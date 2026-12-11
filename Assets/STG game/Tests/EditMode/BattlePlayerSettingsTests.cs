using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 戰鬥場景玩家的設定 (使用者 2026-12-11：傷害提高和無敵減半二選一，保留無敵減半)
public class BattlePlayerSettingsTests
{
    private const string BattleScene = "Assets/STG game/Scenes/mian game.unity";
    private const string SelectScene = "Assets/STG game/Scenes/CharacterSelect.unity";

    // 使用者 2026-12-11：受傷後的無敵時間 1 秒 → 0.5 秒
    [Test]
    public void BattlePlayer_InvincibilityIsHalfASecond()
    {
        WithScene(BattleScene, scene =>
        {
            PlayerHealth health = Find<PlayerHealth>(scene);
            Assert.IsNotNull(health);
            Assert.AreEqual(0.5f, health.InvincibilityDuration, 0.0001f);
        });
    }

    // 使用者 2026-12-11：藍黃能量自動回復改成 20 秒一格 (一格 = 10%)
    [Test]
    public void BattlePlayer_EnergyRegensOneBarEveryTwentySeconds()
    {
        WithScene(BattleScene, scene =>
        {
            PlayerEnergy energy = Find<PlayerEnergy>(scene);
            Assert.IsNotNull(energy);
            float perSecond = new SerializedObject(energy).FindProperty("passiveRegen").floatValue;
            Assert.AreEqual(10f, perSecond * 20f, 0.0001f);
        });
    }

    // 使用者 2026-12-11：無盡模式改名 Endless Nightmare (選角分頁 + 戰鬥左上關卡名)
    [Test]
    public void EndlessMode_IsNamedEndlessNightmare()
    {
        WithScene(BattleScene, scene =>
        {
            BattleFlow flow = Find<BattleFlow>(scene);
            Assert.IsNotNull(flow);
            Assert.AreEqual("Endless Nightmare", new SerializedObject(flow).FindProperty("endlessStageName").stringValue);
        });
        WithScene(SelectScene, scene =>
        {
            CharacterSelectScreen screen = Find<CharacterSelectScreen>(scene);
            Assert.IsNotNull(screen);
            SerializedProperty options = new SerializedObject(screen).FindProperty("bossOptions");
            bool found = false;
            for (int i = 0; i < options.arraySize; i++)
            {
                SerializedProperty option = options.GetArrayElementAtIndex(i);
                if (!option.FindPropertyRelative("loop").boolValue) continue;
                Assert.AreEqual("Endless Nightmare", option.FindPropertyRelative("label").stringValue);
                found = true;
            }
            Assert.IsTrue(found, "select scene has an endless option");
        });
    }

    private static T Find<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    private static void WithScene(string scenePath, System.Action<UnityEngine.SceneManagement.Scene> check)
    {
        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            check(scene);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
