using System.Collections;
using UnityEngine;

// 氣墊船普通攻擊：砲塔射出幾發迫擊砲，第一發瞄準玩家當下的位置，其餘散落在玩家附近；
// 落點先顯示警示圈，砲彈落地時圈內的玩家扣血，並有機率留下能量道具箱 (和 Perorozilla 的石塊一樣)；
// 兩座砲台是獨立的遮罩層 (turretLayer)：不管船在播哪個動作 (普攻 / 和 ex02 一起放)，射擊期間砲台都播射擊動作。
// 落點還會留下一塊和警示圈一樣大的圓形火焰 (燒幾秒)，讓玩家不能一直站在同一個地方打船
public class HoverShipMortar : MonoBehaviour
{
    [Header("Shells")]
    [SerializeField, Min(1), Tooltip("一次射幾發")] private int shellCount = 4;
    [SerializeField, Min(0f), Tooltip("每發之間隔多久 (秒)")] private float shellInterval = 0.15f;
    [SerializeField, Min(0.05f), Tooltip("砲彈飛行時間 = 落點警示時間 (秒)")] private float flightTime = 1.2f;
    [SerializeField, Min(0f), Tooltip("拋物線最高點比直線高多少 (m)")] private float arcHeight = 35f;
    [SerializeField, Tooltip("砲彈從哪裡射出 (砲口)，留空用自己的位置")] private Transform muzzle;
    [SerializeField, Tooltip("飛行中的砲彈外觀，可留空")] private ArcProjectile shellPrefab;

    [Header("Damage")]
    [SerializeField, Min(0.5f), Tooltip("爆炸半徑 (m)")] private float strikeRadius = 7f;
    [SerializeField, Min(1), Tooltip("命中扣多少血")] private int damage = 2;
    [SerializeField, Min(0f), Tooltip("其他幾發離玩家最近多遠 (m)")] private float spreadMin = 16f;
    [SerializeField, Min(0f), Tooltip("其他幾發離玩家最遠多遠 (m)")] private float spreadMax = 34f;
    [SerializeField, Tooltip("落點範圍 (X / Z) 最小角")] private Vector2 areaMin = new Vector2(-109f, -9f);
    [SerializeField, Tooltip("落點範圍 (X / Z) 最大角")] private Vector2 areaMax = new Vector2(7.3f, 88.5f);
    [SerializeField, Tooltip("地面高度")] private float groundHeight = 0.31f;

    [Header("Visuals")]
    [SerializeField, Tooltip("落點警示圈")] private GroundWarningCircle warningPrefab;
    [SerializeField, Tooltip("落地爆炸特效 (含 ParticleSystem)，可留空")] private GameObject explosionPrefab;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久 (秒)")] private float explosionLifetime = 3f;

    [Header("Sound")]
    [SerializeField, Tooltip("每發砲彈離開砲口的聲音")] private SoundEffect launchSound = new SoundEffect();
    [SerializeField, Tooltip("每發砲彈落地的爆炸聲")] private SoundEffect landSound = new SoundEffect();

    [Header("Burning Ground")]
    [SerializeField, Tooltip("落地後留下的地面火焰 (停用的 Prefab)，可留空")] private GroundFireZone fireZonePrefab;

    [Header("Turret Animation")]
    [SerializeField, Tooltip("船的 Animator，可留空")] private Animator animator;
    [SerializeField, Tooltip("只動兩座砲台骨頭的遮罩層名稱")] private string turretLayer = "TurretFire";
    [SerializeField, Tooltip("遮罩層上的射擊動作")] private string turretState = "Turret_Firing";
    [SerializeField, Min(0.01f), Tooltip("遮罩層淡入淡出時間 (秒)")] private float turretBlend = 0.2f;

    [Header("Item Box")]
    [SerializeField, Tooltip("落地時機率留下的能量道具箱")] private GameObject itemBoxPrefab;
    [SerializeField, Range(0f, 1f), Tooltip("每發留下道具箱的機率")] private float itemBoxChance = 0.15f;

