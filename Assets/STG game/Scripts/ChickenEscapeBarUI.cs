using UnityEngine;
using UnityEngine.UI;

// HUD 上的「連打 A / D 解除變身」BA 風格提示面板：
// 玩家變成雞時顯示，進度 = 左右交替按的次數；[A] / [D] 按鍵徽章會交替彈跳閃爍提示連打節奏，按鍵推進時面板輕微脈動反饋！
// HUD 是 Prefab，參考不進場景裡的玩家，所以在 Awake 自己找一次 PlayerChickenForm (不在 Update 找)
public class ChickenEscapeBarUI : MonoBehaviour
{
    [SerializeField, Tooltip("整個提示面板 (變成雞時才顯示)")] private GameObject root;
    [SerializeField, Tooltip("填色 Image (Filled 類型)")] private Image fill;
    [SerializeField, Tooltip("玩家的變雞元件，留空時自動尋找")] private PlayerChickenForm chicken;

    [Header("BA Styled Feedback (Optional)")]
    [SerializeField, Tooltip("百分比文字 (例如 60%)")] private Text percentLabel;
    [SerializeField, Tooltip("左側 A 鍵徽章 RectTransform")] private RectTransform keyA;
    [SerializeField, Tooltip("右側 D 鍵徽章 RectTransform")] private RectTransform keyD;
    [SerializeField, Tooltip("A 鍵背景圖")] private Image keyABg;
    [SerializeField, Tooltip("D 鍵背景圖")] private Image keyDBg;

    [SerializeField, Tooltip("A 鍵文字")] private Text keyAText;
    [SerializeField, Tooltip("D 鍵文字")] private Text keyDText;

    // 與暫停/設定面板 (SettingsPanel) 完全一致的 BA 藍白配色：待機冰白藍底深藍字、提示按壓轉亮天藍底白字！
    private static readonly Color KeyIdleBg = new Color(0.880f, 0.935f, 0.992f, 1.00f);
    private static readonly Color KeyActiveBg = new Color(0.290f, 0.616f, 0.961f, 1.00f);
    private static readonly Color KeyIdleText = new Color(0.137f, 0.243f, 0.396f, 1.00f);
    private static readonly Color KeyActiveText = new Color(1.000f, 1.000f, 1.000f, 1.00f);

    private float lastProgress;
    private float punchTimer;
    private RectTransform rootRect;

    private void Awake()
    {
        if (chicken == null) chicken = FindAnyObjectByType<PlayerChickenForm>();
        if (root != null)
        {
            rootRect = root.GetComponent<RectTransform>();
            root.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (chicken == null) return;

        chicken.OnChickenChanged += HandleChickenChanged;
        chicken.OnEscapeProgress += HandleProgress;
        HandleChickenChanged(chicken.IsChicken);
    }

    private void OnDisable()
    {
        if (chicken == null) return;

        chicken.OnChickenChanged -= HandleChickenChanged;
        chicken.OnEscapeProgress -= HandleProgress;
    }

    private void HandleChickenChanged(bool isChicken)
    {
        if (root != null) root.SetActive(isChicken);
        lastProgress = 0f;
        punchTimer = 0f;
        if (rootRect != null) rootRect.localScale = Vector3.one;
        HandleProgress(isChicken ? chicken.EscapeProgress : 0f);
    }

    private void HandleProgress(float progress)
    {
        if (fill != null) fill.fillAmount = progress;
        if (percentLabel != null) percentLabel.text = Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f) + "%";
        if (progress > lastProgress + 0.001f) punchTimer = 0.12f;
        lastProgress = progress;
    }

    private void Update()
    {
        if (root == null || !root.activeSelf) return;

        // A / D 鍵帽交替節奏彈跳＋BA 天藍亮起，一眼看懂「左右交替連打」！
        bool highlightA = Mathf.FloorToInt(Time.unscaledTime * 5.2f) % 2 == 0;
        float bob = 1f + 0.13f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5.2f * Mathf.PI));
        if (keyA != null) keyA.localScale = Vector3.one * (highlightA ? bob : 0.94f);
        if (keyD != null) keyD.localScale = Vector3.one * (!highlightA ? bob : 0.94f);
        if (keyABg != null) keyABg.color = highlightA ? KeyActiveBg : KeyIdleBg;
        if (keyDBg != null) keyDBg.color = !highlightA ? KeyActiveBg : KeyIdleBg;
        if (keyAText != null) keyAText.color = highlightA ? KeyActiveText : KeyIdleText;
        if (keyDText != null) keyDText.color = !highlightA ? KeyActiveText : KeyIdleText;

        // 每次按對鍵時面板輕微彈震反饋
        if (punchTimer > 0f && rootRect != null)
        {
            punchTimer = Mathf.Max(0f, punchTimer - Time.unscaledDeltaTime);
            float p = punchTimer / 0.12f;
            rootRect.localScale = Vector3.one * (1f + 0.045f * p);
        }
        else if (rootRect != null && rootRect.localScale != Vector3.one)
        {
            rootRect.localScale = Vector3.one;
        }
    }
}
