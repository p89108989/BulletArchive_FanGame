using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 使用者 2026-12-11：設定面板 (三種音量) + 標題設定鍵 + 選角左上齒輪選單 + 暫停選單 (返回選擇角色 / 撤退 / 設定)
public class SettingsMenuBuildTests
{
    private const string TitleScenePath = "Assets/STG game/Scenes/Title.unity";
    private const string SelectScenePath = "Assets/STG game/Scenes/CharacterSelect.unity";
    private const string BattleScenePath = "Assets/STG game/Scenes/mian game.unity";

    private static Object Field(Object target, string name) => new SerializedObject(target).FindProperty(name).objectReferenceValue;

    private static void InScene(string path, System.Action<Scene> check)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            check(scene);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static T Find<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }

        return null;
    }

    // 三條拉桿、關閉鍵都接好；面板一開始是關的
    private static void AssertPanelWired(SettingsPanel panel)
    {
        Assert.IsNotNull(panel, "settings panel");
        foreach (string field in new[] { "panel", "musicSlider", "voiceSlider", "sfxSlider", "closeButton" })
        {
            Assert.IsNotNull(Field(panel, field), "SettingsPanel." + field);
        }

        Assert.IsFalse(((GameObject)Field(panel, "panel")).activeSelf, "closed at start");
        Slider music = (Slider)Field(panel, "musicSlider");
        Assert.AreEqual(0f, music.minValue);
        Assert.AreEqual(1f, music.maxValue);
    }

    [Test]
    public void TitleScene_HasASettingsButton()
    {
        InScene(TitleScenePath, scene =>
        {
            TitleScreen screen = Find<TitleScreen>(scene);
            Button button = (Button)Field(screen, "settingsButton");
            Assert.IsNotNull(button, "settings button");
            SettingsPanel panel = (SettingsPanel)Field(screen, "settingsPanel");
            AssertPanelWired(panel);
            // 設定面板要蓋在標題選單上面
            Assert.GreaterOrEqual(panel.GetComponentInParent<Canvas>().sortingOrder, button.GetComponentInParent<Canvas>().sortingOrder);
        });
    }

    [Test]
    public void SelectScene_GearAtTheTopLeft_OpensLobbyAndSettings()
    {
        InScene(SelectScenePath, scene =>
        {
            CharacterSelectMenu menu = Find<CharacterSelectMenu>(scene);
            Assert.IsNotNull(menu, "gear menu");
            Button gear = (Button)Field(menu, "gearButton");
            Assert.IsNotNull(gear);
            RectTransform gearRect = (RectTransform)gear.transform;
            Assert.AreEqual(new Vector2(0f, 1f), gearRect.anchorMin, "top-left");
            foreach (string field in new[] { "dropdown", "closeArea", "lobbyButton", "settingsButton" })
            {
                Assert.IsNotNull(Field(menu, field), "CharacterSelectMenu." + field);
            }

            Assert.IsFalse(((GameObject)Field(menu, "dropdown")).activeSelf);
            Assert.AreEqual("Title", new SerializedObject(menu).FindProperty("lobbySceneName").stringValue);
            AssertPanelWired((SettingsPanel)Field(menu, "settingsPanel"));
        });
    }

    [Test]
    public void BattleScene_PauseMenu_HasCharacterSelect_Retreat_AndSettings()
    {
        InScene(BattleScenePath, scene =>
        {
            PauseMenu menu = Find<PauseMenu>(scene);
            Assert.IsNotNull(menu);
            foreach (string field in new[] { "continueButton", "restartButton", "characterSelectButton", "retreatButton", "settingsButton" })
            {
                Assert.IsNotNull(Field(menu, field), "PauseMenu." + field);
            }

            Assert.AreEqual("CharacterSelect", new SerializedObject(menu).FindProperty("characterSelectSceneName").stringValue);
            Assert.AreSame(Find<BattleFlow>(scene), Field(menu, "battleFlow"), "retreat goes through BattleFlow");
            Text label = ((Button)Field(menu, "characterSelectButton")).transform.Find("Label").GetComponent<Text>();
            Assert.AreEqual("返回選擇角色", label.text);
            SettingsPanel settings = (SettingsPanel)Field(menu, "settingsPanel");
            AssertPanelWired(settings);
            GameObject pausePanel = (GameObject)Field(Find<PauseController>(scene), "menu");
            Assert.IsTrue(settings.transform.IsChildOf(pausePanel.transform), "closing the pause menu hides the settings too");

            // 撤退二次確認：放在暫停選單裡，一開始關著
            GameObject confirm = (GameObject)Field(menu, "retreatConfirm");
            Assert.IsNotNull(confirm, "retreat confirm dialog");
            Assert.IsFalse(confirm.activeSelf);
            Assert.IsTrue(confirm.transform.IsChildOf(pausePanel.transform));
            foreach (string field in new[] { "confirmRetreatButton", "cancelRetreatButton", "retreatMessage" })
            {
                Assert.IsNotNull(Field(menu, field), "PauseMenu." + field);
            }
        });
    }
}
