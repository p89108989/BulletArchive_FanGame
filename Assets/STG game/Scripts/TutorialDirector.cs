using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 教學模式 (標題畫面的「教學」按鈕，固定 Rio)：沿用戰鬥場景，進場時把砲台、直升機、戰車、Boss 流程等全部關掉，
// 玩家先沒有藍黃護盾、不能攻擊、也不會倒下。開場先用臉部特寫讓 Rio 打招呼 (IBattleOpening，擋住 START)，
// 戰鬥開始後依序跑 8 個階段：移動 → 攻擊 → 護盾 → 能量條技能 (F/Q 超頻) → 特殊敵人與顏色 → 警示圈 → 掉落道具 → UI 介紹，
// 每階段左上角列出目標 (完成的劃線變灰)、左下角 Rio 講解，完成時稱讚老師；全部結束顯示勝利並進結算。
// 只有教學模式才動作，一般戰鬥時這個元件什麼都不做
[DefaultExecutionOrder(-900)]
public class TutorialDirector : MonoBehaviour, IBattleOpening
{
    private const int MoveKeyCount = 5;
    private const int UiLesson = 8;

    [Header("Mode")]
    [SerializeField, Range(1, UiLesson), Tooltip("從第幾階段開始 (調整教學用；正式請保持 1)")] private int firstLesson = 1;
    [SerializeField, Tooltip("這場的選擇 (標題畫面按教學時會標記為教學)")] private GameSelection gameSelection;
    [SerializeField, Tooltip("戰鬥流程 (開場、勝利結算)")] private BattleFlow flow;
    [SerializeField, Tooltip("玩家")] private PlayerHealth player;
    [SerializeField, Tooltip("教學時整個關掉的物件 (砲台群、直升機、戰車、盾兵生成、無盡模式...)")] private GameObject[] disabledObjects = System.Array.Empty<GameObject>();
    [SerializeField, Tooltip("教學時關掉的元件 (Boss 流程、測試快捷鍵...)")] private Behaviour[] disabledBehaviours = System.Array.Empty<Behaviour>();

    [Header("UI")]
    [SerializeField, Tooltip("左上角的教學目標")] private TutorialObjectiveList objectives;
    [SerializeField, Tooltip("左下角 Rio 的對話框")] private TutorialDialogue dialogue;
    [SerializeField, Tooltip("UI 介紹用的聚光燈")] private TutorialSpotlight spotlight;
    [SerializeField, Tooltip("開場的臉部特寫鏡頭，可留空")] private TutorialOpeningCamera openingCamera;

    [Header("Spawns")]
    [SerializeField, Tooltip("教學用的砲台 Prefab")] private GameObject turretPrefab;
    [SerializeField, Tooltip("砲台生成點，留空時生在玩家「畫面上方」turretDistance 處")] private Transform turretSpawnPoint;
    [SerializeField, Tooltip("遊玩視角的相機：敵人生在畫面上方 (鏡頭前方) 才看得到；留空時用角色的正面")] private Transform viewCamera;
    [SerializeField, Min(1f), Tooltip("沒有生成點時，砲台離玩家多遠 (m)")] private float turretDistance = 30f;
    [SerializeField, Tooltip("盾兵 Prefab (需帶 ShieldTrooper)")] private GameObject trooperPrefab;
    [SerializeField, Tooltip("屬性盾雞 Prefab (需帶 PeroroMinion + ColorShield)")] private GameObject chickenPrefab;
    [SerializeField, Tooltip("彈藥包 / 能量箱 Prefab (需帶 EnergyBox)")] private GameObject energyBoxPrefab;
    [SerializeField, Tooltip("醫療包 Prefab (需帶 HealPack)")] private GameObject healPackPrefab;
    [SerializeField, Tooltip("增益道具 Prefab (需帶 BuffBox)")] private GameObject buffBoxPrefab;
    [SerializeField, Tooltip("Q 技能次數補充道具 Prefab (需帶 DroneChargePickup)")] private GameObject chargePickupPrefab;
    [SerializeField, Min(1f), Tooltip("掉落道具教學：前排道具離玩家多遠 (m)")] private float itemDistance = 14f;
    [SerializeField, Min(1f), Tooltip("掉落道具教學：同排道具之間的水平間距 (m)")] private float itemSpacingX = 22f;
    [SerializeField, Min(1f), Tooltip("掉落道具教學：後排與前排道具之間的前後間距 (m)")] private float itemRowSpacing = 14f;
    [SerializeField, Tooltip("場地的最小 X / Z (盾兵活動範圍、彈藥包落點)")] private Vector2 areaMin = new Vector2(-95f, 0f);
    [SerializeField, Tooltip("場地的最大 X / Z")] private Vector2 areaMax = new Vector2(-5f, 79f);
    [SerializeField, Tooltip("地板高度")] private float groundHeight = 0.31f;

