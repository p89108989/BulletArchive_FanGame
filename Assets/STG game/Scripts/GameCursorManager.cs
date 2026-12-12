using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 全域遊戲滑鼠游標管理器：
/// - 標題畫面（Title）、角色選擇（CharacterSelect）、暫停選單、結算／死亡或任何 Time.timeScale == 0 介面：
///   顯示蔚藍檔案動畫風格的藍色雙色箭頭游標。
/// - 戰鬥進行中（mian game 且玩家存活、未暫停）：
///   自動切換為戰術準心游標，並即時隨玩家目前的護盾極性顏色（藍／黃；護盾失效時為白銀中性）變色；
///   當玩家衝刺（Dash）進入冷卻時，游標同步變暗，並隨冷卻進度平滑回復至完全明亮。
/// </summary>
public class GameCursorManager : MonoBehaviour
{
    public enum CursorKind
    {
        None,
        MenuArrow,
        CrosshairBlue,
        CrosshairYellow,
        CrosshairNeutral
    }

    private const string ResourceFolder = "Cursors/";
    private const int CooldownStepCount = 12; // 0 = 剛衝刺最暗，12 = 冷卻完畢全亮
    private const float ReferenceCursorSize = 64f;
    private static readonly Vector2 ArrowPivot = new Vector2(5f / 64f, 1f - 5f / 64f);
    private static readonly Vector2 CrosshairPivot = new Vector2(0.5f, 0.5f);

    public static GameCursorManager Instance { get; private set; }

    private Texture2D menuArrowTex;
    private Texture2D crosshairBlueTex;
    private Texture2D crosshairYellowTex;
    private Texture2D crosshairNeutralTex;

    // 預先快取各極性準心的冷卻變暗→回復幀，執行期零 GC 配置
    private Texture2D[] blueCooldownFrames;
    private Texture2D[] yellowCooldownFrames;
    private Texture2D[] neutralCooldownFrames;

    // 使用最頂層 Overlay UI RawImage 繪製自訂游標（取代 Cursor.SetCursor Hardware HCURSOR 快取，
    // 徹底根治 Windows 系統 HCURSOR 快取在大量動態 Texture2D 間雜湊碰撞造成「藍變黃／黃倒退」的問題）
    private Canvas cursorCanvas;
    private RectTransform cursorRect;
    private RawImage cursorImage;
    private bool appFocused = true;

    private PlayerPolarity trackedPolarity;
    private PlayerHealth trackedHealth;
    private PlayerMovement trackedMovement;
    private PauseController trackedPause;

