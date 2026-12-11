using System;
using UnityEngine;

// Endless Nightmare (無盡模式) 的難度階段：每打倒一隻 Boss 進一階 (1 = 開場 + Perorozilla、2 = Binah、3 = HoverCraft、4 = 第 2 回合起)，
// 一般戰鬥的各系統 (砲台、盾兵、小怪、能量球、內外圈導彈) 讀 Settings 決定這一階段的強度；不是無盡模式時 Settings = null，各系統用自己的設定。
// 第 2 回合起 Boss 戰的傷害與攻擊間隔逐回合加強 (第 maxBuffRound 回合封頂，避免後面 Boss 攻擊不會停)，機制時間不變。
// 要放在 CombatPhaseController 監聽清單的第一個：回到一般戰鬥時先進階，其他系統才讀得到新階段
public class EndlessNightmare : MonoBehaviour, ICombatPhaseListener
{
    [Serializable]
    public class StageSettings
    {
        [Tooltip("砲台每次射出幾發 (最少 / 最多)")] public Vector2Int turretShots = new Vector2Int(1, 2);
        [Range(0f, 1f), Tooltip("射出最多發數的機率 (其餘平均分給較少的發數)")] public float maxShotChance = 0.5f;
        [Range(0f, 1f), Tooltip("砲台出現 / 重生時帶藍黃護盾的機率")] public float turretShieldChance;
        [Tooltip("砲台會丟 Binah 的能量球 (落地散開一圈子彈)")] public bool energyBallShot;
        [Range(0f, 1f), Tooltip("每段一般戰鬥出現盾兵的機率")] public float trooperChance = 0.55f;
        [Range(0f, 1f), Tooltip("每段一般戰鬥召喚 Boss 小怪的機率")] public float minionChance;
        [Tooltip("小怪除了屬性盾雞，也可能是 Binah 尾巴 (隨機一種)")] public bool tailMinions;
        [Range(0f, 1f), Tooltip("每段一般戰鬥出現內外圈導彈的機率")] public float ringMissileChance;
        [Range(0.1f, 1f), Tooltip("砲台重生時間倍率")] public float turretRespawnScale = 1f;
    }

    [Header("References")]
    [SerializeField, Tooltip("選角場景寫入的選擇 (loop = 無盡模式)")] private GameSelection gameSelection;
    [SerializeField, Tooltip("玩家 (Boss 傷害加成套在這裡)，留空時自動抓 Tag 為 Player 的角色")] private PlayerHealth playerHealth;

    [Header("Stages")]
    [SerializeField, Tooltip("階段 1~4 的設定 (超過的階段沿用最後一個)")] private StageSettings[] stages = DefaultStages();

    [Header("Boss Buff (第 2 回合起)")]
    [SerializeField, Min(1), Tooltip("一回合幾隻 Boss")] private int bossesPerRound = 3;
    [SerializeField, Min(1f), Tooltip("每回合 Boss 傷害倍率 (逐回合相乘)")] private float bossDamagePerRound = 1.2f;
    [SerializeField, Range(0.1f, 1f), Tooltip("每回合 Boss 攻擊間隔倍率 (逐回合相乘)")] private float bossIntervalPerRound = 0.9f;
    [SerializeField, Min(1), Tooltip("加強到第幾回合為止 (之後不再變強)")] private int maxBuffRound = 5;

    private int bossesCleared;
    private bool inBossPhase;
    private bool forced;

    // 場景中唯一的實例 (沒有時視為不是無盡模式)
    public static EndlessNightmare Active { get; private set; }

    // 這一階段的設定；不是無盡模式時為 null
    public static StageSettings Settings => Active != null && Active.IsRunning ? Active.CurrentSettings : null;

    // Boss 攻擊間隔倍率 (BossPower.Scale 會乘上)；Boss 戰以外或第 1 回合 = 1
    public static float BossIntervalScale => Active != null && Active.IsRunning && Active.inBossPhase
        ? BuffFor(Active.bossIntervalPerRound, Active.Round, Active.maxBuffRound) : 1f;

    public static float TurretRespawnScale => Settings != null ? Settings.turretRespawnScale : 1f;

