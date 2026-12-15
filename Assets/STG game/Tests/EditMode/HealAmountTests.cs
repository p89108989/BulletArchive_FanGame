using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 回血量 (使用者 2026-12-07 指定)：補血包回 3；三個角色的 Q 都回 5
public class HealAmountTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string HealPackPath = "Assets/STG game/GameAssets/prefab/HealPack/HealPack.prefab";

    [Test]
    public void HealPack_Heals3()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealPackPath);
        HealPack pack = prefab.GetComponentInChildren<HealPack>(true);
        Assert.AreEqual(3, new SerializedObject(pack).FindProperty("healAmount").intValue);
    }

    [Test]
    public void EveryCharactersQ_Heals5()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            Assert.AreEqual(5, HealAmount<PlayerDroneStrike>(scene), "Rio");
            Assert.AreEqual(5, HealAmount<PlayerArmorForm>(scene), "Toki");
            Assert.AreEqual(5, HealAmount<PlayerFullBurst>(scene), "Arisu");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static int HealAmount<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return new SerializedObject(found).FindProperty("healAmount").intValue;
        }

        Assert.Fail(typeof(T).Name + " missing");
        return 0;
    }
}
