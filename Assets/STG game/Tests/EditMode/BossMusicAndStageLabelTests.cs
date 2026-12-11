using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 使用者 2026-12-11：HoverCraft 的 BGM 要是 Theme_121 (重建 Boss 時選角場景的 BGM 曾經全部被清掉)；
// 無盡模式也要有 HoverCraft；左上關卡名太長 (Wakamo HoverCraft) 時要縮小或換行，不能超出底條
public class BossMusicAndStageLabelTests
{
    private const string SelectScenePath = "Assets/STG game/Scenes/CharacterSelect.unity";
    private const string BattleScenePath = "Assets/STG game/Scenes/mian game.unity";

    [Test]
    public void BossOptions_CarryTheirBattleMusic()
    {
        CharacterSelectScreen.BossOption[] options = CharacterSelectBuilder.CreateBossOptions();
        foreach (CharacterSelectScreen.BossOption option in options)
        {
            Assert.IsNotNull(option.battleMusic, option.label);
        }
        Assert.AreEqual("Theme_121", System.Array.Find(options, o => o.label == "HoverCraft").battleMusic.name);
    }

    [Test]
    public void SelectScene_EveryStageHasMusic_HoverCraftIsTheme121_AndEndlessIncludesHoverCraft()
    {
        Scene scene = SceneManager.GetSceneByPath(SelectScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(SelectScenePath, OpenSceneMode.Additive);
        try
        {
            CharacterSelectScreen screen = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (screen == null) screen = root.GetComponentInChildren<CharacterSelectScreen>(true);
            }
            Assert.IsNotNull(screen);
            SerializedProperty options = new SerializedObject(screen).FindProperty("bossOptions");
            bool endlessHasHoverCraft = false;
            for (int i = 0; i < options.arraySize; i++)
            {
                SerializedProperty option = options.GetArrayElementAtIndex(i);
                string label = option.FindPropertyRelative("label").stringValue;
                Object music = option.FindPropertyRelative("battleMusic").objectReferenceValue;
                Assert.IsNotNull(music, label);
                if (label == "HoverCraft") Assert.AreEqual("Theme_121", music.name);
                if (!option.FindPropertyRelative("loop").boolValue) continue;
                SerializedProperty bosses = option.FindPropertyRelative("bosses");
                for (int j = 0; j < bosses.arraySize; j++)
                {
                    Object boss = bosses.GetArrayElementAtIndex(j).objectReferenceValue;
                    if (boss != null && boss.name == "Boss_HoverCraft") endlessHasHoverCraft = true;
                }
            }
            Assert.IsTrue(endlessHasHoverCraft, "endless mode includes HoverCraft");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void StageLabel_ShrinksOrWrapsToStayInsideItsBar()
    {
        Scene scene = SceneManager.GetSceneByPath(BattleScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Additive);
        try
        {
            BattleFlow flow = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (flow == null) flow = root.GetComponentInChildren<BattleFlow>(true);
            }
            Assert.IsNotNull(flow);
            Text label = (Text)new SerializedObject(flow).FindProperty("stageLabel").objectReferenceValue;
            Assert.IsNotNull(label);
            Assert.IsTrue(label.resizeTextForBestFit, "shrinks when too long");
            Assert.Less(label.resizeTextMinSize, label.resizeTextMaxSize);
            Assert.AreEqual(HorizontalWrapMode.Wrap, label.horizontalOverflow, "wraps instead of running past the bar");
            Assert.AreEqual(VerticalWrapMode.Truncate, label.verticalOverflow);
            Assert.Less(label.rectTransform.offsetMax.x, 0f, "keeps a margin on the right");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
