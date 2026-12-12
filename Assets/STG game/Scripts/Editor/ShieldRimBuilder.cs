#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 把玩家的藍 / 黃護盾改成貼著角色外框的發光外皮 (Tools/STG/Build Shield Rim)：
// 拿掉原本的半透明大球，在護盾物件底下複製角色的身體與武器蒙皮網格 (共用同一副骨架，跟著動作走)，套上 STG/ShieldRim 材質。
// 護盾的顯示 / 隱藏仍由 PlayerPolarity 切換護盾物件。也移除以大球為準的子彈判定 (外皮貼著身體，改回用身體的碰撞體)。
// 戰鬥場景有未存的修改時只套用不存檔；可重複執行
public static class ShieldRimBuilder
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string MaterialFolder = "Assets/STG game/resources/prefab/Shield";
    private const string RimPrefix = "Rim_";

    // 要包上外皮的角色網格：
    // - Toki (CH0187)：CH0187_Body 僅含頭臉髮，女僕裝身體在 CH0187_A_Body，裝甲型態在 CH0187_B_Body + CH0187_Machine！
    // - Arisu (CH0334)：涵蓋頭部 CH0334_Head_Body、上半身機甲背包 CH0334_Arms_Body、下半身 CH0334_Body 與武器！
    private static readonly string[] CoveredRenderers =
    {
        "CH0331_Body", "CH0331_Weapon",
        "CH0187_Body", "CH0187_Weapon", "CH0187_A_Body", "CH0187_B_Body", "CH0187_Machine",
        "CH0334_Head_Body", "CH0334_Arms_Body", "CH0334_Body", "CH0334_Weapon01",
        "CH0175_Body", "CH0175_Weapon", "CH0175_Umbrella",
    };

    // 隨角色型態／動作動態切換顯示的子部件：掛在對應主身體 Rim 底下並加上 ShieldRimSync，
    // 既維持 PlayerLoadout.extraObjects 精簡相容測試，又能隨女僕裝／外骨骼裝甲即時切換全身護盾！
    private static readonly System.Collections.Generic.Dictionary<string, string> DynamicRimParents =
        new System.Collections.Generic.Dictionary<string, string>
        {
            { "CH0187_A_Body", "CH0187_Body" },
            { "CH0187_B_Body", "CH0187_Body" },
            { "CH0187_Machine", "CH0187_Body" },
            { "CH0175_Umbrella", "CH0175_Body" },
        };

    // 輕透質感極性光框色 (降低飽和與過度 Bloom，僅勾勒輪廓不覆蓋角色原材質！)
    private static readonly Color BlueRim = new Color(0.22f, 0.62f, 1.25f, 1f);
    private static readonly Color BlueCore = new Color(0.68f, 1.05f, 1.55f, 1f);
    private static readonly Color YellowRim = new Color(1.25f, 0.92f, 0.24f, 1f);
    private static readonly Color YellowCore = new Color(1.55f, 1.32f, 0.68f, 1f);

    [MenuItem("Tools/STG/Build Shield Rim")]
    private static void BuildMenu()
    {
        if (EditorApplication.isPlaying) return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        bool hadChanges = wasOpen && scene.isDirty;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        Build(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (hadChanges) Debug.LogWarning("[ShieldRimBuilder] 戰鬥場景有未儲存的修改，護盾外皮已套用但沒有存檔，請自行存檔");
        else EditorSceneManager.SaveScene(scene);

        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    public static void Build(Scene scene)
    {
        PlayerPolarity player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (player == null) player = root.GetComponentInChildren<PlayerPolarity>(true);
        }

        if (player == null)
        {
            Debug.LogWarning("[ShieldRimBuilder] 戰鬥場景找不到 PlayerPolarity");
            return;
        }

        SerializedObject serialized = new SerializedObject(player);
        BuildRim(player, serialized.FindProperty("blueShield").objectReferenceValue as GameObject, GetOrCreateMaterial("Shield_Rim_Blue", BlueRim, BlueCore));
        BuildRim(player, serialized.FindProperty("yellowShield").objectReferenceValue as GameObject, GetOrCreateMaterial("Shield_Rim_Yellow", YellowRim, YellowCore));

        Transform hitbox = player.transform.Find("ShieldHitbox");
        if (hitbox != null) Object.DestroyImmediate(hitbox.gameObject);
    }

    private static void BuildRim(PlayerPolarity player, GameObject shield, Material material)
    {
        if (shield == null) return;

        // 拿掉大球的外觀；物件本身留著 (PlayerPolarity 用它切換顯示)，位置歸零讓外皮的包圍盒正確
        Object.DestroyImmediate(shield.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(shield.GetComponent<MeshFilter>());
        shield.transform.localPosition = Vector3.zero;
        shield.transform.localRotation = Quaternion.identity;
        shield.transform.localScale = Vector3.one;
        for (int i = shield.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = shield.transform.GetChild(i);
            if (child.name.StartsWith(RimPrefix)) Object.DestroyImmediate(child.gameObject);
        }

        var createdRims = new System.Collections.Generic.Dictionary<string, GameObject>();
        var pendingDynamic = new System.Collections.Generic.List<(SkinnedMeshRenderer source, GameObject rimGo, SkinnedMeshRenderer rim, string parentKey)>();

        foreach (SkinnedMeshRenderer source in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (System.Array.IndexOf(CoveredRenderers, source.name) < 0) continue;

            GameObject rimObject = new GameObject(RimPrefix + source.name);
            rimObject.layer = player.gameObject.layer;
            rimObject.transform.SetParent(shield.transform, false);
            SkinnedMeshRenderer rim = rimObject.AddComponent<SkinnedMeshRenderer>();
            rim.sharedMesh = source.sharedMesh;
            rim.bones = source.bones;
            rim.rootBone = source.rootBone;
            rim.localBounds = source.localBounds;
            rim.updateWhenOffscreen = source.updateWhenOffscreen;
            rim.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rim.receiveShadows = false;
            Material[] materials = new Material[source.sharedMesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            rim.sharedMaterials = materials;

            createdRims[source.name] = rimObject;
            if (DynamicRimParents.TryGetValue(source.name, out string parentKey))
            {
                pendingDynamic.Add((source, rimObject, rim, parentKey));
            }
        }

        foreach (var entry in pendingDynamic)
        {
            if (createdRims.TryGetValue(entry.parentKey, out GameObject parentRim))
            {
                entry.rimGo.transform.SetParent(parentRim.transform, false);
            }
            ShieldRimSync sync = entry.rimGo.AddComponent<ShieldRimSync>();
            sync.Bind(entry.source, entry.rim);
            entry.rim.enabled = entry.source.gameObject.activeSelf && entry.source.enabled;
        }
    }

    private static Material GetOrCreateMaterial(string name, Color color, Color coreColor)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "Shield");

        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("STG/ShieldRim");
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_Color", color);
        material.SetColor("_CoreColor", coreColor);
        material.SetFloat("_RimPower", 2.95f);
        material.SetFloat("_Intensity", 1.08f);
        material.SetFloat("_BaseAlpha", 0.0f);
        material.SetFloat("_Inflate", 0.14f);
        material.SetFloat("_PulseSpeed", 3.2f);
        material.SetFloat("_PulseAmount", 0.14f);
        material.SetFloat("_ScanSpeed", 2.0f);
        material.SetFloat("_ScanDensity", 2.2f);
        material.SetFloat("_ScanStrength", 0.14f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }
}
#endif