    [Header("Turret Fire")]
    [SerializeField, Tooltip("砲台子彈 Prefab (需帶 EnemyBullet)")] private GameObject bulletPrefab;
    [SerializeField, Min(0.2f), Tooltip("護盾教學時砲台每隔幾秒開一槍")] private float fireInterval = 1.2f;
    [SerializeField, Tooltip("子彈速度 (m/s)")] private float bulletSpeed = 30f;
    [SerializeField, Tooltip("瞄準玩家身上往上偏移的高度")] private float aimHeight = 5.8f;

    [Header("Warning Circles")]
    [SerializeField, Tooltip("警示圈 Prefab (需帶 AreaStrike)")] private GameObject warningStrikePrefab;
    [SerializeField, Min(1f), Tooltip("警示圈半徑 (m)")] private float warningStrikeRadius = 10f;
    [SerializeField, Min(0.1f), Tooltip("警示圈從出現到爆炸的時間 (秒)，教學用比實戰寬鬆")] private float warningStrikeSeconds = 2f;
    [SerializeField, Min(0f), Tooltip("階段開始後多久落下第一個圈 (秒)，先讓 Rio 講完說明")] private float warningFirstDelay = 4f;
    [SerializeField, Min(0f), Tooltip("一個圈結束後隔多久落下下一個 (秒)")] private float warningInterval = 1f;
    [SerializeField, Tooltip("警示圈貼地的高度")] private float warningStrikeHeight = 0.35f;

    [Header("Pacing")]
    [SerializeField, Min(0f), Tooltip("稱讚說完後再停幾秒才進下一階段 (真實時間)")] private float praiseHoldSeconds = 1.2f;
    [SerializeField, Min(0f), Tooltip("UI 介紹時聚光燈框比區域大多少 (px)")] private float spotlightPadding = 16f;

