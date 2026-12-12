using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// HoverCraft 第一階段 (Wakamo 本體) 的溢傷機制 (使用者 2026-12-10)：
// 開戰 15 秒、王血量第一次掉到 35% 各觸發一次 (第一輪回饋：拿掉 60 秒循環) →
// Wakamo 播 Callsign 爆出紅色氣焰 (玩家身上也冒一份 1/3 大小的) → 地上冒紅煙、在以王為中心的六角形頂點生成 6 個符文
// (3 紅 + 藍黃綠各一，哪顆在哪個頂點隨機；頂點和牆之間留一段讓玩家站，才能「王 → 符文 → 玩家 → 牆」引王的子彈打符文) → 炸彈開始倒數。玩家打破 buff 符文、撿道具先存起來；引導 Wakamo 打破紅符文讓她疊 debuff。
// 時間到判定：Wakamo 疊滿 3 層 → 引爆失敗，Wakamo 暈眩 (受到傷害 ×1.5)，玩家拿到存著的 buff；
// 否則引爆成功，玩家扣血並隨機吃一種 debuff。效果持續到下一次機制或第一階段結束 (EndPhase)
public class HoverOverflowMechanic : MonoBehaviour
{
    [Header("Trigger")]
    [SerializeField, Min(0f), Tooltip("開戰後幾秒觸發第一次 (只有一次)")] private float openingTriggerDelay = 15f;
    [SerializeField, Range(0f, 1f), Tooltip("王血量第一次掉到這個比例時觸發 (只有一次)")] private float healthThreshold = 0.35f;

    [Header("Intro")]
    [SerializeField, Tooltip("播 Callsign 的 Animator，可留空")] private Animator animator;
    [SerializeField, Tooltip("爆氣演出的狀態名稱")] private string castState = "Callsign";
    [SerializeField, Tooltip("演出結束回到的狀態名稱")] private string idleState = "Idle";
    [SerializeField, Min(0f), Tooltip("爆氣演出長度 (秒)，期間 Wakamo 不攻擊、炸彈還沒開始倒數")] private float castDuration = 1.67f;
    [SerializeField, Min(0f), Tooltip("演出開始後幾秒冒出符文")] private float runeSpawnDelay = 0.6f;
    [SerializeField, Tooltip("符文冒出來時的紅色煙塵，可留空")] private GameObject runeSmokePrefab;
    // 使用者 2026-12-11：原本氣墊船電場的紅色雷光改放在 Wakamo 施放機制時的腳下
    [SerializeField, Tooltip("機制期間 Wakamo 腳下的紅色雷光，可留空")] private GameObject footFieldPrefab;
    [SerializeField, Min(0.1f), Tooltip("腳下雷光的半徑 (世界 m)")] private float footFieldRadius = 9f;
    [SerializeField, Min(0.1f), Tooltip("雷光 Prefab 設計時對應的半徑 (m)")] private float footFieldReferenceRadius = 6f;

    [Header("Bomb")]
    [SerializeField, Min(0.1f), Tooltip("炸彈幾秒後判定")] private float bombDuration = 30f;
    [SerializeField, Min(0), Tooltip("引爆成功時玩家扣多少血")] private int bombDamage = 10;
    [SerializeField, Min(1), Tooltip("Wakamo 要疊幾層 debuff 才會引爆失敗")] private int stacksNeeded = 3;
    [SerializeField, Tooltip("掛在玩家身上的炸彈外觀 (Wakamo Q 的印記煙霧)，可留空")] private GameObject bombMarkPrefab;
    [SerializeField, Tooltip("炸彈外觀離玩家腳底的高度 (世界 m)；貼近地板，放頭上太搶眼")] private float bombMarkHeight = 0.8f;
    [SerializeField, Min(0.01f), Tooltip("炸彈外觀相對 Prefab 原本的大小")] private float bombMarkScale = 2f / 9f;
    [SerializeField, Tooltip("引爆的爆炸特效，可留空")] private GameObject detonationPrefab;
    [SerializeField, Tooltip("引爆的聲音")] private SoundEffect detonationSound = new SoundEffect();
    [SerializeField, Tooltip("機制開始時 Wakamo 喊的 EX 語音")] private SoundEffect castVoice = new SoundEffect();

