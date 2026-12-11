#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Endless Nightmare (使用者 2026-12-11)：
// 1. 砲台 Prefab 加上屬性盾 (ColorShield + 球體，盾量 10，跟小雞同一套材質) 與 TurretShieldRoll (依階段機率重骰)
// 2. 戰鬥場景加一個 EndlessNightmare 物件：階段設定、砲台能量球 (Binah 普通攻擊)、Boss 小怪、內外圈導彈 (設定從 Binah / 氣墊船複製)，
//    接到 CombatPhaseController 的監聽清單 (EndlessNightmare 放第一個，回到一般戰鬥時先進階)；並加上數字鍵 1~5 的測試快捷鍵
public static class EndlessNightmareBuilder
{
    private const string PrefabFolder = "Assets/STG game/resources/prefab";
    private const string TurretPath = PrefabFolder + "/EnemyTurret.prefab";
    private const string MinionPath = PrefabFolder + "/Peroro_Minion.prefab";
    private const string BinahPath = PrefabFolder + "/Boss_Binah.prefab";
    private const string HoverShipPath = PrefabFolder + "/Boss_HoverShip.prefab";
    private const string ShieldMaterialFolder = PrefabFolder + "/Perorozilla/ChickenShield_";
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string HostName = "EndlessNightmare";

    private const float TurretShieldDiameter = 12f;
    private const float TurretShieldHeight = 3.5f;
    private const int TurretShieldAmount = 10;

    [MenuItem("Tools/STG/Build Endless Nightmare")]
    public static void Build()
    {
        PatchTurret();
        WireScene();
        AssetDatabase.SaveAssets();
        Debug.Log("[EndlessNightmareBuilder] 已套用 Endless Nightmare");
    }

    // ---- 砲台護盾 ----

