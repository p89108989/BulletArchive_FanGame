#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 修復四位角色 (Rio CH0331 / Toki CH0187 / Arisu CH0334 / Wakamo CH0175) 在所有場景的光環：
/// 1. 補齊 Toki / Arisu / Wakamo 原本完全缺少的 3D 光環網格與 URP 材質 (並將 Rio 在選角/標題缺少的也補上)
/// 2. 校正 Rio CH0331_Halo.glb 內建的 (0, 0.223, 1.040) 烘培偏移，讓光環幾何中心精準歸零
/// 3. 在 HaloRoot 掛載 CharacterHaloFollower 跟隨 Bip001 Head，解決 Rio 光環偏到背後以及動作時脫節的問題
/// </summary>
public static class CharacterHaloFixBuilder
{
    private const string HaloFolder = "Assets/STG game/resources/prefab/CharacterHalos";

    private const string RioGlbPath   = "Assets/STG game/resources/model/CH0331_調月リオ/bundles/Assets/_MX/Characters/CH0331/Model/CH0331_Halo.glb";
    private const string RioTexPath   = "Assets/STG game/resources/model/CH0331_調月リオ/bundles/Assets/_MX/Characters/CH0331/Model/Texture/CH0331_Halo.png";

    private const string TokiGlbPath  = "Assets/STG game/resources/model/CH0187_飛鳥馬トキ/bundles/Assets/_MX/Characters/CH0187/Model/CH0187_Halo.glb";
    private const string TokiTexPath  = "Assets/STG game/resources/model/CH0187_飛鳥馬トキ/bundles/Assets/_MX/Characters/CH0187/Model/Texture/CH0187_Halo.png";

    private const string ArisuGlbPath = "Assets/STG game/resources/model/CH0334_天童アリス/bundles/Assets/_MX/Characters/CH0334/Model/CH0334_Halo.glb";
    private const string ArisuTexPath = "Assets/STG game/resources/model/CH0334_天童アリス/bundles/Assets/_MX/Characters/CH0334/Model/Texture/CH0334_Halo.png";

    private const string WakamoTexPath  = HaloFolder + "/CH0175_Wakamo_Halo.png";
    private const string WakamoMeshPath = HaloFolder + "/CH0175_Wakamo_Halo_Mesh.asset";

    private struct HaloSpec
    {
        public string charId;
        public string matPath;
        public string glbPath;       // null for Wakamo (uses procedural quad mesh)
        public string texPath;
        public bool transparent;
        public Color tint;
        public Vector3 offsetFromHead; // 在角色本地空間相對 Bip001 Head 的位置
        public Vector3 meshLocalEuler; // 子網格旋轉 (glTF Z-up 轉 Unity Y-up = 270,0,0)
        public float meshScale;
    }

    private static readonly HaloSpec[] Specs =
    {
        new HaloSpec
        {
            charId = "CH0331", // Rio：正紅幾何光環，位於後腦勺上方 (對齊 BA 官方 Halo_Position 比例並即時跟隨頭骨)
            matPath = HaloFolder + "/CH0331_Rio_Halo.mat",
            glbPath = RioGlbPath,
            texPath = RioTexPath,
            transparent = false,
            tint = new Color(1.32f, 1.32f, 1.32f, 1f),
            offsetFromHead = new Vector3(0f, 0.40f, -0.17f),
            meshLocalEuler = new Vector3(270f, 0f, 0f),
            meshScale = 1.05f,
        },
        new HaloSpec
        {
            charId = "CH0187", // Toki：藍灰雙色幾何光環，位於後腦勺上方
            matPath = HaloFolder + "/CH0187_Toki_Halo.mat",
            glbPath = TokiGlbPath,
            texPath = TokiTexPath,
            transparent = false,
            tint = new Color(1.32f, 1.32f, 1.32f, 1f),
            offsetFromHead = new Vector3(0f, 0.38f, -0.17f),
            meshLocalEuler = new Vector3(270f, 0f, 0f),
            meshScale = 1.06f,
        },
        new HaloSpec
        {
            charId = "CH0334", // Arisu：薄荷青色幾何光環，位於後腦勺上方 (自然錯開雙天線後方)
            matPath = HaloFolder + "/CH0334_Arisu_Halo.mat",
            glbPath = ArisuGlbPath,
            texPath = ArisuTexPath,
            transparent = false,
            tint = new Color(1.32f, 1.32f, 1.32f, 1f),
            offsetFromHead = new Vector3(0f, 0.40f, -0.17f),
            meshLocalEuler = new Vector3(270f, 0f, 0f),
            meshScale = 1.06f,
        },
        new HaloSpec
        {
            charId = "CH0175", // Wakamo：緋紅梅花雙尾尖光環，對齊原廠 Halo_Position 位於後腦勺上方
            matPath = HaloFolder + "/CH0175_Wakamo_Halo.mat",
            glbPath = null,
            texPath = WakamoTexPath,
            transparent = true,
            tint = new Color(1.30f, 1.30f, 1.30f, 1f),
            offsetFromHead = new Vector3(0f, 0.41f, -0.18f),
            meshLocalEuler = new Vector3(-42f, 0f, 0f),
            meshScale = 1.18f,
        },
    };