    [Header("Stun")]
    [SerializeField, Min(0.1f), Tooltip("引爆失敗時 Wakamo 暈眩幾秒")] private float stunDuration = 6f;
    [SerializeField, Min(1f), Tooltip("暈眩時受到的傷害倍率")] private float stunDamageMultiplier = 1.5f;
    [SerializeField, Tooltip("機制成功使 Boss Wakamo 暈眩時，在 Boss 身上引爆的玩家 Q 技能爆炸特效 (留空則沿用 detonationPrefab)")] private GameObject bossDetonationPrefab;
    [SerializeField, Min(0.1f), Tooltip("Boss 身上爆炸特效的縮放倍率")] private float bossDetonationScale = 1.45f;
    [SerializeField, Tooltip("Boss 身上爆炸特效離腳底的高度 (m)")] private float bossDetonationHeight = 5.5f;

    [Header("Status Effects")]
    [SerializeField, Tooltip("打破紅符文時飛向 Wakamo 的紅色能量球，可留空")] private HomingOrb debuffOrbPrefab;
    [SerializeField, Tooltip("打破藍／黃／綠符文時飛向玩家的綠色能量球，可留空")] private HomingOrb buffOrbPrefab;
    [SerializeField, Tooltip("角色身上的狀態箭頭 (buff 往上飄、debuff 往下掉)，Wakamo 和玩家各掛一份，可留空")] private StatusArrows statusArrowsPrefab;
    [SerializeField, Min(0.01f), Tooltip("玩家身上狀態箭頭的大小 (Prefab 以 1.6 m 高的角色為準；場上玩家約 10 m 高，換算掉角色本身的縮放)")] private float statusArrowsScale = 6f;
    [SerializeField, Min(0.01f), Tooltip("Wakamo 身上狀態箭頭的大小 (Boss 約 16 m 高)")] private float bossArrowsScale = 10f;

    [Header("Runes")]
    [SerializeField, Tooltip("buff 符文 Prefab (藍 / 黃 / 綠共用，由 Setup 換色)")] private OverflowRune buffRunePrefab;
    [SerializeField, Tooltip("debuff 符文 Prefab (紅)")] private OverflowRune debuffRunePrefab;
    [SerializeField, Min(1f), Tooltip("六角形的半徑上限 (m)；會再縮到每個頂點都在玩家活動範圍內")] private float hexRadius = 45f;
    [SerializeField, Min(0f), Tooltip("頂點離活動範圍邊緣至少留多少 (m)：要夠玩家站在符文和牆中間，引 Wakamo 的子彈打符文")] private float edgeMargin = 18f;
    [SerializeField, Tooltip("六角形第一個頂點的角度 (度，0 = 正右方)")] private float hexStartAngle = 90f;

    private static readonly AttackColor[] BuffColors = { AttackColor.Blue, AttackColor.Yellow, AttackColor.Green };

    private readonly List<OverflowRune> runes = new List<OverflowRune>(6);
    private readonly List<BuffPickup> pickups = new List<BuffPickup>(3);
    private readonly List<PlayerStatKind> storedBuffs = new List<PlayerStatKind>(3);
    private readonly int[] slotOrder = { 0, 1, 2, 3, 4, 5 };

    private EnemyHealth boss;
    private PlayerHealth player;
    private PlayerStatModifiers stats;
    private Vector2 areaMin;
    private Vector2 areaMax;
    private bool initialized;
    private bool ended;
    private bool thresholdUsed;
    private bool openingTriggerUsed;
    private float openingTriggerAt;
    private float bombEndTime;
    private GameObject bombMark;
    private GameObject footField;
    private StatusArrows bossArrows;
    private StatusArrows playerArrows;
    private Action refreshStatus;
    private Coroutine routine;
    private Action<OverflowRune, BuffPickup> runeBroken;
    private Action<BuffPickup> pickupCollected;

