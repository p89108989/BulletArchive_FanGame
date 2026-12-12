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

    private static string LineContaining(SerializedProperty lines, string word)
    {
        for (int i = 0; i < lines.arraySize; i++)
        {
            string line = lines.GetArrayElementAtIndex(i).stringValue;
            if (line.Contains(word)) return line;
        }
        Assert.Fail("no line mentions " + word);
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
                                             "turretPrefab", "trooperPrefab", "chickenPrefab", "energyBoxPrefab", "bulletPrefab",
                                             "warningStrikePrefab", "healPackPrefab", "buffBoxPrefab", "chargePickupPrefab" })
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
            // 教學講者改名為 リオ；技能階段先於特殊敵人並說明 Q 亦屬超頻技能
            SerializedProperty skillLines = so.FindProperty("skillLesson").FindPropertyRelative("lines");
            StringAssert.Contains("超頻", LineContaining(skillLines, "Q"));
            StringAssert.Contains("消除", LineContaining(skillLines, "F"));

            // 特殊敵人階段一併講顏色 (藍 = 脈衝、黃 = 烈焰、綠 = 超頻、紅盾引導 Boss) 並刪除盾兵反彈偵測任務
            SerializedProperty specialLines = so.FindProperty("specialLesson").FindPropertyRelative("lines");
            SerializedProperty specialObjectives = so.FindProperty("specialLesson").FindPropertyRelative("objectives");
            Assert.AreEqual(3, specialObjectives.arraySize);
            for (int i = 0; i < specialObjectives.arraySize; i++)
                StringAssert.DoesNotContain("反彈", specialObjectives.GetArrayElementAtIndex(i).stringValue);
            StringAssert.Contains("脈衝", LineContaining(specialLines, "脈衝"));
            StringAssert.Contains("烈焰", LineContaining(specialLines, "烈焰"));
            StringAssert.Contains("超頻", LineContaining(specialLines, "超頻"));
            Assert.IsNotNull(LineContaining(specialLines, "紅色"));
            // 警示圈 (紅/藍/黃 3 次)、掉落道具 (醫療包、能量箱、手槍、拉麵、軍靴、Q 補充 共 6 個)、技能階段 (F / Q)
            Assert.AreEqual(3, so.FindProperty("warningLesson").FindPropertyRelative("objectives").arraySize);
            Assert.AreEqual(6, so.FindProperty("itemLesson").FindPropertyRelative("objectives").arraySize);
            Assert.AreEqual(2, so.FindProperty("skillLesson").FindPropertyRelative("objectives").arraySize);

            // 確認對話框講者為 リオ，且對話框維持固定字體自動換行 (不縮字)
            Transform speakerT = director.transform.Find("TutorialCanvas/Dialogue/Panel/Bubble/Label_Speaker");
            Assert.IsNotNull(speakerT);
            Assert.AreEqual("リオ", speakerT.GetComponent<UnityEngine.UI.Text>().text);
            Transform lineT = director.transform.Find("TutorialCanvas/Dialogue/Panel/Bubble/Label_Line");
            Assert.IsNotNull(lineT);
            UnityEngine.UI.Text lineText = lineT.GetComponent<UnityEngine.UI.Text>();
            Assert.IsFalse(lineText.resizeTextForBestFit, "dialogue should wrap rather than shrink font size");
            Assert.AreEqual(HorizontalWrapMode.Wrap, lineText.horizontalOverflow);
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
