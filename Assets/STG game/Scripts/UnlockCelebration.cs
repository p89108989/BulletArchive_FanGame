using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 角色解鎖演出 (使用者 2026-12-11，參考 BA 的 REWARD 畫面，菱形換成六角形)：
// 壓黑 → UNLOCK 字樣 → 兩側白線伸出、小六角形浮現 → 頭像 → 六角框彈出 → 大六角形閃光 + 星光 →
// 留下橫向光帶與漂浮的六角形，下方「點擊任一處關閉」。用不受暫停影響的時間播放
public class UnlockCelebration : MonoBehaviour, IPointerClickHandler
{
    [Header("Content")]
    [SerializeField, Tooltip("整個演出 (播放時打開)")] private GameObject content;
    [SerializeField, Tooltip("壓黑的底 (全螢幕，也負責接住點擊)")] private Image dim;
    [SerializeField, Range(0f, 1f), Tooltip("壓黑程度")] private float dimAlpha = 0.9f;
    [SerializeField, Tooltip("UNLOCK 字樣")] private Text title;
    [SerializeField, Tooltip("字樣左右的白線 (pivot 在靠字的那端)")] private RectTransform[] lines = Array.Empty<RectTransform>();
    [SerializeField, Min(0f), Tooltip("白線伸出的長度")] private float lineLength = 300f;
    [SerializeField, Tooltip("角色頭像")] private Image portrait;
    [SerializeField, Tooltip("頭像外的六角框 (彈出後隨閃光淡出)")] private Image hexFrame;
    [SerializeField, Tooltip("閃光的大六角形")] private Image hexBurst;
    [SerializeField, Tooltip("左右兩側往外飛的六角形")] private Image[] sideHexes = Array.Empty<Image>();
    [SerializeField, Min(0f), Tooltip("兩側六角形從中心往外飛多遠")] private float sideHexTravel = 260f;
    [SerializeField, Tooltip("兩側六角形飛出的中心 (和頭像同高)")] private Vector2 sideHexCentre = new Vector2(0f, -40f);
    [SerializeField, Tooltip("閃光時的星光")] private Image[] sparkles = Array.Empty<Image>();
    [SerializeField, Tooltip("最後留下的橫向光帶")] private Image streak;
    [SerializeField, Tooltip("周圍漂浮的小六角形")] private Image[] floatingHexes = Array.Empty<Image>();
    [SerializeField, Tooltip("「點擊任一處關閉」")] private Text hint;

    [Header("Timing")]
    [SerializeField, Min(0.1f), Tooltip("播放速度倍率 (測試用)")] private float playbackSpeed = 1f;
    [SerializeField, Min(0.01f), Tooltip("關閉時淡出多久 (秒)")] private float closeDuration = 0.25f;

    [Header("Sound")]
    [SerializeField, Tooltip("演出開始的聲音")] private SoundEffect openSound = new SoundEffect();
    [SerializeField, Tooltip("六角形閃光的聲音")] private SoundEffect flashSound = new SoundEffect();

    // 各段的開始 / 結束時間 (秒)
    private const float DimEnd = 0.25f;
    private const float LineStart = 0.3f, LineEnd = 0.6f;
    private const float PortraitStart = 0.45f, PortraitEnd = 0.7f;
    private const float FrameStart = 0.7f, FrameEnd = 0.95f;
    private const float BurstStart = 0.95f, BurstEnd = 1.45f;
    private const float SettleStart = 1.3f, SettleEnd = 1.7f;

    private CanvasGroup group;
    private Vector2[] floatHome = Array.Empty<Vector2>();
    private float elapsed;
    private float closeElapsed;
    private bool closing;
    private bool flashed;

    public event Action OnClosed;
    public bool IsShowing => content != null && content.activeSelf;
    public bool IsReady => IsShowing && !closing && elapsed >= SettleEnd;

    private void Awake()
    {
        Setup();
    }

    private void Setup()
    {
        if (content == null || group != null) return;

        group = content.GetComponent<CanvasGroup>();
        if (group == null) group = content.AddComponent<CanvasGroup>();
        floatHome = new Vector2[floatingHexes.Length];
        for (int i = 0; i < floatingHexes.Length; i++)
        {
            if (floatingHexes[i] != null) floatHome[i] = floatingHexes[i].rectTransform.anchoredPosition;
        }
    }

