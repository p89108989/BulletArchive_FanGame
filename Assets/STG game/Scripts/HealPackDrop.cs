using UnityEngine;

// 掛在會掉道具的敵人 (砲台) 上：被玩家打倒時依機率在「玩家附近」掉一個道具 (醫療箱、能量道具箱)，不是在敵人原地；
// 落點在玩家周圍 minDistance ~ maxDistance 公尺、場地範圍內。系統直接清掉的 (Demolish，例如進入 Boss 戰) 不掉
[RequireComponent(typeof(EnemyHealth))]
public class HealPackDrop : MonoBehaviour
{
    [SerializeField, Tooltip("掉落的道具 Prefab (醫療箱、能量道具箱…)；一個砲台可以掛好幾個，各自擲機率")] private GameObject healPackPrefab;
    [SerializeField, Range(0f, 1f), Tooltip("掉落機率")] private float dropChance = 0.5f;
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
        if (healPackPrefab == null || player == null || Random.value >= dropChance) return;

        Vector3 spot = PickSpot(player.position, minDistance, maxDistance, areaMin, areaMax);
        spot.y = groundHeight;
        GameObject pack = Instantiate(healPackPrefab, spot, Quaternion.identity);
        pack.SetActive(true);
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
