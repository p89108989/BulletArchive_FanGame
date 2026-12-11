using UnityEngine;

// 掛在會掉道具的敵人 (砲台) 上：被玩家打倒時擲一次骰，依掉落表最多掉一個道具 (醫療箱、彈藥箱、增益道具)，
// 掉在「玩家附近」而不是敵人原地；落點在玩家周圍 minDistance ~ maxDistance 公尺、場地範圍內。
// 系統直接清掉的 (Demolish，例如進入 Boss 戰) 不掉
[RequireComponent(typeof(EnemyHealth))]
public class HealPackDrop : MonoBehaviour
{
    [System.Serializable]
    public struct Drop
    {
        [Tooltip("掉落的道具 Prefab")] public GameObject prefab;
        [Range(0f, 1f), Tooltip("掉這個的機率 (整張表加起來不超過 1，剩下的 = 不掉)")] public float chance;
    }

    [SerializeField, Tooltip("掉落表：只擲一次骰，最多掉一個 (例：醫療箱 0.4、彈藥箱 0.2、增益道具 0.1 → 30% 不掉)")] private Drop[] drops = System.Array.Empty<Drop>();
    [SerializeField, Tooltip("玩家，留空時自動抓 Tag 為 Player 的角色")] private Transform player;

    [Header("Placement")]
    [SerializeField, Min(0f), Tooltip("離玩家至少幾公尺")] private float minDistance = 6f;
    [SerializeField, Min(0f), Tooltip("離玩家最多幾公尺")] private float maxDistance = 12f;
    [SerializeField, Tooltip("場地範圍的最小 X / Z (落點不會超出)")] private Vector2 areaMin = new Vector2(-95f, 0f);
    [SerializeField, Tooltip("場地範圍的最大 X / Z")] private Vector2 areaMax = new Vector2(-5f, 79f);
    [SerializeField, Tooltip("地板高度")] private float groundHeight = 0.31f;

    private EnemyHealth health;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        if (player != null) return;

        GameObject found = GameObject.FindWithTag("Player");
        if (found != null) player = found.transform;
    }

    private void OnEnable()
    {
        health.OnKilled += HandleKilled;
    }

    private void OnDisable()
    {
        health.OnKilled -= HandleKilled;
    }

    private void HandleKilled()
    {
        if (player == null) return;
        int index = PickDrop(Random.value, drops);
        if (index < 0 || drops[index].prefab == null) return;

        Vector3 spot = PickSpot(player.position, minDistance, maxDistance, areaMin, areaMax);
        spot.y = groundHeight;
        GameObject pack = Instantiate(drops[index].prefab, spot, Quaternion.identity);
        pack.SetActive(true);
    }

    // roll (0~1) 依序落在哪一格的機率範圍內；超過全部加總 = -1 (不掉)
    public static int PickDrop(float roll, Drop[] table)
    {
        float cumulative = 0f;
        for (int i = 0; i < table.Length; i++)
        {
            cumulative += table[i].chance;
            if (roll < cumulative) return i;
        }
        return -1;
    }

    // 玩家周圍隨機一點；超出場地就夾回場地內 (玩家貼牆時落點會比較近，但一定在場內)
    public static Vector3 PickSpot(Vector3 center, float minDistance, float maxDistance, Vector2 areaMin, Vector2 areaMax)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Random.Range(minDistance, Mathf.Max(minDistance, maxDistance));
        float x = Mathf.Clamp(center.x + Mathf.Cos(angle) * distance, areaMin.x, areaMax.x);
        float z = Mathf.Clamp(center.z + Mathf.Sin(angle) * distance, areaMin.y, areaMax.y);
        return new Vector3(x, center.y, z);
    }
}
