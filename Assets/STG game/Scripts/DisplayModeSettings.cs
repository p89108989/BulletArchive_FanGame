using System;
using UnityEngine;

// 顯示模式設定 (全螢幕 / 視窗模式，不提供比例調整，視窗模式鎖定固定 16:9 尺寸)。
// 存在 PlayerPrefs 跨次遊玩保留，建置版啟動時自動套用。
public static class DisplayModeSettings
{
    public const string PrefKey = "STG.Display.FullScreen";
    public const bool DefaultFullScreen = true;

    // 固定 16:9 視窗尺寸階梯 (由大到小挑選不超過螢幕 80% 的最大規格，確保標題列與工作列有餘裕)
    private static readonly Vector2Int[] WindowedSizes16x9 =
    {
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720),
        new Vector2Int(960, 540),
    };

    private static bool cached = DefaultFullScreen;
    private static bool loaded;

    public static event Action<bool> OnChanged;

    // 預設直接呼叫 Screen.SetResolution；PlayMode 測試可替換此委派驗證呼叫參數
    public static Action<int, int, FullScreenMode> ResolutionApplier = DefaultApplyResolution;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        cached = DefaultFullScreen;
        loaded = false;
        OnChanged = null;
        ResolutionApplier = DefaultApplyResolution;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyOnStartup()
    {
        if (Application.isEditor) return;
        ApplyCurrent();
    }

    public static bool IsFullScreen
    {
        get
        {
            if (!loaded)
            {
                cached = PlayerPrefs.GetInt(PrefKey, DefaultFullScreen ? 1 : 0) != 0;
                loaded = true;
            }

            return cached;
        }
    }

    public static void SetFullScreen(bool fullScreen)
    {
        cached = fullScreen;
        loaded = true;
        PlayerPrefs.SetInt(PrefKey, fullScreen ? 1 : 0);
        PlayerPrefs.Save();
        Apply(fullScreen);
        OnChanged?.Invoke(fullScreen);
    }

    public static void ApplyCurrent()
    {
        Apply(IsFullScreen);
    }

    public static Vector2Int ComputeWindowedSize(int monitorWidth, int monitorHeight)
    {
        if (monitorWidth <= 0 || monitorHeight <= 0) return new Vector2Int(1280, 720);

        int maxW = Mathf.FloorToInt(monitorWidth * 0.8f);
        int maxH = Mathf.FloorToInt(monitorHeight * 0.8f);
        for (int i = 0; i < WindowedSizes16x9.Length; i++)
        {
            Vector2Int size = WindowedSizes16x9[i];
            if (size.x <= maxW && size.y <= maxH) return size;
        }

        // 極小螢幕仍嚴格維持 16:9 比例
        int h = Mathf.Max(360, Mathf.Min(maxH, maxW * 9 / 16));
        int w = h * 16 / 9;
        return new Vector2Int(w, h);
    }

    private static void Apply(bool fullScreen)
    {
        int monitorW = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : 1920;
        int monitorH = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : 1080;

        if (fullScreen)
        {
            ResolutionApplier?.Invoke(monitorW, monitorH, FullScreenMode.FullScreenWindow);
        }
        else
        {
            Vector2Int size = ComputeWindowedSize(monitorW, monitorH);
            ResolutionApplier?.Invoke(size.x, size.y, FullScreenMode.Windowed);
        }
    }

    private static void DefaultApplyResolution(int width, int height, FullScreenMode mode)
    {
        Screen.SetResolution(width, height, mode);
    }
}
