using System.Collections;
using UnityEngine;

// Endless Nightmare 階段 4：每段一般戰鬥開始時依機率骰一次，骰中就在 fireTimeRange 之間的某個時間點
// 用氣墊船 ex02 的內外圈導彈轟炸 (同物件的 HoverShipRingMissiles，設定由建置工具從氣墊船複製)。Boss 戰開始時中止
[RequireComponent(typeof(HoverShipRingMissiles))]
public class EndlessRingMissiles : MonoBehaviour, ICombatPhaseListener
{
    [SerializeField, Tooltip("轟炸的時間點：一般戰鬥開始後的第幾秒 (最小 ~ 最大之間隨機)")] private Vector2 fireTimeRange = new Vector2(15f, 75f);
    [SerializeField, Tooltip("玩家，留空時自動抓 Tag 為 Player 的角色")] private PlayerHealth player;

    private HoverShipRingMissiles missiles;
    private PlayerStatModifiers stats;

    // 累計轟炸過幾次 (測試與除錯用)
    public int TimesFired { get; private set; }

    private void Awake()
    {
        missiles = GetComponent<HoverShipRingMissiles>();
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) player = found.GetComponentInParent<PlayerHealth>();
        }
        if (player != null) stats = player.GetComponent<PlayerStatModifiers>();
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
        StopAllCoroutines();
        if (phase == CombatPhase.Normal && isActiveAndEnabled) StartRound();
    }

    private void StartRound()
    {
        StopAllCoroutines();
        EndlessNightmare.StageSettings settings = EndlessNightmare.Settings;
        if (settings == null || Random.value >= settings.ringMissileChance) return;

        StartCoroutine(FireAfter(Random.Range(Mathf.Min(fireTimeRange.x, fireTimeRange.y), Mathf.Max(fireTimeRange.x, fireTimeRange.y))));
    }

    private IEnumerator FireAfter(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        while (EnemyCeasefire.Active) yield return null;

        TimesFired++;
        yield return missiles.Fire(player, stats);
    }
}
