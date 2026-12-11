using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// 展示模式快捷鍵 (ShowcaseShortcutBuilder)：戰鬥場景的 CombatPhase 物件上要有 ShowcaseShortcut，按鍵預設 6
public class ShowcaseBuildTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    [Test]
    public void BattleScene_HasShowcaseShortcut_OnDigit6()
    {
        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            CombatPhaseController phase = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (phase == null) phase = root.GetComponentInChildren<CombatPhaseController>(true);
            }
            Assert.IsNotNull(phase);

            ShowcaseShortcut shortcut = phase.GetComponent<ShowcaseShortcut>();
            Assert.IsNotNull(shortcut);
            var so = new UnityEditor.SerializedObject(shortcut);
            Assert.AreEqual("Digit6", so.FindProperty("toggleKey").enumNames[so.FindProperty("toggleKey").enumValueIndex]);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
