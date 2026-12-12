using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 選角畫面左上角的齒輪：點開下拉選單 (返回大廳 / 設定)，再點齒輪或點選單以外的地方收起來
public class CharacterSelectMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("左上角齒輪按鈕")] private Button gearButton;
    [SerializeField, Tooltip("下拉選單 (開關這個物件)")] private GameObject dropdown;
    [SerializeField, Tooltip("選單底下鋪滿畫面的透明按鈕：點選單以外的地方就收起來")] private Button closeArea;
    [SerializeField, Tooltip("返回大廳 (標題畫面)")] private Button lobbyButton;
    [SerializeField, Tooltip("打開設定面板")] private Button settingsButton;
    [SerializeField, Tooltip("設定面板，可留空")] private SettingsPanel settingsPanel;

    [Header("Scenes")]
    [SerializeField, Tooltip("換場景的轉場，可留空 (留空直接換場景)")] private SceneTransition sceneTransition;
    [SerializeField, Tooltip("返回大廳載入的場景；留空則只發出事件")] private string lobbySceneName = "Title";

    public bool IsOpen => dropdown != null && dropdown.activeSelf;

    public event Action OnLobbyRequested;

    private void Awake()
    {
        if (dropdown != null) dropdown.SetActive(false);
    }

    private void OnEnable()
    {
        if (gearButton != null) gearButton.onClick.AddListener(Toggle);
        if (closeArea != null) closeArea.onClick.AddListener(Close);
        if (lobbyButton != null) lobbyButton.onClick.AddListener(BackToLobby);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
    }

    private void OnDisable()
    {
        if (gearButton != null) gearButton.onClick.RemoveListener(Toggle);
        if (closeArea != null) closeArea.onClick.RemoveListener(Close);
        if (lobbyButton != null) lobbyButton.onClick.RemoveListener(BackToLobby);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) HandleEscape();
    }

    // Esc 鍵：設定面板開啟時先關設定，否則開關左上角齒輪選單
    public void HandleEscape()
    {
        if (SceneTransition.IsBusy) return;
        if (settingsPanel != null && settingsPanel.IsOpen)
        {
            settingsPanel.Close();
            return;
        }

        Toggle();
    }

    public void Toggle()
    {
        if (dropdown != null) dropdown.SetActive(!dropdown.activeSelf);
    }

    public void Close()
    {
        if (dropdown != null) dropdown.SetActive(false);
    }

    public void BackToLobby()
    {
        if (sceneTransition != null && SceneTransition.IsBusy) return;

        Close();
        OnLobbyRequested?.Invoke();
        if (string.IsNullOrEmpty(lobbySceneName)) return;

        if (sceneTransition != null) sceneTransition.LoadScene(lobbySceneName, false);
        else SceneManager.LoadScene(lobbySceneName);
    }

    public void OpenSettings()
    {
        Close();
        if (settingsPanel != null) settingsPanel.Open();
    }
}
