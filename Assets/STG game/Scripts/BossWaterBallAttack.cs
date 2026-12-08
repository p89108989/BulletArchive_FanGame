using System.Collections;
using UnityEngine;

// Perorozilla 的水球 (紅色攻擊)：播放 WaterBall 動畫，從嘴裡朝玩家當下的位置拋出一顆水球，落點先顯示紅色倒數圈；
// 水球本身不扣血 (受傷後的無敵會讓緊接著的水波打不到)，
// 落地後炸開成一圈往外擴散的水波 (像 Arisu F 的光波)，水波掃到玩家就把玩家變成雞 (PlayerChickenForm)。
// 紅色攻擊：護盾擋不住，只能閃開或在水波經過時用衝刺的無敵穿過去。Boss 強化 (BossPower) 後間隔變短
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(BossAttackGate))]
public class BossWaterBallAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("Boss 模型上的 Animator (需有 WaterBall 觸發參數)")] private Animator animator;
    [SerializeField, Tooltip("水球吐出的位置 (嘴巴)")] private Transform mouth;
    [SerializeField, Tooltip("水球 Prefab (需帶 ArcProjectile)")] private GameObject waterBallPrefab;
    [SerializeField, Tooltip("落地後擴散的水波 Prefab (需帶 WaterRipple)")] private GameObject ripplePrefab;
    [SerializeField, Tooltip("落點的倒數警示圈 (GroundWarningCircle Prefab)，留空時不警示")] private GroundWarningCircle warningPrefab;
    [SerializeField, Tooltip("攻擊目標，留空時自動抓 Tag 為 Player 的角色")] private Transform target;

    [Header("Schedule")]
    [SerializeField, Min(0f), Tooltip("Boss 出場後第一次丟水球的延遲 (秒)")] private float firstAttackDelay = 11f;
    [SerializeField, Min(1f), Tooltip("丟水球的間隔 (秒，從上次結束起算)；Boss 正在進行其他攻擊時會等到空檔")] private float attackInterval = 13f;

    [Header("Timing")]
    [SerializeField, Tooltip("觸發動畫後第幾秒丟出水球")] private float throwDelay = 1.5f;
    [SerializeField, Tooltip("整段動畫的長度 (秒)，結束後才讓出攻擊權")] private float attackDuration = 4f;
    [SerializeField, Min(0.1f), Tooltip("水球飛行時間 (秒)，也是警示圈的倒數時間")] private float flightTime = 1.4f;
    [SerializeField, Tooltip("水球拋物線最高點比直線高多少 (m)")] private float arcHeight = 25f;

    [Header("Impact")]
    [SerializeField, Min(0.1f), Tooltip("落點警示圈的半徑 (m)")] private float warningRadius = 5f;
    [SerializeField, Min(0.1f), Tooltip("水波最後擴散到的半徑 (m)")] private float rippleRadius = 30f;
    [SerializeField, Min(0.05f), Tooltip("水波擴散到最大的時間 (秒)")] private float rippleDuration = 1.4f;
    [SerializeField, Tooltip("地板表面高度")] private float groundHeight = 0.31f;

    [Header("Sound")]
    [SerializeField, Tooltip("丟出水球的聲音")] private SoundEffect throwSound = new SoundEffect();
    [SerializeField, Tooltip("水球落地炸開的聲音")] private SoundEffect splashSound = new SoundEffect();

    private static readonly int WaterBallHash = Animator.StringToHash("WaterBall");

    private EnemyHealth health;
    private BossAttackGate gate;
    private BossPower power;
    private GroundWarningCircle warning;
    private GameObjectPool ripplePool;
    private PlayerChickenForm playerChicken;
    private PlayerHealth playerHealth;
    private System.Action<ArcProjectile> ballLanded;
    private System.Action<Transform> rippleHit;
    private System.Action<WaterRipple> rippleFinished;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        gate = GetComponent<BossAttackGate>();
        power = GetComponent<BossPower>();
        ballLanded = HandleBallLanded;
        rippleHit = HandleRippleHit;
        rippleFinished = ripple => ripplePool.Release(ripple.gameObject);
        if (RequiredReference.IsMissing(animator, nameof(animator), this)) return;
        if (RequiredReference.IsMissing(mouth, nameof(mouth), this)) return;
        if (RequiredReference.IsMissing(waterBallPrefab, nameof(waterBallPrefab), this)) return;
        if (RequiredReference.IsMissing(ripplePrefab, nameof(ripplePrefab), this)) return;

        ripplePool = new GameObjectPool(ripplePrefab, null, 2);
        if (warningPrefab == null) return;

        // 警示不掛在 Boss 底下，直接用世界座標
        warning = Instantiate(warningPrefab);
        warning.Hide();
    }

    private void OnEnable()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        playerChicken = target != null ? target.GetComponent<PlayerChickenForm>() : null;
        playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
        StartCoroutine(AttackLoop());
    }

    // 停用時若正在攻擊要讓出攻擊權，否則其他攻擊會永遠等不到
    private void OnDestroy()
    {
        if (warning != null) Destroy(warning.gameObject);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (warning != null) warning.Hide();
        if (gate != null) gate.Release(this);
    }

    private IEnumerator AttackLoop()
    {
        yield return new WaitForSeconds(firstAttackDelay);

        while (true)
        {
            // 冷卻好了就預約排隊 (每幀重新預約：被波次事件蓋掉的話，事件結束後再排)
            while (health.IsDead || target == null || !gate.TryAcquire(this, attackDuration))
            {
                if (!health.IsDead) gate.Reserve(this);
                yield return null;
            }

            yield return AttackRoutine();
            gate.Release(this);
            float interval = BossPower.Scale(power, attackInterval);
            for (float elapsed = 0f; elapsed < interval; elapsed += Time.deltaTime) yield return null;
        }
    }

    private IEnumerator AttackRoutine()
    {
        animator.SetTrigger(WaterBallHash);
        for (float elapsed = 0f; elapsed < throwDelay; elapsed += Time.deltaTime) yield return null;

        if (health.IsDead) yield break;

        Vector3 landingPoint = new Vector3(target.position.x, groundHeight, target.position.z);
        ThrowBall(landingPoint);
        if (warning != null) warning.Show(landingPoint, warningRadius);
        for (float elapsed = 0f; elapsed < flightTime; elapsed += Time.deltaTime)
        {
            if (warning != null) warning.SetProgress(elapsed / flightTime);
            yield return null;
        }

        if (warning != null) warning.Hide();
        for (float elapsed = throwDelay + flightTime; elapsed < attackDuration; elapsed += Time.deltaTime) yield return null;
    }

    // 落點取丟出當下的玩家位置；警示圈與水球同時出發，倒數結束時水球剛好落地
    private void ThrowBall(Vector3 landingPoint)
    {
        throwSound.Play();
        ArcProjectile ball = Instantiate(waterBallPrefab, mouth.position, Quaternion.identity).GetComponent<ArcProjectile>();
        ball.Launch(mouth.position, landingPoint, flightTime, arcHeight, ballLanded);
    }

    private void HandleBallLanded(ArcProjectile ball)
    {
        if (health.IsDead) return;

        splashSound.Play();
        Vector3 center = ball.transform.position;
        center.y = groundHeight;
        WaterRipple ripple = ripplePool.Get(center, Quaternion.identity).GetComponent<WaterRipple>();
        ripple.Begin(center, rippleRadius, rippleDuration, target, rippleHit, rippleFinished);
    }

    // 水波掃到玩家：衝刺 / 受傷後的無敵時間內躲得掉
    private void HandleRippleHit(Transform hit)
    {
        if (playerChicken == null) return;
        if (playerHealth != null && playerHealth.IsInvincible) return;

        playerChicken.Transform();
    }
}
