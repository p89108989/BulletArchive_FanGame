using System.Collections;
using UnityEngine;

// Endless Nightmare 階段 2 起：一般戰鬥中每隔 interval 秒，隨機一座還活著的砲台朝玩家丟出 Binah 的能量球 (Binah 普通攻擊)，
// 落點顯示紅色倒數圈、落地造成範圍傷害並往四周散開一圈子彈 (LandingBurst)。Boss 戰期間與不是無盡模式時不丟
public class EndlessTurretMortar : MonoBehaviour, ICombatPhaseListener
{
    [Header("References")]
    [SerializeField, Tooltip("會丟能量球的砲台 (只挑還活著、本體顯示中的)")] private EnemyHealth[] turrets = System.Array.Empty<EnemyHealth>();
    [SerializeField, Tooltip("能量球 Prefab (需帶 ArcProjectile)")] private GameObject ballPrefab;
    [SerializeField, Tooltip("落點警示與落地傷害 (AreaStrike Prefab)，可留空")] private GameObject strikePrefab;
    [SerializeField, Tooltip("落地散開的一圈子彈，可留空")] private LandingBurst landingBurst;
    [SerializeField, Tooltip("攻擊目標，留空時自動抓 Tag 為 Player 的角色")] private Transform target;

    [Header("Schedule")]
    [SerializeField, Min(0.1f), Tooltip("每隔幾秒丟一次 (秒)")] private float interval = 10f;

    [Header("Flight")]
    [SerializeField, Tooltip("能量球從砲台的哪個高度丟出 (m)")] private float launchHeight = 6f;
    [SerializeField, Min(0.1f), Tooltip("飛行時間 (秒)，也是警示圈的倒數時間")] private float flightTime = 1.3f;
    [SerializeField, Tooltip("拋物線最高點比直線高多少 (m)")] private float arcHeight = 20f;
    [SerializeField, Tooltip("落地傷害範圍半徑 (m)")] private float strikeRadius = 8f;
    [SerializeField, Tooltip("地板表面高度")] private float groundHeight = 0.31f;

    [Header("Sound")]
    [SerializeField, Tooltip("丟出能量球的聲音")] private SoundEffect launchSound = new SoundEffect();

    private GameObjectPool strikePool;
    private System.Action<ArcProjectile> ballLanded;
    private System.Action<AreaStrike> returnStrike;
    private bool inBossPhase;

    // 累計丟出幾顆 (測試與除錯用)
    public int BallsLaunched { get; private set; }

    private void Awake()
    {
        ballLanded = HandleBallLanded;
        returnStrike = ReturnStrike;
        if (strikePrefab != null) strikePool = new GameObjectPool(strikePrefab, null, 2);
    }

    private void OnEnable()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        StartCoroutine(Loop());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    public void OnCombatPhaseChanged(CombatPhase phase)
    {
        inBossPhase = phase == CombatPhase.Boss;
    }

    private IEnumerator Loop()
    {
        WaitForSeconds wait = new WaitForSeconds(interval);
        while (true)
        {
            yield return wait;

            EndlessNightmare.StageSettings settings = EndlessNightmare.Settings;
            if (inBossPhase || EnemyCeasefire.Active || settings == null || !settings.energyBallShot || target == null || ballPrefab == null) continue;

            EnemyHealth turret = PickTurret();
            if (turret != null) Launch(turret.transform.position + Vector3.up * launchHeight, target.position);
        }
    }

    // 從活著的砲台中隨機挑一座 (先數再挑，不配置清單)
    private EnemyHealth PickTurret()
    {
        int alive = 0;
        for (int i = 0; i < turrets.Length; i++)
        {
            if (IsAlive(turrets[i])) alive++;
        }
        if (alive == 0) return null;

        int pick = Random.Range(0, alive);
        for (int i = 0; i < turrets.Length; i++)
        {
            if (!IsAlive(turrets[i])) continue;
            if (pick-- == 0) return turrets[i];
        }
        return null;
    }

    private static bool IsAlive(EnemyHealth turret)
    {
        return turret != null && turret.isActiveAndEnabled && !turret.IsDead;
    }

    // 紅圈與能量球同時出發，倒數結束時剛好落地
    private void Launch(Vector3 from, Vector3 point)
    {
        Vector3 landingPoint = new Vector3(point.x, groundHeight, point.z);
        if (strikePool != null)
        {
            GameObject strikeObject = strikePool.Get(landingPoint + Vector3.up * 0.04f, Quaternion.identity);
            strikeObject.GetComponent<AreaStrike>().Begin(strikeRadius, flightTime, BulletPolarity.None, returnStrike);
        }

        GameObject ballObject = Instantiate(ballPrefab, from, Quaternion.identity);
        ballObject.SetActive(true);
        ballObject.GetComponent<ArcProjectile>().Launch(from, landingPoint, flightTime, arcHeight, ballLanded);
        launchSound.Play();
        BallsLaunched++;
    }

    private void HandleBallLanded(ArcProjectile ball)
    {
        if (landingBurst == null) return;

        Vector3 position = ball.transform.position;
        position.y = groundHeight;
        landingBurst.Fire(position);
    }

    private void ReturnStrike(AreaStrike strike)
    {
        strikePool.Release(strike.gameObject);
    }
}
