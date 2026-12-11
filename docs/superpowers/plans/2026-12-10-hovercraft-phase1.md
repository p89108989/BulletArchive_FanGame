# HoverCraft 第一階段 (Wakamo 本體) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 新 Boss「Wakamo HoverCraft」的第一階段：Wakamo 本體 500 血，開場飛彈煙塵、紅色線條普通攻擊、Exs 六連射、溢傷炸彈 + 六符文機制，加上玩家 buff/debuff 系統與「綠打藍黃盾減半」。

**Architecture:** 每個攻擊 / 機制一個 MonoBehaviour，由 `HoverWakamoBrain` 依優先權排程 (機制 > 六連射 > 普通攻擊)；
Boss 子彈是自管物件池的線條彈 (`BossLineShot`)，用線段距離判定玩家與紅符文；buff 是玩家身上的 `PlayerStatModifiers`，射擊 / 彈匣 / 移動讀倍率。
Prefab、Animator Controller、BossProfile 由 Editor Builder 產生 (`HoverWakamoPrefabBuilder`)。

**Tech Stack:** Unity 6000.0.74f1 URP、Unity Test Framework (EditMode / PlayMode，經 UnityMCP run_tests)。

**Spec:** docs/superpowers/specs/2026-12-10-hovercraft-phase1-design.md

## Global Constraints
- 遵守 CLAUDE.md：`[SerializeField] private` + Tooltip、Awake 快取、OnEnable/OnDisable 註冊事件、無每幀 GC、註解寫「為什麼」、Editor 腳本放 Editor/。
- 所有回覆繁體中文；**不 commit** (使用者沒要求)，計畫中的 commit 步驟一律略過。
- Builder 執行前檢查場景 isDirty，不覆蓋使用者未存的編輯；Play Mode 中不重新編譯。
- `D:\BA_asset resource\output` 只能讀 / 複製。
- 數值 (全部開 Inspector)：Wakamo 500 血；子彈每發 2；普攻冷卻 1.5 s；六連射冷卻 12 s；第六發扇形 60° 7 發；
  溢傷：50% 血量或每 60 s、炸彈 30 s、成功引爆扣 10；符文 buff 20 血、紅符文被 Wakamo 打 2 下破；暈眩 6 s、受傷 ×1.5；
  buff 射速 +30% (Wakamo 換彈 +30%)、移速 +25%、傷害 +30%；debuff 各 -25%。Boss 子彈外觀 = 玩家第 4 發紅光彈 ×1.75。

## Review Focus
1. 機制進行中 Wakamo 死亡 / 第一階段結束：炸彈、符文、存著的 buff 必須清掉，不能在之後引爆扣血。
2. 玩家在炸彈判定前死亡：判定不再觸發、不報錯。
3. 符文剛好生成在牆外 / 玩家活動範圍外：六角形半徑要受活動範圍限制，玩家必須打得到、撿得到。
4. buff 與 debuff 疊加或第二次機制開始：上一輪效果先清掉再重新計算，倍率不能累乘。
5. 暈眩期間不出手攻擊，暈眩結束恢復；暈眩中再次觸發機制要等暈眩結束。

---

### Task 1: 綠色攻擊打藍黃盾傷害減半
**Files:** Modify `Scripts/ColorShield.cs`、`Scripts/EnemyHealth.cs`、`Scripts/EnergyShield.cs`；Create `Scripts/IDamageScale.cs`；Test `Tests/PlayMode/GreenHalfShieldTests.cs`
**Interfaces — Produces:** `public interface IDamageScale { float DamageScale(AttackColor color); }` (EnemyHealth 在同物件上找，乘進傷害)；
`AttackColors.ShieldScale(AttackColor shield, AttackColor attack)`：shield 藍/黃 且 attack 綠 → 0.5，其餘 1。
- [ ] 寫測試：藍雞盾 shieldHealth 10 被綠色打 10 → 盾未破、再打 10 → 破；被黃色打 10 → 破。黃色 EnergyShield (EnemyHealth 20) 被綠打 10 → 剩 15。
- [ ] 跑測試確認失敗。
- [ ] 實作：ColorShield 用 float 累積 (小數帶到下一次)；EnergyShield 實作 IDamageScale (綠 → 0.5)；EnemyHealth.TakeDamage 乘上 scale (與 DamageMultiplier 同一個 carry)。
- [ ] 跑測試 + 既有 ColorShield / ShieldTrooper 測試全綠。