    [Header("Lines")]
    [SerializeField, TextArea, Tooltip("開場 (臉部特寫) 依序說的話，玩家按一下才往下")]
    private string[] openingLines =
    {
        "老師，你來了。這裡是千年科學學園的模擬訓練場。",
        "接下來由我，調月リオ，帶你熟悉實戰需要的基本操作。",
        "放心，這裡受到的傷害都只是模擬數據……不用緊張。",
        "那麼，開始吧。",
    };
    [SerializeField] private TutorialLessonText moveLesson = new TutorialLessonText(
        "1. 移動",
        new[] { "W 往上", "A 往左", "S 往下", "D 往右", "Shift 衝刺" },
        new[] { "先從移動開始。用 W A S D 在場地上走動看看。", "按 Shift 可以衝刺，衝刺瞬間有無敵時間。" },
        "做得很好，老師。移動很穩。");
    [SerializeField] private TutorialLessonText attackLesson = new TutorialLessonText(
        "2. 攻擊",
        new[] { "按住滑鼠左鍵射擊", "打中砲台" },
        new[] { "前面出現了一座砲台。", "按住滑鼠左鍵會朝滑鼠方向射擊，試著打中它。" },
        "命中確認。做得很好，老師。");
    [SerializeField] private TutorialLessonText shieldLesson = new TutorialLessonText(
        "3. 護盾",
        new[] { "吸收藍色脈衝攻擊", "吸收黃色烈焰攻擊", "破壞砲台" },
        new[]
        {
            "接下來是護盾。現在幫老師套上藍黃護盾了。",
            "護盾與攻擊同色就能吸收成能量。按 Space 切換藍「脈衝」與黃「烈焰」。",
            "砲台開始發射藍色子彈了，用藍色護盾吸收它。",
        },
        "完美。這就是我們的戰鬥方式，老師。");
    [SerializeField, Tooltip("護盾教學中，藍色吸收成功後換黃色時說的話")] private string shieldYellowLine = "很好。換黃色「烈焰」了，按 Space 切換護盾顏色。";
    [SerializeField, Tooltip("護盾教學中，兩色都吸收後說的話")] private string shieldDestroyLine = "攻擊解鎖了。把那座砲台破壞掉吧。";
    [SerializeField] private TutorialLessonText skillLesson = new TutorialLessonText(
        "4. 能量條與超頻技能",
        new[] { "按 F 使用超頻技能", "按 Q 使用特殊技能" },
        new[]
        {
            "剛才吸收攻擊累積的能量會顯示在右下角，先幫老師補滿。",
            "按 F 消耗藍黃能量發動綠色「超頻」技能，能消除藍黃子彈（紅彈消不掉）。",
            "按 Q 的無人機轟炸一樣屬於綠色「超頻」攻擊，次數有限，關鍵時刻再用。",
        },
        "做得很好，老師。F 與 Q 的時機掌握得很準。");
    [SerializeField] private TutorialLessonText specialLesson = new TutorialLessonText(
        "5. 特殊敵人與顏色",
        new[] { "破除藍盾（脈衝）", "破除黃盾（烈焰）", "用超頻破除綠盾" },
        new[]
        {
            "實戰會遇到帶屬性盾的敵人，攻擊分藍「脈衝」、黃「烈焰」、綠「超頻」。",
            "藍盾用黃色烈焰打、黃盾用藍色脈衝打；打中盾兵同色盾還會反彈喔。",
            "綠盾只能用 F、Q 這類綠色「超頻」攻擊打破（超頻打藍黃盾傷害減半）。",
            "另外實戰偶爾會有玩家打不動的「紅色」盾或符文，需引導 Boss 攻擊破除。",
            "能量已補滿，把眼前三面盾都打破吧！",
        },
        "做得很好，老師。各種顏色的護盾都難不倒你。");
    [SerializeField] private TutorialLessonText warningLesson = new TutorialLessonText(
        "6. 警示圈",
        new[] { "躲開紅色警示圈", "處理藍色警示圈", "處理黃色警示圈" },
        new[]
        {
            "接下來是警示圈。圈填滿瞬間就會爆炸，務必注意顏色。",
            "紅色警示圈無法吸收，請移出圈外或用 Shift 衝刺躲開。",
            "藍色「脈衝」與黃色「烈焰」圈可用同色護盾吸收回能量，先從紅圈開始！",
        },
        "反應很快，老師。實戰中也要時時注意腳下與顏色。");
    [SerializeField, Tooltip("警示圈教學：躲過紅圈後準備出藍圈時說的話")] private string warningBlueLine = "躲得很好。接下來是藍色「脈衝」圈，切藍盾就能直接吸收！";
    [SerializeField, Tooltip("警示圈教學：通過藍圈後準備出黃圈時說的話")] private string warningYellowLine = "很好。最後是黃色「烈焰」圈，換成黃盾試試看！";
    [SerializeField] private TutorialLessonText itemLesson = new TutorialLessonText(
        "7. 掉落道具",
        new[] { "撿起醫療包", "撿起能量箱", "撿起手槍（攻擊增益）", "撿起拉麵（射速增益）", "撿起軍靴（移速增益）", "撿起 Q 補充道具" },
        new[]
        {
            "打倒砲台與特殊敵人會掉落道具，落地前會有綠色光柱標示。",
            "場上排開了所有六種實戰道具，逐一走過去撿起來看看效果吧。",
        },
        "很好。看到綠色光柱記得去撿，老師。");
    [SerializeField, Tooltip("撿到醫療包時的說明")] private string itemHealLine = "醫療包能回復 3 點體力；滿血時會多存成額外體力，受傷優先扣除。";
    [SerializeField, Tooltip("撿到能量箱時的說明")] private string itemEnergyLine = "能量箱能讓藍、黃能量各回 1.5 格（15%），全滿時會留在地上。";
    [SerializeField, Tooltip("撿到手槍增益時的說明")] private string itemDamageBuffLine = "手槍是攻擊力增益道具，撿起後 10 秒內提升傷害，狀態會顯示在左下角。";
    [SerializeField, Tooltip("撿到拉麵增益時的說明")] private string itemFireRateBuffLine = "拉麵是射速增益道具，撿起後 10 秒內加快射擊速度，重複撿會刷新時間。";
    [SerializeField, Tooltip("撿到軍靴增益時的說明")] private string itemMoveSpeedBuffLine = "軍靴是移動速度增益道具，撿起後 10 秒內走位更靈活，方便閃躲彈幕！";
    [SerializeField, Tooltip("撿到 Q 技能補充道具時的說明")] private string itemChargeLine = "盾兵掉落的補充道具可回 1 次 Q 技能次數，次數全滿時會留在地上。";
    [SerializeField, Tooltip("UI 介紹開始時說的話 (玩家按一下才往下)")] private string uiIntroLine = "最後，介紹一下畫面上的資訊。";
    [SerializeField, Tooltip("UI 介紹：依序亮起的區域與說明")] private TutorialSpotlightStop[] uiStops = System.Array.Empty<TutorialSpotlightStop>();
    [SerializeField, TextArea, Tooltip("全部結束時說的話 (玩家按一下才往下)")]
    private string[] endingLines =
    {
        "以上就是全部的基本操作。做得很好，老師。",
        "實戰就交給老師了。我很期待喔。",
    };

    private readonly bool[] moveKeysDone = new bool[MoveKeyCount];
    private PlayerPolarity polarity;
    private PlayerActionLock actionLock;
    private PlayerEnergy energy;
    private PlayerLaser laser;
    private IChargedSkill specialSkill;
    private GameObjectPool bulletPool;
    private System.Action<EnemyBullet> releaseBullet;
    private Coroutine talk;
    private BulletPolarity firePolarity = BulletPolarity.None;
    private float nextFireTime;
    private Transform muzzle;
    private EnemyHealth turretHealth;
    private ShieldTrooper trooper;
    private PeroroMinion yellowChicken;
    private ColorShield yellowChickenShield;
    private PeroroMinion greenChicken;
    private ColorShield greenChickenShield;
    private bool lessonsStarted;
    private bool warningHit;
    private System.Action markWarningHit;
    private System.Action<AreaStrike> removeStrike;