    private int shellsInFlight;
    private int layerIndex = -1;
    private int turretStateHash;
    private float turretWeight;
    private int firing;

    // 每次啟用都重抓 (Animator 的 controller 可能在停用期間才接上)
    private void OnEnable()
    {
        layerIndex = animator != null && animator.runtimeAnimatorController != null ? animator.GetLayerIndex(turretLayer) : -1;
        turretStateHash = Animator.StringToHash(turretState);
    }

    private void OnDisable()
    {
        firing = 0;
        turretWeight = 0f;
        if (layerIndex >= 0 && animator != null) animator.SetLayerWeight(layerIndex, 0f);
    }

    // 射完並等最後一發落地才結束 (大腦用 yield return 等它)
    public IEnumerator Fire(PlayerHealth player)
    {
        if (player == null) yield break;

        // 普攻和 ex02 可能疊在一起射：用計數，最後一輪射完才收回砲台動作
        firing++;
        if (firing == 1 && layerIndex >= 0 && animator.HasState(layerIndex, turretStateHash))
        {
            animator.Play(turretStateHash, layerIndex, 0f);
        }

        Vector3 aim = player.transform.position;
        for (int i = 0; i < shellCount; i++)
        {
            Vector3 target = i == 0 ? Ground(aim) : Ground(HealPackDrop.PickSpot(aim, spreadMin, spreadMax, areaMin, areaMax));
            StartCoroutine(Shell(target, player));
            if (shellInterval > 0f) yield return new WaitForSeconds(shellInterval);
        }

        while (shellsInFlight > 0) yield return null;
        firing = Mathf.Max(0, firing - 1);
    }

    private void Update()
    {
        if (layerIndex < 0) return;

        float goal = firing > 0 ? 1f : 0f;
        if (Mathf.Approximately(turretWeight, goal)) return;
        turretWeight = Mathf.MoveTowards(turretWeight, goal, Time.deltaTime / turretBlend);
        animator.SetLayerWeight(layerIndex, turretWeight);
    }

    private IEnumerator Shell(Vector3 target, PlayerHealth player)
    {
        shellsInFlight++;
        launchSound.Play();
        GroundWarningCircle warning = warningPrefab != null ? Instantiate(warningPrefab) : null;
        if (warning != null) warning.Show(target, strikeRadius);
        if (shellPrefab != null)
        {
            ArcProjectile shell = Instantiate(shellPrefab);
            shell.Launch(muzzle != null ? muzzle.position : transform.position, target, flightTime, arcHeight, null);
        }

        for (float elapsed = 0f; elapsed < flightTime; elapsed += Time.deltaTime)
        {
            if (warning != null) warning.SetProgress(elapsed / flightTime);
            yield return null;
        }

        if (warning != null) Destroy(warning.gameObject);
        Land(target, player);
        shellsInFlight--;
    }

    private void Land(Vector3 point, PlayerHealth player)
    {
        landSound.Play();
        if (explosionPrefab != null)
        {
            GameObject explosion = Instantiate(explosionPrefab, point, Quaternion.identity);
            explosion.SetActive(true);
            Destroy(explosion, explosionLifetime);
        }

        if (player != null)
        {
            Vector3 offset = player.transform.position - point;
            offset.y = 0f;
            if (offset.sqrMagnitude <= strikeRadius * strikeRadius) player.TakeDamage(damage);
        }

        if (fireZonePrefab != null)
        {
            GroundFireZone fire = Instantiate(fireZonePrefab);
            fire.BeginCircle(point, strikeRadius, player);
        }

        if (itemBoxPrefab != null && Random.value < itemBoxChance)
        {
            GameObject box = Instantiate(itemBoxPrefab, point, Quaternion.identity);
            box.SetActive(true);
        }
    }

    private Vector3 Ground(Vector3 point)
    {
        point.y = groundHeight;
        return point;
    }
}
