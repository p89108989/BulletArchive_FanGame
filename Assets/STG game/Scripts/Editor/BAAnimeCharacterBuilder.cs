#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 一鍵升級全遊戲四位角色至「蔚藍檔案風卡通 Shader (STG/BAAnimeCharacter)」＋「即時動態嘴型對嘴系統 (CharacterMouthController)」：
// 1. 原地升級 CharacterSelect / mian game / Title 全部角色材質 (保留檔名與資產參照，100% 相容既有測試！)
// 2. EyeMouth 自動接上 2048x2048 共用嘴型圖集 Character_Mouth_High.png 與各角色精準膚色底
// 3. 選角場景改為 BA 編隊棚拍暖白打光，並於選角與戰鬥場景全部角色自動掛上 CharacterMouthController
public static class BAAnimeCharacterBuilder
{
    private const string ShaderName = "STG/BAAnimeCharacter";
    // 必須與 CharacterMouthBaker / MouthTile 使用同一張 8×8 Chibi 共用嘴型圖集 (Character_Mouth.png)！
    private const string MouthAtlasPath = "Assets/STG game/resources/model/Common_Character_Mouth/Character_Mouth.png";

    private static readonly string[] MaterialFolders =
    {
        "Assets/STG game/resources/prefab/CharacterSelect/Materials",
        "Assets/STG game/resources/prefab/CharacterSelect/Mouth",
        "Assets/STG game/resources/prefab/Materials",
        "Assets/STG game/resources/prefab/CharacterS/CH0187_Materials",
        "Assets/STG game/resources/prefab/CharacterS/CH0334_Materials",
        "Assets/STG game/resources/prefab/CharacterS/CH0175_Materials",
        "Assets/STG game/resources/prefab/Title/Materials",
        "Assets/STG game/resources/prefab/Title/Mouth",
    };

