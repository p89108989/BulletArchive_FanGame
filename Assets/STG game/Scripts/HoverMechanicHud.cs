using UnityEngine;
using UnityEngine.UI;

// 溢傷機制的炸彈倒數 (使用者 2026-12-10 第三輪)：只顯示剩餘秒數到小數點後兩位，放在 Boss 血條正下方置中；
// 機制沒在進行時隱藏 (其他提示文字都拿掉，buff / debuff 改看角色身上的箭頭和血條上方的數值)。
// 0.00 ~ 炸彈秒數的字串第一次用到時一次做好，之後每幀只換參照，不配置記憶體
[RequireComponent(typeof(HoverOverflowMechanic))]
public class HoverMechanicHud : MonoBehaviour
{
    [SerializeField, Tooltip("顯示倒數的文字")] private Text label;
    [SerializeField, Tooltip("文字頂端離 Boss 血條底部多遠 (畫面像素)")] private float gapBelowBar = 6f;

    private static string[] countdownTexts = System.Array.Empty<string>();

    private readonly Vector3[] corners = new Vector3[4];
    private HoverOverflowMechanic mechanic;
    private RectTransform bossBar;
    private System.Action refresh;
    private int shownHundredths = -1;

    private void Awake()
    {
        mechanic = GetComponent<HoverOverflowMechanic>();
        refresh = Refresh;
    }

    private void OnEnable()
    {
        mechanic.OnMechanicStarted += refresh;
        mechanic.OnMechanicEnded += refresh;
        Refresh();
    }

    private void OnDisable()
    {
        mechanic.OnMechanicStarted -= refresh;
        mechanic.OnMechanicEnded -= refresh;
        if (label != null) label.gameObject.SetActive(false);
    }

    // 生成後由 HoverWakamoPhase 接上：buff 系統 (保留參數相容)、畫面上方的 Boss 血條 (倒數跟著它的位置)
    public void Initialize(PlayerStatModifiers playerStats, RectTransform bossHealthBar = null)
    {
        bossBar = bossHealthBar;
        Refresh();
    }

    private void Update()
    {
        if (mechanic.IsRunning) ShowCountdown();
    }

    // 血條在 HUD 的 Canvas 裡；兩邊都是 Screen Space Overlay，世界座標就是畫面像素，直接對齊
    private void LateUpdate()
    {
        if (bossBar == null || label == null || !label.gameObject.activeSelf) return;

        bossBar.GetWorldCorners(corners);
        Vector3 bottomCentre = (corners[0] + corners[3]) * 0.5f;
        RectTransform rect = label.rectTransform;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.position = bottomCentre + Vector3.down * gapBelowBar;
    }

    private void Refresh()
    {
        if (label == null) return;

        bool visible = mechanic.IsRunning;
        if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
        shownHundredths = -1;
        if (visible) ShowCountdown();
    }

    private void ShowCountdown()
    {
        if (label == null) return;

        int hundredths = Mathf.CeilToInt(mechanic.BombRemaining * 100f - 0.001f);
        if (hundredths == shownHundredths) return;

        shownHundredths = hundredths;
        label.text = CountdownText(Mathf.Max(0, hundredths));
    }

    private static string CountdownText(int hundredths)
    {
        if (hundredths >= countdownTexts.Length)
        {
            string[] grown = new string[hundredths + 1];
            System.Array.Copy(countdownTexts, grown, countdownTexts.Length);
            for (int i = countdownTexts.Length; i < grown.Length; i++) grown[i] = (i / 100f).ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            countdownTexts = grown;
        }

        return countdownTexts[hundredths];
    }
}