    private static readonly BulletPolarity[] WarningPolarities =
    {
        BulletPolarity.None,
        BulletPolarity.Blue,
        BulletPolarity.Yellow,
    };

    public bool IsTutorial => gameSelection != null && gameSelection.HasSelection && gameSelection.IsTutorial;
    // 目前在第幾階段 (1~8)；還沒開始是 0，全部結束是 9
    public int CurrentLesson { get; private set; }
    public GameObject Turret { get; private set; }

    bool IBattleOpening.IsActive => IsTutorial && openingLines.Length > 0;

    private void Awake()
    {
        if (!IsTutorial)
        {
            enabled = false;
            return;
        }

        foreach (GameObject target in disabledObjects)
        {
            if (target != null) target.SetActive(false);
        }
        foreach (Behaviour behaviour in disabledBehaviours)
        {
            if (behaviour != null) behaviour.enabled = false;
        }

        if (player != null)
        {
            player.CannotDie = true;
            player.PreventHealthLoss = true;
            polarity = player.GetComponent<PlayerPolarity>();
            actionLock = player.GetComponent<PlayerActionLock>();
            energy = player.GetComponent<PlayerEnergy>();
            laser = player.GetComponent<PlayerLaser>();
        }
        if (polarity != null) polarity.SetShieldSuppressed(true);
        if (actionLock != null) actionLock.Lock(this);
        if (bulletPrefab != null) bulletPool = new GameObjectPool(bulletPrefab, null, 6);
        releaseBullet = ReleaseBullet;
        markWarningHit = MarkWarningHit;
        removeStrike = RemoveStrike;
        if (flow != null) flow.Opening = this;
    }

    private void OnEnable()
    {
        if (flow != null) flow.OnBattleStarted += StartLessons;
    }

    private void OnDisable()
    {
        if (flow != null) flow.OnBattleStarted -= StartLessons;
        if (player != null) player.OnDamaged -= markWarningHit;
        if (talk != null) StopCoroutine(talk);
        talk = null;
    }

    private void Update()
    {
        if (CurrentLesson == 1) ReadMoveKeys();
        if (firePolarity != BulletPolarity.None && Time.time >= nextFireTime) FireAtPlayer();
    }

    // ---- 開場 ----

    IEnumerator IBattleOpening.Play()
    {
        if (openingCamera != null) openingCamera.FocusFace();
        foreach (string line in openingLines) yield return dialogue.Say(line, true);
        dialogue.Hide();
        if (openingCamera != null) yield return openingCamera.ReturnToPlay();
    }

    // ---- 流程 ----

    // 戰鬥開始 (START) 時由 BattleFlow 觸發；測試也直接呼叫
    public void StartLessons()
    {
        if (!IsTutorial || lessonsStarted) return;

        lessonsStarted = true;
        StartCoroutine(RunLessons());
    }

    private IEnumerator RunLessons()
    {
        if (firstLesson > 3) SkipBasics();
        if (firstLesson <= 1) yield return MoveLesson();
        if (firstLesson <= 2) yield return AttackLesson();
        if (firstLesson <= 3) yield return ShieldLesson();
        if (firstLesson <= 4) yield return SkillLesson();
        if (firstLesson <= 5) yield return SpecialEnemyLesson();
        if (firstLesson <= 6) yield return WarningLesson();
        if (firstLesson <= 7) yield return ItemLesson();
        yield return UiTour();
        yield return Ending();
    }

    // 從中間階段開始時，補上前面階段解鎖的東西 (護盾、攻擊)
    private void SkipBasics()
    {
        if (polarity != null) polarity.SetShieldSuppressed(false);
        SetAttackLocked(false);
    }

    // 第 1 階段：W A S D Shift 都按過一次
    private IEnumerator MoveLesson()
    {
        System.Array.Clear(moveKeysDone, 0, MoveKeyCount);
        BeginLesson(1, moveLesson);
        while (!objectives.AllComplete) yield return null;
        yield return FinishLesson(moveLesson);
    }

    // 1~5 對應 W A S D Shift (Update 讀鍵盤時呼叫；測試直接呼叫)
    public void NotifyMoveKey(int index)
    {
        if (CurrentLesson != 1 || index < 0 || index >= MoveKeyCount || moveKeysDone[index]) return;

        moveKeysDone[index] = true;
        objectives.Complete(index);
    }

