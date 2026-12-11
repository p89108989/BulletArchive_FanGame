using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 教學模式建置結果 (TutorialBuilder)：戰鬥場景的 TutorialDirector 與教學 UI、標題畫面教學按鈕的接線
public class TutorialBuildTests
{
    private const string BattleScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string TitleScenePath = "Assets/STG game/Scenes/Title.unity";

    private static T FindInScene<T>(string path, out Scene scene, out bool wasOpen) where T : Component
    {
        scene = EditorSceneManager.GetSceneByPath(path);
        wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    [Test]
    public void BattleScene_HasATutorialDirector_WiredToTheUiAndSpawns()
    {
        TutorialDirector director = FindInScene<TutorialDirector>(BattleScenePath, out Scene scene, out bool wasOpen);
        try
        {
            Assert.IsNotNull(director);
            SerializedObject so = new SerializedObject(director);
            foreach (string field in new[] { "gameSelection", "flow", "player", "objectives", "dialogue", "spotlight", "openingCamera", "viewCamera",
                                             "turretPrefab", "trooperPrefab", "chickenPrefab", "energyBoxPrefab", "bulletPrefab" })
            {
                Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);
            }

            SerializedProperty disabled = so.FindProperty("disabledObjects");
            bool hasEnemy = false;
            for (int i = 0; i < disabled.arraySize; i++)
            {
                Object target = disabled.GetArrayElementAtIndex(i).objectReferenceValue;
                hasEnemy |= target != null && target.name == "Enemy";
            }
            Assert.IsTrue(hasEnemy, "the turrets are switched off");

            SerializedProperty behaviours = so.FindProperty("disabledBehaviours");
            bool hasPhase = false;
            for (int i = 0; i < behaviours.arraySize; i++) hasPhase |= behaviours.GetArrayElementAtIndex(i).objectReferenceValue is CombatPhaseController;
            Assert.IsTrue(hasPhase, "no boss countdown");
            Assert.Greater(so.FindProperty("uiStops").arraySize, 3, "the UI tour visits the HUD areas");

            // 使用者 2026-12-11：教學 BGM = Theme_03、點對話有 UI 點擊音、學園名稱用中文、衝刺冷卻在右下技能卡
            AudioClip music = new SerializedObject((Object)so.FindProperty("flow").objectReferenceValue).FindProperty("tutorialMusic").objectReferenceValue as AudioClip;
            Assert.IsNotNull(music);
            Assert.AreEqual("Theme_03", music.name);
            Object dialogue = so.FindProperty("dialogue").objectReferenceValue;
            Assert.IsNotNull(new SerializedObject(dialogue).FindProperty("clickSound").objectReferenceValue);
            StringAssert.Contains("千年科學學園", so.FindProperty("openingLines").GetArrayElementAtIndex(0).stringValue);
            // 雞的屬性盾跟盾兵一樣要異色攻擊才破 (使用者 2026-12-11)
            SerializedProperty specialLines = so.FindProperty("specialLesson").FindPropertyRelative("lines");
            StringAssert.Contains("不同顏色", specialLines.GetArrayElementAtIndex(2).stringValue);
            StringAssert.DoesNotContain("同顏色的攻擊才打得破", specialLines.GetArrayElementAtIndex(2).stringValue);
            SerializedProperty stops = so.FindProperty("uiStops");
            for (int i = 0; i < stops.arraySize; i++)
            {
                SerializedProperty stop = stops.GetArrayElementAtIndex(i);
                string target = stop.FindPropertyRelative("target").objectReferenceValue.name;
                string line = stop.FindPropertyRelative("line").stringValue;
                if (target == "PlayerStatus") StringAssert.DoesNotContain("衝刺", line);
                if (target == "SkillCards") StringAssert.Contains("衝刺", line);
            }

            Canvas canvas = director.GetComponentInChildren<Canvas>(true);
            Assert.IsNotNull(canvas, "the tutorial UI has its own canvas");
            Assert.Greater(canvas.sortingOrder, 10, "drawn over the battle HUD so the spotlight can darken it");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void TitleScene_TutorialButton_KnowsTheSelectionAndScene()
    {
        TitleScreen title = FindInScene<TitleScreen>(TitleScenePath, out Scene scene, out bool wasOpen);
        try
        {
            Assert.IsNotNull(title);
            SerializedObject so = new SerializedObject(title);
            Assert.IsNotNull(so.FindProperty("gameSelection").objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("tutorialButton").objectReferenceValue);
            Assert.AreEqual("mian game", so.FindProperty("tutorialSceneName").stringValue);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