    public bool IsRunning => forced || (gameSelection != null && gameSelection.HasSelection && gameSelection.Loop);
    public int BossesCleared => bossesCleared;
    public int Stage => StageFor(bossesCleared, stages.Length);
    public int Round => RoundFor(bossesCleared, bossesPerRound);
    public StageSettings CurrentSettings => stages.Length > 0 ? stages[Stage - 1] : null;
    public StageSettings[] StageTable => stages;

    // 專案關掉了 Domain Reload，靜態引用每次進 Play 要清空
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active = null;
    }

    private void Awake()
    {
        if (playerHealth == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerHealth = player.GetComponentInParent<PlayerHealth>();
        }
    }

    private void OnEnable()
    {
        Active = this;
    }

    private void OnDisable()
    {
        if (Active == this) Active = null;
        if (playerHealth != null) playerHealth.IncomingDamageScale = 1f;
    }

    // Boss 戰 → 一般戰鬥 = 打倒一隻 Boss，進下一階
    public void OnCombatPhaseChanged(CombatPhase phase)
    {
        bool wasBoss = inBossPhase;
        inBossPhase = phase == CombatPhase.Boss;
        if (wasBoss && !inBossPhase) bossesCleared++;
        ApplyBossDamage();
    }

    // 測試用快捷鍵：直接跳到「已打倒幾隻 Boss」的進度 (不是無盡模式也會啟用)
    public void SetProgress(int clearedBosses)
    {
        forced = true;
        bossesCleared = Mathf.Max(0, clearedBosses);
        ApplyBossDamage();
    }

    private void ApplyBossDamage()
    {
        if (playerHealth == null) return;
        playerHealth.IncomingDamageScale = IsRunning && inBossPhase ? BuffFor(bossDamagePerRound, Round, maxBuffRound) : 1f;
    }

    public static int StageFor(int clearedBosses, int stageCount)
    {
        return Mathf.Clamp(clearedBosses + 1, 1, Mathf.Max(1, stageCount));
    }

    public static int RoundFor(int clearedBosses, int perRound)
    {
        return Mathf.Max(0, clearedBosses) / Mathf.Max(1, perRound) + 1;
    }

    // 第 1 回合 = 1，之後每回合乘一次，到 maxRound 為止
    public static float BuffFor(float perRound, int round, int maxRound)
    {
        int steps = Mathf.Clamp(round, 1, Mathf.Max(1, maxRound)) - 1;
        return Mathf.Pow(perRound, steps);
    }

    // rollMax < maxChance 時射最多發；否則用 rollRest 平均挑較少的發數 (最少 = 最多時一律最多)
    public static int RollShots(Vector2Int range, float maxChance, float rollMax, float rollRest)
    {
        int min = Mathf.Max(1, range.x);
        int max = Mathf.Max(min, range.y);
        if (min == max || rollMax < maxChance) return max;

        int options = max - min;
        return min + Mathf.Min(options - 1, Mathf.FloorToInt(Mathf.Clamp01(rollRest) * options));
    }

    public int RollTurretShots()
    {
        StageSettings settings = CurrentSettings;
        return RollShots(settings.turretShots, settings.maxShotChance, UnityEngine.Random.value, UnityEngine.Random.value);
    }

    // 使用者 2026-12-11 給的各階段數值 (後面的階段繼承前面加入的東西)
    public static StageSettings[] DefaultStages()
    {
        return new[]
        {
            new StageSettings { turretShots = new Vector2Int(1, 2), maxShotChance = 0.5f, trooperChance = 0.55f },
            new StageSettings
            {
                turretShots = new Vector2Int(1, 3), maxShotChance = 0.2f, turretShieldChance = 0.3f, energyBallShot = true,
                trooperChance = 0.8f, minionChance = 0.6f
            },
            new StageSettings
            {
                turretShots = new Vector2Int(2, 3), maxShotChance = 0.4f, turretShieldChance = 0.5f, energyBallShot = true,
                trooperChance = 1f, minionChance = 0.8f, tailMinions = true
            },
            new StageSettings
            {
                turretShots = new Vector2Int(2, 3), maxShotChance = 0.4f, turretShieldChance = 0.7f, energyBallShot = true,
                trooperChance = 1f, minionChance = 1f, tailMinions = true, ringMissileChance = 0.8f, turretRespawnScale = 0.8f
            },
        };
    }
}
