#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// 蔚藍檔案風格 Buff / Debuff 狀態圖示重製工具 (Tools/STG/Rebuild Blue Archive Status Icons)：
// 以 4x4 超取樣反鋸齒 SDF 向量演算法重新繪製 256x256 高解析度戰術徽章，
// 徹底取代舊版粗黑線條剪貼畫，呈現乾淨俐落的藍白／緋紅戰術 UI 視覺：
// - Buff (_Up)：藍檔夏萊天青鈷藍漸層圓角斜切徽章 + 細緻白青內框 + 純白向量圖標 + 右下亮金雙上箭頭 (▲)
// - Debuff (_Down)：藍檔警戒緋紅漸層圓角斜切徽章 + 細緻粉白內框 + 純白向量圖標 + 右下純白雙下箭頭 (▼)
// - Stat_Damage：極簡斜向利劍 (攻擊力)
// - Stat_FireRate：三發交錯高速子彈 ＋ 速度流線 (射速)
// - Stat_MoveSpeed：流線翼形衝刺標誌 ＋ 風切速度線 (移速)
public static class StatusIconRedesignBuilder
{
    private const string Folder = "Assets/STG game/resources/UI/StatusIcons";
    private const int Size = 256;
    private const int Samples = 4;

    private enum StatGlyph
    {
        Damage,
        FireRate,
        MoveSpeed,
    }

    [MenuItem("Tools/STG/Rebuild Blue Archive Status Icons")]
    public static void RebuildAll()
    {
        if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);

        RenderIcon(StatGlyph.Damage, true, Folder + "/Stat_Damage_Up.png");
        RenderIcon(StatGlyph.Damage, false, Folder + "/Stat_Damage_Down.png");
        RenderIcon(StatGlyph.FireRate, true, Folder + "/Stat_FireRate_Up.png");
        RenderIcon(StatGlyph.FireRate, false, Folder + "/Stat_FireRate_Down.png");
        RenderIcon(StatGlyph.MoveSpeed, true, Folder + "/Stat_MoveSpeed_Up.png");
        RenderIcon(StatGlyph.MoveSpeed, false, Folder + "/Stat_MoveSpeed_Down.png");