    public CursorKind CurrentKind { get; private set; } = CursorKind.None;
    public int CurrentCooldownStep { get; private set; } = CooldownStepCount;
    public float CurrentDashRecovery { get; private set; } = 1f;
    public Texture CurrentDisplayedTexture => cursorImage != null ? cursorImage.texture : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("GameCursorManager");
        DontDestroyOnLoad(go);
        go.AddComponent<GameCursorManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        LoadCursorTextures();
        BuildCursorOverlay();
    }

    private void OnDestroy()
    {
        Cursor.visible = true;
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        DestroyFrameCache(blueCooldownFrames);
        DestroyFrameCache(yellowCooldownFrames);
        DestroyFrameCache(neutralCooldownFrames);
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        BindSceneComponents();
        RefreshCursor(force: true);
        SyncCursorOverlayTransform();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnbindSceneComponents();
        Cursor.visible = true;
        if (cursorImage != null) cursorImage.enabled = false;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        appFocused = hasFocus;
        SyncCursorOverlayTransform();
    }

    private void Update()
    {
        // 若戰鬥場景玩家物件延後啟用或重新生成，自動補綁定
        if (trackedPolarity == null && IsCombatScene(SceneManager.GetActiveScene().name))
            BindSceneComponents();
        else if (trackedMovement == null && trackedPolarity != null)
            trackedMovement = trackedPolarity.GetComponent<PlayerMovement>();

        RefreshCursor(force: false);
        SyncCursorOverlayTransform();
    }

    private void LateUpdate()
    {
        SyncCursorOverlayTransform();
    }

    private void BuildCursorOverlay()
    {
        GameObject canvasObj = new GameObject("CursorCanvas", typeof(RectTransform));
        canvasObj.transform.SetParent(transform, false);
        cursorCanvas = canvasObj.AddComponent<Canvas>();
        cursorCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        cursorCanvas.sortingOrder = 32767;
        cursorCanvas.pixelPerfect = false;

        GameObject imgObj = new GameObject("CursorImage", typeof(RectTransform));
        imgObj.transform.SetParent(canvasObj.transform, false);
        cursorRect = (RectTransform)imgObj.transform;
        cursorRect.anchorMin = Vector2.zero;
        cursorRect.anchorMax = Vector2.zero;
        cursorRect.sizeDelta = new Vector2(ReferenceCursorSize, ReferenceCursorSize);
        cursorImage = imgObj.AddComponent<RawImage>();
        cursorImage.raycastTarget = false;
        cursorImage.color = Color.white;
        cursorImage.enabled = false;

        // 清除任何先前註冊的系統 HCURSOR，完全交由 Overlay RawImage 精準繪製
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    private void SyncCursorOverlayTransform()
    {
        if (cursorImage == null || cursorRect == null) return;

        Mouse mouse = Mouse.current;
        bool hasTex = cursorImage.texture != null;
        if (!appFocused || mouse == null || !hasTex)
        {
            cursorImage.enabled = false;
            Cursor.visible = true;
            return;
        }

        Vector2 pos = mouse.position.ReadValue();
        bool inside = pos.x >= 0f && pos.x <= Screen.width && pos.y >= 0f && pos.y <= Screen.height;
        cursorImage.enabled = inside;
        Cursor.visible = !inside;
        if (!inside) return;

        float size = Mathf.Clamp(Screen.height * (ReferenceCursorSize / 1080f), 40f, 76f);
        cursorRect.sizeDelta = new Vector2(size, size);
        cursorRect.anchoredPosition = pos;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindSceneComponents();
        RefreshCursor(force: true);
    }

    private void LoadCursorTextures()
    {
        menuArrowTex = Resources.Load<Texture2D>(ResourceFolder + "Cursor_MenuArrow");
        crosshairBlueTex = Resources.Load<Texture2D>(ResourceFolder + "Cursor_Crosshair_Blue");
        crosshairYellowTex = Resources.Load<Texture2D>(ResourceFolder + "Cursor_Crosshair_Yellow");
        crosshairNeutralTex = Resources.Load<Texture2D>(ResourceFolder + "Cursor_Crosshair_Neutral");

        blueCooldownFrames = BuildCooldownFrames(crosshairBlueTex);
        yellowCooldownFrames = BuildCooldownFrames(crosshairYellowTex);
        neutralCooldownFrames = BuildCooldownFrames(crosshairNeutralTex);
    }

    private void BindSceneComponents()
    {
        UnbindSceneComponents();

        trackedPolarity = FindFirstObjectByType<PlayerPolarity>();
        trackedHealth = trackedPolarity != null
            ? trackedPolarity.GetComponent<PlayerHealth>()
            : FindFirstObjectByType<PlayerHealth>();
        trackedMovement = trackedPolarity != null
            ? trackedPolarity.GetComponent<PlayerMovement>()
            : FindFirstObjectByType<PlayerMovement>();
        trackedPause = FindFirstObjectByType<PauseController>();

        if (trackedPolarity != null)
        {
            trackedPolarity.OnPolarityChanged += HandlePolarityChanged;
            trackedPolarity.OnShieldSuppressionChanged += HandleSuppressionChanged;
        }
        if (trackedPause != null)
        {
            trackedPause.OnPauseChanged += HandlePauseChanged;
        }
    }

    private void UnbindSceneComponents()
    {
        if (trackedPolarity != null)
        {
            trackedPolarity.OnPolarityChanged -= HandlePolarityChanged;
            trackedPolarity.OnShieldSuppressionChanged -= HandleSuppressionChanged;
            trackedPolarity = null;
        }
        if (trackedPause != null)
        {
            trackedPause.OnPauseChanged -= HandlePauseChanged;
            trackedPause = null;
        }
        trackedHealth = null;
        trackedMovement = null;
    }

    private void HandlePolarityChanged(BulletPolarity _) => RefreshCursor(force: false);
    private void HandleSuppressionChanged(bool _) => RefreshCursor(force: false);
    private void HandlePauseChanged() => RefreshCursor(force: false);

    /// <summary>計算目前畫面應顯示的游標類型（供測試與即時狀態切換共用）。</summary>
    public CursorKind EvaluateDesiredKind()
    {
        // 暫停、開場倒數、結算面板等 TimeScale == 0 狀態，一律使用藍色箭頭方便點擊 UI
        if (Time.timeScale <= 0f) return CursorKind.MenuArrow;
        if (trackedPause != null && trackedPause.IsPaused) return CursorKind.MenuArrow;

        // 非戰鬥場景（Title / CharacterSelect 等沒有啟用中的 PlayerPolarity）一律顯示藍色箭頭
        if (trackedPolarity == null || !trackedPolarity.isActiveAndEnabled) return CursorKind.MenuArrow;
        if (trackedHealth != null && trackedHealth.IsDead) return CursorKind.MenuArrow;

        if (trackedPolarity.IsShieldSuppressed) return CursorKind.CrosshairNeutral;
        return trackedPolarity.CurrentPolarity == BulletPolarity.Yellow
            ? CursorKind.CrosshairYellow
            : CursorKind.CrosshairBlue;
    }

    /// <summary>計算衝刺冷卻回復比例（0 = 剛衝刺最暗，1 = 冷卻完成完全明亮）。</summary>
    public float EvaluateDashRecovery()
    {
        if (trackedMovement == null || !trackedMovement.isActiveAndEnabled) return 1f;
        float cd = trackedMovement.DashCooldown;
        if (cd <= 0.001f) return 1f;
        float rem = trackedMovement.DashCooldownRemaining;
        if (rem <= 0.001f) return 1f;
        return Mathf.Clamp01(1f - rem / cd);
    }

    public void RefreshCursor(bool force)
    {
        CursorKind desired = EvaluateDesiredKind();
        float recovery = desired == CursorKind.MenuArrow ? 1f : EvaluateDashRecovery();
        int step = recovery >= 0.999f
            ? CooldownStepCount
            : Mathf.Clamp(Mathf.FloorToInt(recovery * CooldownStepCount), 0, CooldownStepCount - 1);

        CurrentDashRecovery = recovery;
        if (!force && desired == CurrentKind && step == CurrentCooldownStep) return;

        CurrentKind = desired;
        CurrentCooldownStep = step;

        Texture2D tex;
        Vector2 pivot;

        switch (desired)
        {
            case CursorKind.CrosshairBlue:
                tex = PickFrame(crosshairBlueTex, blueCooldownFrames, step);
                pivot = CrosshairPivot;
                break;
            case CursorKind.CrosshairYellow:
                tex = PickFrame(crosshairYellowTex, yellowCooldownFrames, step);
                pivot = CrosshairPivot;
                break;
            case CursorKind.CrosshairNeutral:
                tex = PickFrame(crosshairNeutralTex != null ? crosshairNeutralTex : crosshairBlueTex,
                                neutralCooldownFrames != null ? neutralCooldownFrames : blueCooldownFrames, step);
                pivot = CrosshairPivot;
                break;
            default:
                tex = menuArrowTex;
                pivot = ArrowPivot;
                break;
        }

        if (cursorImage != null && tex != null)
        {
            cursorImage.texture = tex;
            if (cursorRect != null) cursorRect.pivot = pivot;
        }
    }

    private static Texture2D PickFrame(Texture2D fullTex, Texture2D[] cache, int step)
    {
        if (step >= CooldownStepCount || cache == null || step < 0 || step >= cache.Length)
            return fullTex;
        return cache[step] != null ? cache[step] : fullTex;
    }

    /// <summary>
    /// 由清晰的原版準心貼圖生成 0..CooldownStepCount-1 段的冷卻變暗→回復漸層貼圖：
    /// 剛衝刺時整體準心立刻變暗降飽和（外框維持清楚不遺失位置），並隨冷卻進度順時針與整體同步亮回原色！
    /// </summary>
    public static Texture2D GenerateCooldownCursorFrame(Texture2D source, float recovery01)
    {
        if (source == null || !source.isReadable) return source;
        int w = source.width;
        int h = source.height;
        Color[] src = source.GetPixels();
        Color[] dst = new Color[src.Length];

        float t = Mathf.Clamp01(recovery01);
        // 整體亮度由 0.34 漸進回到 0.88（最後冷卻完成時直接切回 100% 全亮原圖）
        float globalBright = Mathf.Lerp(0.34f, 0.88f, t);
        float globalSat = Mathf.Lerp(0.22f, 0.84f, t);
        float glowFade = Mathf.Lerp(0.18f, 0.85f, t);

        float cx = (w - 1) * 0.5f;
        float cy = (h - 1) * 0.5f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int idx = y * w + x;
                Color c = src[idx];
                if (c.a <= 0.001f)
                {
                    dst[idx] = c;
                    continue;
                }

                // 順時針角度（12 點鐘方向為 0 → 順時針一圈為 1；Unity Texture y=0 在底部，故向上為 +dy）
                float dx = x - cx;
                float dy = y - cy;
                float clock01 = Mathf.Atan2(dx, dy) / (Mathf.PI * 2f);
                if (clock01 < 0f) clock01 += 1f;

                // 已回復的順時針扇區明顯更亮，未回復區域保持暗沉，一眼看出冷卻剩餘時間！
                float radialMask = SmoothStep(t + 0.04f, t - 0.04f, clock01);
                float bright = Mathf.Lerp(globalBright * 0.82f, Mathf.Lerp(0.76f, 0.98f, t), radialMask);
                float sat = Mathf.Lerp(globalSat * 0.72f, Mathf.Lerp(0.70f, 0.96f, t), radialMask);

                float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                float r = Mathf.Lerp(lum, c.r, sat) * bright;
                float g = Mathf.Lerp(lum, c.g, sat) * bright;
                float b = Mathf.Lerp(lum, c.b, sat) * bright;

                // 外圍微光暈隨冷卻變暗收起，本體實心線條與深色描邊維持 100% 清楚不消失
                float outAlpha = c.a < 0.45f ? c.a * Mathf.Lerp(glowFade, 1f, radialMask) : c.a;
                dst[idx] = new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), Mathf.Clamp01(outAlpha));
            }
        }

        Texture2D frame = new Texture2D(w, h, TextureFormat.RGBA32, false);
        frame.filterMode = FilterMode.Bilinear;
        frame.wrapMode = TextureWrapMode.Clamp;
        frame.SetPixels(dst);
        frame.Apply(false, false);
        return frame;
    }

    private static Texture2D[] BuildCooldownFrames(Texture2D source)
    {
        if (source == null || !source.isReadable) return null;
        Texture2D[] frames = new Texture2D[CooldownStepCount];
        for (int i = 0; i < CooldownStepCount; i++)
        {
            frames[i] = GenerateCooldownCursorFrame(source, i / (float)CooldownStepCount);
        }
        return frames;
    }

    private static void DestroyFrameCache(Texture2D[] cache)
    {
        if (cache == null) return;
        for (int i = 0; i < cache.Length; i++)
        {
            if (cache[i] != null) Destroy(cache[i]);
        }
    }

    private static float SmoothStep(float a, float b, float x)
    {
        float u = Mathf.Clamp01((x - a) / (b - a));
        return u * u * (3f - 2f * u);
    }

    private static bool IsCombatScene(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName)
            && !sceneName.Equals("Title", System.StringComparison.OrdinalIgnoreCase)
            && !sceneName.Equals("CharacterSelect", System.StringComparison.OrdinalIgnoreCase);
    }
}
