using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

// 暫停選單的按鈕：繼續 (關閉選單)、重新開始 (重新載入戰鬥場景)、返回選擇角色、
// 撤退 (先跳確認視窗，確定後交給 BattleFlow：單一 Boss 戰 = 落敗、無盡模式 = 勝利)、設定 (音量)。
// 換場景前先恢復時間，否則下一個場景會從 timeScale = 0 開始
public class PauseMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("負責暫停 / 恢復時間與選單顯示")] private PauseController pauseController;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button restartButton;
    [FormerlySerializedAs("lobbyButton")]
    [SerializeField, Tooltip("返回選擇角色")] private Button characterSelectButton;
    [SerializeField, Tooltip("撤退：結束這場戰鬥並結算")] private Button retreatButton;
    [SerializeField, Tooltip("打開設定面板")] private Button settingsButton;
    [SerializeField, Tooltip("撤退時判定勝敗；留空時自動抓場景中的")] private BattleFlow battleFlow;
    [SerializeField, Tooltip("設定面板 (蓋在暫停選單上，關掉回到暫停選單)，可留空")] private SettingsPanel settingsPanel;

    [Header("Retreat Confirm")]
    [SerializeField, Tooltip("撤退的二次確認視窗 (放在暫停選單裡)，留空則按撤退直接結算")] private GameObject retreatConfirm;
    [SerializeField, Tooltip("確認視窗的「撤退」")] private Button confirmRetreatButton;
    [SerializeField, Tooltip("確認視窗的「取消」")] private Button cancelRetreatButton;
    [SerializeField, Tooltip("確認視窗的說明文字 (依模式顯示撤退的結果)，可留空")] private Text retreatMessage;
    [SerializeField, TextArea, Tooltip("單一 Boss 戰的說明")] private string defeatMessage = "撤退後這場戰鬥將判定為落敗。\n確定要撤退嗎？";
    [SerializeField, TextArea, Tooltip("無盡模式的說明")] private string endlessMessage = "撤退後將以目前的成績結算。\n確定要撤退嗎？";

    [Header("Scenes")]
    [SerializeField, Tooltip("換場景的轉場，可留空 (留空直接換場景)")] private SceneTransition sceneTransition;
    [SerializeField, Tooltip("重新開始載入的場景 (戰鬥場景)；留空則只發出事件")] private string restartSceneName = "mian game";
    [FormerlySerializedAs("lobbySceneName")]
    [SerializeField, Tooltip("返回選擇角色載入的場景；留空則只發出事件")] private string characterSelectSceneName = "CharacterSelect";

    public event Action OnRestartRequested;
    public event Action OnCharacterSelectRequested;
    public event Action OnRetreatRequested;

    private Action hideConfirm;

    private void Awake()
    {
        if (battleFlow == null) battleFlow = FindFirstObjectByType<BattleFlow>();
        hideConfirm = HideRetreatConfirm;
        HideRetreatConfirm();
    }

    private void OnEnable()
    {
        if (continueButton != null) continueButton.onClick.AddListener(Continue);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (characterSelectButton != null) characterSelectButton.onClick.AddListener(BackToCharacterSelect);
        if (retreatButton != null) retreatButton.onClick.AddListener(AskRetreat);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (confirmRetreatButton != null) confirmRetreatButton.onClick.AddListener(Retreat);
        if (cancelRetreatButton != null) cancelRetreatButton.onClick.AddListener(HideRetreatConfirm);
        if (pauseController != null) pauseController.OnPauseChanged += hideConfirm;
    }

    private void OnDisable()
    {
        if (continueButton != null) continueButton.onClick.RemoveListener(Continue);
        if (restartButton != null) restartButton.onClick.RemoveListener(Restart);
        if (characterSelectButton != null) characterSelectButton.onClick.RemoveListener(BackToCharacterSelect);
        if (retreatButton != null) retreatButton.onClick.RemoveListener(AskRetreat);
        if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        if (confirmRetreatButton != null) confirmRetreatButton.onClick.RemoveListener(Retreat);
        if (cancelRetreatButton != null) cancelRetreatButton.onClick.RemoveListener(HideRetreatConfirm);
        if (pauseController != null) pauseController.OnPauseChanged -= hideConfirm;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) HandleEscape();
    }

    // Esc 鍵：設定或撤退確認開啟時先關掉子視窗，否則切換暫停選單
    public void HandleEscape()
    {
        if (SceneTransition.IsBusy) return;
        if (settingsPanel != null && settingsPanel.IsOpen)
        {
            settingsPanel.Close();
            return;
        }
        if (retreatConfirm != null && retreatConfirm.activeSelf)
        {
            HideRetreatConfirm();
            return;
        }
        if (pauseController != null) pauseController.TogglePause();
    }

    public void Continue()
    {
        if (settingsPanel != null) settingsPanel.Close();
        if (pauseController != null) pauseController.Resume();
    }

    // 重新開始走淡藍白稜鏡轉場；若有轉場，維持暫停直到舊場景卸載 (PauseController.OnDisable 還原 timeScale)，
    // 避免轉場蓋上期間戰鬥繼續進行讓玩家被打到
    public void Restart()
    {
        if (sceneTransition != null && SceneTransition.IsBusy) return;

        bool viaTransition = sceneTransition != null && !string.IsNullOrEmpty(restartSceneName);
        if (viaTransition) CloseSubPanels();
        else Continue();
        OnRestartRequested?.Invoke();
        Load(restartSceneName, true);
    }

    public void BackToCharacterSelect()
    {
        if (sceneTransition != null && SceneTransition.IsBusy) return;

        bool viaTransition = sceneTransition != null && !string.IsNullOrEmpty(characterSelectSceneName);
        if (viaTransition) CloseSubPanels();
        else Continue();
        OnCharacterSelectRequested?.Invoke();
        Load(characterSelectSceneName, false);
    }

    private void CloseSubPanels()
    {
        if (settingsPanel != null) settingsPanel.Close();
        HideRetreatConfirm();
    }

    // 撤退前先問一次 (誤按就結束整場太可惜)；說明依模式不同
    public void AskRetreat()
    {
        if (retreatConfirm == null)
        {
            Retreat();
            return;
        }

        if (retreatMessage != null) retreatMessage.text = battleFlow != null && battleFlow.IsEndless ? endlessMessage : defeatMessage;
        retreatConfirm.SetActive(true);
    }

    public void HideRetreatConfirm()
    {
        if (retreatConfirm != null) retreatConfirm.SetActive(false);
    }

    // 確定撤退：先關選單恢復時間，BattleFlow 結算時會再把時間停住 (否則恢復時會蓋掉結算的暫停)
    public void Retreat()
    {
        HideRetreatConfirm();
        Continue();
        OnRetreatRequested?.Invoke();
        if (battleFlow != null) battleFlow.Retreat();
    }

    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.Open();
    }

    private void Load(string sceneName, bool fromBlack)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        if (sceneTransition != null) sceneTransition.LoadScene(sceneName, fromBlack);
        else SceneManager.LoadScene(sceneName);
    }
}
