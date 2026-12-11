using UnityEngine;
using UnityEngine.InputSystem;

// Debug 用快捷鍵：測試 Endless Nightmare 各階段 (使用者 2026-12-11)。
// 數字鍵 1~4 = 直接跳到階段 1~4 (4 = 第 2 回合)，5 = 再多一回合 (Boss 加強到第 5 回合封頂)。不是無盡模式也能用 (會直接啟用)。
// 一般戰鬥中按下時，這一段的盾兵 / 小怪 / 內外圈導彈立刻依新階段重骰；Boss 戰中按下時，Boss 加強立刻套用。
// 只在 Editor 與 Development Build 生效
public class EndlessDebugShortcut : MonoBehaviour
{
    [SerializeField, Tooltip("階段設定，留空時自動抓場景中的")] private EndlessNightmare endless;
    [SerializeField, Tooltip("跳階段後重新宣告目前階段用，留空時自動抓同物件上的")] private CombatPhaseController phaseController;
    [SerializeField, Tooltip("跳到階段 1~4 的按鍵")] private Key[] stageKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
    [SerializeField, Tooltip("再多一回合的按鍵")] private Key nextRoundKey = Key.Digit5;
    [SerializeField, Min(1), Tooltip("一回合幾隻 Boss (跟 EndlessNightmare 一致)")] private int bossesPerRound = 3;

    private void Awake()
    {
        if (endless == null) endless = FindFirstObjectByType<EndlessNightmare>();
        if (phaseController == null) phaseController = GetComponent<CombatPhaseController>();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || endless == null) return;

        for (int i = 0; i < stageKeys.Length; i++)
        {
            if (keyboard[stageKeys[i]].wasPressedThisFrame) Jump(i);
        }

        // 至少先到階段 4 (第 2 回合)，再往後多一回合
        if (keyboard[nextRoundKey].wasPressedThisFrame) Jump(Mathf.Max(endless.BossesCleared, stageKeys.Length - 1) + bossesPerRound);
    }

    // clearedBosses = 已打倒幾隻 Boss (0 = 階段 1)
    private void Jump(int clearedBosses)
    {
        endless.SetProgress(clearedBosses);
        if (phaseController != null && phaseController.CurrentPhase == CombatPhase.Normal) phaseController.ReannouncePhase();
        Debug.Log("[Endless Nightmare] 階段 " + endless.Stage + "，第 " + endless.Round + " 回合");
    }
#endif
}
