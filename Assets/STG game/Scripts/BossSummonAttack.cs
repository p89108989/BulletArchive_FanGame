using System.Collections;
using UnityEngine;

// Boss 召喚攻擊：播放召喚動畫 (Exs03)，張嘴期間從嘴裡依序吐出膠囊，膠囊落地後在落點生成小怪。
// 何時召喚由波次事件 (BossWaveCycle) 決定，攻擊權也由它管理。
// 每隻小雞帶一面屬性盾，shieldColors 每波洗牌後依序分配 (四種顏色一定都有)
[RequireComponent(typeof(EnemyHealth))]
public class BossSummonAttack : MonoBehaviour, IBossWaveStep
{
    [Header("References")]
    [SerializeField, Tooltip("Boss 模型上的 Animator (需有 Summon 觸發參數)")] private Animator animator;
    [SerializeField, Tooltip("膠囊吐出的位置 (嘴巴的 fire_01 骨骼)")] private Transform mouth;
    [SerializeField, Tooltip("召喚膠囊 Prefab (需帶有 SummonCapsule 元件)")] private GameObject capsulePrefab;
    [SerializeField, Tooltip("落地後生成的小怪 Prefab")] private GameObject minionPrefab;
    [SerializeField, Tooltip("小怪生成時面向的目標，也是落點要避開的位置；留空時自動抓 Tag 為 Player 的角色")] private Transform target;

    [Header("Summon")]
    [SerializeField, Range(1, 6), Tooltip("每次召喚的小怪數量")] private int summonCount = 4;
    [SerializeField, Tooltip("動畫開始後第幾秒吐出每一顆膠囊 (Exs03 約 2.25 ~ 4.25 秒張嘴)；數量不足時沿用最後一個時間")]
    private float[] spitTimes = { 2.4f, 2.8f, 3.2f, 3.6f };
    [SerializeField, Tooltip("召喚動畫 (Exs03) 的長度 (秒)，播完才讓出攻擊權")] private float summonAnimationDuration = 5f;
    [SerializeField, Min(0.1f), Tooltip("膠囊飛行時間 (秒)")] private float capsuleFlightTime = 1.4f;
    [SerializeField, Tooltip("膠囊拋物線最高點比直線高多少 (m)")] private float capsuleArcHeight = 25f;
    [SerializeField, Tooltip("每隻小怪子彈的顏色，依召喚順序套用 (None = 紅色，護盾無法吸收)")]
    private BulletPolarity[] minionPolarities = { BulletPolarity.Blue, BulletPolarity.Blue, BulletPolarity.Yellow, BulletPolarity.Yellow };
    [SerializeField, Tooltip("小雞屬性盾的顏色，每波洗牌後依序分配 (數量 = 召喚數量時每種顏色各一隻)")]
    private AttackColor[] shieldColors = { AttackColor.Blue, AttackColor.Yellow, AttackColor.Green, AttackColor.Red };
    [SerializeField, Tooltip("開始召喚的聲音")] private SoundEffect summonSound = new SoundEffect();
    [SerializeField, Tooltip("吐出膠囊時從嘴巴噴出的口水特效 Prefab (純視覺、無傷害)，可留空")] private GameObject spitEffectPrefab;
    [SerializeField, Min(0.2f), Tooltip("口水特效自動銷毀秒數")] private float spitEffectLifetime = 1.8f;

    [Header("Landing Impact")]
    [SerializeField, Tooltip("落點警示與落地傷害 (AreaStrike Prefab)，倒數時間 = 膠囊飛行時間；留空時不警示也不傷害")]
    private GameObject landingStrikePrefab;
    [SerializeField, Tooltip("落地傷害範圍半徑 (m)")] private float landingStrikeRadius = 9f;

    [Header("Landing")]
    [SerializeField, Tooltip("落點範圍的最小 X / Z (Boss 戰的玩家活動範圍內)")] private Vector2 landingAreaMin = new Vector2(-98f, 2f);
    [SerializeField, Tooltip("落點範圍的最大 X / Z")] private Vector2 landingAreaMax = new Vector2(-3f, 44f);
    [SerializeField, Tooltip("落點彼此至少相距 (m)")] private float minLandingSeparation = 25f;
    [SerializeField, Tooltip("落點與玩家至少相距 (m)")] private float avoidTargetRadius = 15f;
    [SerializeField, Tooltip("地板表面高度")] private float groundHeight = 0.31f;

    private static readonly int SummonHash = Animator.StringToHash("Summon");

