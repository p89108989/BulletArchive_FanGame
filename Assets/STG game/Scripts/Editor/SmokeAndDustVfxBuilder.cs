#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 統一升級並區分三類煙塵特效 (Tools/STG/Upgrade All Smoke And Dust VFX)：
// 1. 爆炸類 (EnemyExplosion / AreaStrike / Boss_VanishSmoke)：
//    - EnemyExplosion & AreaStrike：高能量動漫賽璐璐爆炎 (銳利火舌雲團 + 瞬閃核心 + 濃郁熱炭灰翻騰硝煙 + 銳利拉長火星 + 衝擊光環)
//    - Boss_VanishSmoke：乾淨俐落的銀白動漫瞬移煙團 (Poof)
// 2. 掉落/落地類 (HealPack / BuffBox / EnergyBox / Turret_RespawnFx / Tank)：
//    - 道具掉落 (HealPack / BuffBox / EnergyBox / Turret_RespawnFx)：升級 STG/ToonDust 蓬鬆奶油白雲團 + 輕盈擴散節奏 (完全保留綠色光柱 FxBeamDrop)
//    - 戰車重落地 (Tank)：厚重物理揚塵 (無黑框日光沙米雲團 + 稜角碎石片 + 地面衝擊塵環，無火焰/無黑煙)
// 3. 導彈尾煙類 (StrikeMissile / HoverShip_BarrageMissile_01..05 / BayMissile / BigMissile_02 / MortarShell)：
//    - 空氣動力學白藍細緻凝結尾流 (柔順細長、帶微弱氣流擾動) + 噴口橘白高溫尾焰 (JetFlame)
public static class SmokeAndDustVfxBuilder
{
    private const string VfxFolder = "Assets/STG game/resources/prefab/SmokeVFX";
    private const string CloudPuffPath = "Assets/STG game/resources/prefab/SkillFX/Anime_CloudPuff_Tex.asset";
    private const string EnergyRingPath = "Assets/STG game/resources/prefab/SkillFX/Anime_EnergyRing_Tex.asset";
    private const string RockShardPath = "Assets/STG game/resources/prefab/Perorozilla/Peroro_RockShard_Tex.asset";

    private const string EnemyExplosionPath = "Assets/STG game/resources/prefab/EnemyExplosion.prefab";
    private const string AreaStrikePath = "Assets/STG game/resources/prefab/AreaStrike.prefab";
    private const string BossVanishSmokePath = "Assets/STG game/resources/prefab/Boss_VanishSmoke.prefab";
    private const string BinahFineSmokePath = "Assets/STG game/resources/prefab/WaterFX/FX_FineSmoke.prefab";
    private const string TokiArmorShellMatPath = "Assets/STG game/resources/prefab/CharacterS/CH0187_Materials/CH0187_Machine_Shell.mat";
    private const string TankPrefabPath = "Assets/STG game/resources/prefab/Tank.prefab";
    private const string HealPackPath = "Assets/STG game/resources/prefab/HealPack/HealPack.prefab";
    private const string BuffBoxPath = "Assets/STG game/resources/prefab/HealPack/BuffBox.prefab";
    private const string EnergyBoxPath = "Assets/STG game/resources/prefab/Perorozilla/EnergyBox.prefab";
    private const string TurretRespawnPath = "Assets/STG game/resources/prefab/HealPack/Turret_RespawnFx.prefab";
    private const string HealPackDustMatPath = "Assets/STG game/resources/prefab/HealPack/Fx_Dust.mat";
    private const string StrikeMissilePath = "Assets/STG game/resources/prefab/StrikeMissile.prefab";

    private static readonly string[] BarrageMissilePaths =
    {
        "Assets/STG game/resources/prefab/HoverCraft/HoverShip_BarrageMissile_01.prefab",
        "Assets/STG game/resources/prefab/HoverCraft/HoverShip_BarrageMissile_02.prefab",
        "Assets/STG game/resources/prefab/HoverCraft/HoverShip_BarrageMissile_03.prefab",
        "Assets/STG game/resources/prefab/HoverCraft/HoverShip_BarrageMissile_04.prefab",
        "Assets/STG game/resources/prefab/HoverCraft/HoverShip_BarrageMissile_05.prefab",
    };
    private const string BayMissilePath = "Assets/STG game/resources/prefab/HoverCraft/HoverShip_BayMissile.prefab";
    private const string BigMissilePath = "Assets/STG game/resources/prefab/HoverCraft/HoverShip_BigMissile_02.prefab";
    private const string MortarShellPath = "Assets/STG game/resources/prefab/HoverCraft/HoverShip_MortarShell.prefab";

    private struct SharedAssets
    {
        public Material exploFlameMat;
        public Material exploSootMat;
        public Material exploSparkMat;
        public Material exploFlashMat;
        public Material exploRingMat;
        public Material vanishCloudMat;
        public Material binahDeathSandMat;
        public Material defeatSparkleMat;

        public Material heavyDustMat;
        public Material heavyPlumeMat;
        public Material heavyDebrisMat;
        public Material heavyRingMat;

        public Material contrailMat;
        public Material jetFlameMat;
    }

