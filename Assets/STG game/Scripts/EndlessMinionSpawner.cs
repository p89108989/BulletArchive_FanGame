using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Endless Nightmare 的 Boss 小怪：每段一般戰鬥開始時依階段機率骰一次，骰中就在 spawnTimeRange 之間的某個時間點出現。
// 階段 2：Perorozilla 的屬性盾雞一次兩隻 (盾色藍 / 黃 / 綠隨機)；階段 3 起雞或 Binah 尾巴隨機一種 (尾巴先顯示紅圈再冒出)。
// 這裡的小怪不屬於任何 Boss (不溢傷、不會被吸收)；Boss 戰開始時全部移除
public class EndlessMinionSpawner : MonoBehaviour, ICombatPhaseListener
{
    [Header("Prefabs")]
    [SerializeField, Tooltip("屬性盾雞 (Peroro_Minion)")] private PeroroMinion chickenPrefab;
    [SerializeField, Tooltip("Binah 尾巴 (Binah_Tail)")] private BinahTail tailPrefab;
    [SerializeField, Tooltip("尾巴冒出前的地面紅圈警示，可留空")] private GroundWarningCircle warningPrefab;
    [SerializeField, Tooltip("玩家，留空時自動抓 Tag 為 Player 的角色")] private PlayerHealth player;

    [Header("Schedule")]
    [SerializeField, Tooltip("出現的時間點：一般戰鬥開始後的第幾秒 (最小 ~ 最大之間隨機)")] private Vector2 spawnTimeRange = new Vector2(10f, 70f);
    [SerializeField, Min(0f), Tooltip("尾巴紅圈警示多久後冒出 (秒)")] private float tailWarningTime = 1.5f;
    [SerializeField, Min(0.1f), Tooltip("尾巴紅圈警示的半徑 (m)")] private float tailWarningRadius = 9f;

    [Header("Chickens")]
    [SerializeField, Min(1), Tooltip("一次幾隻雞")] private int chickenCount = 2;
    [SerializeField, Tooltip("雞的盾色從這些顏色隨機挑")] private AttackColor[] shieldColors = { AttackColor.Blue, AttackColor.Yellow, AttackColor.Green };
    [SerializeField, Tooltip("雞射出的子彈屬性從這些隨機挑")] private BulletPolarity[] boltPolarities = { BulletPolarity.Blue, BulletPolarity.Yellow };

    [Header("Area")]
    [SerializeField, Tooltip("出現範圍的最小 X / Z")] private Vector2 areaMin = new Vector2(-92f, 5f);
    [SerializeField, Tooltip("出現範圍的最大 X / Z")] private Vector2 areaMax = new Vector2(-8f, 74f);
    [SerializeField, Min(0f), Tooltip("小怪彼此至少相距 (m)")] private float minSeparation = 20f;
    [SerializeField, Min(0f), Tooltip("離玩家至少多遠 (m)")] private float avoidPlayerRadius = 20f;
    [SerializeField, Tooltip("地板高度")] private float groundHeight = 0.31f;

    private readonly List<GameObject> spawned = new List<GameObject>();
    private Vector3[] points;
    private GroundWarningCircle warning;

    private void Awake()
    {
        points = new Vector3[Mathf.Max(1, chickenCount)];
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) player = found.GetComponentInParent<PlayerHealth>();
        }
        if (warningPrefab != null)
        {
            warning = Instantiate(warningPrefab);
            warning.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        StartRound();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (warning != null) warning.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (warning != null) Destroy(warning.gameObject);
    }

    public void OnCombatPhaseChanged(CombatPhase phase)
    {
        if (phase == CombatPhase.Normal)
        {
            if (isActiveAndEnabled) StartRound();
            return;
        }

        StopAllCoroutines();
        if (warning != null) warning.gameObject.SetActive(false);
        RemoveAll();
    }

    // 先決定這一段要不要出現 (與哪一種)，再決定什麼時候出現
    private void StartRound()
    {
        StopAllCoroutines();
        EndlessNightmare.StageSettings settings = EndlessNightmare.Settings;
        if (settings == null || Random.value >= settings.minionChance) return;

        bool tail = settings.tailMinions && tailPrefab != null && (chickenPrefab == null || Random.value < 0.5f);
        if (!tail && chickenPrefab == null) return;

        float delay = Random.Range(Mathf.Min(spawnTimeRange.x, spawnTimeRange.y), Mathf.Max(spawnTimeRange.x, spawnTimeRange.y));
        StartCoroutine(tail ? SpawnTail(delay) : SpawnChickens(delay));
    }

    private IEnumerator SpawnChickens(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        int count = SummonPlacement.PickPoints(areaMin, areaMax, minSeparation, PlayerPosition(), avoidPlayerRadius, groundHeight, points);
        for (int i = 0; i < count; i++)
        {
            Vector3 facing = PlayerPosition() - points[i];
            facing.y = 0f;
            Quaternion rotation = facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing, Vector3.up) : Quaternion.identity;
            PeroroMinion minion = Instantiate(chickenPrefab, points[i], rotation);
            BulletPolarity polarity = boltPolarities.Length > 0 ? boltPolarities[Random.Range(0, boltPolarities.Length)] : BulletPolarity.None;
            minion.Initialize(null, polarity, areaMin.x, areaMax.x);
            if (shieldColors.Length > 0) minion.SetShieldColor(shieldColors[Random.Range(0, shieldColors.Length)]);
            minion.gameObject.SetActive(true);
            spawned.Add(minion.gameObject);
        }
    }

    private IEnumerator SpawnTail(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        int count = SummonPlacement.PickPoints(areaMin, areaMax, minSeparation, PlayerPosition(), avoidPlayerRadius, groundHeight, points);
        if (count == 0) yield break;
        Vector3 spot = points[0];

        if (warning != null) warning.Show(spot, tailWarningRadius);
        for (float elapsed = 0f; elapsed < tailWarningTime; elapsed += Time.deltaTime)
        {
            if (warning != null) warning.SetProgress(elapsed / tailWarningTime);
            yield return null;
        }
        if (warning != null) warning.gameObject.SetActive(false);

        BinahTail tail = Instantiate(tailPrefab, spot, Quaternion.identity);
        tail.Initialize(player, null);
        tail.gameObject.SetActive(true);
        spawned.Add(tail.gameObject);
    }

    private Vector3 PlayerPosition()
    {
        return player != null ? player.transform.position : new Vector3(9999f, 0f, 9999f);
    }

    private void RemoveAll()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] != null) Destroy(spawned[i]);
        }
        spawned.Clear();
    }
}
