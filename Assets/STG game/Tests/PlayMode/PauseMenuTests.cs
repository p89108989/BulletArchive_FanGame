using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 暫停選單：按暫停鍵顯示選單並停住時間；繼續 = 關掉選單恢復；重新開始 / 返回選擇角色 = 恢復時間後換場景；
// 撤退 = 交給 BattleFlow 判定勝敗；設定 = 打開音量設定 (使用者 2026-12-11)。
// 遊戲已經被別的東西停住 (開場 START、結算) 時不能暫停
public class PauseMenuTests
{
    private readonly List<Object> spawned = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        foreach (Object o in spawned)
        {
            if (o != null) Object.Destroy(o);
        }

        spawned.Clear();
    }

    private Button NewButton(string name, Transform parent)
    {
        Button button = new GameObject(name, typeof(RectTransform)).AddComponent<Image>().gameObject.AddComponent<Button>();
        button.transform.SetParent(parent, false);
        return button;
    }

    private PauseMenu CreateMenu(out PauseController controller, out GameObject panel, out Button continueButton, out Button restartButton, out Button lobbyButton)
    {
        return CreateMenu(out controller, out panel, out continueButton, out restartButton, out lobbyButton, out _, out _, null, null);
    }

    // 撤退確認視窗 (最近一次 CreateMenu 建的)
    private GameObject confirm;
    private Button confirmYes;
    private Button confirmNo;
    private Text confirmMessage;

    private PauseMenu CreateMenu(out PauseController controller, out GameObject panel, out Button continueButton, out Button restartButton, out Button lobbyButton,
        out Button retreatButton, out Button settingsButton, BattleFlow flow, SettingsPanel settings)
    {
        GameObject root = new GameObject("Pause", typeof(RectTransform));
        spawned.Add(root);
        root.SetActive(false);
        panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform, false);
        continueButton = NewButton("Continue", panel.transform);
        restartButton = NewButton("Restart", panel.transform);
        lobbyButton = NewButton("CharacterSelect", panel.transform);
        retreatButton = NewButton("Retreat", panel.transform);
        settingsButton = NewButton("Settings", panel.transform);
        confirm = new GameObject("RetreatConfirm", typeof(RectTransform));
        confirm.transform.SetParent(panel.transform, false);
        confirmYes = NewButton("Yes", confirm.transform);
        confirmNo = NewButton("No", confirm.transform);
        confirmMessage = new GameObject("Message", typeof(RectTransform)).AddComponent<Text>();
        confirmMessage.transform.SetParent(confirm.transform, false);

        controller = root.AddComponent<PauseController>();
        TestUtil.SetField(controller, "menu", panel);
        PauseMenu menu = root.AddComponent<PauseMenu>();
        TestUtil.SetField(menu, "pauseController", controller);
        TestUtil.SetField(menu, "continueButton", continueButton);
        TestUtil.SetField(menu, "restartButton", restartButton);
        TestUtil.SetField(menu, "characterSelectButton", lobbyButton);
        TestUtil.SetField(menu, "retreatButton", retreatButton);
        TestUtil.SetField(menu, "settingsButton", settingsButton);
        TestUtil.SetField(menu, "battleFlow", flow);
        TestUtil.SetField(menu, "settingsPanel", settings);
        TestUtil.SetField(menu, "retreatConfirm", confirm);
        TestUtil.SetField(menu, "confirmRetreatButton", confirmYes);
        TestUtil.SetField(menu, "cancelRetreatButton", confirmNo);
        TestUtil.SetField(menu, "retreatMessage", confirmMessage);
        TestUtil.SetField(menu, "restartSceneName", "");
        TestUtil.SetField(menu, "characterSelectSceneName", "");
        root.SetActive(true);
        return menu;
    }

    [UnityTest]
    public IEnumerator Pause_ShowsTheMenu_ContinueHidesIt()
    {
        CreateMenu(out PauseController controller, out GameObject panel, out Button continueButton, out _, out _);
        yield return null;
        Assert.IsFalse(panel.activeSelf, "hidden while playing");

        controller.TogglePause();
        Assert.IsTrue(panel.activeSelf);
        Assert.AreEqual(0f, Time.timeScale);

        continueButton.onClick.Invoke();
        Assert.IsFalse(panel.activeSelf);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator Restart_And_Lobby_UnpauseAndRequestTheirScene()
    {
        PauseMenu menu = CreateMenu(out PauseController controller, out _, out _, out Button restartButton, out Button lobbyButton);
        int restarts = 0;
        int lobbies = 0;
        menu.OnRestartRequested += () => restarts++;
        menu.OnCharacterSelectRequested += () => lobbies++;
        yield return null;

        controller.TogglePause();
        restartButton.onClick.Invoke();
        Assert.AreEqual(1, restarts);
        Assert.AreEqual(1f, Time.timeScale, "time runs again for the next scene");

        controller.TogglePause();
        lobbyButton.onClick.Invoke();
        Assert.AreEqual(1, lobbies);
        Assert.IsFalse(controller.IsPaused);
    }

    private BattleFlow CreateFlow(bool endless)
    {
        GameObject flowObject = new GameObject("Flow");
        spawned.Add(flowObject);
        BattleFlow flow = TestUtil.CreateBattleFlowWithResults(flowObject, null, out _, out _);
        GameSelection selection = ScriptableObject.CreateInstance<GameSelection>();
        spawned.Add(selection);
        selection.Select("CH0331", new BossProfile[0], endless);
        flowObject.SetActive(false);
        TestUtil.SetField(flow, "gameSelection", selection);
        flowObject.SetActive(true);
        return flow;
    }

    // 撤退 (使用者 2026-12-11 加二次確認)：先跳確認視窗，戰鬥還沒結束、遊戲仍暫停
    [UnityTest]
    public IEnumerator Retreat_AsksFirst_CancelKeepsThePausedMenu()
    {
        BattleFlow flow = CreateFlow(false);
        int defeats = 0;
        flow.OnDefeated += () => defeats++;
        CreateMenu(out PauseController controller, out GameObject panel, out _, out _, out _, out Button retreat, out _, flow, null);
        yield return null;
        Assert.IsFalse(confirm.activeSelf, "no dialog at first");
        yield return null;

        controller.TogglePause();
        retreat.onClick.Invoke();
        Assert.IsTrue(confirm.activeSelf, "asks first");
        Assert.AreEqual(0, defeats);
        Assert.IsTrue(controller.IsPaused);
        StringAssert.Contains("落敗", confirmMessage.text, "tells what happens in a single boss fight");

        confirmNo.onClick.Invoke();
        Assert.IsFalse(confirm.activeSelf);
        Assert.IsTrue(panel.activeSelf, "back to the pause menu");
        Assert.IsTrue(controller.IsPaused);
        Assert.AreEqual(0, defeats);
    }

    // 確認後：關掉選單恢復時間，再讓 BattleFlow 判定 (單一 Boss 戰 = 落敗，時間又停住顯示結算)
    [UnityTest]
    public IEnumerator Retreat_Confirmed_ClosesTheMenu_AndEndsTheBattle()
    {
        BattleFlow flow = CreateFlow(false);
        int defeats = 0;
        flow.OnDefeated += () => defeats++;
        CreateMenu(out PauseController controller, out GameObject panel, out _, out _, out _, out Button retreat, out _, flow, null);
        yield return null;
        yield return null;

        controller.TogglePause();
        retreat.onClick.Invoke();
        confirmYes.onClick.Invoke();

        Assert.IsFalse(panel.activeSelf);
        Assert.IsFalse(confirm.activeSelf);
        Assert.IsFalse(controller.IsPaused);
        Assert.AreEqual(1, defeats);
        Assert.AreEqual(0f, Time.timeScale, "the result screen keeps the game stopped");
    }

    // 無盡模式的提示：以目前成績結算 (勝利)
    [UnityTest]
    public IEnumerator Retreat_InEndless_SaysItCountsAsAVictory()
    {
        BattleFlow flow = CreateFlow(true);
        CreateMenu(out PauseController controller, out _, out _, out _, out _, out Button retreat, out _, flow, null);
        yield return null;
        yield return null;

        controller.TogglePause();
        retreat.onClick.Invoke();

        StringAssert.Contains("結算", confirmMessage.text);
        StringAssert.DoesNotContain("落敗", confirmMessage.text);
    }

    // 確認視窗開著時按暫停鍵直接恢復：下次打開暫停選單不會還停在確認視窗
    [UnityTest]
    public IEnumerator ClosingThePauseMenu_DropsTheRetreatDialog()
    {
        CreateMenu(out PauseController controller, out _, out _, out _, out _, out Button retreat, out _, CreateFlow(false), null);
        yield return null;
        yield return null;

        controller.TogglePause();
        retreat.onClick.Invoke();
        controller.TogglePause();
        controller.TogglePause();

        Assert.IsFalse(confirm.activeSelf);
    }

    // 設定：在暫停中打開音量設定，選單留著 (關掉設定回到暫停選單)
    [UnityTest]
    public IEnumerator Settings_OpensOnTopOfThePausedMenu()
    {
        SettingsPanel settings = SettingsPanelTests.CreatePanel(spawned, out GameObject body, out _, out _);
        CreateMenu(out PauseController controller, out GameObject panel, out _, out _, out _, out _, out Button settingsButton, null, settings);
        yield return null;

        controller.TogglePause();
        settingsButton.onClick.Invoke();

        Assert.IsTrue(body.activeSelf);
        Assert.IsTrue(panel.activeSelf);
        Assert.IsTrue(controller.IsPaused);
    }

    // 開場 START 或結算面板已經把時間停住時，按暫停鍵不做事 (不然恢復時會跟它們搶時間)
    [UnityTest]
    public IEnumerator Pause_IsIgnored_WhenSomethingElseStoppedTime()
    {
        CreateMenu(out PauseController controller, out GameObject panel, out _, out _, out _);
        yield return null;
        Time.timeScale = 0f;

        controller.TogglePause();

        Assert.IsFalse(controller.IsPaused);
        Assert.IsFalse(panel.activeSelf);
    }

    // Esc 鍵：遊戲中開啟暫停；若有開設定或撤退確認先關閉子視窗，再按一次恢復遊戲
    [UnityTest]
    public IEnumerator Escape_TogglesPause_AndClosesSubPanelsFirst()
    {
        SettingsPanel settings = SettingsPanelTests.CreatePanel(spawned, out GameObject settingsBody, out _, out _);
        PauseMenu menu = CreateMenu(out PauseController controller, out GameObject panel, out _, out _, out _, out Button retreat, out Button settingsButton, CreateFlow(false), settings);
        yield return null;
        yield return null;

        menu.HandleEscape();
        Assert.IsTrue(controller.IsPaused);
        Assert.IsTrue(panel.activeSelf);

        settingsButton.onClick.Invoke();
        Assert.IsTrue(settingsBody.activeSelf);
        menu.HandleEscape();
        Assert.IsFalse(settingsBody.activeSelf, "Esc closes settings first");
        Assert.IsTrue(controller.IsPaused, "still paused after closing settings");

        retreat.onClick.Invoke();
        Assert.IsTrue(confirm.activeSelf);
        menu.HandleEscape();
        Assert.IsFalse(confirm.activeSelf, "Esc closes retreat confirm first");
        Assert.IsTrue(controller.IsPaused);

        menu.HandleEscape();
        Assert.IsFalse(controller.IsPaused, "Esc resumes the game");
        Assert.IsFalse(panel.activeSelf);
    }

    // 透過轉場返回選角時，轉場蓋上期間必須維持暫停 (timeScale = 0)，不可讓戰鬥繼續跑被敵人打到；
    // 直到舊場景物件停用卸載 (PauseController.OnDisable) 才自動還原 timeScale = 1
    [UnityTest]
    public IEnumerator BackToCharacterSelect_WithTransition_KeepsGamePausedDuringTransition()
    {
        PauseMenu menu = CreateMenu(out PauseController controller, out _, out _, out _, out Button lobbyButton);
        GameObject transitionObj = new GameObject("Transition", typeof(RectTransform));
        spawned.Add(transitionObj);
        SceneTransition transition = transitionObj.AddComponent<SceneTransition>();
        TestUtil.SetField(transition, "coverDuration", 10f);
        TestUtil.SetField(menu, "sceneTransition", transition);
        TestUtil.SetField(menu, "characterSelectSceneName", "CharacterSelect");
        yield return null;

        controller.TogglePause();
        Assert.AreEqual(0f, Time.timeScale);

        lobbyButton.onClick.Invoke();
        yield return null;

        Assert.IsTrue(controller.IsPaused, "game stays paused while transition covers the screen");
        Assert.AreEqual(0f, Time.timeScale, "battle must not run during scene transition");

        // 模擬舊場景卸載時 PauseController 停用 → 自動恢復 timeScale = 1
        controller.gameObject.SetActive(false);
        Assert.AreEqual(1f, Time.timeScale, "timeScale restored when old scene unloads");
        Object.Destroy(transitionObj);
    }
}
