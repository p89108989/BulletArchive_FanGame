using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 1. 升級全場 12 個地面警示區材質為 STG/TacticalWarningFlow（流光質感），完整保留各材質原本配色、極性變色與貼圖。
/// 2. 產出 4 張 4x4 超採樣（64x64）蔚藍檔案風格自訂滑鼠游標至 Resources/Cursors/：
///    - Cursor_MenuArrow.png：參考使用者示意圖的雙色天藍動畫風箭頭（標題、選角、暫停與結算介面）
///    - Cursor_Crosshair_Blue.png：藍色護盾極性戰術準心
///    - Cursor_Crosshair_Yellow.png：黃色護盾極性戰術準心
///    - Cursor_Crosshair_Neutral.png：護盾暫時失效時之白銀戰術準心
/// </summary>
public static class WarningAndCursorBuilder
{
    private const string CursorDir = "Assets/STG game/Resources/Cursors";

    private struct WarningSpec
    {
        public string path;
        public float sheenStrength;
        public float sheenSpeed;
        public float sheenScale;
        public float stripeStrength;
        public float stripeScale;
        public float pulseAmp;

        public WarningSpec(string path, float sheenStrength, float sheenSpeed, float sheenScale, float stripeStrength, float stripeScale, float pulseAmp)
        {
            this.path = path;
            this.sheenStrength = sheenStrength;
            this.sheenSpeed = sheenSpeed;
            this.sheenScale = sheenScale;
            this.stripeStrength = stripeStrength;
            this.stripeScale = stripeScale;
            this.pulseAmp = pulseAmp;
        }
    }

    private static readonly WarningSpec[] WarningMaterials =
    {
        // 圓形落點警示（AreaStrike / 水球 / 迫擊砲 / 雷射追蹤圈）
        new WarningSpec("Assets/STG game/resources/prefab/AreaStrike/AreaStrike_Fill.mat",            0.85f, 3.0f, 0.48f, 0.24f, 1.9f, 0.08f),
        new WarningSpec("Assets/STG game/resources/prefab/AreaStrike/AreaStrike_Ring.mat",            0.95f, 3.6f, 0.55f, 0.00f, 1.0f, 0.06f),

        // 坦克／Boss 共用長條警示（支援 MaterialPropertyBlock 紅／藍／黃變色）
        new WarningSpec("Assets/STG game/resources/prefab/Tank/LaneWarning.mat",                      0.82f, 3.2f, 0.42f, 0.22f, 1.8f, 0.07f),

        // 氣墊船長條與環形警示
        new WarningSpec("Assets/STG game/resources/prefab/HoverCraft/HoverShip_LaneWarning.mat",      0.85f, 3.2f, 0.42f, 0.24f, 1.8f, 0.08f),
        new WarningSpec("Assets/STG game/resources/prefab/HoverCraft/HoverShip_RingWarning_Fill.mat", 0.88f, 3.0f, 0.40f, 0.24f, 1.7f, 0.08f),
        new WarningSpec("Assets/STG game/resources/prefab/HoverCraft/HoverShip_RingWarning_Outline.mat", 0.68f, 2.6f, 0.40f, 0.12f, 1.6f, 0.06f),

        // 盾兵扇形散彈警示
        new WarningSpec("Assets/STG game/resources/prefab/ShieldTrooper/ConeWarning_Area.mat",        0.68f, 2.8f, 0.48f, 0.18f, 2.0f, 0.06f),
        new WarningSpec("Assets/STG game/resources/prefab/ShieldTrooper/ConeWarning_Fill.mat",        0.90f, 3.4f, 0.50f, 0.26f, 2.0f, 0.08f),

        // Binah 光炮與衝鋒長條警示
        new WarningSpec("Assets/STG game/resources/prefab/BinahFX/Binah_CannonWarning.mat",           0.68f, 2.8f, 0.36f, 0.16f, 1.6f, 0.06f),
        new WarningSpec("Assets/STG game/resources/prefab/BinahFX/Binah_CannonWarningFill.mat",       0.92f, 3.6f, 0.42f, 0.26f, 1.7f, 0.09f),
        new WarningSpec("Assets/STG game/resources/prefab/BinahFX/Binah_LaneWarning.mat",             0.68f, 2.8f, 0.36f, 0.16f, 1.6f, 0.06f),
        new WarningSpec("Assets/STG game/resources/prefab/BinahFX/Binah_LaneWarningFill.mat",         0.92f, 3.6f, 0.42f, 0.26f, 1.7f, 0.09f),
    };