    [MenuItem("Tools/STG/Fix All Character Halos")]
    public static void FixAllScenes()
    {
        EnsureFolder(HaloFolder);
        ConfigureWakamoTexture();
        Mesh wakamoMesh = BuildOrUpdateWakamoMesh();

        // 先建立/更新全部 4 份材質
        Material[] mats = new Material[Specs.Length];
        Mesh[] meshes = new Mesh[Specs.Length];
        for (int i = 0; i < Specs.Length; i++)
        {
            mats[i] = BuildOrUpdateMaterial(Specs[i]);
            meshes[i] = Specs[i].glbPath != null ? LoadGlbMesh(Specs[i].glbPath) : wakamoMesh;
            if (meshes[i] == null)
                Debug.LogError("[CharacterHaloFixBuilder] Missing mesh for " + Specs[i].charId);
        }

        AssetDatabase.SaveAssets();

        string prevScenePath = SceneManager.GetActiveScene().path;
        string[] targetScenes =
        {
            "Assets/STG game/Scenes/mian game.unity",
            "Assets/STG game/Scenes/CharacterSelect.unity",
            "Assets/STG game/Scenes/Title.unity",
        };

        int totalFixed = 0;
        foreach (string scenePath in targetScenes)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int sceneFixed = ApplyToScene(scene, meshes, mats);
            totalFixed += sceneFixed;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[CharacterHaloFixBuilder] {scene.name}: fixed {sceneFixed} character halos.");
        }

