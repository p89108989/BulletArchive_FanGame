using UnityEngine;
using UnityEngine.UI;

// 戰鬥計時器 (HUD 右上)：一般戰鬥時倒數到 Boss 出場 (01:30 → 00:00)；進入 Boss 戰後改成從 00:00 往上數，
// 無盡模式打完 Boss 回到一般戰鬥時重新倒數。沒有指定階段控制時就單純往上數。
// 用遊戲時間，暫停 (時間流速 0) 時自然停住；只在顯示的秒數改變時才更新文字，避免每幀產生字串
public class BattleTimerUI : MonoBehaviour
{
    [SerializeField, Tooltip("顯示時間的文字")] private Text label;
    [SerializeField, Tooltip("戰鬥階段 (倒數到 Boss 戰)，留空則只往上數")] private CombatPhaseController phaseController;

    private int shownSeconds = -1;
    private bool shownCountdown;

    // 往上數的秒數 (Boss 戰開始時歸零)
    public float Elapsed { get; private set; }

    private bool IsCountingDown => phaseController != null && phaseController.CurrentPhase == CombatPhase.Normal;

    private void Awake()
    {
        RequiredReference.IsMissing(label, nameof(label), this);
    }

    private void OnEnable()
    {
        if (phaseController != null) phaseController.OnPhaseChanged += HandlePhaseChanged;
        Refresh();
    }

    private void OnDisable()
    {
        if (phaseController != null) phaseController.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(CombatPhase phase)
    {
        if (phase == CombatPhase.Boss) Elapsed = 0f;
        Refresh();
    }

    private void Update()
    {
        Elapsed += Time.deltaTime;
        Refresh();
    }

    private void Refresh()
    {
        bool countingDown = IsCountingDown;
        float shown = countingDown ? CountdownSeconds() : Elapsed;
        int seconds = Mathf.FloorToInt(shown);
        if ((seconds == shownSeconds && countingDown == shownCountdown) || label == null) return;

        shownSeconds = seconds;
        shownCountdown = countingDown;
        label.text = BattleClock.Format(shown);
    }

    // 倒數無條件進位 (剩 89.98 秒顯示 01:30，顯示 00:00 的同時 Boss 出場)；
    // 倒數還沒開始 (例如剛啟用、同一幀) 時顯示完整的倒數時間
    private float CountdownSeconds()
    {
        float remaining = phaseController.BossCountdownRemaining;
        return Mathf.Ceil(remaining > 0f ? remaining : phaseController.BossStartDelay);
    }
}
