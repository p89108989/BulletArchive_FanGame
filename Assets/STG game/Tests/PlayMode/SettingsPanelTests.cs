using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 設定面板 (使用者 2026-12-11)：三條音量拉桿 (BGM / 語音 / 特效音)，標題、選角齒輪選單、暫停選單都能打開
public class SettingsPanelTests
{
    private readonly List<Object> spawned = new List<Object>();
    private float music;
    private float voice;
    private float sfx;
    private bool hadFullScreenPref;
    private int savedFullScreenPref;

    [SetUp]
    public void SetUp()
    {
        music = AudioVolumeSettings.Get(AudioCategory.Music);
        voice = AudioVolumeSettings.Get(AudioCategory.Voice);
        sfx = AudioVolumeSettings.Get(AudioCategory.Sfx);
        hadFullScreenPref = PlayerPrefs.HasKey(DisplayModeSettings.PrefKey);
        savedFullScreenPref = PlayerPrefs.GetInt(DisplayModeSettings.PrefKey, 1);
    }

    [TearDown]
    public void TearDown()
    {
        AudioVolumeSettings.Set(AudioCategory.Music, music);
        AudioVolumeSettings.Set(AudioCategory.Voice, voice);
        AudioVolumeSettings.Set(AudioCategory.Sfx, sfx);
        DisplayModeSettings.ResolutionApplier = Screen.SetResolution;
        if (hadFullScreenPref) PlayerPrefs.SetInt(DisplayModeSettings.PrefKey, savedFullScreenPref);
        else PlayerPrefs.DeleteKey(DisplayModeSettings.PrefKey);
        DisplayModeSettings.SetFullScreen(savedFullScreenPref != 0);
        if (!hadFullScreenPref) PlayerPrefs.DeleteKey(DisplayModeSettings.PrefKey);
        Time.timeScale = 1f;
        foreach (Object o in spawned)
        {
            if (o != null) Object.Destroy(o);
        }

        spawned.Clear();
    }

    internal static Button NewButton(string name, Transform parent)
    {
        Button button = new GameObject(name, typeof(RectTransform)).AddComponent<Image>().gameObject.AddComponent<Button>();
        button.transform.SetParent(parent, false);
        return button;
    }

    private static Slider NewSlider(string name, Transform parent)
    {
        Slider slider = new GameObject(name, typeof(RectTransform)).AddComponent<Slider>();
        slider.transform.SetParent(parent, false);
        return slider;
    }

    // 面板本體一開始是關的
    internal static SettingsPanel CreatePanel(List<Object> track, out GameObject body, out Slider[] sliders, out Button close)
    {
        GameObject root = new GameObject("Settings", typeof(RectTransform));
        track.Add(root);
        root.SetActive(false);
        body = new GameObject("Body", typeof(RectTransform));
        body.transform.SetParent(root.transform, false);
        sliders = new[] { NewSlider("Music", body.transform), NewSlider("Voice", body.transform), NewSlider("Sfx", body.transform) };
        close = NewButton("Close", body.transform);
        SettingsPanel panel = root.AddComponent<SettingsPanel>();
        TestUtil.SetField(panel, "panel", body);
        TestUtil.SetField(panel, "musicSlider", sliders[0]);
        TestUtil.SetField(panel, "voiceSlider", sliders[1]);
        TestUtil.SetField(panel, "sfxSlider", sliders[2]);
        TestUtil.SetField(panel, "closeButton", close);
        root.SetActive(true);
        return panel;
    }

    [UnityTest]
    public IEnumerator Open_ShowsTheCurrentVolumes_SlidersChangeThem_CloseHides()
    {
        AudioVolumeSettings.Set(AudioCategory.Music, 0.2f);
        AudioVolumeSettings.Set(AudioCategory.Voice, 0.4f);
        AudioVolumeSettings.Set(AudioCategory.Sfx, 0.6f);
        SettingsPanel panel = CreatePanel(spawned, out GameObject body, out Slider[] sliders, out Button close);
        int closed = 0;
        panel.OnClosed += () => closed++;
        yield return null;
        Assert.IsFalse(body.activeSelf, "hidden until opened");

        panel.Open();
        Assert.IsTrue(body.activeSelf);
        Assert.IsTrue(panel.IsOpen);
        Assert.AreEqual(0.2f, sliders[0].value, 0.001f);
        Assert.AreEqual(0.4f, sliders[1].value, 0.001f);
        Assert.AreEqual(0.6f, sliders[2].value, 0.001f);

        sliders[0].value = 0.9f;
        sliders[1].value = 0.1f;
        sliders[2].value = 0f;
        Assert.AreEqual(0.9f, AudioVolumeSettings.Get(AudioCategory.Music), 0.001f);
        Assert.AreEqual(0.1f, AudioVolumeSettings.Get(AudioCategory.Voice), 0.001f);
        Assert.AreEqual(0f, AudioVolumeSettings.Get(AudioCategory.Sfx), 0.001f);

        close.onClick.Invoke();
        Assert.IsFalse(body.activeSelf);
        Assert.AreEqual(1, closed);
    }