### Task 2: 玩家 buff / debuff (PlayerStatModifiers)
**Files:** Create `Scripts/PlayerStatModifiers.cs`、`Scripts/PlayerStatKind.cs`；Modify `PlayerLaser.cs`、`PlayerMagazine.cs`、`PlayerMovement.cs`、`Editor/PlayerLoadoutBuilder.cs` (玩家加元件)；Test `Tests/PlayMode/PlayerStatModifiersTests.cs`
**Interfaces — Produces:**
`enum PlayerStatKind { FireRate, MoveSpeed, Damage }`；
`PlayerStatModifiers`：`float FireRate`、`float MoveSpeed`、`float Damage`、`float ReloadSpeed` (皆為倍率，預設 1)；
`void Apply(PlayerStatKind kind, bool buff)` (同一種同方向不重複疊；FireRate 同時改 ReloadSpeed)、`void ClearAll()`、`event Action OnChanged`；
Inspector：buffFireRate 0.3、buffMoveSpeed 0.25、buffDamage 0.3、buffReload 0.3、debuffAmount 0.25。
- [ ] 測試：Apply(FireRate,true) → FireRate 1.3、ReloadSpeed 1.3；重複 Apply 不變；Apply(MoveSpeed,false) → 0.75；ClearAll → 全 1。
- [ ] 測試：玩家 Wakamo 彈匣 shotInterval 0.8 在 FireRate 1.3 時兩發間隔 ≈ 0.615；換彈時間 / 1.3；PlayerMovement 速度 ×MoveSpeed；PlayerLaser FireOne 傷害 ×Damage 四捨五入 (最少 1)。
- [ ] 失敗 → 實作 (各元件 Awake 快取 `GetComponent<PlayerStatModifiers>()`，可為 null = 倍率 1) → 全綠。

### Task 3: Boss 線條子彈 (BossLineShot / BossLineShooter)
**Files:** Create `Scripts/BossLineShooter.cs`、`Scripts/IBossShotTarget.cs`；Test `Tests/PlayMode/BossLineShotTests.cs`
**Interfaces — Produces:**
`public interface IBossShotTarget { bool IsHitBy(Vector3 from, Vector3 to, float radius); void OnBossShotHit(); }` (紅符文實作)；
`BossLineShooter : MonoBehaviour`：`void Fire(Vector3 origin, Vector3 direction)`、`static void Register/Unregister(IBossShotTarget)`、
Inspector：speed 150、range 150、length 7 (同玩家)、hitRadius 1、damage 2、lineWidthScale 1.3×1.75、shotMaterial (紅)、trailPrefab (紅光彈)、poolSize 16。
子彈每幀從舊位置掃到新位置：碰到玩家 (`PlayerHealth`, 水平距離 ≤ hitRadius + 玩家半徑) → TakeDamage(damage) 並消失；碰到 IBossShotTarget → OnBossShotHit 一次 (同一發不重複)，**繼續飛** (穿過)。
- [ ] 測試：朝玩家發射 → 玩家扣 2；朝旁邊發射 → 不扣；路線上的假 IBossShotTarget 被通知一次且子彈繼續打到後面的玩家。
- [ ] 失敗 → 實作 → 綠。