    [MenuItem("Tools/STG/Upgrade Warning Flow And Build Cursors")]
    public static void BuildAll()
    {
        UpgradeWarningMaterials();
        BuildAllCursors();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[WarningAndCursorBuilder] Upgraded 12 warning materials to STG/TacticalWarningFlow and generated 4 Blue Archive cursors in Resources/Cursors/.");
    }

    private static void UpgradeWarningMaterials()
    {
        Shader shader = Shader.Find("STG/TacticalWarningFlow");
        if (shader == null)
            throw new System.InvalidOperationException("Shader 'STG/TacticalWarningFlow' not found!");

        foreach (WarningSpec spec in WarningMaterials)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(spec.path);
            if (mat == null) continue;

            // 完整保留原材質的顏色與貼圖（包含 null 貼圖以通過 HoverShipBuildTests）
            Color baseColor = mat.HasProperty("_BaseColor")
                ? mat.GetColor("_BaseColor")
                : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : new Color(1f, 0.1f, 0.05f, 0.4f));
            Texture baseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;

            mat.shader = shader;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetFloat("_SheenStrength", spec.sheenStrength);
            mat.SetFloat("_SheenSpeed", spec.sheenSpeed);
            mat.SetFloat("_SheenScale", spec.sheenScale);
            mat.SetFloat("_StripeStrength", spec.stripeStrength);
            mat.SetFloat("_StripeScale", spec.stripeScale);
            mat.SetFloat("_StripeSpeed", 1.8f);
            mat.SetFloat("_PulseAmp", spec.pulseAmp);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
        }
    }

    private static void BuildAllCursors()
    {
        EnsureFolder(CursorDir);

        // 1. 標題／選角／選單：蔚藍檔案夏萊風格雙色藍動畫箭頭（參考使用者附圖造型）
        SaveCursorPng(CursorDir + "/Cursor_MenuArrow.png", 64, RenderMenuArrowPixel);

        // 2. 戰鬥準心（藍護盾極性）：夏萊亮天藍＋深藏青外框＋白亮準心點
        SaveCursorPng(CursorDir + "/Cursor_Crosshair_Blue.png", 64,
            (u, v) => RenderCrosshairPixel(u, v,
                mainColor: new Color(0.14f, 0.72f, 1.00f),
                highlightColor: new Color(0.68f, 0.95f, 1.00f),
                outlineColor: new Color(0.05f, 0.14f, 0.28f)));

        // 3. 戰鬥準心（黃護盾極性）：蔚藍耀眼琥珀金＋深棕藏青外框＋白亮準心點
        SaveCursorPng(CursorDir + "/Cursor_Crosshair_Yellow.png", 64,
            (u, v) => RenderCrosshairPixel(u, v,
                mainColor: new Color(1.00f, 0.76f, 0.12f),
                highlightColor: new Color(1.00f, 0.96f, 0.62f),
                outlineColor: new Color(0.20f, 0.12f, 0.03f)));

        // 4. 戰鬥準心（護盾暫時失效中性狀態）：清爽白銀＋深藏青外框
        SaveCursorPng(CursorDir + "/Cursor_Crosshair_Neutral.png", 64,
            (u, v) => RenderCrosshairPixel(u, v,
                mainColor: new Color(0.84f, 0.90f, 0.96f),
                highlightColor: new Color(1.00f, 1.00f, 1.00f),
                outlineColor: new Color(0.08f, 0.14f, 0.22f)));
    }

    // ==================== 4x4 超採樣游標繪製 ====================

    private static void SaveCursorPng(string assetPath, int size, System.Func<float, float, Color> pixelFunc)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];

        // 4x4 超採樣抗鋸齒；Unity Texture2D y=0 在最下方，故將 y 翻轉使 v=0 在最上方（與螢幕座標／Hotspot 一致）
        const int ss = 4;
        const float invSS = 1f / (ss * ss);

        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float rSum = 0f, gSum = 0f, bSum = 0f, aSum = 0f;
                for (int sy = 0; sy < ss; sy++)
                {
                    float screenY = (size - 1 - py) + (sy + 0.5f) / ss;
                    float v = screenY / size; // 0 = top, 1 = bottom
                    for (int sx = 0; sx < ss; sx++)
                    {
                        float screenX = px + (sx + 0.5f) / ss;
                        float u = screenX / size; // 0 = left, 1 = right
                        Color c = pixelFunc(u, v);
                        // 預乘 Alpha 累加避免邊緣黑邊
                        rSum += c.r * c.a;
                        gSum += c.g * c.a;
                        bSum += c.b * c.a;
                        aSum += c.a;
                    }
                }

                float a = aSum * invSS;
                Color finalCol = a > 1e-4f
                    ? new Color(Mathf.Clamp01(rSum / aSum), Mathf.Clamp01(gSum / aSum), Mathf.Clamp01(bSum / aSum), Mathf.Clamp01(a))
                    : new Color(0f, 0f, 0f, 0f);
                pixels[py * size + px] = finalCol;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Cursor;
            imp.isReadable = true;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
    }

    /// <summary>
    /// 蔚藍檔案動畫風藍色箭頭（嚴格參考使用者示意圖：圓潤紙飛機式雙色箭頭，左上角尖端為 Hotspot (5,5)，
    /// 右上切面淺冰青、左下切面亮夏萊藍，搭配俐落深藏青動漫描邊與細緻高光）。
    /// </summary>
    private static Color RenderMenuArrowPixel(float u, float v)
    {
        // 正規化座標 p ∈ [0, 1]（(0,0) 左上角）
        Vector2 p = new Vector2(u, v);

        // 紙飛機／滑鼠箭頭的 4 個主控制點（與使用者草圖角度完全吻合：尖端左上、左右翼飽滿圓角、尾端內凹）
        Vector2 tip = new Vector2(0.095f, 0.095f);
        Vector2 rightWing = new Vector2(0.68f, 0.42f);
        Vector2 notch = new Vector2(0.41f, 0.46f);
        Vector2 leftWing = new Vector2(0.32f, 0.72f);

        // 以兩個圓角三角形（左上-右翼-凹口 + 左上-凹口-左翼）聯集形成流暢圓潤的動畫箭頭外型
        float roundR = 0.045f;
        float dRightHalf = SdTriangle(p, tip, rightWing, notch) - roundR;
        float dLeftHalf = SdTriangle(p, tip, notch, leftWing) - roundR;
        float dBody = Mathf.Min(dRightHalf, dLeftHalf);

        // 柔和陰影（往右下方微微偏移，增加介面漂浮感）
        Vector2 ps = p - new Vector2(0.025f, 0.032f);
        float dShadow = Mathf.Min(SdTriangle(ps, tip, rightWing, notch), SdTriangle(ps, tip, notch, leftWing)) - roundR;

        // 描邊寬度與顏色
        float outlineWidth = 0.028f;
        Color outlineCol = new Color(0.06f, 0.17f, 0.34f, 1f); // 深夏萊藏青描邊

        // 判斷像素在中脊線（tip -> notch）的哪一側，切出雙色折紙動畫明暗面！
        Vector2 spine = (notch - tip).normalized;
        Vector2 rel = p - tip;
        float cross = spine.x * rel.y - spine.y * rel.x; // < 0 為右上亮面，>= 0 為左下主藍面
        float along = Mathf.Clamp01(Vector2.Dot(rel, spine) / (notch - tip).magnitude);

        // 右上亮面：清透冰天青漸層（由尖端亮白青過渡到柔和冰藍）
        Color topFacet = Color.Lerp(new Color(0.76f, 0.96f, 1.00f), new Color(0.42f, 0.86f, 0.99f), along);
        // 左下主面：鮮明夏萊戰術藍漸層
        Color botFacet = Color.Lerp(new Color(0.14f, 0.72f, 1.00f), new Color(0.05f, 0.48f, 0.90f), along);

        // 沿著中脊與上緣加上一條細緻動漫高光
        Color fillCol = cross < 0f ? topFacet : botFacet;
        float bevelGlint = Mathf.Exp(-Mathf.Pow((dBody + 0.032f) / 0.018f, 2f)) * (cross < 0f ? 0.38f : 0.16f);
        float spineGlint = Mathf.Exp(-Mathf.Pow(cross / 0.014f, 2f)) * (1f - along * 0.5f) * 0.25f;
        fillCol = Color.Lerp(fillCol, Color.white, Mathf.Clamp01(bevelGlint + spineGlint));

        // 合成順序：陰影 → 深藏青描邊 → 內部雙色填充
        Color outCol = new Color(0f, 0f, 0f, 0f);
        if (dShadow < 0.035f)
        {
            float sa = SmoothStep(0.035f, -0.01f, dShadow) * 0.26f;
            outCol = new Color(0.03f, 0.10f, 0.22f, sa);
        }

        if (dBody < outlineWidth)
        {
            float oa = SmoothStep(outlineWidth, outlineWidth - 0.010f, dBody);
            outCol = AlphaOver(outCol, new Color(outlineCol.r, outlineCol.g, outlineCol.b, oa));
        }

        if (dBody < 0.005f)
        {
            float fa = SmoothStep(0.005f, -0.006f, dBody);
            outCol = AlphaOver(outCol, new Color(fillCol.r, fillCol.g, fillCol.b, fa));
        }

        return outCol;
    }

    /// <summary>
    /// 蔚藍檔案戰術準心（參考使用者圓圈＋十字草圖，強化中心瞄準視線、加入細緻深色描邊與 45° 戰術刻度，
    /// 讓藍／黃極性在亮青色白天甲板與黃昏沙漠皆清晰俐落）。
    /// </summary>
    private static Color RenderCrosshairPixel(float u, float v, Color mainColor, Color highlightColor, Color outlineColor)
    {
        // 以 (0.5, 0.5) 為圓心（對應 Hotspot (32, 32)），單位化到 [-1, 1]
        float x = (u - 0.5f) * 2f;
        float y = (v - 0.5f) * 2f;
        float r = Mathf.Sqrt(x * x + y * y);
        float ax = Mathf.Abs(x);
        float ay = Mathf.Abs(y);

        // 1. 主圓環（加粗線條讓高速彈幕戰中一眼清楚定位：半徑 0.46，半線寬 0.064）
        float dRing = Mathf.Abs(r - 0.46f) - 0.064f;

        // 2. 四向十字準線（加粗俐落十字，中心保留微小透氣空隙讓瞄準點精準不遮擋）
        float dLineH = SdBox(new Vector2(ax - 0.53f, ay), new Vector2(0.35f, 0.056f)) - 0.012f;
        float dLineV = SdBox(new Vector2(ax, ay - 0.53f), new Vector2(0.056f, 0.35f)) - 0.012f;

        // 3. 中心精準圓點（略微加大，白核更清楚）
        float dCenterDot = r - 0.090f;

        // 4. 45° 加粗戰術小刻度（緊貼圓環外側 r=0.60）
        float diag = Mathf.Abs(ax - ay) * 0.7071f;
        float diagAlong = (ax + ay) * 0.7071f;
        float dCornerTicks = SdBox(new Vector2(diagAlong - 0.60f, diag), new Vector2(0.062f, 0.032f)) - 0.008f;

        float dShape = Mathf.Min(Mathf.Min(dRing, Mathf.Min(dLineH, dLineV)), Mathf.Min(dCenterDot, dCornerTicks));
        float outlineWidth = 0.052f;

        Color outCol = new Color(0f, 0f, 0f, 0f);

        // 柔和極性外暈光（讓準心在暗色與亮色背景皆有能量感）
        if (dShape < 0.14f)
        {
            float ga = SmoothStep(0.14f, 0.0f, dShape) * 0.28f;
            outCol = new Color(mainColor.r, mainColor.g, mainColor.b, ga);
        }

        // 高對比深色外描邊（確保白天亮青色地板上 100% 銳利清楚！）
        if (dShape < outlineWidth)
        {
            float oa = SmoothStep(outlineWidth, outlineWidth - 0.020f, dShape);
            outCol = AlphaOver(outCol, new Color(outlineColor.r, outlineColor.g, outlineColor.b, oa * 0.94f));
        }

        // 主色填充 + 內核心亮白高光
        if (dShape < 0.012f)
        {
            float fa = SmoothStep(0.012f, -0.012f, dShape);
            // 越靠線條中心越亮，中心點為純白核心
            float coreMix = SmoothStep(0.0f, -0.030f, dShape);
            Color fillCol = Color.Lerp(mainColor, highlightColor, coreMix * 0.78f);
            if (dCenterDot < 0.01f)
                fillCol = Color.Lerp(highlightColor, Color.white, 0.85f);
            outCol = AlphaOver(outCol, new Color(fillCol.r, fillCol.g, fillCol.b, fa));
        }

        return outCol;
    }

    private static Color AlphaOver(Color dst, Color src)
    {
        float outA = src.a + dst.a * (1f - src.a);
        if (outA <= 1e-5f) return new Color(0f, 0f, 0f, 0f);
        return new Color(
            (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
            (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
            (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
            outA);
    }

    private static float SdBox(Vector2 p, Vector2 b)
    {
        Vector2 d = new Vector2(Mathf.Abs(p.x) - b.x, Mathf.Abs(p.y) - b.y);
        return Mathf.Sqrt(Mathf.Max(d.x, 0f) * Mathf.Max(d.x, 0f) + Mathf.Max(d.y, 0f) * Mathf.Max(d.y, 0f))
             + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
    }

    private static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
        Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(
            Vector2.Min(
                new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
            new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    private static float SmoothStep(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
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
