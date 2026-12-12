using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 盾兵的出場：每一段一般戰鬥開始時先擲一次 spawnChance 決定這段要不要出現，
// 要的話在 spawnTimeRange 秒內隨機挑一個時間點，從場地邊界的一點與它的對面 (對場地中心對稱) 各生一隻，一藍盾一黃盾，
// 往同一個方向繞圈 (保持在玩家兩側)。進入 Boss 戰時取消還沒出場的這一輪，場上的盾兵直接撤掉
public class ShieldTrooperSpawner : MonoBehaviour, ICombatPhaseListener
{
    [SerializeField, Tooltip("盾兵 Prefab (需帶 ShieldTrooper)")] private GameObject trooperPrefab;
    [SerializeField, Tooltip("玩家，留空時自動抓 Tag 為 Player 的角色")] private Transform player;

    [Header("Schedule")]
    [SerializeField, Range(0f, 1f), Tooltip("每段一般戰鬥會出現盾兵的機率")] private float spawnChance = 0.5f;
    [SerializeField, Tooltip("出現的時間點：一般戰鬥開始後的第幾秒 (最小 ~ 最大之間隨機)")] private Vector2 spawnTimeRange = new Vector2(10f, 70f);

    [Header("Arena")]
    [SerializeField, Tooltip("場地邊界的最小 X / Z (盾兵在邊界上出生，也不會走出這個範圍)")] private Vector2 areaMin = new Vector2(-95f, 0f);
    [SerializeField, Tooltip("場地邊界的最大 X / Z")] private Vector2 areaMax = new Vector2(-5f, 79f);
    [SerializeField, Tooltip("地板高度")] private float groundHeight = 0.31f;

    private readonly List<ShieldTrooper> troopers = new List<ShieldTrooper>();

    private void Awake()
    {
        if (player != null) return;

        GameObject found = GameObject.FindWithTag("Player");
        if (found != null) player = found.transform;
    }

    private void OnEnable()
    {
        StartRound();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    public void OnCombatPhaseChanged(CombatPhase phase)
    {
        if (phase == CombatPhase.Normal)
        {
            if (isActiveAndEnabled) StartRound();
            return;
        }

        StopAllCoroutines();
        RemoveTroopers();
    }

    // 先決定這一段要不要出現，再決定什麼時候出現
    private void StartRound()
    {
        StopAllCoroutines();
        // Endless Nightmare 依階段提高出現機率 (階段 3 起必定出現)
        float chance = EndlessNightmare.Settings != null ? EndlessNightmare.Settings.trooperChance : spawnChance;
        if (trooperPrefab == null || Random.value >= chance) return;

        StartCoroutine(SpawnAfter(Random.Range(Mathf.Min(spawnTimeRange.x, spawnTimeRange.y), Mathf.Max(spawnTimeRange.x, spawnTimeRange.y))));
    }

    private IEnumerator SpawnAfter(float delay)
    {
        yield return new WaitForSeconds(delay);

        BorderPair(Random.value, areaMin, areaMax, out Vector3 first, out Vector3 second);
        bool firstIsBlue = Random.value < 0.5f;
        // 兩隻往同一個方向繞：一直保持在玩家的兩側，不會互相重疊
        float orbit = Random.value < 0.5f ? 1f : -1f;
        Spawn(first, firstIsBlue ? BulletPolarity.Blue : BulletPolarity.Yellow, orbit);
        Spawn(second, firstIsBlue ? BulletPolarity.Yellow : BulletPolarity.Blue, orbit);
    }

    private void Spawn(Vector3 position, BulletPolarity polarity, float orbitSign)
    {
        position.y = groundHeight;
        GameObject go = Instantiate(trooperPrefab, position, Quaternion.identity);
        ShieldTrooper trooper = go.GetComponent<ShieldTrooper>();
        trooper.Initialize(player, polarity, orbitSign, areaMin, areaMax);
        go.SetActive(true);
        trooper.PlayAppear();
        troopers.Add(trooper);
    }

    private void RemoveTroopers()
    {
        for (int i = 0; i < troopers.Count; i++)
        {
            if (troopers[i] != null) Destroy(troopers[i].gameObject);
        }

        troopers.Clear();
    }

    // 沿場地邊界一圈的位置 t (0~1) 取一點，另一點是它對場地中心的對稱點 (長方形的對稱點也在邊界上)
    public static void BorderPair(float t, Vector2 min, Vector2 max, out Vector3 first, out Vector3 second)
    {
        float width = max.x - min.x;
        float depth = max.y - min.y;
        float distance = Mathf.Repeat(t, 1f) * 2f * (width + depth);
        Vector2 point;
        if (distance < width) point = new Vector2(min.x + distance, min.y);
        else if (distance < width + depth) point = new Vector2(max.x, min.y + distance - width);
        else if (distance < 2f * width + depth) point = new Vector2(max.x - (distance - width - depth), max.y);
        else point = new Vector2(min.x, max.y - (distance - 2f * width - depth));

        Vector2 mirrored = min + max - point;
        first = new Vector3(point.x, 0f, point.y);
        second = new Vector3(mirrored.x, 0f, mirrored.y);
    }
}
