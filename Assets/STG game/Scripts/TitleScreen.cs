using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 開始畫面的按鈕：start 進入選角場景、教學 (還沒做，按鈕先停用)、離開遊戲
public class TitleScreen : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField, Tooltip("開始：載入下一個場景")] private Button startButton;
    [SerializeField, Tooltip("教學：用 Rio 直接進戰鬥場景跑教學流程")] private Button tutorialButton;
    [SerializeField, Tooltip("離開遊戲")] private Button quitButton;
    [SerializeField, Tooltip("設定：打開音量設定面板")] private Button settingsButton;
    [SerializeField, Tooltip("設定面板，可留空")] private SettingsPanel settingsPanel;

    [Header("Flow")]
    [SerializeField, Tooltip("按 start 後載入的場景 (要在 Build Settings 裡)；留空則只發出事件")] private string nextSceneName = "CharacterSelect";
    [SerializeField, Tooltip("按離開遊戲時真的關閉程式 (編輯器中為停止 Play)；測試時關掉")] private bool quitApplication = true;
    [SerializeField, Tooltip("換場景用的稜鏡轉場，可留空 (留空直接換場景)")] private SceneTransition sceneTransition;

    [Header("Tutorial")]
    [SerializeField, Tooltip("寫入教學模式的選擇 (跟選角場景共用的那份)")] private GameSelection gameSelection;
    [SerializeField, Tooltip("教學用的角色 (使用者 2026-12-11：固定 Rio)")] private string tutorialCharacterId = "CH0331";
    [SerializeField, Tooltip("教學的戰鬥場景；留空則只發出事件")] private string tutorialSceneName = "mian game";

    public event Action OnStartRequested;
    public event Action OnTutorialRequested;
    public event Action OnQuitRequested;

    private void OnEnable()
    {
        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (tutorialButton != null) tutorialButton.onClick.AddListener(StartTutorial);
    }

    private void OnDisable()
    {
        if (startButton != null) startButton.onClick.RemoveListener(StartGame);
        if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        if (tutorialButton != null) tutorialButton.onClick.RemoveListener(StartTutorial);
    }

    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.Open();
    }

    public void StartGame()
    {
        if (sceneTransition != null && SceneTransition.IsBusy) return;

        OnStartRequested?.Invoke();
        if (string.IsNullOrEmpty(nextSceneName)) return;

        if (sceneTransition != null) sceneTransition.LoadScene(nextSceneName, true);
        else SceneManager.LoadScene(nextSceneName);
    }

    // 教學：寫入「Rio + 教學模式」後直接進戰鬥場景 (不經過選角)
    public void StartTutorial()
    {
        if (sceneTransition != null && SceneTransition.IsBusy) return;

        if (gameSelection != null) gameSelection.SelectTutorial(tutorialCharacterId);
        OnTutorialRequested?.Invoke();
        if (string.IsNullOrEmpty(tutorialSceneName)) return;

        if (sceneTransition != null) sceneTransition.LoadScene(tutorialSceneName, true);
        else SceneManager.LoadScene(tutorialSceneName);
    }

    public void QuitGame()
    {
        OnQuitRequested?.Invoke();
        if (!quitApplication) return;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