    private void ReadMoveKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.wKey.wasPressedThisFrame) NotifyMoveKey(0);
        if (keyboard.aKey.wasPressedThisFrame) NotifyMoveKey(1);
        if (keyboard.sKey.wasPressedThisFrame) NotifyMoveKey(2);
        if (keyboard.dKey.wasPressedThisFrame) NotifyMoveKey(3);
        if (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame) NotifyMoveKey(4);
    }

    // 第 2 階段：生成砲台、解鎖攻擊；射擊過並打中砲台
    private IEnumerator AttackLesson()
    {
        SpawnTurret();
        BeginLesson(2, attackLesson);
        SetAttackLocked(false);
        if (laser != null) laser.OnShotFired += HandleShotFired;
        if (turretHealth != null) turretHealth.OnDamageTaken += HandleTurretHit;

        while (!objectives.AllComplete) yield return null;

        if (laser != null) laser.OnShotFired -= HandleShotFired;
        if (turretHealth != null) turretHealth.OnDamageTaken -= HandleTurretHit;
        // 打中就先收起攻擊並把砲台補滿血：下一階段要先練護盾，砲台不能在這裡就被打掉
        SetAttackLocked(true);
        if (turretHealth != null) turretHealth.ResetHealth();
        yield return FinishLesson(attackLesson);
    }

    private void HandleShotFired() => objectives.Complete(0);

    private void HandleTurretHit(int amount)
    {
        objectives.Complete(0);
        objectives.Complete(1);
    }

    // 第 3 階段：套上護盾 → 砲台打藍色、吸收後換黃色 → 兩色都吸收後解鎖攻擊、破壞砲台
    private IEnumerator ShieldLesson()
    {
        if (Turret == null) SpawnTurret();
        if (polarity != null) polarity.SetShieldSuppressed(false);
        BeginLesson(3, shieldLesson);
        if (polarity != null) polarity.OnAttackAbsorbed += HandleAbsorbed;
        StartFiring(BulletPolarity.Blue);

        while (!objectives.IsComplete(0)) yield return null;
        StartFiring(BulletPolarity.Yellow);
        Talk(shieldYellowLine);

        while (!objectives.IsComplete(1)) yield return null;
        StartFiring(BulletPolarity.None);
        if (polarity != null) polarity.OnAttackAbsorbed -= HandleAbsorbed;
        SetAttackLocked(false);
        Talk(shieldDestroyLine);

        while (turretHealth != null && !turretHealth.IsDead) yield return null;
        objectives.Complete(2);
        RemoveTurret();
        yield return FinishLesson(shieldLesson);
    }

    private void HandleAbsorbed(BulletPolarity absorbed)
    {
        if (absorbed == BulletPolarity.Blue && firePolarity == BulletPolarity.Blue) objectives.Complete(0);
        if (absorbed == BulletPolarity.Yellow && firePolarity == BulletPolarity.Yellow) objectives.Complete(1);
    }

    // 第 5 階段：藍盾盾兵 + 黃盾小雞 + 綠盾小雞；依序用異色攻擊與 F/Q 綠色超頻技能打破三面盾
    private IEnumerator SpecialEnemyLesson()
    {
        SetAttackLocked(false);
        SpawnSpecialEnemies();
        FillEnergy();
        BeginLesson(5, specialLesson);
        EnergyShield trooperShield = trooper != null ? trooper.Shield : null;

        while (!objectives.AllComplete)
        {
            if (trooperShield == null || trooperShield.IsBroken) objectives.Complete(0);
            if (yellowChickenShield == null || yellowChickenShield.IsBroken) objectives.Complete(1);
            if (greenChickenShield == null || greenChickenShield.IsBroken) objectives.Complete(2);

            // 綠盾還沒破且能量不夠開 F 超頻技能時自動補滿，確保玩家絕不會卡關
            if (!objectives.IsComplete(2) && energy != null && laser != null && !laser.IsBurstActive)
            {
                float need = laser.BurstEnergyCost;
                if (energy.GetEnergy(BulletPolarity.Blue) < need || energy.GetEnergy(BulletPolarity.Yellow) < need)
                    FillEnergy();
            }
            yield return null;
        }

        if (trooper != null) Destroy(trooper.gameObject);
        if (yellowChicken != null) Destroy(yellowChicken.gameObject);
        if (greenChicken != null) Destroy(greenChicken.gameObject);
        trooper = null;
        yellowChicken = null;
        yellowChickenShield = null;
        greenChicken = null;
        greenChickenShield = null;
        yield return FinishLesson(specialLesson);
    }

    private void SpawnSpecialEnemies()
    {
        Vector3 center = PlayerPosition();
        Vector3 forward = PlayerForward();
        Vector3 right = PlayerRight();

        if (trooperPrefab != null)
        {
            GameObject go = Instantiate(trooperPrefab, GroundPoint(center + forward * turretDistance - right * 14f), Quaternion.identity);
            trooper = go.GetComponent<ShieldTrooper>();
            if (trooper != null) trooper.Initialize(player != null ? player.transform : null, BulletPolarity.Blue, 1f, areaMin, areaMax);
            // 教學第 4 階段先關閉盾兵掉落，避免提前掉出 Q 補充道具影響第 6 階段道具教學
            DroneChargeDrop drop = go.GetComponent<DroneChargeDrop>();
            if (drop != null) drop.enabled = false;
            go.SetActive(true);
        }

        if (chickenPrefab != null)
        {
            yellowChicken = SpawnShieldChicken(center + forward * turretDistance, forward, BulletPolarity.Yellow, AttackColor.Yellow, out yellowChickenShield);
            greenChicken = SpawnShieldChicken(center + forward * turretDistance + right * 14f, forward, BulletPolarity.Blue, AttackColor.Green, out greenChickenShield);
        }
    }

    private PeroroMinion SpawnShieldChicken(Vector3 rawSpot, Vector3 forward, BulletPolarity boltPolarity, AttackColor shieldColor, out ColorShield shield)
    {
        Vector3 spot = GroundPoint(rawSpot);
        GameObject go = Instantiate(chickenPrefab, spot, Quaternion.LookRotation(-forward, Vector3.up));
        PeroroMinion minion = go.GetComponent<PeroroMinion>();
        shield = go.GetComponent<ColorShield>();
        if (minion != null)
        {
            minion.Initialize(null, boltPolarity, Mathf.Max(areaMin.x, spot.x - 10f), Mathf.Min(areaMax.x, spot.x + 10f));
            minion.SetShieldColor(shieldColor);
        }
        go.SetActive(true);
        return minion;
    }

    // 第 6 階段：依序練習紅（必須閃避）、藍（脈衝護盾吸收或閃避）、黃（烈焰護盾吸收或閃避）三色警示圈；被打中則重複同色
    private IEnumerator WarningLesson()
    {
        BeginLesson(6, warningLesson);
        if (warningFirstDelay > 0f) yield return new WaitForSeconds(warningFirstDelay);

        int step = 0;
        WaitForSeconds pause = new WaitForSeconds(warningInterval);
        while (step < warningLesson.Objectives.Length)
        {
            BulletPolarity circlePolarity = step < WarningPolarities.Length ? WarningPolarities[step] : BulletPolarity.None;
            AreaStrike strike = SpawnWarningStrike(circlePolarity);
            if (strike == null) break;

            warningHit = false;
            if (player != null) player.OnDamaged += markWarningHit;
            while (strike != null && strike.TimeUntilDetonation > 0f) yield return null;
            // 爆炸判定在 AreaStrike 的 Update 裡，多等一幀確定結果
            yield return null;
            if (player != null) player.OnDamaged -= markWarningHit;

            if (!warningHit)
            {
                objectives.Complete(step++);
                if (step == 1 && !string.IsNullOrEmpty(warningBlueLine)) Talk(warningBlueLine);
                else if (step == 2 && !string.IsNullOrEmpty(warningYellowLine)) Talk(warningYellowLine);
            }
            yield return pause;
        }

        // 沒有警示圈 Prefab：不卡關
        for (int i = 0; i < warningLesson.Objectives.Length; i++) objectives.Complete(i);
        yield return FinishLesson(warningLesson);
    }

    private void MarkWarningHit() => warningHit = true;

    private AreaStrike SpawnWarningStrike(BulletPolarity circlePolarity)
    {
        if (warningStrikePrefab == null) return null;

        Vector3 spot = GroundPoint(PlayerPosition());
        spot.y = warningStrikeHeight;
        GameObject go = Instantiate(warningStrikePrefab, spot, Quaternion.identity);
        go.SetActive(true);
        AreaStrike strike = go.GetComponent<AreaStrike>();
        if (strike == null)
        {
            Destroy(go);
            return null;
        }

        strike.Begin(warningStrikeRadius, warningStrikeSeconds, circlePolarity, removeStrike);
        return strike;
    }

    private void RemoveStrike(AreaStrike strike) => Destroy(strike.gameObject);

    // 第 7 階段：前排（醫療包、能量箱、Q 補充）與後排（手槍攻擊、拉麵射速、軍靴移速）拉開間距排開，全部撿完過關
    private IEnumerator ItemLesson()
    {
        PrepareForItemPickups();
        BeginLesson(7, itemLesson);

        GameObject[] spawned =
        {
            SpawnItemAt(healPackPrefab, -1f, 0f),
            SpawnItemAt(energyBoxPrefab, 0f, 0f),
            SpawnBuffItem(PlayerStatKind.Damage, -1f, 1f),
            SpawnBuffItem(PlayerStatKind.FireRate, 0f, 1f),
            SpawnBuffItem(PlayerStatKind.MoveSpeed, 1f, 1f),
            SpawnItemAt(chargePickupPrefab, 1f, 0f),
        };
        string[] pickupLines =
        {
            itemHealLine,
            itemEnergyLine,
            itemDamageBuffLine,
            itemFireRateBuffLine,
            itemMoveSpeedBuffLine,
            itemChargeLine,
        };

        // 教學中不讓能量箱因 20 秒倒數而自動消失
        if (spawned[1] != null && spawned[1].TryGetComponent(out EnergyBox energyBox)) energyBox.SetLifetime(0f);

        bool[] done = new bool[spawned.Length];
        for (int i = 0; i < spawned.Length; i++)
        {
            if (spawned[i] == null)
            {
                done[i] = true;
                objectives.Complete(i);
            }
        }

        string lastPickedLine = null;
        while (!objectives.AllComplete)
        {
            for (int i = 0; i < spawned.Length; i++)
            {
                if (done[i] || spawned[i] != null) continue;

                done[i] = true;
                objectives.Complete(i);
                lastPickedLine = pickupLines[i];
                if (!objectives.AllComplete && !string.IsNullOrEmpty(pickupLines[i])) Talk(pickupLines[i]);
            }
            yield return null;
        }

        if (!string.IsNullOrEmpty(lastPickedLine) && dialogue != null)
        {
            StopTalk();
            yield return dialogue.Say(lastPickedLine, false);
        }

        yield return FinishLesson(itemLesson);
    }

    private GameObject SpawnBuffItem(PlayerStatKind kind, float col, float row)
    {
        GameObject item = SpawnItemAt(buffBoxPrefab, col, row);
        if (item == null) return null;

        item.name = buffBoxPrefab.name + "_" + kind + "(Clone)";
        if (item.TryGetComponent(out BuffBox buffBox))
        {
            buffBox.SetKind(kind);
            buffBox.SetLifetime(0f);
        }
        return item;
    }

    // 確保能量與 Q 技能次數不是全滿狀態，讓能量箱與 Q 補充道具一定能被撿起來且在 HUD 看見回補效果
    private void PrepareForItemPickups()
    {
        if (energy != null && energy.GetEnergy(BulletPolarity.Blue) >= energy.MaxEnergy && energy.GetEnergy(BulletPolarity.Yellow) >= energy.MaxEnergy)
        {
            energy.Drain(BulletPolarity.Blue, 30f);
            energy.Drain(BulletPolarity.Yellow, 30f);
        }

        if (player != null && specialSkill == null) specialSkill = FindEquippedSkill(player.gameObject);
        if (specialSkill is PlayerDroneStrike drone && drone.Charges >= drone.MaxCharges)
        {
            drone.ConsumeCharge();
        }
    }

    // col：-1 左、0 中、+1 右；row：0 前排、1 後排，拉開間距避免一次不小心全吃
    private GameObject SpawnItemAt(GameObject prefab, float col, float row)
    {
        if (prefab == null) return null;

        // 以場地中心為基準避免玩家靠牆時把道具擠在一起，同時確保落在玩家正上方視野內
        Vector3 forward = PlayerForward();
        Vector3 right = PlayerRight();
        Vector3 baseSpot = PlayerPosition() + forward * (itemDistance + row * itemRowSpacing);
        // 水平先夾進離牆壁留白的位置，再左右拉開 itemSpacingX
        float safeMinX = areaMin.x + itemSpacingX + 4f;
        float safeMaxX = areaMax.x - itemSpacingX - 4f;
        if (safeMinX <= safeMaxX) baseSpot.x = Mathf.Clamp(baseSpot.x, safeMinX, safeMaxX);

        Vector3 spot = baseSpot + right * (col * itemSpacingX);
        GameObject item = Instantiate(prefab, GroundPoint(spot), Quaternion.identity);
        item.SetActive(true);
        return item;
    }

    // 第 4 階段：能量直接補滿 → 按 F (超頻技能) → 按 Q (特殊超頻技能)。放一座打不壞的砲台當 Q 的目標
    private IEnumerator SkillLesson()
    {
        SetAttackLocked(false);
        SpawnTurret();
        if (turretHealth != null) turretHealth.DamageMultiplier = 0f;
        // 角色的技能在 PlayerLoadout 套用後才知道是哪個，到這裡再找
        if (player != null) specialSkill = FindEquippedSkill(player.gameObject);
        if (specialSkill != null) specialSkill.AddCharges(1);
        BeginLesson(4, skillLesson);
        if (laser != null) laser.OnBurstStarted += HandleBurst;
        if (specialSkill != null) specialSkill.OnSkillStarted += HandleSpecialSkill;
        FillEnergy();

        while (!objectives.AllComplete)
        {
            // 先按了 Q 把次數用掉、F 還沒成功：補回次數，免得卡住
            if (specialSkill != null && !objectives.IsComplete(1) && specialSkill.Charges <= 0) specialSkill.AddCharges(1);
            yield return null;
        }

        if (laser != null) laser.OnBurstStarted -= HandleBurst;
        if (specialSkill != null) specialSkill.OnSkillStarted -= HandleSpecialSkill;
        yield return FinishLesson(skillLesson);
        RemoveTurret();
    }

    private void HandleBurst() => objectives.Complete(0);

    private void HandleSpecialSkill() => objectives.Complete(1);

    private void FillEnergy()
    {
        if (energy == null) return;

        energy.Add(BulletPolarity.Blue, energy.MaxEnergy);
        energy.Add(BulletPolarity.Yellow, energy.MaxEnergy);
    }

    // 第 8 階段：遊戲暫停、畫面壓暗，HUD 各區域依序亮起來講解
    private IEnumerator UiTour()
    {
        CurrentLesson = UiLesson;
        StopTalk();
        objectives.Hide();
        float previousScale = Time.timeScale;
        Time.timeScale = 0f;

        yield return dialogue.Say(uiIntroLine, true);
        foreach (TutorialSpotlightStop stop in uiStops)
        {
            if (stop.Target == null || !stop.Target.gameObject.activeInHierarchy) continue;

            if (spotlight != null) spotlight.Focus(stop.Target, spotlightPadding);
            yield return dialogue.Say(stop.Line, true);
        }

        if (spotlight != null) spotlight.Hide();
        Time.timeScale = previousScale;
    }

    private IEnumerator Ending()
    {
        CurrentLesson = UiLesson + 1;
        foreach (string line in endingLines) yield return dialogue.Say(line, true);
        dialogue.Hide();
        if (flow != null) flow.ShowVictory();
    }

    // ---- 共用 ----

    private void BeginLesson(int lesson, TutorialLessonText text)
    {
        CurrentLesson = lesson;
        objectives.Show(text.Title, text.Objectives);
        Talk(text.Lines);
    }

    // 目標全部完成：打斷還沒講完的說明，稱讚老師，停一下再進下一階段
    private IEnumerator FinishLesson(TutorialLessonText text)
    {
        StopTalk();
        if (!string.IsNullOrEmpty(text.Praise)) yield return dialogue.Say(text.Praise, false);
        if (praiseHoldSeconds > 0f) yield return new WaitForSecondsRealtime(praiseHoldSeconds);
    }

    private void Talk(params string[] lines)
    {
        StopTalk();
        if (dialogue != null && lines.Length > 0) talk = StartCoroutine(TalkLines(lines));
    }

    private IEnumerator TalkLines(string[] lines)
    {
        foreach (string line in lines) yield return dialogue.Say(line, false);
        talk = null;
    }

    private void StopTalk()
    {
        if (talk != null) StopCoroutine(talk);
        talk = null;
    }

    private void SetAttackLocked(bool locked)
    {
        if (actionLock == null) return;

        if (locked) actionLock.Lock(this);
        else actionLock.Unlock(this);
    }

    // 教學砲台：不掉落道具、不重生 (DisableOnDeath 倒下只是關掉，這裡另外整個移除)
    private void SpawnTurret()
    {
        RemoveTurret();
        if (turretPrefab == null) return;

        Vector3 position = turretSpawnPoint != null ? turretSpawnPoint.position : GroundPoint(PlayerPosition() + PlayerForward() * turretDistance);
        Turret = Instantiate(turretPrefab, position, Quaternion.LookRotation(-PlayerForward(), Vector3.up));
        HealPackDrop drop = Turret.GetComponent<HealPackDrop>();
        if (drop != null) drop.enabled = false;
        Turret.SetActive(true);
        turretHealth = Turret.GetComponent<EnemyHealth>();
        muzzle = FindChild(Turret.transform, "Muzzle");
    }

    private void RemoveTurret()
    {
        if (Turret != null) Destroy(Turret);
        Turret = null;
        turretHealth = null;
        muzzle = null;
    }

    private void StartFiring(BulletPolarity color)
    {
        firePolarity = color;
        nextFireTime = Time.time + fireInterval;
    }

    private void FireAtPlayer()
    {
        nextFireTime = Time.time + fireInterval;
        if (bulletPool == null || player == null || Turret == null || !Turret.activeInHierarchy) return;

        Vector3 from = muzzle != null ? muzzle.position : Turret.transform.position + Vector3.up * aimHeight;
        Vector3 direction = (player.transform.position + Vector3.up * aimHeight - from).normalized;
        GameObject bullet = bulletPool.Get(from, Quaternion.identity);
        bullet.GetComponent<EnemyBullet>().Launch(direction, bulletSpeed, firePolarity, releaseBullet);
    }

    private void ReleaseBullet(EnemyBullet bullet) => bulletPool.Release(bullet.gameObject);

    private Vector3 PlayerPosition() => player != null ? player.transform.position : transform.position;

    // 「前方」= 畫面上方 (鏡頭朝向的水平方向)；角色自己的正面常常朝著鏡頭，生在那邊會擋住畫面
    private Vector3 PlayerForward()
    {
        Vector3 forward = viewCamera != null ? viewCamera.forward : player != null ? player.transform.forward : Vector3.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
    }

    private Vector3 PlayerRight() => Vector3.Cross(Vector3.up, PlayerForward());

    // 夾在場地內、貼地
    private Vector3 GroundPoint(Vector3 point)
    {
        point.x = Mathf.Clamp(point.x, areaMin.x, areaMax.x);
        point.z = Mathf.Clamp(point.z, areaMin.y, areaMax.y);
        point.y = groundHeight;
        return point;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName) return child;
        }
        return null;
    }

    // 選到的角色的 Q 技能 (PlayerLoadout 只開選到的角色的技能)
    private static IChargedSkill FindEquippedSkill(GameObject owner)
    {
        foreach (IChargedSkill skill in owner.GetComponents<IChargedSkill>())
        {
            if (skill.IsEquipped) return skill;
        }
        return null;
    }
}
