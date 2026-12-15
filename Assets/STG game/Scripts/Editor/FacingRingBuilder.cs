#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 角色腳下的面向光圈 (Tools/STG/Build Facing Ring)：
// 平貼地面的圓圈，面向那一側多一個尖角，一眼看出角色朝哪裡。
// 掛在玩家根物件底下跟著轉身，並由 PlayerFacingRing 元件與 STG/FacingRing Shader 即時同步護盾顏色與衝刺冷卻倒數。
// 戰鬥場景有未存的修改時只建貼圖與材質，不動場景；可重複執行
public static class FacingRingBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/Characters";
    private const string TexturePath = Folder + "/FacingRing.png";
    private const string MaterialPath = Folder + "/FacingRing.mat";
    private const string ShaderName = "STG/FacingRing";
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string RingName = "FacingRing";

    private const int TextureSize = 256;
    // 世界尺寸 (m)：角色碰撞體半徑約 3.3 m
    private const float RingRadius = 4.5f;
    private const float RingThickness = 0.45f;
    private const float PointerLength = 1.8f;
    private const float PointerHalfAngle = 22f;
    // 貼地高度：地板表面再略高一點，避免 Z-fighting (和其他地面警示一樣)
    private const float GroundHeight = 0.4f;
    private static readonly Color DefaultColor = new Color(0.14f, 0.72f, 1.00f, 0.68f);

    private static float QuadSize => 2f * (RingRadius + PointerLength);

    [MenuItem("Tools/STG/Build Facing Ring")]
    public static void Build()
    {
        Material material = BuildMaterial();

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[FacingRingBuilder] 戰鬥場景有未儲存的修改，只建立了貼圖與材質，沒有加到玩家身上");
            return;
        }

        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        PlayerLaser player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (player == null) player = root.GetComponentInChildren<PlayerLaser>(true);
        }

        if (player == null) Debug.LogWarning("[FacingRingBuilder] 戰鬥場景找不到玩家 (PlayerLaser)");
        else
        {
            AttachRing(player.transform, material);
            EditorSceneManager.SaveScene(scene);
        }

        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[FacingRingBuilder] 已建立面向光圈");
    }

    // 平放的 Quad：貼圖上方 = 根物件的前方 (Quad 繞 X 轉 90 度後，本地 +Y 朝前、正面朝上)
    private static void AttachRing(Transform player, Material material)
    {
        Transform ring = player.Find(RingName);
        if (ring == null)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = RingName;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            ring = quad.transform;
            ring.SetParent(player, false);
        }

        // 根物件有縮放 (角色放大)：換算成本地值，世界尺寸固定
        Vector3 scale = player.lossyScale;
        ring.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ring.localScale = Vector3.one * (QuadSize / Mathf.Max(0.0001f, scale.x));
        ring.localPosition = new Vector3(0f, (GroundHeight - player.position.y) / Mathf.Max(0.0001f, scale.y), 0f);

        MeshRenderer renderer = ring.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        PlayerFacingRing controller = ring.GetComponent<PlayerFacingRing>();
        if (controller == null) controller = ring.gameObject.AddComponent<PlayerFacingRing>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("ringRenderer").objectReferenceValue = renderer;
        so.FindProperty("playerPolarity").objectReferenceValue = player.GetComponent<PlayerPolarity>();
        so.FindProperty("playerMovement").objectReferenceValue = player.GetComponent<PlayerMovement>();
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Material BuildMaterial()
    {
        Texture2D texture = BuildTexture();
        Shader shader = Shader.Find(ShaderName);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", DefaultColor);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        else if (shader != null && material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", DefaultColor);
        material.SetFloat("_CooldownProgress", 1f);
        material.SetFloat("_ReadyFlash", 0f);
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    // 白色圖形 + 透明度 (每個像素 4×4 取樣做反鋸齒)。圖片中心 = 角色腳下，上方 = 前方
    private static Texture2D BuildTexture()
    {
        float metersPerPixel = QuadSize / TextureSize;
        float half = QuadSize * 0.5f;
        Color32[] pixels = new Color32[TextureSize * TextureSize];
        const int Samples = 4;
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                int covered = 0;
                for (int sy = 0; sy < Samples; sy++)
                {
                    for (int sx = 0; sx < Samples; sx++)
                    {
                        float px = (x + (sx + 0.5f) / Samples) * metersPerPixel - half;
                        float py = (y + (sy + 0.5f) / Samples) * metersPerPixel - half;
                        if (IsInside(new Vector2(px, py))) covered++;
                    }
                }

                byte alpha = (byte)Mathf.RoundToInt(255f * covered / (Samples * Samples));
                pixels[y * TextureSize + x] = new Color32(255, 255, 255, alpha);
            }
        }

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        System.IO.File.WriteAllBytes(TexturePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(TexturePath);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
    }

    // 圓環 + 前方 (+Y) 的尖角：尖角的底邊從圓環內緣長出來，看起來是圓圈往前凸出一角
    private static bool IsInside(Vector2 p)
    {
        float distance = p.magnitude;
        float inner = RingRadius - RingThickness;
        if (distance >= inner && distance <= RingRadius) return true;
        if (distance < inner) return false;

        float angle = PointerHalfAngle * Mathf.Deg2Rad;
        Vector2 left = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * inner;
        Vector2 right = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * inner;
        Vector2 tip = new Vector2(0f, RingRadius + PointerLength);
        return InTriangle(p, left, tip, right);
    }

    private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(p, a, b);
        float d2 = Cross(p, b, c);
        float d3 = Cross(p, c, a);
        bool negative = d1 < 0f || d2 < 0f || d3 < 0f;
        bool positive = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(negative && positive);
    }

    private static float Cross(Vector2 p, Vector2 a, Vector2 b)
    {
        return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
    }
}
#endif