    private static void PatchTurret()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(TurretPath);
        try
        {
            ConfigureTurret(root);
            PrefabUtility.SaveAsPrefabAsset(root, TurretPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // 球體放在 Pivot 底下：砲台被打掉 (Pivot 停用) 時盾跟著消失
    public static void ConfigureTurret(GameObject root)
    {
        Transform pivot = root.transform.Find("Pivot");
        Transform parent = pivot != null ? pivot : root.transform;
        Transform sphere = parent.Find("ShieldSphere");
        if (sphere == null)
        {
            GameObject created = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            created.name = "ShieldSphere";
            Object.DestroyImmediate(created.GetComponent<Collider>());
            sphere = created.transform;
            sphere.SetParent(parent, false);
        }

        sphere.localPosition = Vector3.up * TurretShieldHeight;
        sphere.localScale = Vector3.one * TurretShieldDiameter;
        Renderer renderer = sphere.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.enabled = false;

        ColorShield shield = GetOrAdd<ColorShield>(root);
        // 破盾音效等沿用小雞的設定，再換成砲台自己的球體
        ColorShield minionShield = AssetDatabase.LoadAssetAtPath<GameObject>(MinionPath)?.GetComponent<ColorShield>();
        if (minionShield != null) EditorUtility.CopySerialized(minionShield, shield);

        SerializedObject serialized = new SerializedObject(shield);
        serialized.FindProperty("sphere").objectReferenceValue = renderer;
        serialized.FindProperty("shieldHealth").intValue = TurretShieldAmount;
        serialized.FindProperty("appearDelay").floatValue = 0f;
        SerializedProperty materials = serialized.FindProperty("colorMaterials");
        materials.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            materials.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ShieldMaterialFolder + (AttackColor)i + ".mat");
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        renderer.sharedMaterial = (Material)materials.GetArrayElementAtIndex(0).objectReferenceValue;

        GetOrAdd<TurretShieldRoll>(root);
    }

    // ---- 戰鬥場景 ----

    private static void WireScene()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[EndlessNightmareBuilder] 戰鬥場景有未儲存的修改，沒有接上 Endless Nightmare");
            return;
        }

        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            ConfigureScene(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void ConfigureScene(Scene scene)
    {
        CombatPhaseController phase = null;
        BattleFlow flow = null;
        List<EnemyHealth> turrets = new List<EnemyHealth>();
        GameObject host = null;
        GameObject turretAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TurretPath);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (phase == null) phase = root.GetComponentInChildren<CombatPhaseController>(true);
            if (flow == null) flow = root.GetComponentInChildren<BattleFlow>(true);
            if (root.name == HostName) host = root;
            foreach (EnemyHealth health in root.GetComponentsInChildren<EnemyHealth>(true))
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(health.gameObject);
                if (source == turretAsset) turrets.Add(health);
            }
        }

        if (phase == null || flow == null)
        {
            Debug.LogWarning("[EndlessNightmareBuilder] 戰鬥場景找不到 CombatPhaseController 或 BattleFlow");
            return;
        }

        if (host == null)
        {
            host = new GameObject(HostName);
            SceneManager.MoveGameObjectToScene(host, scene);
        }

        EndlessNightmare endless = GetOrAdd<EndlessNightmare>(host);
        SerializedObject endlessSo = new SerializedObject(endless);
        endlessSo.FindProperty("gameSelection").objectReferenceValue = new SerializedObject(flow).FindProperty("gameSelection").objectReferenceValue;
        endlessSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject binah = AssetDatabase.LoadAssetAtPath<GameObject>(BinahPath);
        EndlessTurretMortar mortar = ConfigureMortar(host, binah, turrets);
        EndlessMinionSpawner minions = ConfigureMinions(host, binah);
        EndlessRingMissiles rings = ConfigureRings(host);

        SerializedObject phaseSo = new SerializedObject(phase);
        SerializedProperty listeners = phaseSo.FindProperty("phaseListeners");
        List<Object> list = new List<Object> { endless };
        for (int i = 0; i < listeners.arraySize; i++)
        {
            Object listener = listeners.GetArrayElementAtIndex(i).objectReferenceValue;
            if (listener != null && !list.Contains(listener)) list.Add(listener);
        }
        foreach (Object extra in new Object[] { mortar, minions, rings })
        {
            if (!list.Contains(extra)) list.Add(extra);
        }
        listeners.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++) listeners.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        phaseSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject shortcut = new SerializedObject(GetOrAdd<EndlessDebugShortcut>(phase.gameObject));
        shortcut.FindProperty("endless").objectReferenceValue = endless;
        shortcut.FindProperty("phaseController").objectReferenceValue = phase;
        shortcut.ApplyModifiedPropertiesWithoutUndo();
    }

    // Binah 普通攻擊的能量球 + 紅圈 + 落地散開 10 發 (數值從 Binah 複製)
    private static EndlessTurretMortar ConfigureMortar(GameObject host, GameObject binah, List<EnemyHealth> turrets)
    {
        LandingBurst burst = GetOrAdd<LandingBurst>(host);
        LandingBurst binahBurst = binah.GetComponentInChildren<LandingBurst>(true);
        if (binahBurst != null) EditorUtility.CopySerialized(binahBurst, burst);
        SerializedObject burstSo = new SerializedObject(burst);
        burstSo.FindProperty("bulletCount").vector2IntValue = new Vector2Int(10, 10);
        burstSo.ApplyModifiedPropertiesWithoutUndo();

        EndlessTurretMortar mortar = GetOrAdd<EndlessTurretMortar>(host);
        SerializedObject so = new SerializedObject(mortar);
        SerializedObject debris = new SerializedObject(binah.GetComponent<BossDebrisAttack>());
        SerializedProperty balls = debris.FindProperty("debrisPrefabs");
        so.FindProperty("ballPrefab").objectReferenceValue = balls.arraySize > 0 ? balls.GetArrayElementAtIndex(0).objectReferenceValue : null;
        so.FindProperty("strikePrefab").objectReferenceValue = debris.FindProperty("strikePrefab").objectReferenceValue;
        so.FindProperty("flightTime").floatValue = debris.FindProperty("flightTime").floatValue;
        so.FindProperty("arcHeight").floatValue = debris.FindProperty("arcHeight").floatValue;
        so.FindProperty("strikeRadius").floatValue = debris.FindProperty("strikeRadius").floatValue;
        so.FindProperty("landingBurst").objectReferenceValue = burst;
        SerializedProperty list = so.FindProperty("turrets");
        list.arraySize = turrets.Count;
        for (int i = 0; i < turrets.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = turrets[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return mortar;
    }

    private static EndlessMinionSpawner ConfigureMinions(GameObject host, GameObject binah)
    {
        EndlessMinionSpawner spawner = GetOrAdd<EndlessMinionSpawner>(host);
        SerializedObject so = new SerializedObject(spawner);
        so.FindProperty("chickenPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(MinionPath).GetComponent<PeroroMinion>();
        BinahTailSpawner tails = binah.GetComponentInChildren<BinahTailSpawner>(true);
        if (tails != null)
        {
            SerializedObject tailSo = new SerializedObject(tails);
            so.FindProperty("tailPrefab").objectReferenceValue = tailSo.FindProperty("tailPrefab").objectReferenceValue;
            so.FindProperty("warningPrefab").objectReferenceValue = tailSo.FindProperty("warningPrefab").objectReferenceValue;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return spawner;
    }

    // 內外圈導彈：整個元件從氣墊船複製 (同心圓中心就是戰鬥場地中央)
    private static EndlessRingMissiles ConfigureRings(GameObject host)
    {
        HoverShipRingMissiles missiles = GetOrAdd<HoverShipRingMissiles>(host);
        HoverShipRingMissiles source = AssetDatabase.LoadAssetAtPath<GameObject>(HoverShipPath).GetComponentInChildren<HoverShipRingMissiles>(true);
        if (source != null) EditorUtility.CopySerialized(source, missiles);
        return GetOrAdd<EndlessRingMissiles>(host);
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }
}
#endif
