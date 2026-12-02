using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 戰鬥場景裡「HUD 以外的物件」和 HUD 之間的連結：HUD 每次重建都會換成新的實例，這些連結必須跟著接到新的 HUD，
// 否則暫停選單一開場就顯示、按繼續沒反應，左上角也不會顯示 Boss 名稱
public class BattleSceneHudWiringTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }

        return null;
    }

    private static Object Field(Object target, string name) => new SerializedObject(target).FindProperty(name).objectReferenceValue;

    [Test]
    public void PauseMenu_StageLabel_CutIn_AndTimer_AreWiredToTheHud()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            PauseController controller = FindInScene<PauseController>(scene);
            PauseMenu menu = FindInScene<PauseMenu>(scene);
            BattleFlow flow = FindInScene<BattleFlow>(scene);
            PlayerDroneStrike strike = FindInScene<PlayerDroneStrike>(scene);
            Assert.IsNotNull(controller, "HUD PauseController");
            Assert.IsNotNull(menu, "PauseMenu");
            Assert.IsNotNull(flow, "BattleFlow");

            Assert.IsNotNull(Field(controller, "menu"), "PauseController.menu (the pause panel)");
            Assert.AreSame(controller, Field(menu, "pauseController"), "PauseMenu.pauseController");
            Text stage = Field(flow, "stageLabel") as Text;
            Assert.IsNotNull(stage, "BattleFlow.stageLabel");
            Assert.AreSame(controller.transform.root, stage.transform.root, "stage label lives in the current HUD");
            if (strike != null) Assert.IsNotNull(Field(strike, "cutIn"), "PlayerDroneStrike.cutIn");

            // 計時器要接上階段控制才會倒數到 Boss 戰 (沒接就只會往上數)
            BattleTimerUI timer = FindInScene<BattleTimerUI>(scene);
            Assert.IsNotNull(timer, "HUD BattleTimerUI");
            Assert.AreSame(FindInScene<CombatPhaseController>(scene), Field(timer, "phaseController"), "BattleTimerUI.phaseController");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
