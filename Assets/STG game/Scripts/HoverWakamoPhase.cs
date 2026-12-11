using UnityEngine;

// Boss Wakamo HoverCraft 第一階段的進入點：生成後找到玩家，把玩家、buff 系統、場地範圍交給大腦與溢傷機制，再播開場。
// 第一階段用一般戰鬥的鏡頭 (看得到整個場地)，範圍 = 整個場地地板
[RequireComponent(typeof(HoverWakamoBrain), typeof(HoverWakamoOpening))]
public class HoverWakamoPhase : MonoBehaviour
{
    [Header("Field")]
    [SerializeField, Tooltip("場地範圍 (X / Z) 的最小角：符文擺放、開場把玩家推到牆邊用")] private Vector2 areaMin = new Vector2(-109f, -9f);
    [SerializeField, Tooltip("場地範圍 (X / Z) 的最大角")] private Vector2 areaMax = new Vector2(7.3f, 88.5f);

    [Header("Player")]
    [SerializeField, Tooltip("玩家的 Tag")] private string playerTag = "Player";

    private HoverWakamoBrain brain;
    private HoverWakamoOpening opening;
    private HoverMechanicHud hud;

    private void Awake()
    {
        brain = GetComponent<HoverWakamoBrain>();
        opening = GetComponent<HoverWakamoOpening>();
        hud = GetComponentInChildren<HoverMechanicHud>(true);
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag(playerTag);
        PlayerHealth player = playerObject != null ? playerObject.GetComponentInParent<PlayerHealth>() : null;
        if (player == null && playerObject != null) player = playerObject.GetComponentInChildren<PlayerHealth>();
        if (player == null) Debug.LogWarning("[HoverWakamoPhase] 找不到玩家，Wakamo 不會攻擊", this);

        PlayerStatModifiers stats = player != null ? player.GetComponent<PlayerStatModifiers>() : null;
        if (player != null && stats == null) Debug.LogWarning("[HoverWakamoPhase] 玩家身上沒有 PlayerStatModifiers，buff / debuff 不會生效", player);

        brain.Initialize(player, stats, areaMin, areaMax);
        // 打倒後的轉場 (吊走 → 氣墊船開進來) 要讓玩家無敵、鎖操作
        if (TryGetComponent(out HoverCraftTransition transition)) transition.SetPlayer(player);
        if (hud != null)
        {
            // 倒數放在畫面上方 Boss 血條的正下方 (Boss 出場時 BossEncounter 已經接好這條血條)
            EnemyHealthBarUI bossBar = FindFirstObjectByType<EnemyHealthBarUI>();
            hud.Initialize(stats, bossBar != null ? bossBar.transform as RectTransform : null);
        }
        opening.Play(player, areaMin, areaMax);
    }
}