    // 暫停中 (timeScale = 0) 也要能調
    [UnityTest]
    public IEnumerator WorksWhileTheGameIsPaused()
    {
        SettingsPanel panel = CreatePanel(spawned, out GameObject body, out Slider[] sliders, out _);
        yield return null;
        Time.timeScale = 0f;

        panel.Open();
        sliders[2].value = 0.35f;

        Assert.IsTrue(body.activeSelf);
        Assert.AreEqual(0.35f, AudioVolumeSettings.Get(AudioCategory.Sfx), 0.001f);
    }

    // 暫停選單裡的設定面板放在選單底下：按暫停鍵直接恢復遊戲時選單被關掉，設定也要跟著收起來，
    // 下次打開暫停選單不會還開著
    [UnityTest]
    public IEnumerator HidingItsParent_ClosesThePanel()
    {
        SettingsPanel panel = CreatePanel(spawned, out GameObject body, out _, out _);
        yield return null;
        panel.Open();

        panel.gameObject.SetActive(false);
        panel.gameObject.SetActive(true);

        Assert.IsFalse(body.activeSelf);
    }

    [UnityTest]
    public IEnumerator TitleSettingsButton_OpensThePanel()
    {
        SettingsPanel panel = CreatePanel(spawned, out GameObject body, out _, out _);
        GameObject title = new GameObject("Title", typeof(RectTransform));
        spawned.Add(title);
        title.SetActive(false);
        Button settings = NewButton("Settings", title.transform);
        TitleScreen screen = title.AddComponent<TitleScreen>();
        TestUtil.SetField(screen, "settingsButton", settings);
        TestUtil.SetField(screen, "settingsPanel", panel);
        TestUtil.SetField(screen, "quitApplication", false);
        title.SetActive(true);
        yield return null;

        settings.onClick.Invoke();

        Assert.IsTrue(body.activeSelf);
    }

    [Test]
    public void DisplayMode_WindowedSizes_AlwaysUseFixed16By9Ratio()
    {
        Vector2Int on1080p = DisplayModeSettings.ComputeWindowedSize(1920, 1080);
        Assert.AreEqual(new Vector2Int(1280, 720), on1080p);

        Vector2Int on1440p = DisplayModeSettings.ComputeWindowedSize(2560, 1440);
        Assert.AreEqual(new Vector2Int(1920, 1080), on1440p);

        Vector2Int onLaptop = DisplayModeSettings.ComputeWindowedSize(1366, 768);
        Assert.AreEqual(new Vector2Int(960, 540), onLaptop);

        foreach (Vector2Int size in new[] { on1080p, on1440p, onLaptop })
        {
            Assert.AreEqual(size.y * 16, size.x * 9, "windowed mode stays locked to 16:9");
        }
    }

    [UnityTest]
    public IEnumerator DisplayModeButtons_ToggleFullScreenAndWindowed_ApplyingFixed16By9()
    {
        int appliedW = 0;
        int appliedH = 0;
        FullScreenMode appliedMode = FullScreenMode.ExclusiveFullScreen;
        int applyCount = 0;
        DisplayModeSettings.ResolutionApplier = (w, h, mode) =>
        {
            appliedW = w;
            appliedH = h;
            appliedMode = mode;
            applyCount++;
        };
        DisplayModeSettings.SetFullScreen(true);
        applyCount = 0;

        SettingsPanel panel = CreatePanel(spawned, out GameObject body, out _, out _);
        Button fsButton = NewButton("FullScreen", body.transform);
        Button winButton = NewButton("Windowed", body.transform);
        Image fsBg = fsButton.GetComponent<Image>();
        Image winBg = winButton.GetComponent<Image>();
        Text fsLabel = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
        fsLabel.transform.SetParent(fsButton.transform, false);
        Text winLabel = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
        winLabel.transform.SetParent(winButton.transform, false);

        panel.gameObject.SetActive(false);
        TestUtil.SetField(panel, "fullScreenButton", fsButton);
        TestUtil.SetField(panel, "windowedButton", winButton);
        TestUtil.SetField(panel, "fullScreenBackground", fsBg);
        TestUtil.SetField(panel, "windowedBackground", winBg);
        TestUtil.SetField(panel, "fullScreenLabel", fsLabel);
        TestUtil.SetField(panel, "windowedLabel", winLabel);
        panel.gameObject.SetActive(true);
        yield return null;

        panel.Open();
        Assert.AreEqual(Color.white, fsLabel.color, "fullscreen selected on open");
        Assert.AreNotEqual(Color.white, winLabel.color, "windowed unselected on open");

        winButton.onClick.Invoke();
        Assert.IsFalse(DisplayModeSettings.IsFullScreen);
        Assert.AreEqual(1, applyCount);
        Assert.AreEqual(FullScreenMode.Windowed, appliedMode);
        Assert.AreEqual(appliedH * 16, appliedW * 9, "windowed resolution stays 16:9");
        Assert.AreEqual(Color.white, winLabel.color);
        Assert.AreNotEqual(Color.white, fsLabel.color);

        fsButton.onClick.Invoke();
        Assert.IsTrue(DisplayModeSettings.IsFullScreen);
        Assert.AreEqual(2, applyCount);
        Assert.AreEqual(FullScreenMode.FullScreenWindow, appliedMode);
        Assert.AreEqual(Color.white, fsLabel.color);
        Assert.AreNotEqual(Color.white, winLabel.color);
    }
}