        AssetDatabase.Refresh();
        EnsureSpriteImportSettings();
        Debug.Log("[StatusIconRedesignBuilder] 已完成 6 張蔚藍檔案戰術風格 Buff / Debuff UI 圖示重製");
    }

    private static void EnsureSpriteImportSettings()
    {
        string[] files =
        {
            "Stat_Damage_Up.png", "Stat_Damage_Down.png",
            "Stat_FireRate_Up.png", "Stat_FireRate_Down.png",
            "Stat_MoveSpeed_Up.png", "Stat_MoveSpeed_Down.png",
        };
        foreach (string f in files)
        {
            string path = Folder + "/" + f;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    private static void RenderIcon(StatGlyph glyph, bool isBuff, string assetPath)
    {
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[Size * Size];

        // 蔚藍檔案戰術色盤 (sRGB)
        Color bgTop = isBuff ? Hex(0x38BEFF) : Hex(0xFF4F6B);
        Color bgMid = isBuff ? Hex(0x1C84F2) : Hex(0xDC2645);
        Color bgBot = isBuff ? Hex(0x1158C7) : Hex(0x9E142E);
        Color rimColor = isBuff ? Hex(0xDDF8FF) : Hex(0xFFD9E0);
        Color cornerBg = isBuff ? Hex(0x0A3D94) : Hex(0x6E0B1E);
        Color arrowColor = isBuff ? Hex(0xFFE45E) : Hex(0xFFFFFF);
        Color outerBorder = isBuff ? Hex(0x0B3880) : Hex(0x630A1A);

        const float invSamples = 1f / (Samples * Samples);

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Color acc = Color.clear;
                for (int sy = 0; sy < Samples; sy++)
                {
                    float fy = (y + (sy + 0.5f) / Samples) / Size * 2f - 1f;
                    for (int sx = 0; sx < Samples; sx++)
                    {
                        float fx = (x + (sx + 0.5f) / Samples) / Size * 2f - 1f;
                        Color c = EvaluatePixel(fx, fy, glyph, isBuff, bgTop, bgMid, bgBot, rimColor, cornerBg, arrowColor, outerBorder);
                        // Premultiplied accumulation for clean edges
                        acc.r += c.r * c.a;
                        acc.g += c.g * c.a;
                        acc.b += c.b * c.a;
                        acc.a += c.a;
                    }
                }
                acc.a *= invSamples;
                if (acc.a > 0.0001f)
                {
                    float invA = 1f / (acc.a * Samples * Samples);
                    pixels[y * Size + x] = new Color(acc.r * invA, acc.g * invA, acc.b * invA, Mathf.Clamp01(acc.a));
                }
                else
                {
                    pixels[y * Size + x] = Color.clear;
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);
        File.WriteAllBytes(assetPath, png);
    }

    private static Color EvaluatePixel(
        float x, float y, StatGlyph glyph, bool isBuff,
        Color bgTop, Color bgMid, Color bgBot, Color rimColor, Color cornerBg, Color arrowColor, Color outerBorder)
    {
        // 微斜切 (藍檔戰術 UI 招牌輕微動感斜度 -6°)
        Vector2 p = new Vector2(x - y * 0.075f, y);

        // 1. 柔和外陰影
        float shadowSdf = SdfChamferBadge(p - new Vector2(0.02f, -0.05f), 0.78f, 0.78f, 0.19f);
        float shadowAlpha = Mathf.Clamp01(1f - Mathf.SmoothStep(-0.02f, 0.14f, shadowSdf)) * 0.32f;
        Color col = new Color(0.03f, 0.07f, 0.15f, shadowAlpha);

        // 2. 徽章主體 (圓角帶藍檔右上斜切角)
        float badgeSdf = SdfChamferBadge(p, 0.78f, 0.78f, 0.18f);
        if (badgeSdf < 0.035f)
        {
            float outerMask = SmoothCoverage(badgeSdf - 0.028f);
            col = AlphaBlend(col, new Color(outerBorder.r, outerBorder.g, outerBorder.b, outerMask));

            float bodyMask = SmoothCoverage(badgeSdf);
            if (bodyMask > 0f)
            {
                float gradT = Mathf.Clamp01((y + 0.78f) / 1.56f);
                Color body = gradT > 0.5f
                    ? Color.Lerp(bgMid, bgTop, (gradT - 0.5f) * 2f)
                    : Color.Lerp(bgBot, bgMid, gradT * 2f);

                // 藍檔上方玻璃斜向高光帶
                float glossBand = Mathf.SmoothStep(0.10f, 0.62f, y - x * 0.35f) * 0.22f;
                // 細微網點／科技斜線紋理
                float diagLine = Mathf.Sin((x - y) * 34f) * 0.5f + 0.5f;
                float techPattern = Mathf.SmoothStep(0.86f, 0.96f, diagLine) * 0.055f;
                body = Color.Lerp(body, Color.white, glossBand + techPattern);

                // 底部微暗穩定重心
                float bottomShade = Mathf.SmoothStep(-0.35f, -0.80f, y) * 0.18f;
                body = Color.Lerp(body, outerBorder, bottomShade);

                // 內部銳利高光細邊框 (約 3px)
                float innerRim = SmoothCoverage(Mathf.Abs(badgeSdf + 0.042f) - 0.015f);
                body = Color.Lerp(body, rimColor, innerRim * 0.85f);

                // 徽章左上小小藍檔裝飾斜塊
                float decoSdf = SdfRoundedBox(p - new Vector2(-0.56f, 0.61f), new Vector2(0.11f, 0.032f), 0.015f);
                float decoMask = SmoothCoverage(decoSdf);
                body = Color.Lerp(body, rimColor, decoMask * 0.70f);

                col = AlphaBlend(col, new Color(body.r, body.g, body.b, bodyMask));
            }
        }

        // 3. 中央純白戰術向量圖標 (稍微偏左上讓位給右下箭頭角標)
        Vector2 gp = (p - new Vector2(-0.07f, 0.06f)) / 0.54f;
        float glyphShadow = GlyphSdf(gp - new Vector2(0.05f, -0.08f), glyph);
        float glyphDist = GlyphSdf(gp, glyph);
        if (badgeSdf < 0f)
        {
            float gsMask = Mathf.Clamp01(1f - Mathf.SmoothStep(-0.02f, 0.12f, glyphShadow)) * 0.34f;
            col = AlphaBlend(col, new Color(outerBorder.r, outerBorder.g, outerBorder.b, gsMask));

            float gMask = SmoothCoverage(glyphDist * 0.54f);
            if (gMask > 0f)
            {
                // 圖標頂部純白、底部帶極淡冰藍/粉白層次
                Color gCol = Color.Lerp(rimColor, Color.white, Mathf.Clamp01(gp.y * 0.45f + 0.68f));
                col = AlphaBlend(col, new Color(gCol.r, gCol.g, gCol.b, gMask));
            }
        }

        // 4. 右下角俐落雙重箭頭角標 (▲ 增益 / ▼ 減益)
        Vector2 ap = p - new Vector2(0.46f, -0.46f);
        float pillSdf = SdfRoundedBox(ap, new Vector2(0.32f, 0.32f), 0.11f);
        float pillOuter = SmoothCoverage(pillSdf - 0.035f);
        if (pillOuter > 0f)
        {
            col = AlphaBlend(col, new Color(rimColor.r, rimColor.g, rimColor.b, pillOuter * 0.95f));
            float pillInner = SmoothCoverage(pillSdf);
            col = AlphaBlend(col, new Color(cornerBg.r, cornerBg.g, cornerBg.b, pillInner));

            // 雙重粗細俐落箭頭 (<< 或 >> 感)
            float dir = isBuff ? 1f : -1f;
            float ch1 = SdfChevron(ap - new Vector2(0f, 0.08f * dir), 0.18f, 0.10f, 0.052f, dir);
            float ch2 = SdfChevron(ap - new Vector2(0f, -0.09f * dir), 0.18f, 0.10f, 0.052f, dir);
            float chevronMask = SmoothCoverage(Mathf.Min(ch1, ch2));
            if (chevronMask > 0f)
            {
                col = AlphaBlend(col, new Color(arrowColor.r, arrowColor.g, arrowColor.b, chevronMask));
            }
        }

        return col;
    }

    // -------------------------------------------------------------------------
    // 三大屬性純白向量圖標 SDF
    // -------------------------------------------------------------------------
    private static float GlyphSdf(Vector2 p, StatGlyph glyph)
    {
        switch (glyph)
        {
            case StatGlyph.Damage: return SdfDamageCrosshair(p);
            case StatGlyph.FireRate: return SdfFireRateBullets(p);
            default: return SdfMoveSpeedWing(p);
        }
    }

    // 攻擊力 (Damage)：藍檔極簡扁平向量斜向利劍 (45° 朝右上揮刺，俐落劍鋒＋護手＋握柄劍首)
    private static float SdfDamageCrosshair(Vector2 p)
    {
        // 順時針轉 45°，讓局部 +X 朝右上 45° (劍尖朝右上、握柄在左下)
        const float c = 0.70710678f;
        Vector2 q = new Vector2((p.x + p.y) * c, (-p.x + p.y) * c);

        // 1. 劍身：俐落平滑銜接的雙刃長劍身 (x: -0.18 ~ +0.52，無倒鉤缺口，直順收束至劍尖)
        float bladeRect = SdfRoundedBox(q - new Vector2(0.17f, 0f), new Vector2(0.35f, 0.140f), 0.018f);
        // 劍尖：平滑接軌的銳利三角形劍鋒 (x: +0.50 ~ +0.96，底寬與劍身完全對齊)
        float bladeTip = SdfTriangle(q, new Vector2(0.50f, 0.126f), new Vector2(0.50f, -0.126f), new Vector2(0.96f, 0f)) - 0.014f;
        float blade = Mathf.Min(bladeRect, bladeTip);

        // 2. 劍身中央極細血槽凹痕 (增加高質感剪影層次，但保持 46px 小圖示下依然清晰)
        float fuller = SdfRoundedBox(q - new Vector2(0.16f, 0f), new Vector2(0.28f, 0.024f), 0.012f);
        blade = Mathf.Max(blade, -fuller);

        // 3. 戰術俐落護手 (寬度適中、兩端微削尖)
        float guard = SdfRoundedBox(q - new Vector2(-0.22f, 0f), new Vector2(0.085f, 0.36f), 0.035f);

        // 4. 握柄與菱形劍首 (x: -0.28 ~ -0.76)
        float grip = SdfRoundedBox(q - new Vector2(-0.50f, 0f), new Vector2(0.20f, 0.078f), 0.03f);
        Vector2 pommelP = q - new Vector2(-0.74f, 0f);
        float pommel = (Mathf.Abs(pommelP.x) + Mathf.Abs(pommelP.y)) * 0.70710678f - 0.105f;

        return Mathf.Min(Mathf.Min(blade, guard), Mathf.Min(grip, pommel));
    }

    // 射速 (FireRate)：三發錯落高速步槍彈頭斜飛 ＋ 後方疾速殘影條
    private static float SdfFireRateBullets(Vector2 p)
    {
        // 轉 36° 朝右上高速射出
        const float ang = -0.62f;
        float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
        Vector2 q = new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);

        float d = 10f;
        // 三發交錯子彈 (中上領先、左右略後)
        d = Mathf.Min(d, SdfBulletWithTrail(q - new Vector2(0.18f, 0.00f), 1.0f));
        d = Mathf.Min(d, SdfBulletWithTrail(q - new Vector2(-0.08f, 0.44f), 0.88f));
        d = Mathf.Min(d, SdfBulletWithTrail(q - new Vector2(-0.08f, -0.44f), 0.88f));
        return d;
    }

    private static float SdfBulletWithTrail(Vector2 p, float scale)
    {
        Vector2 q = p / scale;
        // 尖頭流線子彈本體 (朝 +X)
        float body = SdfRoundedBox(q - new Vector2(0.04f, 0f), new Vector2(0.24f, 0.135f), 0.05f);
        float tip = SdfTriangle(q, new Vector2(0.24f, 0.135f), new Vector2(0.24f, -0.135f), new Vector2(0.60f, 0f)) - 0.025f;
        float bullet = Mathf.Min(body, tip);
        // 彈殼後方短疾速線 (間隔一個俐落空隙)
        float trail = SdfRoundedBox(q - new Vector2(-0.56f, 0f), new Vector2(0.24f, 0.055f), 0.025f);
        return Mathf.Min(bullet, trail) * scale;
    }

    // 移速 (MoveSpeed)：藍檔風翼衝刺雙箭頭 ＋ 疾風氣流切線
    private static float SdfMoveSpeedWing(Vector2 p)
    {
        // 兩道銳利向右衝刺的流線箭矢 (>>)
        float a1 = SdfRightChevron(p - new Vector2(0.26f, 0.04f), 0.42f, 0.50f, 0.13f);
        float a2 = SdfRightChevron(p - new Vector2(-0.18f, 0.04f), 0.34f, 0.42f, 0.11f);
        // 上下三道疾風速度尾線
        float s1 = SdfRoundedBox(p - new Vector2(-0.58f, 0.42f), new Vector2(0.28f, 0.06f), 0.03f);
        float s2 = SdfRoundedBox(p - new Vector2(-0.68f, 0.04f), new Vector2(0.22f, 0.06f), 0.03f);
        float s3 = SdfRoundedBox(p - new Vector2(-0.52f, -0.34f), new Vector2(0.32f, 0.06f), 0.03f);
        return Mathf.Min(Mathf.Min(a1, a2), Mathf.Min(s1, Mathf.Min(s2, s3)));
    }

    // -------------------------------------------------------------------------
    // SDF Math Primitives
    // -------------------------------------------------------------------------
    private static float SdfChamferBadge(Vector2 p, float hw, float hh, float r)
    {
        float box = SdfRoundedBox(p, new Vector2(hw, hh), r);
        // 右上角與左下角輕微藍檔戰術 45° 切角
        float cutTR = (p.x + p.y) * 0.7071f - (hw + hh - 0.30f) * 0.7071f;
        return Mathf.Max(box, cutTR);
    }

    private static float SdfRoundedBox(Vector2 p, Vector2 b, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (b - Vector2.one * r);
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    private static float SdfSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    private static float SdfChevron(Vector2 p, float halfW, float height, float thickness, float dirY)
    {
        Vector2 apex = new Vector2(0f, height * 0.5f * dirY);
        Vector2 left = new Vector2(-halfW, -height * 0.5f * dirY);
        Vector2 right = new Vector2(halfW, -height * 0.5f * dirY);
        return Mathf.Min(SdfSegment(p, left, apex), SdfSegment(p, apex, right)) - thickness;
    }

    private static float SdfRightChevron(Vector2 p, float width, float halfH, float thickness)
    {
        Vector2 apex = new Vector2(width * 0.55f, 0f);
        Vector2 top = new Vector2(-width * 0.45f, halfH);
        Vector2 bot = new Vector2(-width * 0.45f, -halfH);
        return Mathf.Min(SdfSegment(p, top, apex), SdfSegment(p, apex, bot)) - thickness;
    }

    private static float SdfTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
        Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(
            Vector2.Min(new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                        new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
            new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    private static float SmoothCoverage(float sdf)
    {
        return Mathf.Clamp01(0.5f - sdf / 0.014f);
    }

    private static Color AlphaBlend(Color dst, Color src)
    {
        float outA = src.a + dst.a * (1f - src.a);
        if (outA < 1e-5f) return Color.clear;
        return new Color(
            (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
            (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
            (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
            outA);
    }

    private static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
#endif