    public void Play(Sprite portraitSprite)
    {
        if (content == null) return;

        Setup();
        if (portrait != null && portraitSprite != null) portrait.sprite = portraitSprite;
        elapsed = 0f;
        closeElapsed = 0f;
        closing = false;
        flashed = false;
        content.SetActive(true);
        group.alpha = 1f;
        Evaluate(0f);
        openSound.Play();
    }

    // 播完 (提示出現) 才能關
    public void RequestClose()
    {
        if (IsReady) closing = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        RequestClose();
    }

    private void Update()
    {
        if (!IsShowing) return;

        float dt = Time.unscaledDeltaTime * playbackSpeed;
        if (closing)
        {
            closeElapsed += dt;
            group.alpha = 1f - Mathf.Clamp01(closeElapsed / closeDuration);
            if (closeElapsed < closeDuration) return;

            content.SetActive(false);
            OnClosed?.Invoke();
            return;
        }

        elapsed += dt;
        if (!flashed && elapsed >= BurstStart)
        {
            flashed = true;
            flashSound.Play();
        }
        Evaluate(elapsed);
        if (IsReady && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) RequestClose();
    }

    private void Evaluate(float t)
    {
        SetAlpha(dim, dimAlpha * Ease(t, 0f, DimEnd));

        float titleIn = Ease(t, 0f, DimEnd);
        SetAlpha(title, titleIn);
        if (title != null) title.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, titleIn);

        float line = Ease(t, LineStart, LineEnd);
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i] != null) lines[i].sizeDelta = new Vector2(lineLength * line, lines[i].sizeDelta.y);
        }

        float portraitIn = Ease(t, PortraitStart, PortraitEnd);
        float burst = Ease(t, BurstStart, BurstEnd);
        SetAlpha(portrait, portraitIn);
        if (portrait != null) portrait.rectTransform.localScale = Vector3.one * (Mathf.Lerp(0.6f, 0.85f, portraitIn) + 0.15f * burst);

        float frame = Ease(t, FrameStart, FrameEnd);
        SetAlpha(hexFrame, frame * (1f - burst));
        if (hexFrame != null)
        {
            hexFrame.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, frame);
            hexFrame.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-30f, 0f, frame));
        }

        bool bursting = t >= BurstStart;
        SetAlpha(hexBurst, bursting ? 0.9f * (1f - burst) : 0f);
        if (hexBurst != null) hexBurst.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.8f, burst);

        for (int i = 0; i < sideHexes.Length; i++)
        {
            Image hex = sideHexes[i];
            if (hex == null) continue;

            float side = i % 2 == 0 ? -1f : 1f;
            SetAlpha(hex, frame * (1f - burst));
            hex.rectTransform.anchoredPosition = sideHexCentre + new Vector2(side * Mathf.Lerp(sideHexTravel * 0.45f, sideHexTravel, burst), 0f);
            hex.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.4f, burst);
        }

        for (int i = 0; i < sparkles.Length; i++)
        {
            if (sparkles[i] == null) continue;

            // 每顆星光錯開一點時間閃
            float twinkle = Mathf.Sin(Mathf.Clamp01((t - BurstStart - i * 0.05f) / 0.45f) * Mathf.PI);
            SetAlpha(sparkles[i], bursting ? twinkle : 0f);
            sparkles[i].rectTransform.localScale = Vector3.one * (0.4f + twinkle * 0.6f);
        }

        float settle = Ease(t, SettleStart, SettleEnd);
        SetAlpha(streak, 0.75f * Mathf.Max(settle, burst * 0.5f));
        SetAlpha(hint, settle);

        for (int i = 0; i < floatingHexes.Length; i++)
        {
            Image hex = floatingHexes[i];
            if (hex == null) continue;

            // 慢慢往上飄、忽明忽暗
            float phase = t * 0.8f + i * 1.7f;
            SetAlpha(hex, line * (0.25f + 0.2f * Mathf.Sin(phase * 2f)));
            hex.rectTransform.anchoredPosition = floatHome[i] + new Vector2(Mathf.Sin(phase) * 6f, Mathf.Repeat(t * 12f + i * 9f, 40f) - 20f);
        }
    }

    private static float Ease(float t, float start, float end)
    {
        float k = Mathf.Clamp01((t - start) / (end - start));
        return 1f - (1f - k) * (1f - k);
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null) return;

        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