        if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);

        Debug.Log($"[CharacterHaloFixBuilder] Completed! Total fixed character halos across all scenes: {totalFixed}");
    }

    private static int ApplyToScene(Scene scene, Mesh[] meshes, Material[] mats)
    {
        int count = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.name != "HaloRoot") continue;
                Transform charRoot = t.parent;
                if (charRoot == null) continue;

                // 跳過氣墊船本體的空殼 HaloRoot (Wakamo_HoverCraft_Original)，只套用角色本體
                if (charRoot.name.Contains("HoverCraft")) continue;

                int specIdx = MatchSpecIndex(charRoot);
                if (specIdx < 0) continue;

                Transform headBone = FindDeepChild(charRoot, "Bip001 Head");
                if (headBone == null) continue;

                HaloSpec spec = Specs[specIdx];
                Mesh mesh = meshes[specIdx];
                Material mat = mats[specIdx];
                if (mesh == null || mat == null) continue;

                // 清空舊的空殼或偏移子物件，建立乾淨置中的 HaloVisual
                for (int c = t.childCount - 1; c >= 0; c--)
                    UnityEngine.Object.DestroyImmediate(t.GetChild(c).gameObject);

                GameObject visual = new GameObject(spec.charId + "_HaloVisual");
                visual.transform.SetParent(t, false);
                Quaternion rot = Quaternion.Euler(spec.meshLocalEuler);
                visual.transform.localRotation = rot;
                visual.transform.localScale = Vector3.one * spec.meshScale;

                // 抵銷 glb 網格內建的烘培偏移 (例如 Rio 的 (0, 0.223, 1.040))，讓光環幾何中心精準位於 HaloRoot 原點；
                // Wakamo 的自訂網格已將梅花圓環中心精準設於 (0, 0, 0)，不需再偏移
                if (spec.glbPath != null)
                {
                    Vector3 rotatedCenter = rot * (mesh.bounds.center * spec.meshScale);
                    visual.transform.localPosition = -rotatedCenter;
                }
                else
                {
                    visual.transform.localPosition = Vector3.zero;
                }

                MeshFilter mf = visual.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                MeshRenderer mr = visual.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                // 在 HaloRoot 掛載 CharacterHaloFollower 跟隨 Bip001 Head
                CharacterHaloFollower follower = t.GetComponent<CharacterHaloFollower>();
                if (follower == null) follower = t.gameObject.AddComponent<CharacterHaloFollower>();

                // Title 場景的角色姿勢是靜態烘培的，不浮動 (bobAmp = 0)
                float bobAmp = scene.name == "Title" ? 0f : 0.010f;
                follower.ConfigureFromCharacterSpace(headBone, charRoot, spec.offsetFromHead, Vector3.zero, bobAmp);

                count++;
            }
        }
        return count;
    }

    private static int MatchSpecIndex(Transform charRoot)
    {
        // 檢查自己與直系父層名稱 (涵蓋 CH0331 / Echelon_CH0331 / CH0187 / CH0334 / Echelon_CH0334 / CH0175 / Echelon_CH0175)
        string n = charRoot.name;
        for (int i = 0; i < Specs.Length; i++)
        {
            if (n.IndexOf(Specs[i].charId, StringComparison.OrdinalIgnoreCase) >= 0)
                return i;
        }
        return -1;
    }

    private static Transform FindDeepChild(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name) return t;
        }
        return null;
    }

    private static Mesh LoadGlbMesh(string glbPath)
    {
        GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
        if (go == null) return null;
        MeshFilter mf = go.GetComponentInChildren<MeshFilter>(true);
        return mf != null ? mf.sharedMesh : null;
    }

    private static void ConfigureWakamoTexture()
    {
        AssetDatabase.ImportAsset(WakamoTexPath, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(WakamoTexPath) as TextureImporter;
        if (imp == null) return;
        bool changed = false;
        if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
        if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
        if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (changed) imp.SaveAndReimport();
    }

    private static Mesh BuildOrUpdateWakamoMesh()
    {
        // 建立水平 (XZ 平面) 的雙面正方形薄片網格，寬度 0.36 (與 Rio/Toki/Arisu 的 ~0.29 圓環視覺大小一致，留出兩根長尖尾空間)
        // UV (0.5, 0.57) 對應圓環中心 (因為我們生成貼圖時將圓環上移 cy=0.14 留給下方長尾)，
        // 所以將網格頂點沿 Z 微調讓「梅花圓環中心」精準對準網格原點 (0, 0, 0)！
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(WakamoMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "CH0175_Wakamo_Halo_Mesh" };

        float half = 0.21f; // 總寬 0.42，圓環直徑約 0.42 * 0.44 = 0.185*2 = 0.37 含尖刺，圓環本體 ~0.185 非常貼近 BA 比例
        float zShift = -0.14f * half; // 讓梅花圓環中心精準落於 (0, 0, 0)，兩條長尾尖刺自然朝頭後方延伸

        mesh.Clear();
        mesh.vertices = new[]
        {
            new Vector3(-half, 0f, -half + zShift),
            new Vector3( half, 0f, -half + zShift),
            new Vector3( half, 0f,  half + zShift),
            new Vector3(-half, 0f,  half + zShift),
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f),
        };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, WakamoMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Material BuildOrUpdateMaterial(HaloSpec spec)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(spec.matPath);
        bool isNew = mat == null;
        if (isNew) mat = new Material(shader);
        else mat.shader = shader;

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.texPath);
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", spec.tint);
        mat.SetFloat("_Cull", 0f); // Double-sided，不論正視或俯視都完全可見

        if (spec.transparent)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.Transparent + 10;
        }
        else
        {
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Geometry;
        }

        if (isNew) AssetDatabase.CreateAsset(mat, spec.matPath);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolder(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
#endif
