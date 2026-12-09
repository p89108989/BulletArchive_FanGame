using System.Collections;
using UnityEngine;

// Boss 普通攻擊：播放攻擊動畫 (Start → Ing → End)，嘴巴張開時一次吐出 debrisPerAttack 塊碎塊：
// 一塊落在玩家當下的位置，其餘散落在玩家周圍。落點顯示紅色倒數圈 (無法以護盾吸收)，碎塊落地瞬間判定傷害；
// 每塊落地時有機率留下能量道具箱 (藍黃能量各回一格半)；指定了 landingBurst 時，散落在周圍的那幾塊落地會散開一圈子彈 (瞄準玩家的那塊不散)。Boss 強化 (BossPower) 後間隔變短、傷害變高
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(BossAttackGate))]
public class BossDebrisAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("Boss 模型上的 Animator (需有 Attack 觸發參數)")] private Animator animator;
    [SerializeField, Tooltip("碎塊吐出的位置 (嘴巴的 fire_01 骨骼)")] private Transform mouth;
    [SerializeField, Tooltip("碎塊 Prefab，每次隨機挑一個 (需帶有 ArcProjectile 元件)")] private GameObject[] debrisPrefabs = System.Array.Empty<GameObject>();
    [SerializeField, Tooltip("落點警示與落地傷害 (AreaStrike Prefab，建議用只有煙塵的 AreaStrike_Dust)")] private GameObject strikePrefab;
    [SerializeField, Tooltip("攻擊目標，留空時自動抓 Tag 為 Player 的角色")] private Transform target;

    [Header("Schedule")]
    [SerializeField, Min(0f), Tooltip("Boss 出場後第一次普通攻擊的延遲 (秒)")] private float firstAttackDelay = 8f;
    [SerializeField, Min(0.5f), Tooltip("普通攻擊的間隔 (秒，從上一次開始算)；Boss 正在進行其他攻擊時這次跳過 (或見 waitForTurn)")] private float attackInterval = 3f;
    // Perorozilla 的召喚 / 雷射 / 吸收會預約攻擊權，間隔到點剛好碰上就整次跳過的話，石塊會稀稀落落 (使用者：普通攻擊不能斷)
    [SerializeField, Tooltip("間隔到點時 Boss 正在做別的：勾選 = 等那招做完立刻丟；不勾 = 這次跳過")] private bool waitForTurn;

    [Header("Timing")]
    [SerializeField, Tooltip("觸發攻擊後第幾秒吐出碎塊 (Perorozilla：起手 1.1 秒 + Ing 張嘴約 0.45 秒，動畫 1.35 倍速)")] private float spitDelay = 1.15f;
    [SerializeField, Tooltip("整段攻擊動畫的長度 (秒)，結束後才讓出攻擊權；要比攻擊間隔短，才能每次都攻擊")] private float attackDuration = 2.95f;
    [SerializeField, Min(0.1f), Tooltip("碎塊飛行時間 (秒)，也是警示圈的倒數時間")] private float flightTime = 1.3f;
    [SerializeField, Tooltip("碎塊拋物線最高點比直線高多少 (m)")] private float arcHeight = 20f;

    [Header("Spread")]
    [SerializeField, Range(1, 6), Tooltip("每次吐出幾塊碎塊 (第一塊瞄準玩家，其餘散落在周圍)")] private int debrisPerAttack = 3;
    [SerializeField, Tooltip("其餘碎塊離玩家的距離 (m，最小 / 最大)")] private Vector2 spreadDistance = new Vector2(12f, 22f);
    [SerializeField, Tooltip("落點範圍的最小 X / Z (超出會夾回來)")] private Vector2 areaMin = new Vector2(-98f, 2f);
    [SerializeField, Tooltip("落點範圍的最大 X / Z")] private Vector2 areaMax = new Vector2(-3f, 44f);

    [Header("Item Box")]
    [SerializeField, Tooltip("碎塊落地時可能掉出的道具箱 Prefab (需帶 EnergyBox)，留空時不掉")] private GameObject itemBoxPrefab;
    [SerializeField, Range(0f, 1f), Tooltip("每塊碎塊落地掉出道具箱的機率")] private float itemBoxChance = 0.2f;

    [Header("Landing Burst")]
    [SerializeField, Tooltip("散落在玩家周圍的碎塊落地時散開一圈子彈 (瞄準玩家的那塊不散)，留空時不散")] private LandingBurst landingBurst;

    [Header("Impact")]
    [SerializeField, Tooltip("落地傷害範圍半徑 (m)")] private float strikeRadius = 8f;
    [SerializeField, Tooltip("地板表面高度")] private float groundHeight = 0.31f;

    [Header("Sound")]
    [SerializeField, Tooltip("吐出碎塊 (普通攻擊) 的聲音")] private SoundEffect attackSound = new SoundEffect();
    [SerializeField, Tooltip("碎塊落地的聲音")] private SoundEffect landSound = new SoundEffect();

    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private EnemyHealth health;
    private BossAttackGate gate;
    private GameObjectPool strikePool;
    private BossPower power;
    private System.Action<ArcProjectile> debrisLanded;
    // 這次攻擊瞄準玩家的那幾塊 (落地時不散開子彈)；落地就移除，不會累積
    private readonly System.Collections.Generic.HashSet<ArcProjectile> aimedDebris = new System.Collections.Generic.HashSet<ArcProjectile>();

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        gate = GetComponent<BossAttackGate>();
        power = GetComponent<BossPower>();
        debrisLanded = HandleDebrisLanded;
        if (RequiredReference.IsMissing(animator, nameof(animator), this)) return;
        if (RequiredReference.IsMissing(mouth, nameof(mouth), this)) return;
        if (RequiredReference.IsMissing(strikePrefab, nameof(strikePrefab), this)) return;
        if (debrisPrefabs.Length == 0)
        {
            Debug.LogError("[BossDebrisAttack] 必填欄位 debrisPrefabs 未指定", this);
            enabled = false;
            return;
        }

        strikePool = new GameObjectPool(strikePrefab, null, debrisPerAttack * 2);
    }

    private void OnEnable()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        StartCoroutine(AttackLoop());
    }

    // 停用時若正在攻擊要讓出攻擊權，否則其他攻擊會永遠等不到
    private void OnDisable()
    {
        StopAllCoroutines();
        if (gate != null) gate.Release(this);
    }

    private IEnumerator AttackLoop()
    {
        yield return new WaitForSeconds(firstAttackDelay);

        while (true)
        {
            if (waitForTurn)
            {
                while (health.IsDead || target == null || !gate.TryAcquire(this, attackDuration)) yield return null;
                StartCoroutine(AttackRoutine());
            }
            else if (!health.IsDead && target != null && gate.TryAcquire(this))
            {
                StartCoroutine(AttackRoutine());
            }

            float interval = BossPower.Scale(power, attackInterval);
            for (float elapsed = 0f; elapsed < interval; elapsed += Time.deltaTime) yield return null;
        }
    }

    private IEnumerator AttackRoutine()
    {
        animator.SetTrigger(AttackHash);
        attackSound.Play();
        yield return new WaitForSeconds(spitDelay);

        if (!health.IsDead)
        {
            Vector3 player = target.position;
            for (int i = 0; i < debrisPerAttack; i++) SpitDebris(i == 0 ? player : ScatterAround(player), i == 0);
        }

        // 飛行時間比攻擊動畫剩下的時間短：在這段等待中途播落地聲
        float remaining = Mathf.Max(0f, attackDuration - spitDelay);
        float landAt = Mathf.Min(flightTime, remaining);
        yield return new WaitForSeconds(landAt);
        if (!health.IsDead) landSound.Play();
        yield return new WaitForSeconds(remaining - landAt);
        gate.Release(this);
    }

    // 紅圈與碎塊同時出發，倒數結束時碎塊剛好落地
    private void SpitDebris(Vector3 point, bool aimed)
    {
        Vector3 landingPoint = new Vector3(point.x, groundHeight, point.z);

        GameObject strikeObject = strikePool.Get(landingPoint + Vector3.up * 0.04f, Quaternion.identity);
        AreaStrike strike = strikeObject.GetComponent<AreaStrike>();
        strike.Begin(strikeRadius, flightTime, BulletPolarity.None, ReturnStrike);
        strike.BonusDamage = BossPower.Damage(power, 0);

        GameObject prefab = debrisPrefabs[Random.Range(0, debrisPrefabs.Length)];
        ArcProjectile debris = Instantiate(prefab, mouth.position, Quaternion.identity).GetComponent<ArcProjectile>();
        if (aimed) aimedDebris.Add(debris);
        debris.Launch(mouth.position, landingPoint, flightTime, arcHeight, debrisLanded);
    }

    // 玩家周圍隨機一點 (夾回場地範圍內)
    private Vector3 ScatterAround(Vector3 center)
    {
        return HealPackDrop.PickSpot(center, spreadDistance.x, spreadDistance.y, areaMin, areaMax);
    }

    private void HandleDebrisLanded(ArcProjectile debris)
    {
        bool aimed = aimedDebris.Remove(debris);
        if (health.IsDead) return;

        Vector3 position = debris.transform.position;
        position.y = groundHeight;
        if (!aimed && landingBurst != null) landingBurst.Fire(position);
        if (itemBoxPrefab == null || Random.value >= itemBoxChance) return;

        Instantiate(itemBoxPrefab, position, Quaternion.identity).SetActive(true);
    }

    private void ReturnStrike(AreaStrike strike)
    {
        strikePool.Release(strike.gameObject);
    }
}