    [MenuItem("Tools/STG/Upgrade All Smoke And Dust VFX")]
    public static void UpgradeAll()
    {
        EnsureFolder(VfxFolder);

        SharedAssets assets = BuildAllTexturesAndMaterials();

        // 1. 爆炸與 Boss 退場死亡煙塵類
        UpgradeExplosionPrefab(EnemyExplosionPath, isAreaStrike: false, assets);
        UpgradeExplosionPrefab(AreaStrikePath, isAreaStrike: true, assets);
        UpgradeBossVanishSmoke(assets);
        UpgradeBinahDeathSmoke(assets);

        // 2. 掉落 / 落地類
        UpgradeItemDropDustMaterial();
        UpgradeItemDropPrefab(HealPackPath, new Color(0.95f, 1.00f, 0.97f, 0.94f), new Color(0.84f, 0.99f, 0.91f, 0.90f));
        UpgradeItemDropPrefab(BuffBoxPath, new Color(1.00f, 0.99f, 0.92f, 0.94f), new Color(1.00f, 0.93f, 0.78f, 0.90f));
        UpgradeItemDropPrefab(EnergyBoxPath, new Color(0.94f, 0.99f, 1.00f, 0.94f), new Color(0.82f, 0.95f, 1.00f, 0.90f));
        UpgradeItemDropPrefab(TurretRespawnPath, new Color(1.00f, 0.94f, 0.98f, 0.92f), new Color(0.98f, 0.84f, 0.93f, 0.88f));
        UpgradeTankLandingDust(assets);
        UpgradeTokiArmorShellShader();

        // 3. 導彈尾煙類
        UpgradeStrikeMissile(assets);
        foreach (string path in BarrageMissilePaths)
            UpgradeHoverShipMissile(path, nozzleZ: -7.0f, trailMin: 2.3f, trailMax: 3.7f, rateDist: 1.40f, rateTime: 28f, lifeMin: 0.55f, lifeMax: 0.90f, flameSize: 2.8f, flameLen: 2.8f, assets);
        UpgradeHoverShipMissile(BayMissilePath, nozzleZ: -3.6f, trailMin: 1.7f, trailMax: 2.8f, rateDist: 1.55f, rateTime: 26f, lifeMin: 0.45f, lifeMax: 0.80f, flameSize: 1.9f, flameLen: 2.6f, assets);
        UpgradeHoverShipMissile(MortarShellPath, nozzleZ: -3.2f, trailMin: 1.6f, trailMax: 2.7f, rateDist: 1.45f, rateTime: 24f, lifeMin: 0.45f, lifeMax: 0.78f, flameSize: 1.6f, flameLen: 2.5f, assets);
        UpgradeHoverShipMissile(BigMissilePath, nozzleZ: -34.8f, trailMin: 9.0f, trailMax: 15.0f, rateDist: 0.46f, rateTime: 32f, lifeMin: 0.95f, lifeMax: 1.50f, flameSize: 12.5f, flameLen: 3.0f, assets);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SmokeAndDustVfxBuilder] 已完成三大類煙塵特效差異化升級 (爆炸 / 掉落落地 / 導彈尾煙)。");
    }

    // =========================================================================
    // 1. 程序化高質感動漫貼圖 & 材質建立
    // =========================================================================

    private static SharedAssets BuildAllTexturesAndMaterials()
    {
        Texture2D flameTex = GenerateExploFlameBurstTexture(VfxFolder + "/Explo_FlameBurst_Tex.asset", 256);
        Texture2D sootTex = GenerateExploSootCloudTexture(VfxFolder + "/Explo_SootCloud_Tex.asset", 256);
        Texture2D sparkTex = GenerateHorizontalSparkTexture(VfxFolder + "/Explo_EmberSpark_Tex.asset", 128, 64);
        Texture2D flashTex = GenerateStarFlashTexture(VfxFolder + "/Explo_FlashCore_Tex.asset", 256);
        Texture2D contrailTex = GenerateContrailWispTexture(VfxFolder + "/Missile_Contrail_Tex.asset", 256);
        Texture2D jetFlameTex = GenerateHorizontalJetFlameTexture(VfxFolder + "/Missile_JetFlame_Tex.asset", 128, 64);
        Texture2D crispDustTex = GenerateCrispSandDustTexture(VfxFolder + "/Drop_SandPuff_Tex.asset", 256);

        Texture2D cloudPuffTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudPuffPath);
        if (cloudPuffTex == null) cloudPuffTex = sootTex;
        Texture2D energyRingTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnergyRingPath);
        Texture2D rockShardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RockShardPath);

        SharedAssets a = new SharedAssets();
        // 爆炸類
        a.exploFlameMat = CreateParticleMat(VfxFolder + "/Explo_FlameBurst.mat", flameTex, new Color(1.26f, 1.20f, 1.12f, 1f), additive: false, queueOffset: 12, softFade: 0.45f);
        a.exploSootMat = CreateParticleMat(VfxFolder + "/Explo_SootCloud.mat", sootTex, new Color(1.05f, 1.05f, 1.08f, 1f), additive: false, queueOffset: 6, softFade: 1.4f);
        a.exploSparkMat = CreateParticleMat(VfxFolder + "/Explo_EmberSpark.mat", sparkTex, new Color(3.2f, 2.7f, 1.8f, 1f), additive: true, queueOffset: 14, softFade: 0f);
        a.exploFlashMat = CreateParticleMat(VfxFolder + "/Explo_FlashCore.mat", flashTex, new Color(2.8f, 2.3f, 1.55f, 1f), additive: true, queueOffset: 15, softFade: 0f);
        a.exploRingMat = CreateParticleMat(VfxFolder + "/Explo_BlastRing.mat", energyRingTex != null ? energyRingTex : flashTex, new Color(2.0f, 1.55f, 0.95f, 1f), additive: true, queueOffset: 11, softFade: 0f);
        a.vanishCloudMat = CreateParticleMat(VfxFolder + "/Boss_VanishCloud.mat", crispDustTex, new Color(1.12f, 1.14f, 1.18f, 1f), additive: false, queueOffset: 8, softFade: 1.1f);
        a.binahDeathSandMat = CreateParticleMat(VfxFolder + "/Binah_DeathSandCloud.mat", crispDustTex, new Color(1.12f, 1.04f, 0.92f, 1f), additive: false, queueOffset: 8, softFade: 1.2f);
        a.defeatSparkleMat = CreateParticleMat(VfxFolder + "/Boss_DefeatSparkle.mat", flashTex, new Color(2.6f, 2.35f, 1.85f, 1f), additive: true, queueOffset: 14, softFade: 0f);

        // 戰車重落地類 (俐落賽璐璐厚重沙塵，無黑框、無模糊感)
        a.heavyDustMat = CreateParticleMat(VfxFolder + "/Drop_HeavyDust.mat", crispDustTex, new Color(1.12f, 1.09f, 1.05f, 1f), additive: false, queueOffset: 7, softFade: 1.0f);
        a.heavyPlumeMat = CreateParticleMat(VfxFolder + "/Drop_HeavyPlume.mat", crispDustTex, new Color(1.06f, 1.03f, 0.99f, 1f), additive: false, queueOffset: 6, softFade: 1.2f);
        a.heavyDebrisMat = CreateParticleMat(VfxFolder + "/Drop_RockDebris.mat", rockShardTex != null ? rockShardTex : sootTex, new Color(1.05f, 1.02f, 0.98f, 1f), additive: false, queueOffset: 9, softFade: 0f);
        a.heavyRingMat = CreateParticleMat(VfxFolder + "/Drop_ShockRing.mat", energyRingTex != null ? energyRingTex : flashTex, new Color(1.15f, 1.10f, 1.00f, 0.9f), additive: false, queueOffset: 5, softFade: 0f);

        // 導彈尾煙類 (尾焰改用 Alpha 混合保住橘紅飽和度，在亮白日間地板上也不會被洗白!)
        a.contrailMat = CreateParticleMat(VfxFolder + "/Missile_Contrail.mat", contrailTex, new Color(1.12f, 1.14f, 1.18f, 1f), additive: false, queueOffset: 8, softFade: 0.75f);
        a.jetFlameMat = CreateParticleMat(VfxFolder + "/Missile_JetFlame.mat", jetFlameTex, new Color(1.75f, 1.45f, 1.10f, 1f), additive: false, queueOffset: 13, softFade: 0f);

        return a;
    }

    // 1A. 爆炸火球貼圖：銳利動漫火舌雲團，內核炙熱白黃、中層明橙、外緣清晰火舌切面
    private static Texture2D GenerateExploFlameBurstTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        float inv = 1f / (size - 1);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x * inv * 2f - 1f;
                float v = y * inv * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float ang = Mathf.Atan2(v, u);

                // 動漫爆炎多尖角火焰輪廓 (比普通雲團更有張力、更銳利)
                float spikes = 0.13f * Mathf.Sin(ang * 7f + 0.4f)
                             + 0.08f * Mathf.Sin(ang * 11f - 1.1f)
                             + 0.05f * Mathf.Cos(ang * 5f + 2.2f);
                float edge = 0.78f + spikes;
                float d = r / Mathf.Max(0.25f, edge);

                // 內核明亮、中層分段賽璐璐火光
                float alpha = 1f - HlslSmoothStep(0.84f, 0.99f, d);
                if (alpha <= 0.005f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                // 偏左上高光 + 中心炙熱核
                float core = 1f - HlslSmoothStep(0.18f, 0.56f, d);
                float celBand = 1f - HlslSmoothStep(0.58f, 0.72f, d);
                float shade = Mathf.Lerp(0.76f, 1.0f, celBand);
                float hot = Mathf.Lerp(shade, 1.0f, core);
                // 邊緣稍帶暖橙暗階，讓疊加火球彼此有層次感
                float rCol = hot;
                float gCol = Mathf.Lerp(0.82f, 1.0f, Mathf.Max(core, celBand * 0.7f));
                float bCol = Mathf.Lerp(0.68f, 1.0f, core);

                tex.SetPixel(x, y, new Color(rCol, gCol, bCol, alpha));
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 1B. 爆炸翻騰硝煙貼圖：立體多球厚重黑灰雲團 (強烈賽璐璐上亮下暗對比，無廉價黑線框)
    private static Texture2D GenerateExploSootCloudTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        Vector2[] centers =
        {
            new Vector2( 0.00f,  0.02f),
            new Vector2(-0.30f,  0.22f),
            new Vector2( 0.30f,  0.18f),
            new Vector2(-0.26f, -0.22f),
            new Vector2( 0.25f, -0.24f),
            new Vector2( 0.02f,  0.34f),
            new Vector2(-0.04f, -0.32f),
        };
        float[] radii = { 0.44f, 0.34f, 0.33f, 0.32f, 0.30f, 0.28f, 0.27f };

        float inv = 1f / (size - 1);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x * inv * 2f - 1f;
                float v = y * inv * 2f - 1f;
                float minD = 99f;
                float maxHeight = 0f;
                for (int i = 0; i < centers.Length; i++)
                {
                    float dist = Vector2.Distance(new Vector2(u, v), centers[i]) - radii[i];
                    if (dist < minD) minD = dist;
                    float h = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), centers[i]) / radii[i]);
                    if (h > maxHeight) maxHeight = h;
                }
                float ang = Mathf.Atan2(v, u);
                minD -= 0.025f * Mathf.Sin(ang * 9f + 1.1f);

                float alpha = 1f - HlslSmoothStep(-0.02f, 0.07f, minD);
                if (alpha <= 0.005f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                // 濃煙賽璐璐三階立體感：左上受火光/天光照亮，右下厚重煙影
                float ndl = Vector2.Dot(new Vector2(u, v), new Vector2(-0.55f, 0.83f));
                float tone = ndl * 0.58f + maxHeight * 0.42f;
                float mid = HlslSmoothStep(-0.18f, 0.02f, tone);
                float hi = HlslSmoothStep(0.32f, 0.48f, tone);
                float shade = Mathf.Lerp(0.50f, 0.84f, mid);
                shade = Mathf.Lerp(shade, 1.0f, hi);
                // 暗部帶一絲冷藍紫灰，避免灰濁
                Color c = new Color(
                    Mathf.Lerp(shade * 0.96f, 1.0f, hi * 0.3f),
                    Mathf.Lerp(shade * 0.97f, 0.99f, hi * 0.2f),
                    Mathf.Lerp(shade * 1.04f, 1.0f, hi * 0.1f),
                    alpha);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 1C. 爆炸火星貼圖 (水平 X 軸方向：X=0 細長尾跡 → X=1 炙熱火頭，符合 Unity Stretch 模式)
    private static Texture2D GenerateHorizontalSparkTexture(string path, int w, int h)
    {
        Texture2D tex = GetOrCreateTex(path, w, h, out bool isNew);
        for (int y = 0; y < h; y++)
        {
            float v = (y / (float)(h - 1)) * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1); // 0=tail, 1=head
                // 頭部圓亮、尾巴尖銳拖曳
                float widthProfile = u < 0.72f
                    ? Mathf.Pow(Mathf.Clamp01(u / 0.72f), 0.75f)
                    : Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((u - 0.72f) / 0.28f, 2f)));
                float halfW = Mathf.Max(0.001f, widthProfile * 0.82f);
                float dy = Mathf.Abs(v) / halfW;
                float alpha = (1f - HlslSmoothStep(0.25f, 1.0f, dy)) * HlslSmoothStep(0.0f, 0.08f, u) * (1f - HlslSmoothStep(0.95f, 1.0f, u));
                if (alpha <= 0.005f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float core = (1f - HlslSmoothStep(0.0f, 0.55f, dy)) * HlslSmoothStep(0.35f, 0.85f, u);
                Color c = Color.Lerp(new Color(1.0f, 0.55f, 0.12f, alpha), new Color(1.0f, 0.98f, 0.88f, alpha), core);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 1D. 爆炸瞬閃星芒貼圖
    private static Texture2D GenerateStarFlashTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        float inv = 1f / (size - 1);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x * inv * 2f - 1f;
                float v = y * inv * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float core = Mathf.Pow(Mathf.Clamp01(1f - r * 1.1f), 2.4f);
                // 柔和十字爆光星芒
                float rayX = Mathf.Exp(-Mathf.Abs(v) * 14f) * Mathf.Clamp01(1f - Mathf.Abs(u) * 1.05f);
                float rayY = Mathf.Exp(-Mathf.Abs(u) * 14f) * Mathf.Clamp01(1f - Mathf.Abs(v) * 1.05f);
                float diag1 = Mathf.Exp(-Mathf.Abs(u - v) * 15f) * Mathf.Clamp01(1f - r * 1.25f) * 0.55f;
                float diag2 = Mathf.Exp(-Mathf.Abs(u + v) * 15f) * Mathf.Clamp01(1f - r * 1.25f) * 0.55f;
                float edgeFade = 1f - HlslSmoothStep(0.75f, 0.98f, r);
                float val = Mathf.Clamp01((core * 1.15f + (rayX + rayY) * 0.55f + diag1 + diag2) * edgeFade);
                if (val <= 0.005f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                tex.SetPixel(x, y, new Color(1f, 0.96f, 0.85f, val));
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 3A. 導彈凝結尾煙貼圖：輕盈細緻、柔霧過渡的空氣動力學白煙 (完全不同於厚重爆炸黑煙或硬邊落地塵！)
    private static Texture2D GenerateContrailWispTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        Vector2[] centers =
        {
            new Vector2( 0.00f,  0.00f),
            new Vector2(-0.22f,  0.14f),
            new Vector2( 0.24f,  0.10f),
            new Vector2(-0.14f, -0.18f),
            new Vector2( 0.18f, -0.16f),
        };
        float[] radii = { 0.50f, 0.34f, 0.32f, 0.30f, 0.28f };

        float inv = 1f / (size - 1);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x * inv * 2f - 1f;
                float v = y * inv * 2f - 1f;
                float density = 0f;
                for (int i = 0; i < centers.Length; i++)
                {
                    float d = Vector2.Distance(new Vector2(u, v), centers[i]) / radii[i];
                    float lobe = 1f - HlslSmoothStep(0.32f, 1.0f, d);
                    density = Mathf.Max(density, lobe);
                }
                // 外圈強制歸零避免方形邊框
                float outer = 1f - HlslSmoothStep(0.74f, 0.98f, Mathf.Sqrt(u * u + v * v));
                float alpha = Mathf.Pow(Mathf.Clamp01(density * outer), 0.85f);
                if (alpha <= 0.005f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                // 乾淨亮白頂面 + 極淺冷天空銀藍陰影 (遠看就像動畫飛彈的潔白尾煙)
                float ndl = Vector2.Dot(new Vector2(u, v), new Vector2(-0.45f, 0.89f));
                float lit = HlslSmoothStep(-0.35f, 0.35f, ndl + density * 0.25f);
                Color coolShadow = new Color(0.84f, 0.89f, 0.96f, alpha);
                Color brightTop = new Color(1.00f, 1.00f, 1.00f, alpha);
                tex.SetPixel(x, y, Color.Lerp(coolShadow, brightTop, lit));
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 2A. 戰車重落地 & 瞬移專用：俐落手繪感多球賽璐璐雲團貼圖 (邊緣銳利無黑框、三階陽光亮暗面)
    private static Texture2D GenerateCrispSandDustTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        Vector2[] centers =
        {
            new Vector2( 0.00f,  0.00f),
            new Vector2(-0.32f,  0.20f),
            new Vector2( 0.31f,  0.19f),
            new Vector2(-0.26f, -0.21f),
            new Vector2( 0.27f, -0.22f),
            new Vector2(-0.02f,  0.34f),
            new Vector2( 0.03f, -0.30f),
        };
        float[] radii = { 0.44f, 0.33f, 0.32f, 0.31f, 0.30f, 0.28f, 0.27f };

        float inv = 1f / (size - 1);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x * inv * 2f - 1f;
                float v = y * inv * 2f - 1f;
                float minD = 99f;
                float maxHeight = 0f;
                for (int i = 0; i < centers.Length; i++)
                {
                    float dist = Vector2.Distance(new Vector2(u, v), centers[i]) - radii[i];
                    if (dist < minD) minD = dist;
                    float h = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), centers[i]) / radii[i]);
                    if (h > maxHeight) maxHeight = h;
                }
                float ang = Mathf.Atan2(v, u);
                minD -= 0.018f * Mathf.Sin(ang * 7f + 0.6f);

                // 俐落動漫硬邊反鋸齒 (沒有模糊霧圈，也沒有黑描邊)
                float alpha = 1f - HlslSmoothStep(-0.015f, 0.035f, minD);
                if (alpha <= 0.005f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float ndl = Vector2.Dot(new Vector2(u, v), new Vector2(-0.52f, 0.85f));
                float tone = ndl * 0.62f + maxHeight * 0.38f;
                float mid = HlslSmoothStep(-0.14f, -0.02f, tone);
                float hi = HlslSmoothStep(0.28f, 0.40f, tone);
                float shade = Mathf.Lerp(0.70f, 0.90f, mid);
                shade = Mathf.Lerp(shade, 1.00f, hi);
                // 暗面稍偏暖土褐、亮面乾淨白暖
                Color c = new Color(
                    Mathf.Lerp(shade * 1.01f, 1.0f, hi),
                    Mathf.Lerp(shade * 0.97f, 1.0f, hi),
                    Mathf.Lerp(shade * 0.91f, 0.99f, hi),
                    alpha);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 3B. 導彈噴口尾焰貼圖 (水平 X 軸方向：X=0 噴口高溫白金核心 → X=1 往彈尾漸細橘紅尾焰，配合 Stretch 精準從噴口往 -Z 延伸)
    private static Texture2D GenerateHorizontalJetFlameTexture(string path, int w, int h)
    {
        Texture2D tex = GetOrCreateTex(path, w, h, out bool isNew);
        for (int y = 0; y < h; y++)
        {
            float v = (y / (float)(h - 1)) * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                // u=0 貼噴口、u=1 往彈尾尖細拉長
                float u = x / (float)(w - 1);
                float profile = u < 0.22f
                    ? Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((0.22f - u) / 0.22f, 2f)))
                    : Mathf.Pow(Mathf.Clamp01((1f - u) / 0.78f), 0.72f);
                float halfW = Mathf.Max(0.001f, profile * 0.88f);
                float dy = Mathf.Abs(v) / halfW;

                float alpha = (1f - HlslSmoothStep(0.18f, 1.0f, dy)) * HlslSmoothStep(0.0f, 0.06f, u) * (1f - HlslSmoothStep(0.90f, 1.0f, u));
                if (alpha <= 0.005f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float core = (1f - HlslSmoothStep(0.0f, 0.56f, dy)) * (1f - HlslSmoothStep(0.14f, 0.65f, u));
                Color outerCol = new Color(1.0f, 0.44f, 0.06f, alpha);
                Color coreCol = new Color(1.0f, 0.98f, 0.84f, alpha);
                tex.SetPixel(x, y, Color.Lerp(outerCol, coreCol, core));
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // =========================================================================
    // 2. 爆炸類 Prefab 升級 (EnemyExplosion / AreaStrike / Boss_VanishSmoke)
    // =========================================================================

    private static void UpgradeExplosionPrefab(string prefabPath, bool isAreaStrike, SharedAssets assets)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Transform exploRoot = isAreaStrike ? root.transform.Find("Explosion") : root.transform;
            if (exploRoot == null)
            {
                Debug.LogWarning("[SmokeAndDustVfxBuilder] 找不到爆炸根物件: " + prefabPath);
                return;
            }

            // (A) 主爆炎火球 (Root ParticleSystem)
            ParticleSystem fire = exploRoot.GetComponent<ParticleSystem>();
            if (fire != null)
            {
                var main = fire.main;
                main.duration = 1.0f;
                main.loop = false;
                main.playOnAwake = !isAreaStrike;
                main.startDelay = 0f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.80f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 26f);
                main.startSize = new ParticleSystem.MinMaxCurve(7.0f, 13.0f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = Color.white;
                main.gravityModifier = -0.35f;
                main.maxParticles = 64;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = fire.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 32) });

                var shape = fire.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 3.2f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                SetDamping(fire, 4.5f, 0.28f);
                SetPopShrinkCurve(fire, 0.42f, 1.32f, 0.24f);

                // 高張力動漫賽璐璐爆炎：前段保持炙熱白黃→明橙，後段才收束成暗紅餘燼
                var col = fire.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient { mode = GradientMode.Blend };
                g.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(1.00f, 0.99f, 0.82f), 0.00f),
                        new GradientColorKey(new Color(1.00f, 0.72f, 0.16f), 0.36f),
                        new GradientColorKey(new Color(0.96f, 0.28f, 0.08f), 0.68f),
                        new GradientColorKey(new Color(0.32f, 0.22f, 0.22f), 0.94f),
                    },
                    new[]
                    {
                        new GradientAlphaKey(1.0f, 0.0f),
                        new GradientAlphaKey(1.0f, 0.72f),
                        new GradientAlphaKey(0.0f, 1.0f),
                    });
                col.color = g;

                var rot = fire.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);

                var fireR = SetupRenderer(fire, assets.exploFlameMat, ParticleSystemRenderMode.Billboard);
                fireR.sortingOrder = 3;
            }

            // (B) 爆炸翻騰硝煙 (Smoke) — 明顯深暖炭灰翻湧、排在爆炎後方升起，與導彈白煙/落地米塵徹底區隔
            ParticleSystem smoke = GetOrCreateChildPs(exploRoot, "Smoke");
            {
                smoke.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                var main = smoke.main;
                main.duration = 1.0f;
                main.loop = false;
                main.playOnAwake = !isAreaStrike;
                main.startDelay = 0.18f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.35f, 2.15f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 13.0f);
                main.startSize = new ParticleSystem.MinMaxCurve(8.5f, 14.5f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.92f, 0.90f, 0.96f), new Color(0.80f, 0.78f, 0.82f, 0.94f));
                main.gravityModifier = -0.26f;
                main.maxParticles = 48;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = smoke.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

                var shape = smoke.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 5.2f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                SetDamping(smoke, 2.8f, 0.24f);
                SetPopShrinkCurve(smoke, 0.42f, 1.48f, 0.34f);

                // 火光映照的暖暗煙 → 厚重炭灰硝煙 → 上升淡散成煙灰
                var col = smoke.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.62f, 0.44f, 0.34f), 0.00f),
                        new GradientColorKey(new Color(0.36f, 0.36f, 0.41f), 0.25f),
                        new GradientColorKey(new Color(0.46f, 0.47f, 0.53f), 0.70f),
                        new GradientColorKey(new Color(0.62f, 0.64f, 0.70f), 1.00f),
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.92f, 0.00f),
                        new GradientAlphaKey(0.95f, 0.55f),
                        new GradientAlphaKey(0.00f, 1.00f),
                    });
                col.color = g;

                var rot = smoke.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);

                var smokeR = SetupRenderer(smoke, assets.exploSootMat, ParticleSystemRenderMode.Billboard);
                smokeR.sortingOrder = 0;
            }

            // (C) 銳利飛濺火星 (Sparks)
            ParticleSystem sparks = GetOrCreateChildPs(exploRoot, "Sparks");
            {
                sparks.transform.localPosition = Vector3.zero;
                var main = sparks.main;
                main.duration = 1.0f;
                main.loop = false;
                main.playOnAwake = !isAreaStrike;
                main.startDelay = 0f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.78f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(24f, 48f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
                main.startColor = Color.white;
                main.gravityModifier = 2.2f;
                main.maxParticles = 60;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = sparks.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 34) });

                var shape = sparks.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 2.2f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                var col = sparks.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1.0f, 0.96f, 0.65f), 0f), new GradientColorKey(new Color(1.0f, 0.42f, 0.08f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.95f, 0.55f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(sparks, assets.exploSparkMat, ParticleSystemRenderMode.Stretch);
                r.velocityScale = 0.065f;
                r.lengthScale = 2.4f;
                r.sortingOrder = 4;
            }

            // (D) 爆心瞬閃星芒 (FlashCore)
            ParticleSystem flash = GetOrCreateChildPs(exploRoot, "FlashCore");
            {
                flash.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                var main = flash.main;
                main.duration = 0.3f;
                main.loop = false;
                main.playOnAwake = !isAreaStrike;
                main.startDelay = 0f;
                main.startLifetime = 0.28f;
                main.startSpeed = 0f;
                main.startSize = 20.0f;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 0.5f);
                main.startColor = new Color(1.0f, 0.92f, 0.72f, 1.0f);
                main.maxParticles = 4;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = flash.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

                var shape = flash.shape;
                shape.enabled = false;

                var sz = flash.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.45f),
                    new Keyframe(0.32f, 1.15f),
                    new Keyframe(1f, 0.75f)));

                var col = flash.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.65f, 0.2f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var flashR = SetupRenderer(flash, assets.exploFlashMat, ParticleSystemRenderMode.Billboard);
                flashR.sortingOrder = 5;
            }

            // (E) 地面衝擊波光環 (BlastRing)
            ParticleSystem ring = GetOrCreateChildPs(exploRoot, "BlastRing");
            {
                ring.transform.localPosition = new Vector3(0f, isAreaStrike ? -1.7f : 0.35f, 0f);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var main = ring.main;
                main.duration = 0.4f;
                main.loop = false;
                main.playOnAwake = !isAreaStrike;
                main.startDelay = 0f;
                main.startLifetime = 0.34f;
                main.startSpeed = 0f;
                main.startSize = 21.0f;
                main.startColor = new Color(1.0f, 0.80f, 0.42f, 0.92f);
                main.maxParticles = 4;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = ring.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

                var shape = ring.shape;
                shape.enabled = false;

                var sz = ring.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.18f, 0f, 3.2f),
                    new Keyframe(1f, 1.15f, 0.2f, 0f)));

                var col = ring.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.95f, 0.72f), 0f), new GradientColorKey(new Color(1f, 0.48f, 0.15f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.5f, 0.45f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(ring, assets.exploRingMat, ParticleSystemRenderMode.Mesh);
                r.mesh = FxSpriteBurst.QuadMesh();
                r.alignment = ParticleSystemRenderSpace.Local;
                r.sortingOrder = 1;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeBossVanishSmoke(SharedAssets assets)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BossVanishSmokePath);
        try
        {
            // Boss_VanishSmoke 結構為 Root -> Explosion (PS) -> Plume (PS)
            Transform exploTf = root.transform.Find("Explosion");
            if (exploTf == null) exploTf = root.transform;

            ParticleSystem ring = exploTf.GetComponent<ParticleSystem>();
            if (ring != null)
            {
                var main = ring.main;
                main.duration = 1.2f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.05f, 1.65f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(16f, 30f);
                main.startSize = new ParticleSystem.MinMaxCurve(5.5f, 10.5f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.98f, 0.99f, 1.0f, 0.95f), new Color(0.84f, 0.90f, 0.98f, 0.92f));
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var em = ring.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
                SetDamping(ring, 3.0f, 0.30f);
                SetPopShrinkCurve(ring, 0.42f, 1.52f, 0.28f);

                var col = ring.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.86f, 0.92f, 1.0f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.85f, 0.58f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var rot = ring.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
                var r = SetupRenderer(ring, assets.vanishCloudMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 1;
            }

            ParticleSystem plume = exploTf.Find("Plume")?.GetComponent<ParticleSystem>();
            if (plume != null)
            {
                var main = plume.main;
                main.duration = 1.2f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.25f, 1.95f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
                main.startSize = new ParticleSystem.MinMaxCurve(7.0f, 12.5f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.98f, 1.0f, 0.92f), new Color(0.82f, 0.89f, 0.97f, 0.88f));
                main.gravityModifier = -0.18f;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var em = plume.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
                SetDamping(plume, 2.5f, 0.24f);
                SetPopShrinkCurve(plume, 0.40f, 1.45f, 0.32f);

                var col = plume.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.84f, 0.91f, 0.99f), 1f) },
                    new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0.76f, 0.58f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var rot = plume.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                var r = SetupRenderer(plume, assets.vanishCloudMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 0;
            }

            // 新增：Boss 擊破退場星芒光點 (DefeatSparkles)
            ParticleSystem sparkles = GetOrCreateChildPs(exploTf, "DefeatSparkles");
            {
                sparkles.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                var main = sparkles.main;
                main.duration = 1.0f;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 24f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3.0f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.98f, 0.82f, 1f), new Color(0.75f, 0.92f, 1.0f, 1f));
                main.gravityModifier = -0.25f;
                main.maxParticles = 32;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = sparkles.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0.02f, 18) });

                var shape = sparkles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 5.0f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                var sz = sparkles.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.2f), new Keyframe(0.25f, 1.15f), new Keyframe(1f, 0f)));

                var col = sparkles.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.95f, 1.0f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(sparkles, assets.defeatSparkleMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 3;
            }

            // 新增：退場擴散氣浪光環 (VanishRing)
            ParticleSystem vRing = GetOrCreateChildPs(exploTf, "VanishRing");
            {
                vRing.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                vRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var main = vRing.main;
                main.duration = 0.5f;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = 0.45f;
                main.startSpeed = 0f;
                main.startSize = 22f;
                main.startColor = new Color(0.92f, 0.97f, 1.0f, 0.85f);
                main.maxParticles = 4;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = vRing.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

                var shape = vRing.shape;
                shape.enabled = false;

                var sz = vRing.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.25f, 0f, 2.8f), new Keyframe(1f, 1.35f, 0.15f, 0f)));

                var col = vRing.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.82f, 0.93f, 1.0f), 1f) },
                    new[] { new GradientAlphaKey(0.88f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(vRing, assets.heavyRingMat, ParticleSystemRenderMode.Mesh);
                r.mesh = FxSpriteBurst.QuadMesh();
                r.alignment = ParticleSystemRenderSpace.Local;
                r.sortingOrder = 2;
            }

            PrefabUtility.SaveAsPrefabAsset(root, BossVanishSmokePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Binah Boss 死亡下沉專用：落日沙漠金黃翻湧沙煙＋微閃金沙光塵 (升級原本廉價的 FX_WaterMist)
    private static void UpgradeBinahDeathSmoke(SharedAssets assets)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(BinahFineSmokePath) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(BinahFineSmokePath);
        try
        {
            ParticleSystem mainPs = root.GetComponent<ParticleSystem>();
            if (mainPs != null)
            {
                var main = mainPs.main;
                main.duration = 1.4f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 24f);
                main.startSize = new ParticleSystem.MinMaxCurve(10f, 18f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.98f, 0.85f, 0.66f, 0.94f),
                    new Color(0.88f, 0.70f, 0.50f, 0.90f));
                main.gravityModifier = -0.15f;
                main.maxParticles = 48;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = mainPs.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });

                var shape = mainPs.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 6f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                SetDamping(mainPs, 3.2f, 0.28f);
                SetPopShrinkCurve(mainPs, 0.45f, 1.50f, 0.30f);

                var col = mainPs.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1.0f, 0.90f, 0.72f), 0f), new GradientColorKey(new Color(0.84f, 0.66f, 0.48f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.82f, 0.58f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var rot = mainPs.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);

                var r = SetupRenderer(mainPs, assets.binahDeathSandMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 1;
            }

            ParticleSystem motes = GetOrCreateChildPs(root.transform, "SandMotes");
            {
                motes.transform.localPosition = Vector3.zero;
                var main = motes.main;
                main.duration = 1.2f;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(12f, 26f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.4f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.88f, 0.52f, 1f), new Color(1.0f, 0.65f, 0.25f, 1f));
                main.gravityModifier = -0.22f;
                main.maxParticles = 32;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = motes.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

                var shape = motes.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 6f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                var col = motes.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1.0f, 0.94f, 0.65f), 0f), new GradientColorKey(new Color(0.95f, 0.58f, 0.20f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.55f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(motes, assets.defeatSparkleMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 2;
            }

            PrefabUtility.SaveAsPrefabAsset(root, BinahFineSmokePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeTokiArmorShellShader()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(TokiArmorShellMatPath);
        Shader baShader = Shader.Find("STG/BAAnimeCharacter");
        if (mat == null || baShader == null || mat.shader == baShader) return;
        Texture baseTex = mat.HasProperty("baseColorTexture") ? mat.GetTexture("baseColorTexture")
                        : mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
        mat.shader = baShader;
        if (baseTex != null) mat.SetTexture("_BaseMap", baseTex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Brightness", 0.99f);
        mat.SetFloat("_Saturation", 1.05f);
        EditorUtility.SetDirty(mat);
    }

    // =========================================================================
    // 3. 物品掉落 & 戰車落地類 Prefab 升級
    // =========================================================================

    private static void UpgradeItemDropDustMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(HealPackDustMatPath);
        if (mat == null) return;
        Shader shader = Shader.Find("STG/ToonDust");
        if (shader != null) mat.shader = shader;
        mat.SetColor("_LightColor", new Color(1.00f, 1.00f, 1.00f, 1f));
        mat.SetColor("_MidColor", new Color(0.94f, 0.98f, 0.96f, 1f));
        mat.SetColor("_ShadeColor", new Color(0.76f, 0.86f, 0.85f, 1f));
        mat.SetColor("_RimColor", new Color(0.92f, 1.00f, 0.96f, 1f));
        mat.SetColor("_Color", Color.white);
        mat.SetFloat("_Lumps", 0.16f);
        mat.renderQueue = (int)RenderQueue.Transparent + 6;
        EditorUtility.SetDirty(mat);
    }

    private static void UpgradeItemDropPrefab(string prefabPath, Color dustColorA, Color dustColorB)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            FxSpriteBurst burst = root.GetComponentInChildren<FxSpriteBurst>(true);
            if (burst == null) return;

            SerializedObject so = new SerializedObject(burst);
            SerializedProperty emitters = so.FindProperty("emitters");
            if (emitters != null && emitters.arraySize >= 4)
            {
                // Emitter 3 是落地召喚煙團 (Fx_Dust.mat)，調整為輕盈閃亮的動漫氣雲綻放
                SerializedProperty dust = emitters.GetArrayElementAtIndex(3);
                dust.FindPropertyRelative("colorA").colorValue = dustColorA;
                dust.FindPropertyRelative("colorB").colorValue = dustColorB;
                dust.FindPropertyRelative("count").intValue = 12;
                dust.FindPropertyRelative("lifetime").floatValue = 1.05f;
                dust.FindPropertyRelative("startRadius").vector2Value = new Vector2(1.4f, 2.8f);
                dust.FindPropertyRelative("startHeight").floatValue = 1.1f;
                dust.FindPropertyRelative("outwardSpeed").vector2Value = new Vector2(7.5f, 13.5f);
                dust.FindPropertyRelative("upwardSpeed").vector2Value = new Vector2(1.8f, 4.6f);
                dust.FindPropertyRelative("drag").floatValue = 4.2f;
                dust.FindPropertyRelative("startSize").vector2Value = new Vector2(3.0f, 5.2f);
                dust.FindPropertyRelative("endScale").floatValue = 1.48f;
                dust.FindPropertyRelative("popTime").floatValue = 0.05f;
                dust.FindPropertyRelative("spinSpeed").floatValue = 38f;
                dust.FindPropertyRelative("fadeStart").floatValue = 0.72f;
                dust.FindPropertyRelative("erodeStart").floatValue = 0.24f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeTankLandingDust(SharedAssets assets)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(TankPrefabPath);
        try
        {
            Transform landing = root.transform.Find("LandingDust");
            if (landing == null) return;

            // (A) 貼地往外滾開的重型沙米色塵環
            ParticleSystem ring = landing.GetComponent<ParticleSystem>();
            if (ring != null)
            {
                var main = ring.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(28f, 48f);
                main.startSize = new ParticleSystem.MinMaxCurve(7.5f, 13.5f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.95f, 0.89f, 0.77f, 0.94f),
                    new Color(0.86f, 0.78f, 0.65f, 0.90f));
                var em = ring.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });
                SetDamping(ring, 3.2f, 0.36f);
                SetPopShrinkCurve(ring, 0.50f, 1.85f, 0.28f);

                var col = ring.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.92f, 0.86f, 0.76f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.85f, 0.62f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var rot = ring.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
                SetupRenderer(ring, assets.heavyDustMat, ParticleSystemRenderMode.Billboard);
            }

            // (B) 中央厚重翻湧土煙柱 (Plume)
            ParticleSystem plume = landing.Find("Plume")?.GetComponent<ParticleSystem>();
            if (plume != null)
            {
                var main = plume.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 17f);
                main.startSize = new ParticleSystem.MinMaxCurve(9.0f, 16.0f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.90f, 0.83f, 0.71f, 0.90f),
                    new Color(0.80f, 0.72f, 0.59f, 0.88f));
                var em = plume.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
                SetDamping(plume, 2.8f, 0.24f);
                SetPopShrinkCurve(plume, 0.45f, 1.55f, 0.32f);

                var col = plume.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.88f, 0.82f, 0.72f), 1f) },
                    new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0.78f, 0.60f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var rot = plume.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
                SetupRenderer(plume, assets.heavyPlumeMat, ParticleSystemRenderMode.Billboard);
            }

            // (C) 震飛的稜角碎石土塊 (Debris — 換成真正的稜角碎岩貼圖，不再是咖啡色圓球煙霧！)
            ParticleSystem debris = landing.Find("Debris")?.GetComponent<ParticleSystem>();
            if (debris != null)
            {
                var main = debris.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.35f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 36f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.58f, 0.49f, 0.39f, 1.0f),
                    new Color(0.40f, 0.33f, 0.26f, 1.0f));
                main.gravityModifier = 4.2f;
                var em = debris.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
                var rot = debris.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-6.5f, 6.5f);
                SetupRenderer(debris, assets.heavyDebrisMat, ParticleSystemRenderMode.Billboard);
            }

            // (D) 重擊地面衝擊波塵環 (DustShockRing)
            ParticleSystem shock = GetOrCreateChildPs(landing, "DustShockRing");
            {
                shock.transform.localPosition = new Vector3(0f, -1.25f, 0f);
                shock.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var main = shock.main;
                main.duration = 0.5f;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = 0.42f;
                main.startSpeed = 0f;
                main.startSize = 36f;
                main.startColor = new Color(0.96f, 0.90f, 0.78f, 0.82f);
                main.maxParticles = 4;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var em = shock.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

                var shape = shock.shape;
                shape.enabled = false;

                var sz = shock.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.22f, 0f, 2.8f),
                    new Keyframe(1f, 1.15f, 0.15f, 0f)));

                var col = shock.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.90f, 0.84f, 0.74f), 1f) },
                    new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(shock, assets.heavyRingMat, ParticleSystemRenderMode.Mesh);
                r.mesh = FxSpriteBurst.QuadMesh();
                r.alignment = ParticleSystemRenderSpace.Local;
            }

            PrefabUtility.SaveAsPrefabAsset(root, TankPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 4. 導彈尾煙類 Prefab 升級 (StrikeMissile & 全部 HoverShip 導彈/迫擊砲)
    // =========================================================================

    private static void UpgradeStrikeMissile(SharedAssets assets)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(StrikeMissilePath);
        try
        {
            Transform trailTf = root.transform.Find("Trail");
            if (trailTf != null)
            {
                ParticleSystem trail = trailTf.GetComponent<ParticleSystem>();
                ConfigureContrail(trail, assets.contrailMat, sizeMin: 0.28f, sizeMax: 0.48f, rateDist: 3.0f, rateTime: 14f, lifeMin: 0.35f, lifeMax: 0.62f, noiseStrength: 0.12f);

                ParticleSystem flame = GetOrCreateChildPs(trailTf, "Flame");
                ConfigureJetFlame(flame, assets.jetFlameMat, flameSize: 0.32f, lengthScale: 2.4f, backwardSpeed: 2.2f);
            }
            PrefabUtility.SaveAsPrefabAsset(root, StrikeMissilePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeHoverShipMissile(
        string prefabPath, float nozzleZ, float trailMin, float trailMax,
        float rateDist, float rateTime, float lifeMin, float lifeMax,
        float flameSize, float flameLen, SharedAssets assets)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Transform smokeTf = root.transform.Find("Smoke");
            if (smokeTf == null)
            {
                Debug.LogWarning("[SmokeAndDustVfxBuilder] 找不到導彈 Smoke 子物件: " + prefabPath);
                return;
            }
            smokeTf.localPosition = new Vector3(0f, 0f, nozzleZ);

            ParticleSystem smoke = smokeTf.GetComponent<ParticleSystem>();
            ConfigureContrail(smoke, assets.contrailMat, trailMin, trailMax, rateDist, rateTime, lifeMin, lifeMax, noiseStrength: trailMax * 0.14f);

            // 新增噴口橘白高溫尾焰 (無 MeshRenderer，不影響 HoverShipBuildTests.ModelLength!)
            ParticleSystem jet = GetOrCreateChildPs(smokeTf, "JetFlame");
            ConfigureJetFlame(jet, assets.jetFlameMat, flameSize, flameLen, backwardSpeed: flameSize * 4.5f);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureContrail(
        ParticleSystem ps, Material mat, float sizeMin, float sizeMax,
        float rateDist, float rateTime, float lifeMin, float lifeMax, float noiseStrength)
    {
        var main = ps.main;
        main.duration = 5.0f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(sizeMin * 0.35f, sizeMax * 0.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.00f, 0.99f, 0.97f, 0.88f),
            new Color(0.92f, 0.96f, 1.00f, 0.82f));
        main.gravityModifier = 0f;
        main.maxParticles = 180;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverDistance = rateDist;
        em.rateOverTime = rateTime;

        // 噴口向後 (-Z) 極窄噴流形狀，保持俐落航跡線條
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 7f;
        shape.radius = sizeMin * 0.16f;
        shape.rotation = new Vector3(0f, 180f, 0f);

        // 順滑膨脹並柔霧淡散：緊密白束 → 空氣膨脹擴散 → 細柔消失
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0.0f, 0.64f, 0f, 1.5f),
            new Keyframe(0.35f, 1.32f, 0.8f, 0.6f),
            new Keyframe(1.0f, 1.95f, 0.25f, 0f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1.00f, 0.97f, 0.90f), 0.00f), // 噴口微暖白
                new GradientColorKey(new Color(0.95f, 0.98f, 1.00f), 0.22f), // 純淨凝結白
                new GradientColorKey(new Color(0.84f, 0.90f, 0.97f), 1.00f), // 冷銀藍散開
            },
            new[]
            {
                new GradientAlphaKey(0.90f, 0.00f),
                new GradientAlphaKey(0.72f, 0.42f),
                new GradientAlphaKey(0.00f, 1.00f),
            });
        col.color = g;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = noiseStrength;
        noise.frequency = 0.85f;
        noise.scrollSpeed = 0.5f;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        SetupRenderer(ps, mat, ParticleSystemRenderMode.Billboard);
    }

    private static void ConfigureJetFlame(ParticleSystem ps, Material mat, float flameSize, float lengthScale, float backwardSpeed)
    {
        ps.transform.localPosition = Vector3.zero;
        ps.transform.localRotation = Quaternion.identity;

        // 關鍵幾何：Stretch Billboard 會以「粒子位置」為前緣 (U=0)，並朝「反速度方向」拉伸整段火焰長度。
        // 因此讓粒子在噴口處給極微小 +Z 速度 (0.05)，即可確保高溫噴口基底鎖在彈尾、火舌完全朝 -Z 往後方噴射，絕不會穿進彈體！
        var main = ps.main;
        main.duration = 5.0f;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.06f, 0.10f);
        main.startSpeed = 0.05f;
        main.startSize = new ParticleSystem.MinMaxCurve(flameSize * 0.82f, flameSize * 1.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1.0f, 0.96f, 0.70f, 1.0f),
            new Color(1.0f, 0.68f, 0.18f, 1.0f));
        main.gravityModifier = 0f;
        main.maxParticles = 24;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 45f;
        em.rateOverDistance = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 1.5f;
        shape.radius = flameSize * 0.04f;
        shape.rotation = Vector3.zero; // +Z 極微速，Stretch 自動朝 -Z (彈尾正後方) 拉伸

        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1.05f),
            new Keyframe(0.5f, 0.92f),
            new Keyframe(1f, 0.55f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1.0f, 0.98f, 0.84f), 0f), new GradientColorKey(new Color(1.0f, 0.48f, 0.08f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.80f, 0.55f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = SetupRenderer(ps, mat, ParticleSystemRenderMode.Stretch);
        r.velocityScale = 0f;
        r.lengthScale = lengthScale;
        r.sortingOrder = 2;
    }

    // =========================================================================
    // 工具函式
    // =========================================================================

    private static ParticleSystem GetOrCreateChildPs(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child == null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            child = go.transform;
        }
        ParticleSystem ps = child.GetComponent<ParticleSystem>();
        if (ps == null) ps = child.gameObject.AddComponent<ParticleSystem>();
        return ps;
    }

    private static void SetDamping(ParticleSystem ps, float limit, float dampen)
    {
        var lv = ps.limitVelocityOverLifetime;
        lv.enabled = true;
        lv.limit = limit;
        lv.dampen = dampen;
    }

    private static void SetPopShrinkCurve(ParticleSystem ps, float start, float peak, float peakTime)
    {
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, start, 0f, 3.0f),
            new Keyframe(peakTime, peak, 0f, 0f),
            new Keyframe(0.76f, peak * 0.86f, -0.5f, -0.7f),
            new Keyframe(1f, 0.15f, -1.6f, 0f));
        sz.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    private static ParticleSystemRenderer SetupRenderer(ParticleSystem ps, Material mat, ParticleSystemRenderMode mode)
    {
        ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = mode;
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }

    private static Material CreateParticleMat(string path, Texture2D tex, Color baseColor, bool additive, int queueOffset, float softFade)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", additive ? 2f : 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;

        if (softFade > 0.001f)
        {
            mat.SetFloat("_SoftParticlesEnabled", 1f);
            mat.SetFloat("_SoftParticlesNearFadeDistance", 0f);
            mat.SetFloat("_SoftParticlesFarFadeDistance", softFade);
            mat.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1f / softFade, 0f, 0f));
            mat.EnableKeyword("_SOFTPARTICLES_ON");
        }
        else
        {
            mat.SetFloat("_SoftParticlesEnabled", 0f);
            mat.DisableKeyword("_SOFTPARTICLES_ON");
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static float HlslSmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    private static Texture2D GetOrCreateTex(string path, int w, int h, out bool isNew)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        isNew = tex == null;
        if (isNew || tex.width != w || tex.height != h)
        {
            if (!isNew)
            {
                tex.Reinitialize(w, h, TextureFormat.RGBA32, true);
            }
            else
            {
                tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            }
        }
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }

    private static Texture2D SaveTex(Texture2D tex, string path, bool isNew)
    {
        tex.Apply(true, false);
        if (isNew) AssetDatabase.CreateAsset(tex, path);
        else EditorUtility.SetDirty(tex);
        return tex;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        string name = Path.GetFileName(folder);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