    [MenuItem("Tools/STG/Upgrade Characters To BA Anime Toon & Dynamic Mouth")]
    public static void UpgradeAllCharacters()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null || ShaderUtil.ShaderHasError(shader))
        {
            Debug.LogError("[BAAnimeCharacterBuilder] 找不到或編譯失敗：" + ShaderName);
            return;
        }

        Texture2D mouthAtlas = PrepareMouthAtlas();
        int upgradedCount = 0;

        foreach (string folder in MaterialFolders)
        {
            if (!AssetDatabase.IsValidFolder(folder)) continue;
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || !IsPlayerCharacterMaterial(mat.name, path)) continue;
                // 保留 Toki 彈射裝甲外殼的透明材質
                if (mat.name.Contains("Machine_Shell")) continue;

                UpgradeMaterial(mat, shader, mouthAtlas);
                upgradedCount++;
            }
        }

        SetupCharacterSelectScene();
        SetupBattleScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BAAnimeCharacterBuilder] 已完成 " + upgradedCount + " 份角色材質升級為 BA 卡通風格，並掛載動態嘴型與選角暖白打光！");
    }

    private static bool IsPlayerCharacterMaterial(string matName, string path)
    {
        // Assets/STG game/resources/prefab/Materials 裡有雜項材質，只處理 Rio (CH0331) 角色材質
        if (path.StartsWith("Assets/STG game/resources/prefab/Materials/"))
            return matName.Contains("CH0331") || matName.StartsWith("Rio_");

        return matName.Contains("CH0331") || matName.Contains("CH0187") || matName.Contains("CH0334") || matName.Contains("CH0175");
    }

    private static Texture2D PrepareMouthAtlas()
    {
        string path = MouthAtlasPath;
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            bool dirty = false;
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.maxTextureSize < 1024) { imp.maxTextureSize = 1024; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void UpgradeMaterial(Material mat, Shader shader, Texture2D mouthAtlas)
    {
        // 先保留原本 glTF 貼圖 (baseColorTexture) 或已升級的 _BaseMap
        Texture albedo = null;
        if (mat.HasProperty("baseColorTexture")) albedo = mat.GetTexture("baseColorTexture");
        if (albedo == null && mat.HasProperty("_BaseMap")) albedo = mat.GetTexture("_BaseMap");
        if (albedo == null && mat.HasProperty("_MainTex")) albedo = mat.GetTexture("_MainTex");

        Color skinSample = new Color(1.0f, 0.89f, 0.85f, 1f);
        bool isEyeMouth = mat.name.Contains("EyeMouth");
        if (isEyeMouth && albedo != null)
        {
            skinSample = SampleCornerSkinColor(albedo);
        }

        mat.shader = shader;
        mat.SetTexture("_BaseMap", albedo);
        mat.SetColor("_BaseColor", Color.white);
        mat.renderQueue = 2000;

        string n = mat.name;
        if (isEyeMouth)
        {
            mat.SetFloat("_SurfaceRole", 3f);
            mat.SetFloat("_Brightness", 1.00f);
            mat.SetFloat("_Saturation", 1.05f);
            mat.SetFloat("_SkinWarmth", 0.024f);
            mat.SetFloat("_ShadowThreshold", -0.15f);
            mat.SetFloat("_ShadowFeather", 0.35f);
            mat.SetFloat("_ShadowStrength", 0.14f);
            mat.SetColor("_ShadowColor", new Color(0.96f, 0.85f, 0.87f, 1f));
            mat.SetFloat("_RimStrength", 0.0f);
            mat.SetFloat("_SpecStrength", 0.0f);
            mat.SetFloat("_OutlineWidth", 0.0f); // 眼口絕不加外描邊

            if (mouthAtlas != null) mat.SetTexture("_MouthAtlasTex", mouthAtlas);
            mat.SetColor("_MouthSkinColor", skinSample);
            mat.SetFloat("_MouthUvSize", 0.25f);
            mat.SetFloat("_MouthTile", ResolveDefaultMouthCode(n));
        }
        else if (n.Contains("Eyebrow"))
        {
            mat.SetFloat("_SurfaceRole", 1f);
            mat.SetFloat("_Brightness", 1.00f);
            mat.SetFloat("_Saturation", 1.05f);
            mat.SetFloat("_SkinWarmth", 0.024f);
            mat.SetFloat("_ShadowThreshold", -0.12f);
            mat.SetFloat("_ShadowFeather", 0.32f);
            mat.SetFloat("_ShadowStrength", 0.14f);
            mat.SetColor("_ShadowColor", new Color(0.96f, 0.85f, 0.87f, 1f));
            mat.SetFloat("_RimStrength", 0.0f);
            mat.SetFloat("_SpecStrength", 0.0f);
            mat.SetFloat("_OutlineWidth", 0.0f); // 眉毛絕不加外描邊
        }
        else if (n.Contains("Face"))
        {
            mat.SetFloat("_SurfaceRole", 1f);
            mat.SetFloat("_Brightness", 1.00f);
            mat.SetFloat("_Saturation", 1.05f);
            mat.SetFloat("_SkinWarmth", 0.026f); // 自然紅潤不發白過曝！
            mat.SetFloat("_ShadowThreshold", -0.12f);
            mat.SetFloat("_ShadowFeather", 0.30f);
            mat.SetFloat("_ShadowStrength", 0.16f);
            mat.SetColor("_ShadowColor", new Color(0.96f, 0.84f, 0.86f, 1f));
            mat.SetColor("_RimColor", new Color(1.0f, 0.97f, 0.97f, 1f));
            mat.SetFloat("_RimPower", 4.0f);
            mat.SetFloat("_RimStrength", 0.08f);
            mat.SetFloat("_SpecStrength", 0.0f);
            mat.SetFloat("_OutlineWidth", 0.0014f);
            mat.SetColor("_OutlineColor", new Color(0.56f, 0.42f, 0.44f, 1f));
        }
        else if (n.Contains("Hair"))
        {
            mat.SetFloat("_SurfaceRole", 2f);
            mat.SetFloat("_Brightness", 0.99f);
            mat.SetFloat("_Saturation", 1.10f);
            mat.SetFloat("_SkinWarmth", 0.012f);
            mat.SetFloat("_ShadowThreshold", 0.08f);
            mat.SetFloat("_ShadowFeather", 0.10f);
            mat.SetFloat("_ShadowStrength", 0.56f);
            mat.SetColor("_ShadowColor", new Color(0.81f, 0.76f, 0.88f, 1f));
            mat.SetColor("_RimColor", new Color(1.0f, 0.98f, 0.97f, 1f));
            mat.SetFloat("_RimPower", 3.4f);
            mat.SetFloat("_RimStrength", 0.14f);
            mat.SetColor("_SpecColor", new Color(1.0f, 0.98f, 0.96f, 1f));
            mat.SetFloat("_SpecStrength", 0.06f);
            mat.SetFloat("_SpecPower", 18f);
            mat.SetFloat("_OutlineWidth", 0.0019f);
            mat.SetColor("_OutlineColor", new Color(0.44f, 0.37f, 0.46f, 1f));
        }
        else if (n.Contains("Weapon") || n.Contains("Machine"))
        {
            mat.SetFloat("_SurfaceRole", 4f);
            mat.SetFloat("_Brightness", 0.94f);
            mat.SetFloat("_Saturation", 1.08f);
            mat.SetFloat("_SkinWarmth", 0.0f);
            mat.SetFloat("_ShadowThreshold", 0.14f);
            mat.SetFloat("_ShadowFeather", 0.06f);
            mat.SetFloat("_ShadowStrength", 0.62f);
            mat.SetColor("_ShadowColor", new Color(0.76f, 0.77f, 0.86f, 1f));
            mat.SetColor("_RimColor", new Color(0.98f, 0.99f, 1.0f, 1f));
            mat.SetFloat("_RimPower", 3.6f);
            mat.SetFloat("_RimStrength", 0.14f);
            mat.SetColor("_SpecColor", new Color(1.0f, 1.0f, 1.0f, 1f));
            mat.SetFloat("_SpecStrength", 0.18f);
            mat.SetFloat("_SpecPower", 30f);
            mat.SetFloat("_OutlineWidth", 0.0017f);
            mat.SetColor("_OutlineColor", new Color(0.38f, 0.38f, 0.44f, 1f));
        }
        else // Body / Outfit / Umbrella
        {
            mat.SetFloat("_SurfaceRole", 0f);
            mat.SetFloat("_Brightness", 0.98f);
            mat.SetFloat("_Saturation", 1.08f);
            mat.SetFloat("_SkinWarmth", 0.016f);
            mat.SetFloat("_ShadowThreshold", 0.08f);
            mat.SetFloat("_ShadowFeather", 0.10f);
            mat.SetFloat("_ShadowStrength", 0.52f);
            mat.SetColor("_ShadowColor", new Color(0.84f, 0.78f, 0.86f, 1f)); // 清楚保留白衣皺褶與淡粉薰衣草陰影，不死白過曝!
            mat.SetColor("_RimColor", new Color(1.0f, 0.98f, 0.97f, 1f));
            mat.SetFloat("_RimPower", 3.4f);
            mat.SetFloat("_RimStrength", 0.12f);
            mat.SetColor("_SpecColor", new Color(1.0f, 0.99f, 0.98f, 1f));
            mat.SetFloat("_SpecStrength", 0.03f);
            mat.SetFloat("_SpecPower", 20f);
            mat.SetFloat("_OutlineWidth", 0.0018f);
            mat.SetColor("_OutlineColor", new Color(0.52f, 0.44f, 0.50f, 1f));
        }

        EditorUtility.SetDirty(mat);
    }

    // 從原本已烘好的 EyeMouth 貼圖左下角落 (2, 2) 精準取回各角色嘴邊臉部膚色 (避開正中央嘴線！)
    private static Color SampleCornerSkinColor(Texture tex)
    {
        int size = Mathf.Clamp(tex.width, 32, 256);
        RenderTexture tmp = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture prev = RenderTexture.active;
        Graphics.Blit(tex, tmp);
        RenderTexture.active = tmp;
        Texture2D read = new Texture2D(size, size, TextureFormat.RGBA32, false);
        read.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        read.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(tmp);

        // 取左下嘴巴區四個外角平均膚色 (UV ~0.01..0.24 外緣，純粹膚色無嘴唇線)
        int edge = Mathf.Max(2, Mathf.RoundToInt(size * 0.23f));
        Color c = (read.GetPixel(2, 2) + read.GetPixel(edge, 2) + read.GetPixel(2, edge) + read.GetPixel(edge, edge)) * 0.25f;
        Object.DestroyImmediate(read);
        c.a = 1f;
        // 若是尚未烘焙的純黑/透明角，退回溫柔 BA 預設膚色
        if (c.r + c.g + c.b < 0.6f) return new Color(1.0f, 0.89f, 0.85f, 1f);
        return c;
    }

    private static int ResolveDefaultMouthCode(string matName)
    {
        // Arisu 預設待機改為自然閉口微笑 (400)，不再常駐開口笑 (701)
        if (matName.Contains("CH0334")) return 400;
        if (matName.Contains("CH0175")) return 4;

        int idx = matName.LastIndexOf("_Mouth");
        if (idx >= 0 && int.TryParse(matName.Substring(idx + 6), out int parsed) && MouthTile.IsValid(parsed))
            return parsed;

        return 103;
    }

    private static void SetupCharacterSelectScene()
    {
        const string scenePath = "Assets/STG game/Scenes/CharacterSelect.unity";
        Scene activeBefore = EditorSceneManager.GetActiveScene();
        bool alreadyOpen = false;
        Scene scene = default;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.path == scenePath) { alreadyOpen = true; scene = s; break; }
        }
        if (!alreadyOpen) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        EditorSceneManager.SetActiveScene(scene);

        try
        {
            // 1. 改為自然通透、不過曝的 BA 編隊棚拍暖白環境光
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.90f, 0.89f, 0.89f, 1f);
            RenderSettings.ambientIntensity = 1.0f;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light light in root.GetComponentsInChildren<Light>(true))
                {
                    if (light.type == LightType.Directional)
                    {
                        light.color = new Color(1.0f, 0.985f, 0.965f, 1f);
                        light.intensity = 0.90f;
                        light.transform.eulerAngles = new Vector3(22f, 162f, 0f);
                        EditorUtility.SetDirty(light);
                    }
                }

                // 2. 在每位選角角色身上掛載並初始化 CharacterMouthController
                foreach (SelectableCharacter sel in root.GetComponentsInChildren<SelectableCharacter>(true))
                {
                    CharacterMouthController mouth = sel.GetComponent<CharacterMouthController>();
                    if (mouth == null) mouth = sel.gameObject.AddComponent<CharacterMouthController>();
                    mouth.ApplyPresetForCharacter(sel.CharacterId);
                    EditorUtility.SetDirty(mouth);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
            if (activeBefore.IsValid()) EditorSceneManager.SetActiveScene(activeBefore);
        }
    }

    private static void SetupBattleScene()
    {
        const string scenePath = "Assets/STG game/Scenes/mian game.unity";
        Scene activeBefore = EditorSceneManager.GetActiveScene();
        bool alreadyOpen = false;
        Scene scene = default;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.path == scenePath) { alreadyOpen = true; scene = s; break; }
        }
        if (!alreadyOpen) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        try
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                PlayerLoadout loadout = root.GetComponentInChildren<PlayerLoadout>(true);
                if (loadout == null) continue;

                SerializedObject lso = new SerializedObject(loadout);
                SerializedProperty chars = lso.FindProperty("characters");
                for (int i = 0; i < chars.arraySize; i++)
                {
                    SerializedProperty rig = chars.GetArrayElementAtIndex(i);
                    CharacterProfile profile = (CharacterProfile)rig.FindPropertyRelative("profile").objectReferenceValue;
                    GameObject model = (GameObject)rig.FindPropertyRelative("model").objectReferenceValue;
                    if (model == null) continue;

                    CharacterMouthController mouth = model.GetComponent<CharacterMouthController>();
                    if (mouth == null) mouth = model.AddComponent<CharacterMouthController>();
                    mouth.ApplyPresetForCharacter(profile != null ? profile.CharacterId : model.name);
                    EditorUtility.SetDirty(mouth);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
            if (activeBefore.IsValid()) EditorSceneManager.SetActiveScene(activeBefore);
        }
    }
}
#endif
