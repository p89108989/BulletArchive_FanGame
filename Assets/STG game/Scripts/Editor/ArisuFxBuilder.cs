#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Arisu 技能的外觀 (PlayerLoadoutBuilder 呼叫)，和 Binah / Toki 光束同一套卡通風格 (STG/ToonBeam)：
// F 綠色能量球、落地的環形光波；Q 的藍色光束 (不要波動，像 Binah 那種俐落的光炮)；翅膀 / 腳的藍色噴射火焰。
// BA 原作特效 (FX_CH0334_*) 是粒子 + 遺失的自訂 shader，不搬
public static class ArisuFxBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/Characters";
    private const string OrbPath = Folder + "/Arisu_BurstOrb.prefab";
    private const string WavePath = Folder + "/Arisu_BurstWave.prefab";
    private const string BeamPath = Folder + "/Arisu_FullBurstBeam.prefab";
    private const string FlamePath = Folder + "/Arisu_ThrusterFlame.prefab";
    private const string RingMeshPath = ToonBeamMaterials.Folder + "/Ring_Annulus.asset";
    private const string ConeMeshPath = ToonBeamMaterials.Folder + "/Flame_Cone.asset";
    private const string WaveMaterialPath = ToonBeamMaterials.Folder + "/Arisu_BurstWave.mat";
    private const string WaveFillMaterialPath = ToonBeamMaterials.Folder + "/Arisu_BurstWaveFill.mat";

    // F 的綠色 (藍 + 黃 = 綠，和 Rio / Toki 的 F 同色系)
    public static readonly ToonBeamMaterials.Palette Burst = new ToonBeamMaterials.Palette
    {
        core = new Color(0.92f, 1f, 0.9f),
        main = new Color(0.35f, 1f, 0.4f),
        edge = new Color(0.1f, 0.75f, 0.25f),
        outline = new Color(0.03f, 0.25f, 0.08f),
    };

    private static readonly Color WaveColor = new Color(0.45f, 1f, 0.5f, 0.9f);
    private static readonly Color WaveFillColor = new Color(0.45f, 1f, 0.5f, 0.18f);

    // 能量球：直徑 3 m 的綠色卡通光球
    private const float OrbDiameter = 3f;
    // Q 光束粗細 (m)：比 Toki 光束砲 (9 m) 細，按住連續照射
    private const float BeamWidth = 6f;
    private const float BeamBallDiameter = 8f;

    public static GameObject BuildOrb()
    {
        GameObject root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(OrbPath));
        try
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(root.transform, false);
            ball.transform.localScale = Vector3.one * OrbDiameter;
            SetupRenderer(ball.GetComponent<Renderer>(), ToonBeamMaterials.GetOrCreate("Arisu_BurstOrb", Burst, ToonBeamMaterials.NoAxis));
            return PrefabUtility.SaveAsPrefabAsset(root, OrbPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 環形光波：亮的外環 + 淡淡的內圈 (直徑 1，ShockwaveRing 依半徑縮放)，貼地稍微抬高避免和地板打架
    public static GameObject BuildWave()
    {
        GameObject root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(WavePath));
        try
        {
            Transform ring = new GameObject("Ring").transform;
            ring.SetParent(root.transform, false);
            ring.localPosition = new Vector3(0f, 0.3f, 0f);
            Renderer outer = AddMesh(ring, "Edge", GetOrCreateAnnulus(), TransparentUnlit(WaveMaterialPath, WaveColor));
            Renderer fill = AddMesh(ring, "Fill", GetOrCreateDisc(), TransparentUnlit(WaveFillMaterialPath, WaveFillColor));

            ShockwaveRing wave = root.AddComponent<ShockwaveRing>();
            SerializedObject settings = new SerializedObject(wave);
            settings.FindProperty("ring").objectReferenceValue = ring;
            SerializedProperty renderers = settings.FindProperty("renderers");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = outer;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = fill;
            settings.FindProperty("colorProperty").stringValue = "_BaseColor";
            settings.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, WavePath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Q 光束：藍色卡通光管，不加波動 (靜止的光管，粗細展開後就維持)
    public static GameObject BuildBeam()
    {
        Material beam = ToonBeamMaterials.GetOrCreate("Arisu_FullBurstBeam", ToonBeamMaterials.Laser, ToonBeamMaterials.AxisZ);
        Material ball = ToonBeamMaterials.GetOrCreate("Battle_LaserBall", ToonBeamMaterials.Laser, ToonBeamMaterials.NoAxis);
        return PerorozillaBeamBuilder.BuildToonBeam(BeamPath, beam, ball, BeamWidth, 1f, BeamBallDiameter).gameObject;
    }

    // 噴射火焰：沿 +Z 的藍色卡通圓錐 (長 1、底半徑 0.5)，掛在噴口節點底下，ThrusterFlames 依技能縮放
    public static GameObject BuildFlame()
    {
        GameObject root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(FlamePath));
        try
        {
            AddMesh(root.transform, "Cone", GetOrCreateCone(), ToonBeamMaterials.GetOrCreate("Arisu_ThrusterFlame", ToonBeamMaterials.Laser, ToonBeamMaterials.AxisZ, 0.4f, 0.3f, 0.05f));
            return PrefabUtility.SaveAsPrefabAsset(root, FlamePath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 一般子彈的一般混合版本：原本的 PlayerShot 是 4 倍亮度的加亮混合，黃色疊在淺藍場地 / 海上會加成白色，
    // Arisu 的子彈很粗所以特別明顯；改成一般混合才看得出藍 / 黃
    public static Material BuildSolidShotMaterial()
    {
        Material source = AssetDatabase.LoadAssetAtPath<Material>(PlayerShotMaterialPath);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(SolidShotMaterialPath);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, SolidShotMaterialPath);
        }
        else
        {
            material.CopyPropertiesFromMaterial(source);
        }

        material.SetColor("_BaseColor", new Color(SolidShotBrightness, SolidShotBrightness, SolidShotBrightness, SolidShotOpacity));
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        EditorUtility.SetDirty(material);
        return material;
    }

    private const string PlayerShotMaterialPath = "Assets/STG game/resources/prefab/PlayerShot.mat";
    private const string SolidShotMaterialPath = "Assets/STG game/resources/prefab/PlayerShot_Solid.mat";
    private const float SolidShotBrightness = 1.2f;
    // 光暈貼圖的透明度很低，一般混合時要放大才不會太淡
    private const float SolidShotOpacity = 4f;

    private static Renderer AddMesh(Transform parent, string name, Mesh mesh, Material material)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = child.AddComponent<MeshRenderer>();
        SetupRenderer(renderer, material);
        return renderer;
    }

    private static void SetupRenderer(Renderer renderer, Material material)
    {
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    // URP Unlit 半透明 (光波淡出改 _BaseColor 的透明度)，不寫深度
    private static Material TransparentUnlit(string path, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", color);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetFloat("_Cull", (float)CullMode.Off);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    private const int Segments = 64;

    // 平面環 (XZ 平面，外徑 0.5、內徑 0.44)
    private static Mesh GetOrCreateAnnulus() => SaveMesh(RingMeshPath, "Ring_Annulus", BuildRing(0.44f, 0.5f));

    // 平面圓盤 (內圈淡淡的填色)
    private static Mesh GetOrCreateDisc() => SaveMesh(ToonBeamMaterials.Folder + "/Ring_Disc.asset", "Ring_Disc", BuildRing(0f, 0.44f));

    private static Mesh BuildRing(float inner, float outer)
    {
        Vector3[] vertices = new Vector3[(Segments + 1) * 2];
        Vector3[] normals = new Vector3[vertices.Length];
        int[] triangles = new int[Segments * 6];
        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            vertices[i * 2] = direction * inner;
            vertices[i * 2 + 1] = direction * outer;
            normals[i * 2] = Vector3.up;
            normals[i * 2 + 1] = Vector3.up;
        }

        for (int i = 0; i < Segments; i++)
        {
            int a = i * 2;
            int t = i * 6;
            triangles[t] = a;
            triangles[t + 1] = a + 3;
            triangles[t + 2] = a + 1;
            triangles[t + 3] = a;
            triangles[t + 4] = a + 2;
            triangles[t + 5] = a + 3;
        }

        Mesh mesh = new Mesh { vertices = vertices, normals = normals, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }

    // 圓錐：底面在 z = 0 (半徑 0.5)、尖端在 z = 1，法線朝外 (卡通描邊往外推)
    private static Mesh GetOrCreateCone()
    {
        Vector3[] vertices = new Vector3[(Segments + 1) * 2];
        Vector3[] normals = new Vector3[vertices.Length];
        int[] triangles = new int[Segments * 3];
        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Vector3 normal = (radial + new Vector3(0f, 0f, 0.5f)).normalized;
            vertices[i * 2] = radial * 0.5f;
            vertices[i * 2 + 1] = new Vector3(0f, 0f, 1f);
            normals[i * 2] = normal;
            normals[i * 2 + 1] = normal;
        }

        for (int i = 0; i < Segments; i++)
        {
            triangles[i * 3] = i * 2;
            triangles[i * 3 + 1] = i * 2 + 1;
            triangles[i * 3 + 2] = i * 2 + 2;
        }

        Mesh mesh = new Mesh { vertices = vertices, normals = normals, triangles = triangles };
        mesh.RecalculateBounds();
        return SaveMesh(ConeMeshPath, "Flame_Cone", mesh);
    }

    private static Mesh SaveMesh(string path, string name, Mesh built)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh();
            AssetDatabase.CreateAsset(mesh, path);
        }

        mesh.Clear();
        mesh.name = name;
        mesh.vertices = built.vertices;
        mesh.normals = built.normals;
        mesh.triangles = built.triangles;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        Object.DestroyImmediate(built);
        return mesh;
    }
}
#endif