### Task 4: 符文 (OverflowRune) 與 buff 道具 (BuffPickup)
**Files:** Create `Scripts/OverflowRune.cs`、`Scripts/BuffPickup.cs`；Test `Tests/PlayMode/OverflowRuneTests.cs`
**Interfaces — Produces:**
`OverflowRune`：`enum RuneKind { Buff, Debuff }`；`void Setup(RuneKind kind, AttackColor color)`；`event Action<OverflowRune> OnBroken`；
Buff：需要 EnemyHealth (20 血) + 自己當 IDamageGate (`!ColorShield 規則 BrokenBy` → 擋) + IDamageScale (藍黃被綠 ×0.5)；破掉時生成 BuffPickup (隨機 PlayerStatKind)。
Debuff：不吃玩家傷害 (gate 全擋、skillTargetable false)，實作 IBossShotTarget，被打 hitsToBreak (2) 次破掉。
`BuffPickup`：`PlayerStatKind Kind`、`event Action<BuffPickup> OnCollected`；玩家碰到 (trigger, Player tag) 收下並消失。三種外觀 Prefab 由 kind 選。
- [ ] 測試：藍 buff 符文被藍打 30 不掉血、被黃打 20 破並掉出 pickup；被綠打 20 剩 10；紅符文被玩家打不掉、被 OnBossShotHit 兩次破；玩家碰 pickup → OnCollected(kind)。
- [ ] 失敗 → 實作 → 綠。

### Task 5: 溢傷機制 (HoverOverflowMechanic)
**Files:** Create `Scripts/HoverOverflowMechanic.cs`；Test `Tests/PlayMode/HoverOverflowMechanicTests.cs`
**Interfaces — Consumes:** Task 2、4。**Produces:**
`bool IsRunning`、`bool IsStunned`、`int DebuffStacks`、`int StoredBuffCount`、`float BombRemaining`、`void Initialize(EnemyHealth boss, PlayerHealth player, PlayerStatModifiers stats, Vector2 areaMin, Vector2 areaMax)`、`bool ShouldTrigger`、`IEnumerator Run()`、`void EndPhase()` (清掉一切)、`event Action OnStunStarted/OnStunEnded`。
Inspector：healthThreshold 0.5、interval 60、bombDuration 30、bombDamage 10、stunDuration 6、stunDamageMultiplier 1.5、hexRadius (會被活動範圍夾住，留 4 m 邊)、runePrefabs、炸彈煙霧 Prefab (Wakamo_MarkSmoke)、爆炸 Prefab (Wakamo_Detonation)。
流程：開始 → ClearAll 上一輪效果 → 6 個頂點洗牌放 3 紅 + 藍黃綠 → 玩家掛煙霧倒數 → 每破一紅 DebuffStacks++、每撿一 pickup 存起 → 時間到收掉剩下符文與 pickup →
stacks ≥ 3：Boss DamageMultiplier 1.5、暈眩 stunDuration、套用存著的 buff；否則玩家 TakeDamage(10) + 隨機 debuff。下次觸發的計時從結束時算。
- [ ] 測試 (縮短時間)：觸發後場上 6 符文 (3 紅、藍黃綠各 1)、都在活動範圍內、彼此距離相等於六角形；3 紅破 → 判定時 IsStunned、Boss 受傷 ×1.5、撿的 buff 生效；不足 3 → 玩家扣 10 + 有一項倍率 0.75；血量掉到 50% 立刻觸發；EndPhase 中途呼叫 → 符文消失、不扣血、倍率回 1。
- [ ] 失敗 → 實作 → 綠。