    private readonly System.Collections.Generic.List<SummonCapsule> activeCapsules = new System.Collections.Generic.List<SummonCapsule>();
    private Vector3[] landingPoints;
    private EnemyHealth health;
    private GameObjectPool strikePool;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        landingPoints = new Vector3[summonCount];
        if (landingStrikePrefab != null) strikePool = new GameObjectPool(landingStrikePrefab, null, summonCount);
        if (RequiredReference.IsMissing(animator, nameof(animator), this)) return;
        if (RequiredReference.IsMissing(mouth, nameof(mouth), this)) return;
        if (RequiredReference.IsMissing(capsulePrefab, nameof(capsulePrefab), this)) return;
        RequiredReference.IsMissing(minionPrefab, nameof(minionPrefab), this);
    }

    private void OnEnable()
    {
        if (health != null) health.OnDied += HandleBossDied;
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }
    }

    private void OnDisable()
    {
        if (health != null) health.OnDied -= HandleBossDied;
    }

    // Boss 死亡時立刻銷毀還在空中飛的膠囊並清掉所有屬於這隻 Boss 的小雞
    private void HandleBossDied()
    {
        StopAllCoroutines();
        for (int i = activeCapsules.Count - 1; i >= 0; i--)
        {
            if (activeCapsules[i] != null) Destroy(activeCapsules[i].gameObject);
        }
        activeCapsules.Clear();

        var all = PeroroMinion.All;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i] != null) all[i].KillIfOwnedBy(health);
        }
    }

    // 波次事件呼叫：吐出一整波小雞，等召喚動畫播完才結束
    public IEnumerator Perform()
    {
        float startTime = Time.time;
        yield return SummonRoutine();
        while (Time.time - startTime < summonAnimationDuration) yield return null;
    }

    // 播動畫後依 spitTimes 逐顆吐出膠囊；落點在動畫開始時一次決定，彼此不重疊
    private IEnumerator SummonRoutine()
    {
        Vector3 avoid = target != null ? target.position : new Vector3(9999f, 0f, 9999f);
        int count = SummonPlacement.PickPoints(landingAreaMin, landingAreaMax, minLandingSeparation, avoid, avoidTargetRadius, groundHeight, landingPoints);

        ShuffleShieldColors();
        animator.SetTrigger(SummonHash);
        summonSound.Play();
        float startTime = Time.time;
        for (int i = 0; i < count; i++)
        {
            float spitTime = spitTimes.Length > 0 ? spitTimes[Mathf.Min(i, spitTimes.Length - 1)] : 0f;
            while (Time.time - startTime < spitTime) yield return null;
            if (health.IsDead) yield break;

            SpitCapsule(landingPoints[i], i);
        }
    }

    // 吐出膠囊的同時在落點顯示紅色倒數圈，倒數與飛行時間相同，膠囊落地瞬間判定傷害
    private void SpitCapsule(Vector3 landingPoint, int index)
    {
        if (strikePool != null)
        {
            GameObject strikeObject = strikePool.Get(landingPoint + Vector3.up * 0.04f, Quaternion.identity);
            strikeObject.GetComponent<AreaStrike>().Begin(landingStrikeRadius, capsuleFlightTime, BulletPolarity.None, ReturnStrike);
        }

        GameObject capsuleObject = Instantiate(capsulePrefab, mouth.position, Quaternion.identity);
        SummonCapsule capsule = capsuleObject.GetComponent<SummonCapsule>();
        activeCapsules.Add(capsule);
        BulletPolarity polarity = minionPolarities.Length > 0 ? minionPolarities[index % minionPolarities.Length] : BulletPolarity.None;
        AttackColor shield = shieldColors.Length > 0 ? shieldColors[index % shieldColors.Length] : AttackColor.Green;
        capsule.Launch(mouth.position, landingPoint, capsuleFlightTime, capsuleArcHeight, landed =>
        {
            activeCapsules.Remove(capsule);
            SpawnMinion(landingPoint, polarity, shield);
        });

        // 吐出小雞膠囊時噴出一點點佩洛洛吉拉口水 (純特效、無傷害)
        if (spitEffectPrefab != null)
        {
            Vector3 toLanding = landingPoint - mouth.position;
            toLanding.y = -Mathf.Abs(toLanding.magnitude) * 0.22f;
            Quaternion spitRot = toLanding.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toLanding.normalized, Vector3.up) : mouth.rotation;
            GameObject spit = Instantiate(spitEffectPrefab, mouth.position, spitRot);
            Destroy(spit, spitEffectLifetime);
        }
    }

    private void ReturnStrike(AreaStrike strike)
    {
        strikePool.Release(strike.gameObject);
    }

    // Fisher-Yates 原地洗牌，不產生 GC
    private void ShuffleShieldColors()
    {
        for (int i = shieldColors.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            AttackColor swap = shieldColors[i];
            shieldColors[i] = shieldColors[j];
            shieldColors[j] = swap;
        }
    }

    // 小怪面向玩家生成，巡邏範圍為落點範圍的左右邊界，受到的傷害會轉給 Boss；Boss 已死時不再生成
    private void SpawnMinion(Vector3 position, BulletPolarity polarity, AttackColor shield)
    {
        if (minionPrefab == null || health == null || health.IsDead) return;

        Vector3 facing = target != null ? target.position - position : Vector3.forward;
        facing.y = 0f;
        Quaternion rotation = facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing, Vector3.up) : Quaternion.identity;
        PeroroMinion minion = Instantiate(minionPrefab, position, rotation).GetComponent<PeroroMinion>();
        minion.Initialize(health, polarity, landingAreaMin.x, landingAreaMax.x);
        minion.SetShieldColor(shield);
    }
}
