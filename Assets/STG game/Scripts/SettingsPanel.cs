using System;
using UnityEngine;
using UnityEngine.UI;

// 設定面板：BGM / 語音 / 特效音三條音量拉桿與畫面模式 (全螢幕 / 視窗，固定 16:9 不提供比例調整)，
// 調整當下就生效並存檔 (AudioVolumeSettings / DisplayModeSettings)。
// 標題、選角齒輪選單、暫停選單共用同一個 Prefab；UI 事件不受 timeScale 影響，暫停中也能調
public class SettingsPanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("面板本體 (開關這個物件)，元件本身要放在一直啟用的物件上")] private GameObject panel;
    [SerializeField, Tooltip("BGM 音量 (0 ~ 1)")] private Slider musicSlider;
    [SerializeField, Tooltip("語音音量 (0 ~ 1)")] private Slider voiceSlider;
    [SerializeField, Tooltip("特效音音量 (0 ~ 1)")] private Slider sfxSlider;
    [SerializeField, Tooltip("關閉按鈕")] private Button closeButton;

    [Header("Display Mode")]
    [SerializeField, Tooltip("全螢幕按鈕，可留空")] private Button fullScreenButton;
    [SerializeField, Tooltip("視窗模式按鈕，可留空")] private Button windowedButton;
    [SerializeField, Tooltip("全螢幕按鈕底圖，可留空")] private Graphic fullScreenBackground;
    [SerializeField, Tooltip("視窗模式按鈕底圖，可留空")] private Graphic windowedBackground;
    [SerializeField, Tooltip("全螢幕按鈕文字，可留空")] private Text fullScreenLabel;
    [SerializeField, Tooltip("視窗模式按鈕文字，可留空")] private Text windowedLabel;

    [Header("Value Labels")]
    [SerializeField, Tooltip("BGM 百分比文字，可留空")] private Text musicValue;
    [SerializeField, Tooltip("語音百分比文字，可留空")] private Text voiceValue;
    [SerializeField, Tooltip("特效音百分比文字，可留空")] private Text sfxValue;

    private static readonly Color SelectedBg = new Color32(0x4A, 0x9D, 0xF5, 0xFF);
    private static readonly Color UnselectedBg = new Color32(0xD6, 0xE6, 0xF8, 0xFF);
    private static readonly Color SelectedText = Color.white;
    private static readonly Color UnselectedText = new Color32(0x23, 0x3E, 0x65, 0xFF);

    // 0 ~ 100 的百分比字串預先做好，拉動時不產生新字串
    private static readonly string[] Percent = BuildPercentLabels();

    private bool initialized;

    public bool IsOpen => panel != null && panel.activeSelf;

    public event Action OnClosed;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(SetMusic);
        if (voiceSlider != null) voiceSlider.onValueChanged.AddListener(SetVoice);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(SetSfx);
        if (fullScreenButton != null) fullScreenButton.onClick.AddListener(SelectFullScreen);
        if (windowedButton != null) windowedButton.onClick.AddListener(SelectWindowed);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(SetMusic);
        if (voiceSlider != null) voiceSlider.onValueChanged.RemoveListener(SetVoice);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(SetSfx);
        if (fullScreenButton != null) fullScreenButton.onClick.RemoveListener(SelectFullScreen);
        if (windowedButton != null) windowedButton.onClick.RemoveListener(SelectWindowed);
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        // 放在暫停選單底下時，選單被關掉 (按暫停鍵直接恢復) 設定也跟著收起來，下次打開不會還開著
        if (panel != null) panel.SetActive(false);
    }

    // 開場一律先關著 (編輯時開著看版面也不會帶進遊戲)
    private void Initialize()
    {
        if (initialized) return;

        initialized = true;
        if (panel != null) panel.SetActive(false);
    }

    public void Open()
    {
        Initialize();
        Sync(musicSlider, musicValue, AudioCategory.Music);
        Sync(voiceSlider, voiceValue, AudioCategory.Voice);
        Sync(sfxSlider, sfxValue, AudioCategory.Sfx);
        RefreshDisplayModeVisuals(DisplayModeSettings.IsFullScreen);
        if (panel != null) panel.SetActive(true);
    }

    public void Close()
    {
        if (!IsOpen) return;

        panel.SetActive(false);
        OnClosed?.Invoke();
    }

    private void SetMusic(float value) => Apply(AudioCategory.Music, value, musicValue);

    private void SetVoice(float value) => Apply(AudioCategory.Voice, value, voiceValue);

    private void SetSfx(float value) => Apply(AudioCategory.Sfx, value, sfxValue);

    private void SelectFullScreen() => SetDisplayMode(true);

    private void SelectWindowed() => SetDisplayMode(false);

    private void SetDisplayMode(bool fullScreen)
    {
        DisplayModeSettings.SetFullScreen(fullScreen);
        RefreshDisplayModeVisuals(fullScreen);
    }

    private void RefreshDisplayModeVisuals(bool isFullScreen)
    {
        ApplyModeStyle(fullScreenBackground, fullScreenLabel, isFullScreen);
        ApplyModeStyle(windowedBackground, windowedLabel, !isFullScreen);
    }

    private static void ApplyModeStyle(Graphic background, Text label, bool selected)
    {
        if (background != null) background.color = selected ? SelectedBg : UnselectedBg;
        if (label != null) label.color = selected ? SelectedText : UnselectedText;
    }

    private static void Apply(AudioCategory category, float value, Text label)
    {
        AudioVolumeSettings.Set(category, value);
        SetLabel(label, value);
    }

    // 打開時拉桿顯示目前設定 (不觸發 onValueChanged，避免開面板就重新存檔)
    private static void Sync(Slider slider, Text label, AudioCategory category)
    {
        float value = AudioVolumeSettings.Get(category);
        if (slider != null) slider.SetValueWithoutNotify(value);
        SetLabel(label, value);
    }

    private static void SetLabel(Text label, float value)
    {
        if (label != null) label.text = Percent[Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)];
    }

    private static string[] BuildPercentLabels()
    {
        string[] labels = new string[101];
        for (int i = 0; i < labels.Length; i++) labels[i] = i.ToString();
        return labels;
    }
}