    public IReadOnlyList<OverflowRune> Runes => runes;
    public bool IsRunning { get; private set; }
    public bool IsStunned { get; private set; }
    public bool IsCasting { get; private set; }
    public int DebuffStacks { get; private set; }
    public int StacksNeeded => stacksNeeded;
    public int StoredBuffCount => storedBuffs.Count;
    // 爆氣演出期間顯示滿的秒數 (倒數從符文出來、演出結束才開始)
    public float BombRemaining => IsRunning ? Mathf.Clamp(bombEndTime - Time.time, 0f, bombDuration) : 0f;
    // 門檻血量取整數 (500 × 0.35f 在 float 是 174.99997，不取整 175 血會判定沒到)
    private bool BelowThreshold => boss.CurrentHealth <= Mathf.RoundToInt(boss.MaxHealth * healthThreshold);

    // 現在該不該觸發 (Wakamo 的大腦每幀問)；機制進行中、暈眩中、第一階段結束後都不會
    public bool ShouldTrigger
    {
        get
        {
            if (!initialized || ended || IsRunning || IsStunned || boss == null || boss.IsDead) return false;
            bool lowHealth = !thresholdUsed && BelowThreshold;
            bool openingDue = !openingTriggerUsed && Time.time >= openingTriggerAt;
            return lowHealth || openingDue;
        }
    }

    public event Action OnStunStarted;
    public event Action OnStunEnded;
    // 機制開始 / 結束 (HUD)
    public event Action OnMechanicStarted;
    public event Action OnMechanicEnded;
    // 疊層數、存著的 buff 改變時 (HUD)
    public event Action OnProgressChanged;

    private void Awake()
    {
        runeBroken = HandleRuneBroken;
        pickupCollected = HandlePickupCollected;
        refreshStatus = RefreshStatus;
    }

    private void OnEnable()
    {
        if (stats != null) stats.OnChanged += refreshStatus;
    }

