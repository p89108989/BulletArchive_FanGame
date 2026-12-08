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

    // 要包上外皮的角色網格 (每個可操作角色一份，PlayerLoadout 只顯示選到的角色的外皮)
    private static readonly string[] CoveredRenderers = { "CH0331_Body", "CH0331_Weapon", "CH0187_Body", "CH0187_Weapon", "CH0334_Body", "CH0334_Weapon01", "CH0175_Body", "CH0175_Weapon" };

    // 半透明混合 (不是加亮)：深藍在亮地板上才看得出來
    private static readonly Color BlueRim = new Color(0.05f, 0.3f, 0.95f, 1f);
    private static readonly Color YellowRim = new Color(1f, 0.78f, 0.05f, 1f);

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
        BuildRim(player, serialized.FindProperty("blueShield").objectReferenceValue as GameObject, GetOrCreateMaterial("Shield_Rim_Blue", BlueRim));
        BuildRim(player, serialized.FindProperty("yellowShield").objectReferenceValue as GameObject, GetOrCreateMaterial("Shield_Rim_Yellow", YellowRim));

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
        }
    }

    private static Material GetOrCreateMaterial(string name, Color color)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "Shield");

        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("STG/ShieldRim"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_Color", color);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }
}
#endif
