using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Endless Nightmare 建置結果 (EndlessNightmareBuilder)：砲台 Prefab 的護盾、戰鬥場景的 EndlessNightmare 物件與監聽順序
public class EndlessNightmareBuildTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string TurretPath = "Assets/STG game/GameAssets/prefab/EnemyTurret.prefab";

    [Test]
    public void Turret_HasATenPointShield_RolledPerStage()
    {
        GameObject turret = AssetDatabase.LoadAssetAtPath<GameObject>(TurretPath);
        ColorShield shield = turret.GetComponent<ColorShield>();
        Assert.IsNotNull(shield);
        Assert.AreEqual(10, shield.MaxShield);
        Assert.IsNotNull(turret.GetComponent<TurretShieldRoll>());
        SerializedObject so = new SerializedObject(shield);
        Renderer sphere = so.FindProperty("sphere").objectReferenceValue as Renderer;
        Assert.IsNotNull(sphere);
        Assert.AreEqual("Pivot", sphere.transform.parent.name, "the shield goes away with the turret body");
        Assert.AreEqual(4, so.FindProperty("colorMaterials").arraySize);
    }

    [Test]
    public void BattleScene_HasEndlessNightmare_FirstListener_AndWiredParts()
    {
        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            EndlessNightmare endless = null;
            CombatPhaseController phase = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (endless == null) endless = root.GetComponentInChildren<EndlessNightmare>(true);
                if (phase == null) phase = root.GetComponentInChildren<CombatPhaseController>(true);
            }
            Assert.IsNotNull(endless);
            Assert.IsNotNull(phase);
            Assert.IsNotNull(new SerializedObject(endless).FindProperty("gameSelection").objectReferenceValue);

            SerializedProperty listeners = new SerializedObject(phase).FindProperty("phaseListeners");
            Assert.AreEqual(endless, listeners.GetArrayElementAtIndex(0).objectReferenceValue, "advance the stage before the others re-roll");

            EndlessTurretMortar mortar = endless.GetComponent<EndlessTurretMortar>();
            EndlessMinionSpawner minions = endless.GetComponent<EndlessMinionSpawner>();
            EndlessRingMissiles rings = endless.GetComponent<EndlessRingMissiles>();
            Assert.IsNotNull(mortar);
            Assert.IsNotNull(minions);
            Assert.IsNotNull(rings);
            bool hasMortar = false, hasMinions = false, hasRings = false;
            for (int i = 0; i < listeners.arraySize; i++)
            {
                Object listener = listeners.GetArrayElementAtIndex(i).objectReferenceValue;
                hasMortar |= listener == mortar;
                hasMinions |= listener == minions;
                hasRings |= listener == rings;
            }
            Assert.IsTrue(hasMortar && hasMinions && hasRings);

            SerializedObject mortarSo = new SerializedObject(mortar);
            Assert.AreEqual(12, mortarSo.FindProperty("turrets").arraySize);
            Assert.AreEqual(10f, mortarSo.FindProperty("interval").floatValue);
            Assert.IsNotNull(mortarSo.FindProperty("ballPrefab").objectReferenceValue);
            Assert.IsNotNull(mortarSo.FindProperty("strikePrefab").objectReferenceValue);
            SerializedObject burst = new SerializedObject(endless.GetComponent<LandingBurst>());
            Assert.AreEqual(new Vector2Int(10, 10), burst.FindProperty("bulletCount").vector2IntValue);
            Assert.IsNotNull(burst.FindProperty("bulletPrefab").objectReferenceValue);

            SerializedObject minionSo = new SerializedObject(minions);
            Assert.IsNotNull(minionSo.FindProperty("chickenPrefab").objectReferenceValue);
            Assert.IsNotNull(minionSo.FindProperty("tailPrefab").objectReferenceValue);

            SerializedObject ringSo = new SerializedObject(endless.GetComponent<HoverShipRingMissiles>());
            Assert.IsNotNull(ringSo.FindProperty("discWarningPrefab").objectReferenceValue, "copied from the hovercraft");

            Assert.IsNotNull(phase.GetComponent<EndlessDebugShortcut>());
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