### Task 6: 攻擊 (普攻 / 六連射) 與大腦 (HoverWakamoBrain)
**Files:** Create `Scripts/HoverWakamoNormalAttack.cs`、`Scripts/HoverWakamoSixShot.cs`、`Scripts/HoverWakamoBrain.cs`、`Scripts/SixShotPattern.cs`；Test `Tests/PlayMode/HoverWakamoAttackTests.cs`、`Tests/EditMode/SixShotPatternTests.cs`
**Interfaces — Produces:**
`SixShotPattern.SweepDirections(Vector3 toPlayer, int count=5, float arc=180)` → 逆時針 (由上往下看) 從 -90° 到 +90° 平均分佈；`FanDirections(Vector3 toPlayer, int count=7, float angle=60)`。
`HoverWakamoNormalAttack`：`IEnumerator Attack()` 面向玩家 → 播 Normal_Attack → 射 1 發；cooldown 1.5。
`HoverWakamoSixShot`：`IEnumerator Attack()` 播 Exs；`shotTimes[]` (動畫時間，含 0.5 倍速後實際秒數，Inspector 可調) 依序射 5 發掃射、第 6 發扇形；丟傘段 speed 1、連射段 speed 0.5 (`slowFrom` 動畫時間)；cooldown 12。
`HoverWakamoBrain`：協程迴圈，Boss 死亡 / 暈眩時停手；優先權 機制 > 六連射 > 普攻；轉身面向玩家 (每幀插值)。
- [ ] EditMode 測試 SixShotPattern：第一發在玩家方向右側 90°、依序逆時針、第五發左側 90°；扇形中心對準玩家、兩端 ±30°。
- [ ] PlayMode 測試：普攻 1.5 s 內最多一發；六連射總共 5 + 7 發子彈；暈眩中不射；機制觸發時優先於攻擊。
- [ ] 失敗 → 實作 → 綠。實作時用 Exs 動畫取樣 (手部 / 槍口骨骼) 找出射擊時間點填 shotTimes 預設值。

### Task 7: 開場 (HoverWakamoOpening)
**Files:** Create `Scripts/HoverWakamoOpening.cs`；Test 併入 `HoverWakamoAttackTests.cs`
**Interfaces — Produces:** `IEnumerator Play()`：Wakamo 隱藏 → 飛彈從天空斜飛到場中 (missileFlightTime 1.2) → 爆炸 + 灰色煙塵 → 玩家沿「中心→玩家」方向被推到活動範圍邊緣 (pushDuration 0.8，期間鎖操作 PlayerActionLock) → 煙塵持續 smokeDuration 2.5 後散去 → Wakamo 出現 → Brain 開始。
- [ ] 測試：開場結束時玩家距離活動範圍邊緣 < 3 m 且在中心反方向；Brain 在開場結束前不出手。
- [ ] 失敗 → 實作 → 綠。

### Task 8: Prefab / Profile / HUD Builder
**Files:** Create `Scripts/Editor/HoverWakamoPrefabBuilder.cs`、`Scripts/HoverMechanicHud.cs`；Modify `Editor/BossProfileBuilder.cs` (Boss_HoverCraft.asset，Portrait_Raidboss_RaidHoverCraft)；Test `Tests/EditMode/HoverWakamoBuildTests.cs`
**Produces:** `Tools/STG/Build Boss HoverCraft`：Prefab `resources/prefab/Boss_HoverCraft.prefab` (CH0175 模型紅色調不用改、隱藏傘以外照玩家版)、Controller (Idle / Normal_Attack / Reload / Exs / Vital_Panic / Vital_Death)、EnemyHealth 500、受擊閃白、BossDeathPerformance (第一批：倒地後結束)、
BossLineShooter (紅材質 + 紅 EmpoweredTrail ×1.75)、符文 / pickup Prefab (PoolFlake、BuffAttackObject、HealObject、TileObject)、開場飛彈 (Wakamo_HoverCraft_Missile_01)、灰色煙塵。
HUD：畫面上方血條下的一行文字 (炸彈倒數、Wakamo debuff x/3、已撿 buff 數、目前效果)。
- [ ] EditMode 測試：Prefab 存在且有上述元件、血量 500、Controller 有六個狀態、Profile 指到 Prefab；符文 Prefab 有 EnemyHealth 20。
- [ ] 失敗 → 建置 → 綠 → 跑全部 EditMode + PlayMode。
- [ ] 實機 (DebugBossShortcut) 看一輪：開場、普攻、六連射、機制兩種結果，截圖確認後刪當天截圖。
