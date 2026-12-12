using System.Collections;
using UnityEngine;

// Binah 的尾巴攻擊排程：跟 Boss 的其他攻擊各自獨立 (不搶攻擊使用權)，每 checkInterval 秒檢查一次，
// 場上沒有尾巴就在場中隨機一處 (離玩家至少 minPlayerDistance) 先顯示紅圈警示，warningDuration 秒後冒出尾巴。
// 尾巴被打死、縮回地底揚起煙塵，煙塵散掉 (duneDelay 秒) 後在原地堆一個沙堆 (與其他沙堆共用上限)；Binah 死亡時尾巴一起死
[RequireComponent(typeof(EnemyHealth))]
public class BinahTailSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("尾巴 Prefab")] private BinahTail tailPrefab;
    [SerializeField, Tooltip("冒出前的地面紅圈警示 Prefab，可留空")] private GroundWarningCircle warningPrefab;
    [SerializeField, Tooltip("尾巴死掉時堆沙堆用，可留空")] private BinahDuneField duneField;
    [SerializeField, Tooltip("留空時自動抓場景中 Tag 為 Player 的角色")] private PlayerHealth playerHealth;

    [Header("Schedule")]
    [SerializeField, Min(0.1f), Tooltip("每隔幾秒檢查一次 (場上沒有尾巴才生成)")] private float checkInterval = 20f;
    [SerializeField, Min(0f), Tooltip("紅圈警示顯示多久後冒出尾巴 (秒)")] private float warningDuration = 1.5f;
    [SerializeField, Min(0.1f), Tooltip("紅圈警示的半徑 (m)")] private float warningRadius = 9f;

    [Header("Spot")]
    [SerializeField, Tooltip("尾巴可冒出範圍的最小 X / Z (場地內)")] private Vector2 areaMin = new Vector2(-95f, 5f);
    [SerializeField, Tooltip("尾巴可冒出範圍的最大 X / Z")] private Vector2 areaMax = new Vector2(-5f, 75f);
    [SerializeField, Min(0f), Tooltip("離玩家至少多遠 (m)，找不到就用最遠的候選")] private float minPlayerDistance = 30f;
    [SerializeField, Tooltip("地板高度")] private float groundHeight = 0.35f;
    [SerializeField, Min(0f), Tooltip("沙堆放在尾巴附近多大範圍內 (m，原地放不下時往旁邊找)")] private float duneRadius = 8f;
    [SerializeField, Min(0f), Tooltip("尾巴縮回地底後等多久 (秒) 才堆沙堆：等死亡煙塵散掉，沙堆在煙塵後面冒出來")] private float duneDelay = 1.6f;

    private const int SpotAttempts = 12;

    private EnemyHealth health;
    private GroundWarningCircle warning;
    private Coroutine spawnRoutine;
    private Coroutine duneRoutine;
    private float timer;
    private System.Action<BinahTail> tailBuried;

    // 場上的尾巴 (死亡動畫播完前都算)
    public BinahTail CurrentTail { get; private set; }

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        tailBuried = HandleTailBuried;
        if (playerHealth == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerHealth = player.GetComponentInParent<PlayerHealth>();
        }

        if (warningPrefab != null)
        {
            warning = Instantiate(warningPrefab);
            warning.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        health.OnDied += HandleBossDied;
    }

    private void OnDisable()
    {
        health.OnDied -= HandleBossDied;
        StopSpawning();
    }

    private void OnDestroy()
    {
        if (warning != null) Destroy(warning.gameObject);
    }

    private void Update()
    {
        if (health.IsDead || EnemyCeasefire.Active) return;

        timer += Time.deltaTime;
        if (timer < BossPower.Scale(null, checkInterval)) return;

        timer = 0f;
        if (CurrentTail == null && spawnRoutine == null) spawnRoutine = StartCoroutine(Spawn());
    }

    private IEnumerator Spawn()
    {
        Vector3 spot = PickSpot();
        if (warning != null) warning.Show(spot, warningRadius);
        for (float elapsed = 0f; elapsed < warningDuration; elapsed += Time.deltaTime)
        {
            if (warning != null) warning.SetProgress(elapsed / warningDuration);
            yield return null;
        }

        if (warning != null) warning.gameObject.SetActive(false);
        spawnRoutine = null;
        if (tailPrefab == null || health.IsDead) yield break;

        BinahTail tail = Instantiate(tailPrefab, spot, Quaternion.identity);
        tail.Initialize(playerHealth, tailBuried, health);
        tail.gameObject.SetActive(true);
        CurrentTail = tail;
    }

    // 場中隨機一點，盡量離玩家遠一點 (冒出來不會直接貼臉)
    private Vector3 PickSpot()
    {
        Vector3 best = Vector3.zero;
        float bestDistance = -1f;
        for (int i = 0; i < SpotAttempts; i++)
        {
            Vector3 candidate = new Vector3(Random.Range(areaMin.x, areaMax.x), groundHeight, Random.Range(areaMin.y, areaMax.y));
            float distance = playerHealth != null ? FlatDistance(candidate, playerHealth.transform.position) : float.MaxValue;
            if (distance >= minPlayerDistance) return candidate;
            if (distance <= bestDistance) continue;

            bestDistance = distance;
            best = candidate;
        }

        return best;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // 尾巴這一幀就會被移除，先記下位置
    private void HandleTailBuried(BinahTail tail)
    {
        if (duneField == null || health.IsDead) return;

        if (duneRoutine != null) StopCoroutine(duneRoutine);
        duneRoutine = StartCoroutine(PileDuneAfterDust(tail.transform.position));
    }

    private IEnumerator PileDuneAfterDust(Vector3 spot)
    {
        if (duneDelay > 0f) yield return new WaitForSeconds(duneDelay);
        duneRoutine = null;
        if (!health.IsDead) duneField.TrySpawnNear(spot, duneRadius);
    }

    private void HandleBossDied()
    {
        StopSpawning();
        if (CurrentTail != null) CurrentTail.KillIfOwnedBy(health);
        foreach (BinahTail tail in FindObjectsByType<BinahTail>(FindObjectsSortMode.None))
        {
            if (tail != null) tail.KillIfOwnedBy(health);
        }
    }

    private void StopSpawning()
    {
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);
        spawnRoutine = null;
        if (warning != null) warning.gameObject.SetActive(false);
        if (duneRoutine != null) StopCoroutine(duneRoutine);
        duneRoutine = null;
    }
}