    private void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        Cleanup();
        IsRunning = false;
        IsCasting = false;
        EndStun();
        if (stats != null) stats.OnChanged -= refreshStatus;
        DestroyArrows();
    }

    // 第一階段開始時呼叫：活動範圍 (X / Z) 用來把符文放在玩家到得了的地方
    public void Initialize(EnemyHealth bossHealth, PlayerHealth target, PlayerStatModifiers playerStats, Vector2 min, Vector2 max)
    {
        if (stats != null && isActiveAndEnabled) stats.OnChanged -= refreshStatus;
        boss = bossHealth;
        player = target;
        stats = playerStats;
        if (stats != null && isActiveAndEnabled) stats.OnChanged += refreshStatus;
        areaMin = Vector2.Min(min, max);
        areaMax = Vector2.Max(min, max);
        initialized = true;
        ended = false;
        openingTriggerAt = Time.time + openingTriggerDelay;
        DestroyArrows();
        bossArrows = SpawnArrows(boss != null ? boss.transform : null, bossArrowsScale);
        playerArrows = SpawnArrows(player != null ? player.transform : null, statusArrowsScale);
        RefreshStatus();
    }

    public void Begin()
    {
        if (!initialized || ended || IsRunning) return;

        castVoice.PlayAsVoice();
        routine = StartCoroutine(Run());
    }

    // 撿到 buff 道具：先存起來，引爆失敗時才生效
    public void StoreBuff(PlayerStatKind kind)
    {
        if (!IsRunning) return;

        storedBuffs.Add(kind);
        RefreshStatus();
        OnProgressChanged?.Invoke();
    }

    // 第一階段結束：收掉符文、炸彈、所有效果，之後不再觸發
    public void EndPhase()
    {
        ended = true;
        if (routine != null) StopCoroutine(routine);
        routine = null;
        Cleanup();
        bool wasRunning = IsRunning;
        IsRunning = false;
        IsCasting = false;
        EndStun();
        if (stats != null) stats.ClearAll();
        RefreshStatus();
        if (wasRunning) OnMechanicEnded?.Invoke();
    }

    private IEnumerator Run()
    {
        IsRunning = true;
        // 每次觸發都算掉開場那一次；血量已經在門檻下就連門檻那次一起算掉 (不會連續觸發兩次)
        openingTriggerUsed = true;
        if (BelowThreshold) thresholdUsed = true;
        DebuffStacks = 0;
        storedBuffs.Clear();
        if (stats != null) stats.ClearAll();
        // 演出期間炸彈還沒開始倒數 (HUD 顯示滿的秒數)
        bombEndTime = Time.time + castDuration + bombDuration;
        OnMechanicStarted?.Invoke();

        yield return PlayIntro();

        while (Time.time < bombEndTime)
        {
            if (player == null || player.IsDead || boss == null || boss.IsDead) break;
            yield return null;
        }

        bool resolve = player != null && !player.IsDead && boss != null && !boss.IsDead;
        Cleanup();
        IsRunning = false;
        routine = null;
        RefreshStatus();

        if (resolve)
        {
            if (DebuffStacks >= stacksNeeded) yield return Stun();
            else Detonate();
        }
        OnMechanicEnded?.Invoke();
    }

    // Callsign 爆氣：Wakamo 腳下出現紅色雷光、玩家身上掛炸彈印記 → 符文從紅煙裡冒出來 (使用者 2026-12-11：原本的紅色火焰氣焰移除)
    private IEnumerator PlayIntro()
    {
        IsCasting = true;
        PlayState(castState);
        footField = SpawnFootField();
        AttachBombMark();

        if (runeSpawnDelay > 0f) yield return new WaitForSeconds(runeSpawnDelay);
        SpawnRunes();
        float rest = castDuration - runeSpawnDelay;
        if (rest > 0f) yield return new WaitForSeconds(rest);

        IsCasting = false;
        PlayState(idleState);
    }

    // 掛在 Wakamo 身上跟著她 (貼地)；大小換算成世界半徑，不受 Boss 本身縮放影響
    private GameObject SpawnFootField()
    {
        if (footFieldPrefab == null) return null;

        Transform owner = boss.transform;
        GameObject field = Instantiate(footFieldPrefab, owner);
        field.name = footFieldPrefab.name;
        field.transform.localPosition = Vector3.zero;
        field.transform.localRotation = Quaternion.identity;
        float ownerScale = Mathf.Max(0.0001f, owner.lossyScale.x);
        field.transform.localScale = footFieldPrefab.transform.localScale * (footFieldRadius / footFieldReferenceRadius / ownerScale);
        return field;
    }

    private void PlayState(string state)
    {
        if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(state)) return;

        int hash = Animator.StringToHash(state);
        if (animator.HasState(0, hash)) animator.CrossFadeInFixedTime(hash, 0.15f, 0);
    }

    private IEnumerator Stun()
    {
        // 機制成功：在 Boss Wakamo 身上引爆玩家 Wakamo 的 Q 技能黑紅櫻花爆炸特效
        GameObject stunFx = bossDetonationPrefab != null ? bossDetonationPrefab : detonationPrefab;
        if (stunFx != null && boss != null)
        {
            GameObject fx = Instantiate(stunFx, boss.transform.position + Vector3.up * bossDetonationHeight, Quaternion.identity);
            fx.transform.localScale = stunFx.transform.localScale * bossDetonationScale;
            fx.SetActive(true);
            Destroy(fx, 3.5f);
        }
        detonationSound.Play();

        for (int i = 0; i < storedBuffs.Count; i++) stats?.Apply(storedBuffs[i], true);
        storedBuffs.Clear();
        IsStunned = true;
        boss.DamageMultiplier = stunDamageMultiplier;
        RefreshStatus();
        OnStunStarted?.Invoke();
        // 判定結果先通知 HUD，暈眩結束再通知一次
        OnMechanicEnded?.Invoke();
        yield return new WaitForSeconds(stunDuration);
        EndStun();
    }

    private void EndStun()
    {
        if (!IsStunned) return;

        IsStunned = false;
        if (boss != null) boss.DamageMultiplier = 1f;
        RefreshStatus();
        OnStunEnded?.Invoke();
    }

    private void Detonate()
    {
        storedBuffs.Clear();
        Vector3 at = player.transform.position;
        if (detonationPrefab != null) Instantiate(detonationPrefab, at, Quaternion.identity);
        detonationSound.Play();
        player.TakeUnavoidableDamage(bombDamage);
        if (stats != null) stats.Apply((PlayerStatKind)UnityEngine.Random.Range(0, 3), false);
    }

    // 6 個頂點洗牌，前 3 個放紅色、後 3 個依序藍黃綠
    private void SpawnRunes()
    {
        Shuffle(slotOrder);
        Vector3 center = boss.transform.position;
        float radius = FitRadius(new Vector2(center.x, center.z));
        for (int i = 0; i < 6; i++)
        {
            float angle = (hexStartAngle + slotOrder[i] * 60f) * Mathf.Deg2Rad;
            Vector3 position = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            bool red = i < 3;
            OverflowRune prefab = red ? debuffRunePrefab : buffRunePrefab;
            if (prefab == null) continue;

            // 正面朝王 (不轉)，從斜上方的鏡頭看得出每顆都對著場中
            Vector3 toBoss = center - position;
            toBoss.y = 0f;
            Quaternion facing = toBoss.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(toBoss, Vector3.up) : Quaternion.identity;
            if (runeSmokePrefab != null) Instantiate(runeSmokePrefab, position, Quaternion.identity).name = runeSmokePrefab.name;
            OverflowRune rune = Instantiate(prefab, position, facing);
            rune.name = prefab.name;
            rune.gameObject.SetActive(true);
            rune.Setup(red ? OverflowRune.RuneKind.Debuff : OverflowRune.RuneKind.Buff, red ? AttackColor.Red : BuffColors[i - 3]);
            rune.OnBroken += runeBroken;
            runes.Add(rune);
        }
    }

    // 六角形頂點全部落在活動範圍內 (留 edgeMargin) 的最大半徑
    private float FitRadius(Vector2 center)
    {
        float radius = hexRadius;
        for (int i = 0; i < 6; i++)
        {
            float angle = (hexStartAngle + i * 60f) * Mathf.Deg2Rad;
            radius = Mathf.Min(radius, AxisLimit(center.x, Mathf.Cos(angle), areaMin.x, areaMax.x));
            radius = Mathf.Min(radius, AxisLimit(center.y, Mathf.Sin(angle), areaMin.y, areaMax.y));
        }
        return Mathf.Max(1f, radius);
    }

    private float AxisLimit(float center, float direction, float min, float max)
    {
        if (direction > 0.001f) return (max - edgeMargin - center) / direction;
        if (direction < -0.001f) return (min + edgeMargin - center) / direction;
        return float.MaxValue;
    }

    private static void Shuffle(int[] values)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }

    private void HandleRuneBroken(OverflowRune rune, BuffPickup pickup)
    {
        if (rune.Kind == OverflowRune.RuneKind.Debuff)
        {
            DebuffStacks++;
            LaunchOrb(debuffOrbPrefab, rune.transform.position, boss != null ? boss.transform : null);
        }
        else if (rune.Kind == OverflowRune.RuneKind.Buff)
        {
            LaunchOrb(buffOrbPrefab, rune.transform.position, player != null ? player.transform : null);
            // 符文打破改由綠色能量球飛向玩家，不生成地面道具時直接存一個隨機 Buff
            if (pickup == null) StoreBuff((PlayerStatKind)UnityEngine.Random.Range(0, 3));
        }
        if (pickup != null)
        {
            pickup.OnCollected += pickupCollected;
            pickups.Add(pickup);
        }
        RefreshStatus();
        OnProgressChanged?.Invoke();
    }

    // 符文被打破：一顆能量球先向外飛出再繞回撞上目標 (紅符文撞 Wakamo、三色符文綠球撞玩家)
    private static void LaunchOrb(HomingOrb prefab, Vector3 from, Transform destination)
    {
        if (prefab == null || destination == null) return;

        HomingOrb orb = Instantiate(prefab, from, Quaternion.identity);
        orb.name = prefab.name;
        orb.gameObject.SetActive(true);
        orb.Launch(destination);
    }

    // 玩家：撿到道具 (還沒生效) 或身上有 buff → 上升箭頭；有 debuff → 下降箭頭。
    // Wakamo：機制中疊了 debuff 或暈眩中 → 下降箭頭
    private void RefreshStatus()
    {
        if (playerArrows != null)
        {
            bool buffed = storedBuffs.Count > 0 || (stats != null && stats.HasAny(true));
            playerArrows.SetState(buffed, stats != null && stats.HasAny(false));
        }

        if (bossArrows != null) bossArrows.SetState(false, (IsRunning && DebuffStacks > 0) || IsStunned);
    }

    private StatusArrows SpawnArrows(Transform owner, float scale)
    {
        if (statusArrowsPrefab == null || owner == null) return null;

        StatusArrows arrows = Instantiate(statusArrowsPrefab, owner);
        arrows.name = statusArrowsPrefab.name;
        arrows.transform.localPosition = Vector3.zero;
        arrows.transform.localRotation = Quaternion.identity;
        // 玩家根物件本身是 10 倍，換算成畫面上的大小
        float ownerScale = Mathf.Max(0.0001f, owner.lossyScale.x);
        arrows.transform.localScale = statusArrowsPrefab.transform.localScale * (scale / ownerScale);
        arrows.SetState(false, false);
        return arrows;
    }

    private void DestroyArrows()
    {
        if (bossArrows != null) Destroy(bossArrows.gameObject);
        if (playerArrows != null) Destroy(playerArrows.gameObject);
        bossArrows = null;
        playerArrows = null;
    }

    private void HandlePickupCollected(BuffPickup pickup)
    {
        pickups.Remove(pickup);
        StoreBuff(pickup.Kind);
    }

    private void AttachBombMark()
    {
        if (bombMarkPrefab == null || player == null) return;

        bombMark = Instantiate(bombMarkPrefab, player.transform);
        bombMark.name = bombMarkPrefab.name;
        // 玩家根物件本身有縮放 (10 倍)，高度換算回 local
        float playerScale = Mathf.Max(0.0001f, player.transform.lossyScale.y);
        bombMark.transform.localPosition = Vector3.up * (bombMarkHeight / playerScale);
        bombMark.transform.localScale = bombMarkPrefab.transform.localScale * bombMarkScale;
    }

    // 收掉剩下的符文、地上的道具、炸彈外觀
    private void Cleanup()
    {
        for (int i = 0; i < runes.Count; i++)
        {
            if (runes[i] == null) continue;
            runes[i].OnBroken -= runeBroken;
            Destroy(runes[i].gameObject);
        }
        runes.Clear();
        for (int i = 0; i < pickups.Count; i++)
        {
            if (pickups[i] == null) continue;
            pickups[i].OnCollected -= pickupCollected;
            Destroy(pickups[i].gameObject);
        }
        pickups.Clear();
        if (bombMark != null) Destroy(bombMark);
        bombMark = null;
        if (footField != null) Destroy(footField);
        footField = null;
    }
}
