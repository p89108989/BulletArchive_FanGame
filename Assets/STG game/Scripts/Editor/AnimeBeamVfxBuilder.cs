#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 日系動畫賽璐珞風格 HDR 光束特效統一建置器 (Tools/STG/Upgrade All Anime Beam VFX)：
// 核心美學：硬邊賽璐珞色階 + 15~18fps 動畫抽幀 + 硬邊切割電漿絲帶 + 銳利手繪幾何粒子 (取代模糊霧點) + 節制清爽 Bloom。
// 1. Arisu Q 全彈發射：鋼彈作畫光束砲 (硬邊白核 + 飽和洋紅/粉紫賽璐珞帶 + 切割青藍電漿絲帶 + 雙線衝擊波環 + 鑽石能量碎片)
// 2. Toki Q 裝甲巨砲：Abi-Eshuh 巨砲 (硬邊白核 + 飽和靛紫賽璐珞帶 + 切割電光青藍絲帶 + 炮口鋸齒賽璐珞能量罩 + 尖刺反作用力射線)
// 3. Perorozilla 雙眼雷射：波狀作畫電漿 (雙頻湧動硬邊白青光束 + 過曝賽璐珞雙眼 + 硬邊手繪青色火舌 + 雙線紅品紅衝擊環)
// 4. Binah 三道光炮 + 全場光錐 + 蓄力球：白金硬邊賽璐珞集束 + 銳利水墨漆黑閃電 + 嘴口純黑彎月弧 + 前端漫畫尖刺爆炎皇冠
public static class AnimeBeamVfxBuilder
{
    public const string Folder = "Assets/STG game/resources/prefab/AnimeBeam";
    private const string BeamShaderName = "STG/AnimeBeamCore";
    private const string OrbShaderName = "STG/AnimeOrbFlare";
    private const string DarkLightningShaderName = "STG/BeamDarkLightning";
    private const string BinahConeShaderName = "STG/BinahCannonCone";

    private const string SampleVolumePath = "Assets/Settings/SampleSceneProfile.asset";
    private const string ShardTexPath = Folder + "/Anime_Shard_Tex.asset";
    private const string FlameTexPath = Folder + "/Anime_FlameTongue_Tex.asset";
    private const string RingTexPath = Folder + "/Anime_Ring_Tex.asset";
    private const string StarTexPath = Folder + "/Anime_StarSpark_Tex.asset";

    public const string ArisuBeamPath = "Assets/STG game/resources/prefab/Characters/Arisu_FullBurstBeam.prefab";
    public const string TokiBeamPath = "Assets/STG game/resources/prefab/Characters/Toki_CannonBeam.prefab";
    public const string TokiChargeOrbPath = "Assets/STG game/resources/prefab/Characters/Toki_CannonChargeOrb.prefab";
    public const string PeroroBeamPath = "Assets/STG game/resources/prefab/Boss_Beam.prefab";

    [MenuItem("Tools/STG/Upgrade All Anime Beam VFX")]
    public static void UpgradeAll()
    {
        EnsureFolder();
        EnsureAnimeTextures();
        TuneBattleBloom();
        BuildArisuBeam();
        BuildTokiBeam();
        BuildTokiChargeOrb();
        BuildPerorozillaBeam();
        UpgradeBinahPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AnimeBeamVfxBuilder] 已完成日系動畫賽璐珞風格光束與 Bloom 升級");
    }

    // -------------------------------------------------------------------------
    // 0. 節制清爽的動畫風 Bloom：維持硬邊銳利度，只在亮芯與能量邊緣透出乾淨光暈
    // -------------------------------------------------------------------------
    public static void TuneBattleBloom()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SampleVolumePath);
        if (assets == null || assets.Length == 0) return;

        foreach (Object asset in assets)
        {
            if (asset == null || asset.GetType().Name != "Bloom") continue;

            SerializedObject so = new SerializedObject(asset);
            SerializedProperty activeProp = so.FindProperty("active");
            if (activeProp != null) activeProp.boolValue = true;
            SetOverrideFloat(so, "threshold", 1.0f);
            SetOverrideFloat(so, "intensity", 0.36f);
            SetOverrideFloat(so, "scatter", 0.54f);
            SetOverrideBool(so, "highQualityFiltering", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            break;
        }
    }

    private static void SetOverrideFloat(SerializedObject so, string name, float value)
    {
        SerializedProperty prop = so.FindProperty(name);
        if (prop == null) return;
        prop.FindPropertyRelative("m_OverrideState").boolValue = true;
        prop.FindPropertyRelative("m_Value").floatValue = value;
    }

    private static void SetOverrideBool(SerializedObject so, string name, bool value)
    {
        SerializedProperty prop = so.FindProperty(name);
        if (prop == null) return;
        prop.FindPropertyRelative("m_OverrideState").boolValue = true;
        prop.FindPropertyRelative("m_Value").boolValue = value;
    }

    // -------------------------------------------------------------------------
    // 1. Arisu Q 光束砲：鋼彈作畫光束砲 (硬邊白核 + 飽和洋紅帶 + 硬切青藍絲帶)
    // -------------------------------------------------------------------------
    public static BossBeamVisual BuildArisuBeam()
    {
        EnsureFolder();
        EnsureAnimeTextures();
        Mesh tube = GetOrCreateTubeMesh();
        Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        Texture2D shardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ShardTexPath);
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexPath);
        Texture2D starTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StarTexPath);

        // Layer 0：硬邊賽璐珞本體 (純白亮芯 → 鮮明洋紅/粉紫 → 銳利青藍外線)
        Material coreMat = CreateBeamMaterial("Arisu_BeamCore",
            core: new Color(2.6f, 2.5f, 2.8f, 1f),
            mid: new Color(2.4f, 0.08f, 1.55f, 1f),
            outer: new Color(0.08f, 1.65f, 2.8f, 1f),
            coreSize: 0.48f, coreSoftness: 0.022f, midPos: 0.30f, edgePower: 0.5f, alpha: 1.0f,
            cutout: 0.0f, animFps: 18f,
            axisMode: 0f, startFlare: 0.25f, endFlare: 0.0f,
            wAmp1: 0.035f, wLen1: 22f, wSpeed1: 115f, wAmp2: 0.02f, wLen2: 9f, wSpeed2: 165f, twist: 1f, waveCoreBoost: 0.08f,
            streakTiling: new Vector2(6f, 0.048f), streakSpeed: 7.2f, streakStrength: 0.55f, streakSharpness: 2.2f,
            startFade: 0.02f, endFade: 0.03f, additive: false, queueOffset: 20);

        // Layer 1：硬邊切割電漿絲帶 (不蓋白芯，讓飽和洋紅/粉紫作畫條紋清晰包覆在純白亮芯外圍！)
        Material ribbonMat = CreateBeamMaterial("Arisu_BeamPlasma",
            core: new Color(2.5f, 0.08f, 1.75f, 1f),
            mid: new Color(2.4f, 0.06f, 1.65f, 1f),
            outer: new Color(0.06f, 1.85f, 3.0f, 1f),
            coreSize: 0.14f, coreSoftness: 0.020f, midPos: 0.48f, edgePower: 0.85f, alpha: 0.90f,
            cutout: 0.46f, animFps: 16f,
            axisMode: 0f, startFlare: 0.42f, endFlare: 0.06f,
            wAmp1: 0.09f, wLen1: 18f, wSpeed1: 120f, wAmp2: 0.04f, wLen2: 8.5f, wSpeed2: 175f, twist: 2f, waveCoreBoost: 0.14f,
            streakTiling: new Vector2(7f, 0.055f), streakSpeed: 9.0f, streakStrength: 0.85f, streakSharpness: 2.5f,
            startFade: 0.02f, endFade: 0.04f, additive: false, queueOffset: 19);

        // Layer 2：外層清爽青色速度線絲帶 (高閾值硬切，只在最外緣閃出幾道銳利青光)
        Material outerMat = CreateBeamMaterial("Arisu_BeamHalo",
            core: new Color(1.4f, 2.2f, 2.8f, 1f),
            mid: new Color(0.06f, 1.70f, 2.8f, 1f),
            outer: new Color(0.04f, 1.05f, 2.4f, 1f),
            coreSize: 0.18f, coreSoftness: 0.025f, midPos: 0.42f, edgePower: 1.1f, alpha: 0.78f,
            cutout: 0.64f, animFps: 15f,
            axisMode: 0f, startFlare: 0.55f, endFlare: 0.10f,
            wAmp1: 0.07f, wLen1: 24f, wSpeed1: 105f, wAmp2: 0.03f, wLen2: 11f, wSpeed2: 150f, twist: 1f, waveCoreBoost: 0.08f,
            streakTiling: new Vector2(5f, 0.040f), streakSpeed: 6.5f, streakStrength: 0.70f, streakSharpness: 2.2f,
            startFade: 0.03f, endFade: 0.05f, additive: true, queueOffset: 23);

        // 炮口硬邊賽璐珞光球 + 雙線鋼彈衝擊環 + 銳利星芒
        Material muzzleOrbMat = CreateOrbMaterial("Arisu_MuzzleOrb", 0f,
            core: new Color(2.8f, 2.7f, 3.0f, 1f),
            rim: new Color(0.08f, 1.75f, 2.9f, 1f),
            accent: new Color(2.4f, 0.08f, 1.65f, 1f),
            coreRadius: 0.58f, ringWidth: 0.08f, edgeFade: 0.03f, noiseScale: 6f, noiseSpeed: 4.5f, noiseStrength: 0.38f,
            rayCount: 0f, rayStrength: 0f, spikyCrown: 0f, animFps: 16f, alpha: 1.0f, additive: false, queueOffset: 25);

        Material shockRingMat = CreateOrbMaterial("Arisu_ShockRing", 1f,
            core: new Color(2.6f, 2.8f, 3.1f, 1f),
            rim: new Color(0.08f, 1.85f, 3.0f, 1f),
            accent: new Color(2.5f, 0.08f, 1.7f, 1f),
            coreRadius: 0.76f, ringWidth: 0.055f, edgeFade: 0.02f, noiseScale: 6f, noiseSpeed: 4.5f, noiseStrength: 0.25f,
            rayCount: 0f, rayStrength: 0f, spikyCrown: 0f, animFps: 18f, alpha: 1.0f, additive: false, queueOffset: 27);

        Material starFlareMat = CreateOrbMaterial("Arisu_StarFlare", 1f,
            core: new Color(2.8f, 2.8f, 3.1f, 1f),
            rim: new Color(0.10f, 1.85f, 3.0f, 1f),
            accent: new Color(2.5f, 0.10f, 1.7f, 1f),
            coreRadius: 0.44f, ringWidth: 0.045f, edgeFade: 0.02f, noiseScale: 5f, noiseSpeed: 3.5f, noiseStrength: 0.20f,
            rayCount: 8f, rayStrength: 1.05f, spikyCrown: 0f, animFps: 15f, alpha: 0.95f, additive: true, queueOffset: 28);

        Material shardMat = CreateCrispParticleMaterial("Arisu_ShardParticle", shardTex, new Color(2.4f, 0.25f, 1.75f, 1f), false, 26);
        Material starSparkMat = CreateCrispParticleMaterial("Arisu_StarSpark", starTex, new Color(2.5f, 2.4f, 2.8f, 1f), true, 27);
        Material impactRingMat = CreateCrispParticleMaterial("Arisu_ImpactRing", ringTex, new Color(0.20f, 1.85f, 2.9f, 1f), false, 26);

        GameObject root = new GameObject("Arisu_FullBurstBeam");
        try
        {
            Renderer[] tubes =
            {
                CreateTube(root.transform, "BeamCore", tube, coreMat),
                CreateTube(root.transform, "BeamPlasma", tube, ribbonMat),
                CreateTube(root.transform, "BeamOuterHalo", tube, outerMat),
            };
            float[] scales = { 0.46f, 0.95f, 1.42f };

            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root.transform, false);

            CreateSphere(muzzle, "MuzzleOrb", 7.4f, muzzleOrbMat);
            CreateQuad(muzzle, "MuzzleStarFlare", Vector3.forward * 1.2f, Quaternion.identity, Vector3.one * 15.0f, starFlareMat);

            ParticleSystem muzzleRoot = CreateRingBurstSystem(muzzle, "GundamShockRings", quad, shockRingMat,
                rate: 7.5f, lifetime: 0.34f, speedMin: 16f, speedMax: 28f, sizeStart: 6.5f, sizeEndMult: 3.3f,
                colorA: Color.white, colorB: new Color(0.85f, 0.98f, 1f, 1f));

            // 銳利鑽石型電漿能量碎片沿光束噴射
            CreateBeamStreakParticles(muzzleRoot.transform, "PlasmaShards", shardMat,
                radius: 3.4f, rate: 75f, speedMin: 80f, speedMax: 140f, sizeMin: 0.7f, sizeMax: 1.6f,
                colorA: new Color(1f, 0.45f, 0.88f, 1f), colorB: new Color(0.45f, 0.96f, 1f, 1f));

            Transform impact = new GameObject("Impact").transform;
            impact.SetParent(root.transform, false);
            ParticleSystem impactRoot = CreateGroundRipples(impact, "ImpactRings", impactRingMat, new Color(0.65f, 0.96f, 1f, 1f), 7f, 6.5f, 4.6f);
            CreateImpactSparks(impactRoot.transform, "ImpactShards", shardMat, new Color(1f, 0.55f, 0.92f, 1f), 70f, 20f, 38f);
            CreateImpactStarBurst(impactRoot.transform, "ImpactStarFlash", starSparkMat, new Color(1f, 0.85f, 1f, 1f), 11f, 17f);

            BossBeamVisual visual = ConfigureBossBeamVisual(root, tubes, scales, 6.8f, 3.6f, muzzle, impact, muzzleRoot, impactRoot);
            return PrefabUtility.SaveAsPrefabAsset(root, ArisuBeamPath).GetComponent<BossBeamVisual>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // -------------------------------------------------------------------------
    // 2. Toki Q 裝甲巨砲：Abi-Eshuh 賽璐珞巨砲 + 炮口鋸齒青紫能量罩
    // -------------------------------------------------------------------------
    public static BossBeamVisual BuildTokiBeam()
    {
        EnsureFolder();
        EnsureAnimeTextures();
        Mesh tube = GetOrCreateTubeMesh();
        Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        Texture2D shardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ShardTexPath);
        Texture2D flameTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FlameTexPath);
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexPath);
        Texture2D starTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StarTexPath);

        // Toki：Material.SetColor 使用 Linear 空間，R 設 0.20~0.26 經 gamma 轉換後才會呈現純正深邃電光紫 (#7A24F2)，與 Arisu 洋紅徹底區隔
        Material coreMat = CreateBeamMaterial("Toki_BeamCore",
            core: new Color(2.6f, 2.7f, 3.2f, 1f),
            mid: new Color(0.22f, 0.015f, 2.9f, 1f),
            outer: new Color(0.04f, 1.45f, 3.0f, 1f),
            coreSize: 0.46f, coreSoftness: 0.022f, midPos: 0.30f, edgePower: 0.5f, alpha: 1.0f,
            cutout: 0.0f, animFps: 18f,
            axisMode: 0f, startFlare: 0.34f, endFlare: 0.0f,
            wAmp1: 0.045f, wLen1: 22f, wSpeed1: 125f, wAmp2: 0.025f, wLen2: 9.5f, wSpeed2: 180f, twist: 1f, waveCoreBoost: 0.10f,
            streakTiling: new Vector2(7f, 0.055f), streakSpeed: 8.0f, streakStrength: 0.58f, streakSharpness: 2.3f,
            startFade: 0.02f, endFade: 0.03f, additive: false, queueOffset: 20);

        // Layer 1：硬邊切割純正電光紫絲帶 (Linear R=0.22~0.26 → sRGB 深邃皇家紫電 + 電青外線)
        Material ribbonMat = CreateBeamMaterial("Toki_BeamPlasma",
            core: new Color(0.28f, 0.02f, 3.2f, 1f),
            mid: new Color(0.20f, 0.015f, 3.0f, 1f),
            outer: new Color(0.04f, 1.75f, 3.1f, 1f),
            coreSize: 0.16f, coreSoftness: 0.020f, midPos: 0.46f, edgePower: 0.85f, alpha: 0.94f,
            cutout: 0.44f, animFps: 16f,
            axisMode: 0f, startFlare: 0.50f, endFlare: 0.08f,
            wAmp1: 0.10f, wLen1: 19f, wSpeed1: 130f, wAmp2: 0.05f, wLen2: 8.5f, wSpeed2: 185f, twist: 2f, waveCoreBoost: 0.16f,
            streakTiling: new Vector2(8f, 0.062f), streakSpeed: 9.5f, streakStrength: 0.88f, streakSharpness: 2.5f,
            startFade: 0.02f, endFade: 0.04f, additive: false, queueOffset: 19);

        Material outerMat = CreateBeamMaterial("Toki_BeamHalo",
            core: new Color(0.24f, 0.75f, 3.1f, 1f),
            mid: new Color(0.04f, 1.75f, 3.1f, 1f),
            outer: new Color(0.14f, 0.10f, 2.8f, 1f),
            coreSize: 0.18f, coreSoftness: 0.025f, midPos: 0.42f, edgePower: 1.1f, alpha: 0.80f,
            cutout: 0.62f, animFps: 15f,
            axisMode: 0f, startFlare: 0.68f, endFlare: 0.12f,
            wAmp1: 0.08f, wLen1: 24f, wSpeed1: 110f, wAmp2: 0.03f, wLen2: 11f, wSpeed2: 160f, twist: 1f, waveCoreBoost: 0.10f,
            streakTiling: new Vector2(5f, 0.042f), streakSpeed: 6.8f, streakStrength: 0.72f, streakSharpness: 2.2f,
            startFade: 0.03f, endFade: 0.05f, additive: true, queueOffset: 23);

        // Toki 招牌：鋸齒硬邊賽璐珞能量罩 (外圍青白手繪鋸齒焰 + 內層純正皇家電光紫！)
        Material domeMat = CreateOrbMaterial("Toki_MuzzleDome", 0f,
            core: new Color(2.6f, 2.6f, 3.2f, 1f),
            rim: new Color(0.05f, 1.80f, 3.1f, 1f),
            accent: new Color(0.25f, 0.02f, 3.1f, 1f),
            coreRadius: 0.48f, ringWidth: 0.08f, edgeFade: 0.025f, noiseScale: 7f, noiseSpeed: 5.5f, noiseStrength: 0.62f,
            rayCount: 0f, rayStrength: 0f, spikyCrown: 0f, animFps: 15f, alpha: 1.0f, additive: false, queueOffset: 25);

        // 砲口周圍銳利鋸齒爆裂皇冠 (對照 Toki 截圖砲口外圍的狂野白青紫尖刺氣浪)
        Material domeCrownMat = CreateOrbMaterial("Toki_MuzzleCrown", 1f,
            core: new Color(2.6f, 2.8f, 3.2f, 1f),
            rim: new Color(0.05f, 1.85f, 3.1f, 1f),
            accent: new Color(0.24f, 0.02f, 3.1f, 1f),
            coreRadius: 0.56f, ringWidth: 0.08f, edgeFade: 0.02f, noiseScale: 7f, noiseSpeed: 5.0f, noiseStrength: 0.45f,
            rayCount: 12f, rayStrength: 1.10f, spikyCrown: 1f, animFps: 15f, alpha: 0.92f, additive: false, queueOffset: 24);

        Material blastRingMat = CreateOrbMaterial("Toki_BlastRing", 1f,
            core: new Color(2.5f, 2.8f, 3.2f, 1f),
            rim: new Color(0.05f, 1.85f, 3.1f, 1f),
            accent: new Color(0.25f, 0.02f, 3.1f, 1f),
            coreRadius: 0.76f, ringWidth: 0.06f, edgeFade: 0.02f, noiseScale: 7f, noiseSpeed: 5.5f, noiseStrength: 0.30f,
            rayCount: 0f, rayStrength: 0f, spikyCrown: 0f, animFps: 16f, alpha: 1.0f, additive: false, queueOffset: 27);

        Material shardMat = CreateCrispParticleMaterial("Toki_ShardParticle", shardTex, new Color(0.32f, 0.08f, 3.0f, 1f), false, 26);
        Material cyanLickMat = CreateCrispParticleMaterial("Toki_CyanLick", flameTex, new Color(0.28f, 1.90f, 3.0f, 1f), false, 26);
        Material starSparkMat = CreateCrispParticleMaterial("Toki_StarSpark", starTex, new Color(2.1f, 2.2f, 3.1f, 1f), true, 27);
        Material impactRingMat = CreateCrispParticleMaterial("Toki_ImpactRing", ringTex, new Color(0.35f, 1.55f, 3.0f, 1f), false, 26);

        GameObject root = new GameObject("Toki_CannonBeam");
        try
        {
            Renderer[] tubes =
            {
                CreateTube(root.transform, "BeamCore", tube, coreMat),
                CreateTube(root.transform, "BeamPlasma", tube, ribbonMat),
                CreateTube(root.transform, "BeamOuterHalo", tube, outerMat),
            };
            float[] scales = { 0.48f, 0.98f, 1.46f };

            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root.transform, false);

            CreateSphere(muzzle, "MuzzleDome", 13.5f, domeMat);
            CreateQuad(muzzle, "MuzzleSpikyCrown", Vector3.forward * 1.0f, Quaternion.identity, Vector3.one * 24.0f, domeCrownMat);

            ParticleSystem muzzleRoot = CreateRingBurstSystem(muzzle, "AbiEshuhBlastRings", quad, blastRingMat,
                rate: 8.5f, lifetime: 0.30f, speedMin: 12f, speedMax: 24f, sizeStart: 10.5f, sizeEndMult: 2.7f,
                colorA: Color.white, colorB: new Color(0.70f, 0.88f, 1f, 1f));

            CreateRecoilRayParticles(muzzleRoot.transform, "RecoilRays", cyanLickMat);
            CreateBeamStreakParticles(muzzleRoot.transform, "BeamShards", shardMat,
                radius: 4.5f, rate: 85f, speedMin: 85f, speedMax: 145f, sizeMin: 0.8f, sizeMax: 1.9f,
                colorA: new Color(0.48f, 0.20f, 1f, 1f), colorB: new Color(0.35f, 0.95f, 1f, 1f));

            Transform impact = new GameObject("Impact").transform;
            impact.SetParent(root.transform, false);
            ParticleSystem impactRoot = CreateGroundRipples(impact, "ImpactRings", impactRingMat, new Color(0.55f, 0.72f, 1f, 1f), 8f, 8f, 5.0f);
            CreateImpactSparks(impactRoot.transform, "ImpactShards", shardMat, new Color(0.50f, 0.25f, 1f, 1f), 80f, 20f, 40f);
            CreateImpactStarBurst(impactRoot.transform, "ImpactStarFlash", starSparkMat, new Color(0.80f, 0.82f, 1f, 1f), 14f, 21f);

            BossBeamVisual visual = ConfigureBossBeamVisual(root, tubes, scales, 9.5f, 5.5f, muzzle, impact, muzzleRoot, impactRoot);
            return PrefabUtility.SaveAsPrefabAsset(root, TokiBeamPath).GetComponent<BossBeamVisual>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    public static GameObject BuildTokiChargeOrb()
    {
        EnsureFolder();
        EnsureAnimeTextures();
        Texture2D shardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ShardTexPath);

        Material orbMat = CreateOrbMaterial("ChargeOrb_HDR", 0f,
            core: new Color(2.8f, 2.8f, 3.1f, 1f),
            rim: new Color(0.08f, 1.85f, 3.0f, 1f),
            accent: new Color(2.2f, 0.12f, 2.6f, 1f),
            coreRadius: 0.58f, ringWidth: 0.08f, edgeFade: 0.025f, noiseScale: 6.5f, noiseSpeed: 5.0f, noiseStrength: 0.45f,
            rayCount: 0f, rayStrength: 0f, spikyCrown: 0f, animFps: 16f, alpha: 1.0f, additive: false, queueOffset: 25);

        Material sparkMat = CreateCrispParticleMaterial("ChargeOrb_Sparks", shardTex, new Color(1.6f, 2.2f, 3.0f, 1f), false, 26);

        GameObject root = new GameObject("Toki_CannonChargeOrb");
        try
        {
            CreateSphere(root.transform, "Ball", 1f, orbMat);

            ParticleSystem sparks = CreateParticleSystem(root.transform, "InwardSparks", sparkMat, worldSpace: false, playOnAwake: true);
            ParticleSystem.MainModule main = sparks.main;
            main.startLifetime = 0.26f;
            main.startSpeed = -4.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.50f, 0.96f, 1f, 1f), new Color(1f, 0.55f, 0.96f, 1f));
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.rateOverTime = 55f;
            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.4f;
            shape.radiusThickness = 0f;
            SetCrispScaleFade(sparks);
            ParticleSystemRenderer renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.09f;
            renderer.lengthScale = 2.0f;

            return PrefabUtility.SaveAsPrefabAsset(root, TokiChargeOrbPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // -------------------------------------------------------------------------
    // 3. Perorozilla 雙眼雷射：硬邊賽璐珞波狀電漿 + 手繪感青藍火舌眼焰
    // -------------------------------------------------------------------------
    public static BossBeamVisual BuildPerorozillaBeam()
    {
        EnsureFolder();
        EnsureAnimeTextures();
        Mesh tube = GetOrCreateTubeMesh();
        Texture2D shardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ShardTexPath);
        Texture2D flameTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FlameTexPath);
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexPath);
        Texture2D starTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StarTexPath);

        Material coreMat = CreateBeamMaterial("Peroro_BeamCore",
            core: new Color(2.8f, 3.0f, 3.2f, 1f),
            mid: new Color(0.12f, 2.0f, 3.0f, 1f),
            outer: new Color(0.05f, 0.95f, 2.6f, 1f),
            coreSize: 0.50f, coreSoftness: 0.024f, midPos: 0.30f, edgePower: 0.5f, alpha: 1.0f,
            cutout: 0.0f, animFps: 18f,
            axisMode: 0f, startFlare: 0.42f, endFlare: 0.08f,
            wAmp1: 0.28f, wLen1: 26f, wSpeed1: 88f, wAmp2: 0.14f, wLen2: 11f, wSpeed2: 142f, twist: 1f, waveCoreBoost: 0.20f,
            streakTiling: new Vector2(5f, 0.042f), streakSpeed: 5.5f, streakStrength: 0.52f, streakSharpness: 2.2f,
            startFade: 0.02f, endFade: 0.03f, additive: false, queueOffset: 20);

        // 硬邊波狀電漿外衣：把外圍波浪切成銳利賽璐珞青藍條紋，擺脫霧氣感！
        Material waveRibbonMat = CreateBeamMaterial("Peroro_BeamWaveJacket",
            core: new Color(1.8f, 2.7f, 3.1f, 1f),
            mid: new Color(0.08f, 1.95f, 3.0f, 1f),
            outer: new Color(0.04f, 0.95f, 2.5f, 1f),
            coreSize: 0.24f, coreSoftness: 0.022f, midPos: 0.42f, edgePower: 0.85f, alpha: 0.90f,
            cutout: 0.46f, animFps: 16f,
            axisMode: 0f, startFlare: 0.62f, endFlare: 0.14f,
            wAmp1: 0.44f, wLen1: 26f, wSpeed1: 88f, wAmp2: 0.20f, wLen2: 10.5f, wSpeed2: 148f, twist: 2f, waveCoreBoost: 0.22f,
            streakTiling: new Vector2(6f, 0.052f), streakSpeed: 6.8f, streakStrength: 0.85f, streakSharpness: 2.4f,
            startFade: 0.02f, endFade: 0.04f, additive: false, queueOffset: 22);

        Material outerMat = CreateBeamMaterial("Peroro_BeamAura",
            core: new Color(0.4f, 2.1f, 3.0f, 1f),
            mid: new Color(0.06f, 1.4f, 2.7f, 1f),
            outer: new Color(0.03f, 0.65f, 2.2f, 1f),
            coreSize: 0.18f, coreSoftness: 0.028f, midPos: 0.48f, edgePower: 1.15f, alpha: 0.72f,
            cutout: 0.62f, animFps: 15f,
            axisMode: 0f, startFlare: 0.78f, endFlare: 0.18f,
            wAmp1: 0.35f, wLen1: 28f, wSpeed1: 82f, wAmp2: 0.14f, wLen2: 12f, wSpeed2: 132f, twist: 1f, waveCoreBoost: 0.12f,
            streakTiling: new Vector2(4f, 0.036f), streakSpeed: 4.8f, streakStrength: 0.65f, streakSharpness: 2.0f,
            startFade: 0.03f, endFade: 0.05f, additive: true, queueOffset: 23);

        // 賽璐珞硬邊過曝雙眼球 (白熱內核 + 較寬鮮明青藍外環 + 鋸齒波動邊緣)
        Material eyeBallMat = CreateOrbMaterial("Peroro_EyeBallHDR", 0f,
            core: new Color(3.0f, 3.1f, 3.3f, 1f),
            rim: new Color(0.08f, 1.95f, 3.0f, 1f),
            accent: new Color(0.04f, 1.25f, 2.8f, 1f),
            coreRadius: 0.50f, ringWidth: 0.10f, edgeFade: 0.03f, noiseScale: 5.5f, noiseSpeed: 4.5f, noiseStrength: 0.48f,
            rayCount: 0f, rayStrength: 0f, spikyCrown: 0f, animFps: 16f, alpha: 1.0f, additive: false, queueOffset: 25);

        // 用銳利手繪青色火舌貼圖取代原本模糊圓點！
        Material eyeFlameMat = CreateCrispParticleMaterial("Peroro_EyeFlame", flameTex, new Color(0.28f, 1.95f, 3.0f, 1f), false, 26);
        Material eyeStarMat = CreateCrispParticleMaterial("Peroro_MuzzleGlow", starTex, new Color(0.8f, 2.2f, 3.0f, 1f), true, 27);
        // 落點紅圈：改用柔和淡透的加算品紅紅光 (低透明度)，保留危險提示同時徹底消除廉價實色貼片感
        Material impactRingMat = CreateCrispParticleMaterial("Peroro_ImpactRing", ringTex, new Color(1.45f, 0.28f, 0.48f, 0.45f), true, 26);
        Material impactShardMat = CreateCrispParticleMaterial("Peroro_ImpactSpark", shardTex, new Color(0.55f, 2.1f, 3.0f, 1f), false, 27);

        GameObject root = new GameObject("Boss_Beam");
        try
        {
            Renderer[] tubes =
            {
                CreateTube(root.transform, "BeamCore", tube, coreMat),
                CreateTube(root.transform, "BeamWaveJacket", tube, waveRibbonMat),
                CreateTube(root.transform, "BeamOuterAura", tube, outerMat),
            };
            float[] scales = { 0.48f, 0.90f, 1.38f };

            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root.transform, false);

            // 眼部銳利星芒脈動
            ParticleSystem muzzleGlow = CreateParticleSystem(muzzle, "MuzzleGlow", eyeStarMat, worldSpace: true, playOnAwake: false);
            ParticleSystem.MainModule glowMain = muzzleGlow.main;
            glowMain.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            glowMain.startSpeed = 0f;
            glowMain.startSize = new ParticleSystem.MinMaxCurve(26f, 36f);
            glowMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI);
            glowMain.startColor = new Color(0.65f, 0.96f, 1f, 0.85f);
            glowMain.maxParticles = 16;
            ParticleSystem.EmissionModule glowEmit = muzzleGlow.emission;
            glowEmit.rateOverTime = 20f;
            SetCrispScaleFade(muzzleGlow);

            CreateSphere(muzzle, "EyeBall", 23.5f, eyeBallMat);
            CreatePeroroEyeFlame(muzzleGlow.transform, eyeFlameMat);

            Transform impact = new GameObject("Impact").transform;
            impact.SetParent(root.transform, false);
            ParticleSystem ripples = CreateGroundRipples(impact, "GroundRipples", impactRingMat, new Color(1f, 0.42f, 0.56f, 0.38f), 5.5f, 6.0f, 4.8f, softFade: true);
            CreateImpactSparks(ripples.transform, "Sparks", impactShardMat, new Color(0.65f, 0.96f, 1f, 1f), 75f, 18f, 36f);
            CreateImpactStarBurst(ripples.transform, "ImpactCoreFlash", eyeStarMat, new Color(1f, 0.92f, 1f, 1f), 11f, 16f);

            BossBeamVisual visual = ConfigureBossBeamVisual(root, tubes, scales, 9.5f, 12f, muzzle, impact, muzzleGlow, ripples);
            return PrefabUtility.SaveAsPrefabAsset(root, PeroroBeamPath).GetComponent<BossBeamVisual>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // -------------------------------------------------------------------------
    // 4. Binah 三道光炮 + 全場光錐 + 蓄力球：白金硬邊賽璐珞 + 水墨黑雷 + 漫畫尖刺爆炎
    // -------------------------------------------------------------------------
    public static void UpgradeBinahPrefab()
    {
        EnsureFolder();
        EnsureAnimeTextures();
        GameObject binah = PrefabUtility.LoadPrefabContents(BinahPrefabBuilder.PrefabPath);
        try
        {
            BinahLaneBeamAttack laneAttack = binah.GetComponent<BinahLaneBeamAttack>();
            if (laneAttack != null)
            {
                SerializedObject so = new SerializedObject(laneAttack);
                SerializedProperty effects = so.FindProperty("beamEffects");
                for (int i = 0; i < effects.arraySize; i++)
                {
                    GameObject laneObj = effects.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                    if (laneObj == null) continue;
                    RebuildBinahLaneBeamChildren(laneObj.transform);
                }
            }

            BinahCannonMechanic mechanic = binah.GetComponent<BinahCannonMechanic>();
            if (mechanic != null)
            {
                SerializedObject mso = new SerializedObject(mechanic);
                GameObject cannonObj = mso.FindProperty("beamEffect").objectReferenceValue as GameObject;
                if (cannonObj != null)
                {
                    Renderer renderer = cannonObj.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        renderer.sharedMaterial = GetOrCreateBinahCannonConeMaterial();
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        renderer.receiveShadows = false;
                    }
                }

                mso.FindProperty("beamColor").colorValue = Color.white;
                mso.ApplyModifiedPropertiesWithoutUndo();

                GameObject chargeObj = mso.FindProperty("chargeEffect").objectReferenceValue as GameObject;
                if (chargeObj != null) UpgradeBinahChargeOrb(chargeObj.transform);
            }

            PrefabUtility.SaveAsPrefabAsset(binah, BinahPrefabBuilder.PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(binah);
        }
    }

    public static void RebuildBinahLaneBeamChildren(Transform laneRoot)
    {
        EnsureFolder();
        for (int i = laneRoot.childCount - 1; i >= 0; i--) Object.DestroyImmediate(laneRoot.GetChild(i).gameObject);

        Mesh cylinder = ToonBeamMeshes.GetOrCreateCylinder();

        // Binah (對照實機影片 00:07)：純白金高熱核心 → 熾烈橘紅邊 → 極細水墨黑紅雷絲 (零紫光！)，嘴口極細集束、前端錐形張開爆裂
        Material coreMat = CreateBeamMaterial("Binah_BeamCore",
            core: new Color(3.2f, 3.05f, 1.95f, 1f),
            mid: new Color(2.9f, 1.35f, 0.08f, 1f),
            outer: new Color(2.4f, 0.28f, 0.02f, 1f),
            coreSize: 0.60f, coreSoftness: 0.022f, midPos: 0.28f, edgePower: 0.45f, alpha: 1.0f,
            cutout: 0.0f, animFps: 18f,
            axisMode: 1f, startFlare: -0.52f, endFlare: 0.72f,
            wAmp1: 0.03f, wLen1: 26f, wSpeed1: 120f, wAmp2: 0.018f, wLen2: 11f, wSpeed2: 175f, twist: 1f, waveCoreBoost: 0.08f,
            streakTiling: new Vector2(6f, 0.055f), streakSpeed: 9.0f, streakStrength: 0.52f, streakSharpness: 2.5f,
            startFade: 0.02f, endFade: 0.03f, additive: false, queueOffset: 20);

        // Layer 1：緊貼核心的熾烈金橘作畫烈焰帶 (同樣從嘴部極細集束、往落點炸開)
        Material fireRibbonMat = CreateBeamMaterial("Binah_BeamFireJacket",
            core: new Color(3.0f, 2.3f, 0.45f, 1f),
            mid: new Color(2.7f, 0.85f, 0.05f, 1f),
            outer: new Color(2.2f, 0.22f, 0.02f, 1f),
            coreSize: 0.26f, coreSoftness: 0.020f, midPos: 0.40f, edgePower: 0.85f, alpha: 0.90f,
            cutout: 0.56f, animFps: 16f,
            axisMode: 1f, startFlare: -0.45f, endFlare: 0.95f,
            wAmp1: 0.07f, wLen1: 22f, wSpeed1: 130f, wAmp2: 0.035f, wLen2: 10f, wSpeed2: 185f, twist: 2f, waveCoreBoost: 0.12f,
            streakTiling: new Vector2(7f, 0.062f), streakSpeed: 10.2f, streakStrength: 0.84f, streakSharpness: 2.6f,
            startFade: 0.02f, endFade: 0.04f, additive: false, queueOffset: 22);

        // Layer 2 & 3：極細甩動水墨黑紅雷絲 (對照影片 00:07：零紫光，純黑＋暗紅橘邊，輕盈纏繞不遮光柱)
        Material darkInnerMat = CreateDarkLightningMaterial("Binah_DarkLightning_Inner",
            boltCount: 2f, thickness: 0.014f, rimWidth: 1.45f, segLen: 26f, jitter: 0.10f,
            twist: 0.0050f, speed: 82f, flickerRate: 15f, visible: 0.88f, subStrength: 0.18f, displaceAmp: 0.09f, queueOffset: 24,
            accentColor: new Color(2.6f, 0.55f, 0.05f, 1.0f));

        Material darkOuterMat = CreateDarkLightningMaterial("Binah_DarkLightning_Outer",
            boltCount: 1f, thickness: 0.012f, rimWidth: 1.50f, segLen: 22f, jitter: 0.14f,
            twist: -0.0065f, speed: 98f, flickerRate: 16f, visible: 0.82f, subStrength: 0.12f, displaceAmp: 0.15f, queueOffset: 25,
            accentColor: new Color(2.5f, 0.45f, 0.04f, 1.0f));

        // 嘴口俐落純黑＋熾橘彎月能量環 (零紫光)
        Material darkCrescentMat = CreateOrbMaterial("Binah_MuzzleDarkCrescent", 2f,
            core: new Color(0.015f, 0.004f, 0.004f, 1f),
            rim: new Color(2.5f, 0.42f, 0.04f, 1f),
            accent: new Color(2.8f, 0.85f, 0.08f, 1f),
            coreRadius: 0.72f, ringWidth: 0.068f, edgeFade: 0.02f, noiseScale: 6f, noiseSpeed: 4.5f, noiseStrength: 0.28f,
            rayCount: 0f, rayStrength: 0f, spikyCrown: 0f, animFps: 15f, alpha: 0.95f, additive: false, queueOffset: 26);

        // 掃射前端：順著光束方向前衝的日系白金橘尖刺爆炎 (雙交叉縱向平面，從俯視視角看像向前噴射的烈焰矛尖，非圓花貼片！)
        Material tipCrownMat = CreateOrbMaterial("Binah_TipFlare", 1f,
            core: new Color(3.2f, 3.0f, 1.85f, 1f),
            rim: new Color(2.8f, 1.25f, 0.08f, 1f),
            accent: new Color(2.3f, 0.25f, 0.03f, 1f),
            coreRadius: 0.42f, ringWidth: 0.07f, edgeFade: 0.02f, noiseScale: 6f, noiseSpeed: 6.0f, noiseStrength: 0.45f,
            rayCount: 8f, rayStrength: 1.15f, spikyCrown: 1f, animFps: 16f, alpha: 0.96f, additive: false, queueOffset: 27);

        // 緊緻高能集束比例 (核心 0.56 / 烈焰 0.76，黑雷輕盈環繞在外 0.90 / 1.28)
        AddCylinder(laneRoot, "BeamCore", cylinder, 0.56f, coreMat);
        AddCylinder(laneRoot, "BeamFireJacket", cylinder, 0.76f, fireRibbonMat);
        AddCylinder(laneRoot, "DarkLightningInner", cylinder, 0.90f, darkInnerMat);
        AddCylinder(laneRoot, "DarkLightningOuter", cylinder, 1.28f, darkOuterMat);

        // 嘴口一道緊湊的黑橘能量彎月環
        CreateQuad(laneRoot, "MuzzleDarkArc_A", new Vector3(0f, -0.88f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.85f, 1.85f, 1f), darkCrescentMat);

        // 前端方向性尖刺爆炎 (沿光束軸交叉兩片，拉出往前衝擊的火焰銳角)
        CreateQuad(laneRoot, "TipBlast_A", new Vector3(0f, 0.88f, 0f), Quaternion.Euler(0f, 0f, 0f), new Vector3(2.35f, 0.26f, 1f), tipCrownMat);
        CreateQuad(laneRoot, "TipBlast_B", new Vector3(0f, 0.88f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(2.35f, 0.26f, 1f), tipCrownMat);
    }

    public static Material GetOrCreateBinahCannonConeMaterial()
    {
        EnsureFolder();
        string path = Folder + "/Binah_CannonCone.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find(BinahConeShaderName);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_CoreColor", new Color(3.4f, 3.0f, 1.8f, 1f));
        mat.SetColor("_BeamColor", new Color(2.6f, 1.15f, 0.12f, 1f));
        mat.SetColor("_EdgeColor", new Color(2.0f, 0.24f, 0.04f, 1f));
        mat.SetColor("_DarkBoltColor", new Color(0.015f, 0.004f, 0.004f, 1f));
        mat.SetColor("_AccentColor", new Color(2.5f, 0.45f, 0.04f, 1f));
        mat.SetFloat("_StreamSpeed", 6.2f);
        mat.SetVector("_StreamTiling", new Vector4(10f, 4.5f, 0f, 0f));
        mat.SetFloat("_BoltCount", 3f);
        mat.SetFloat("_FlickerRate", 15f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void UpgradeBinahChargeOrb(Transform orb)
    {
        // 蓄力球：對照影片 00:06 — 純白金高熱橘核 + 外纏俐落黑橘能量環 (零紫光)
        Material chargeCoreMat = CreateOrbMaterial("Binah_ChargeOrbHDR", 0f,
            core: new Color(3.0f, 2.8f, 1.7f, 1f),
            rim: new Color(2.6f, 0.95f, 0.08f, 1f),
            accent: new Color(2.3f, 0.28f, 0.03f, 1f),
            coreRadius: 0.58f, ringWidth: 0.08f, edgeFade: 0.025f, noiseScale: 6.5f, noiseSpeed: 5.5f, noiseStrength: 0.45f,
            rayCount: 0f, rayStrength: 0f, spikyCrown: 0f, animFps: 15f, alpha: 1.0f, additive: false, queueOffset: 25);

        Transform core = orb.Find("Core");
        if (core != null)
        {
            Renderer r = core.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = chargeCoreMat;
            core.localScale = Vector3.one * 0.92f;
        }

        Transform existingArc = orb.Find("ChargeDarkArc");
        if (existingArc != null) Object.DestroyImmediate(existingArc.gameObject);
        Material darkCrescentMat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Binah_MuzzleDarkCrescent.mat");
        if (darkCrescentMat != null)
        {
            CreateQuad(orb, "ChargeDarkArc", Vector3.zero, Quaternion.identity, Vector3.one * 2.2f, darkCrescentMat);
        }
    }

    // -------------------------------------------------------------------------
    // 5. 生成四張銳利硬邊日系動畫粒子貼圖 (零模糊圓點！)
    // -------------------------------------------------------------------------
    private static void EnsureAnimeTextures()
    {
        SaveTexture(ShardTexPath, "Anime_Shard_Tex", GenerateShardTexture(128));
        SaveTexture(FlameTexPath, "Anime_FlameTongue_Tex", GenerateFlameTongueTexture(128));
        SaveTexture(RingTexPath, "Anime_Ring_Tex", GenerateDoubleRingTexture(256));
        SaveTexture(StarTexPath, "Anime_StarSpark_Tex", GenerateStarSparkTexture(128));
    }

    // 銳利拉長鑽石／能量針碎片 (硬邊白色，粒子著色呈現粉/青/紫高能光片)
    private static Color[] GenerateShardTexture(int size)
    {
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                // 細長菱形針刺：沿 Y 拉長、X 收窄
                float d = Mathf.Abs(u) * 3.0f + Mathf.Abs(v) * 1.05f;
                float a = Mathf.Clamp01((0.92f - d) * 16f);
                float core = Mathf.Clamp01((0.55f - d) * 14f);
                float tint = Mathf.Lerp(0.82f, 1f, core);
                px[y * size + x] = new Color(tint, tint, tint, a);
            }
        }
        return px;
    }

    // 硬邊手繪感賽璐珞火舌／能量焰 (上尖下圓略彎，取代模糊棉花團)
    private static Color[] GenerateFlameTongueTexture(int size)
    {
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float bend = Mathf.Sin(v * Mathf.PI) * 0.14f;
                float width = 0.72f * Mathf.Pow(Mathf.Clamp01(1f - v), 0.78f) * Mathf.Sqrt(Mathf.Clamp01(v * 4.5f));
                float body = width > 0.001f ? 1f - Mathf.Abs(u - bend) / width : -1f;
                // 側邊分出一撮小火苗增加手繪感
                float tv = (v - 0.35f) / 0.45f;
                float tw = 0.24f * Mathf.Clamp01(1f - tv) * Mathf.Sqrt(Mathf.Clamp01(tv * 4f));
                float side = (tv > 0f && tw > 0.001f) ? 1f - Mathf.Abs(u + 0.38f - tv * 0.12f) / tw : -1f;
                float shape = Mathf.Max(body, side * 0.75f);
                float a = Mathf.Clamp01(shape * 22f);
                // 內芯偏白、邊緣吃粒子顏色，呈現賽璐珞雙層火舌
                float inner = Mathf.Clamp01((shape - 0.42f) * 16f);
                float lum = Mathf.Lerp(0.78f, 1.0f, inner);
                px[y * size + x] = new Color(lum, lum, lum, a);
            }
        }
        return px;
    }

    // 雙線精緻衝擊波環 (細銳雙圈 + 微柔外暈，讓地面漣漪清透有層次不顯廉價)
    private static Color[] GenerateDoubleRingTexture(int size)
    {
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float outer = Mathf.Clamp01((0.028f - Mathf.Abs(r - 0.84f)) * 45f);
                float outerGlow = Mathf.Exp(-Mathf.Abs(r - 0.84f) * 18f) * 0.35f;
                float inner = Mathf.Clamp01((0.014f - Mathf.Abs(r - 0.68f)) * 55f) * 0.65f;
                float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(outer, outerGlow), inner));
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return px;
    }

    // 銳利動畫十字尖星閃光 (針尖型四芒＋斜四芒，絕不圓鈍像花瓣！)
    private static Color[] GenerateStarSparkTexture(int size)
    {
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                // 水平 + 垂直極銳利十字針刺
                float hSpike = Mathf.Clamp01((0.11f * Mathf.Clamp01(1f - Mathf.Abs(u)) - Mathf.Abs(v)) * 28f);
                float vSpike = Mathf.Clamp01((0.11f * Mathf.Clamp01(1f - Mathf.Abs(v)) - Mathf.Abs(u)) * 28f);
                // 45 度細長斜星芒
                float du = (u + v) * 0.7071f;
                float dv = (u - v) * 0.7071f;
                float d1Spike = Mathf.Clamp01((0.065f * Mathf.Clamp01(0.75f - Mathf.Abs(du)) - Mathf.Abs(dv)) * 32f);
                float d2Spike = Mathf.Clamp01((0.065f * Mathf.Clamp01(0.75f - Mathf.Abs(dv)) - Mathf.Abs(du)) * 32f);
                float center = Mathf.Clamp01((0.20f - r) * 18f);
                float a = Mathf.Max(center, Mathf.Max(Mathf.Max(hSpike, vSpike), Mathf.Max(d1Spike, d2Spike)));
                a *= Mathf.Clamp01((0.96f - r) * 16f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return px;
    }

    private static void SaveTexture(string path, string name, Color[] pixels)
    {
        int size = Mathf.RoundToInt(Mathf.Sqrt(pixels.Length));
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        bool isNew = tex == null;
        if (isNew) tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = name;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels(pixels);
        tex.Apply();
        if (isNew) AssetDatabase.CreateAsset(tex, path);
        else EditorUtility.SetDirty(tex);
    }

    // -------------------------------------------------------------------------
    // Helper: 材質 / 網格 / 粒子建置
    // -------------------------------------------------------------------------
    private static Material CreateBeamMaterial(
        string name, Color core, Color mid, Color outer,
        float coreSize, float coreSoftness, float midPos, float edgePower, float alpha,
        float cutout, float animFps,
        float axisMode, float startFlare, float endFlare,
        float wAmp1, float wLen1, float wSpeed1, float wAmp2, float wLen2, float wSpeed2, float twist, float waveCoreBoost,
        Vector2 streakTiling, float streakSpeed, float streakStrength, float streakSharpness,
        float startFade, float endFade, bool additive, int queueOffset)
    {
        string path = Folder + "/" + name + ".mat";
        Shader shader = Shader.Find(BeamShaderName);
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

        mat.SetColor("_CoreColor", core);
        mat.SetColor("_MidColor", mid);
        mat.SetColor("_OuterColor", outer);
        mat.SetFloat("_CoreSize", coreSize);
        mat.SetFloat("_CoreSoftness", coreSoftness);
        mat.SetFloat("_MidPos", midPos);
        mat.SetFloat("_EdgePower", edgePower);
        mat.SetFloat("_Alpha", alpha);
        mat.SetFloat("_CutoutThreshold", cutout);
        mat.SetFloat("_AnimFps", animFps);
        mat.SetFloat("_AxisMode", axisMode);
        mat.SetFloat("_StartFlare", startFlare);
        mat.SetFloat("_EndFlare", endFlare);
        mat.SetFloat("_WaveAmp1", wAmp1);
        mat.SetFloat("_WaveLen1", wLen1);
        mat.SetFloat("_WaveSpeed1", wSpeed1);
        mat.SetFloat("_WaveAmp2", wAmp2);
        mat.SetFloat("_WaveLen2", wLen2);
        mat.SetFloat("_WaveSpeed2", wSpeed2);
        mat.SetFloat("_WaveTwist", twist);
        mat.SetFloat("_WaveCoreBoost", waveCoreBoost);
        mat.SetVector("_StreakTiling", new Vector4(streakTiling.x, streakTiling.y, 0f, 0f));
        mat.SetFloat("_StreakSpeed", streakSpeed);
        mat.SetFloat("_StreakStrength", streakStrength);
        mat.SetFloat("_StreakSharpness", streakSharpness);
        mat.SetFloat("_StartFade", startFade);
        mat.SetFloat("_EndFade", endFade);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_Cull", (float)(cutout > 0.01f ? CullMode.Off : CullMode.Back));
        mat.SetFloat("_ZWrite", 0f);
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrbMaterial(
        string name, float shapeMode, Color core, Color rim, Color accent,
        float coreRadius, float ringWidth, float edgeFade, float noiseScale, float noiseSpeed, float noiseStrength,
        float rayCount, float rayStrength, float spikyCrown, float animFps, float alpha, bool additive, int queueOffset)
    {
        string path = Folder + "/" + name + ".mat";
        Shader shader = Shader.Find(OrbShaderName);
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

        mat.SetFloat("_ShapeMode", shapeMode);
        mat.SetColor("_CoreColor", core);
        mat.SetColor("_RimColor", rim);
        mat.SetColor("_AccentColor", accent);
        mat.SetFloat("_CoreRadius", coreRadius);
        mat.SetFloat("_RingWidth", ringWidth);
        mat.SetFloat("_EdgeFade", edgeFade);
        mat.SetFloat("_NoiseScale", noiseScale);
        mat.SetFloat("_NoiseSpeed", noiseSpeed);
        mat.SetFloat("_NoiseStrength", noiseStrength);
        mat.SetFloat("_RayCount", rayCount);
        mat.SetFloat("_RayStrength", rayStrength);
        mat.SetFloat("_SpikyCrown", spikyCrown);
        mat.SetFloat("_AnimFps", animFps);
        mat.SetFloat("_Alpha", alpha);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_Cull", (float)(shapeMode > 0.5f ? CullMode.Off : CullMode.Back));
        mat.SetFloat("_ZWrite", 0f);
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateDarkLightningMaterial(
        string name, float boltCount, float thickness, float rimWidth, float segLen, float jitter,
        float twist, float speed, float flickerRate, float visible, float subStrength, float displaceAmp, int queueOffset, Color? accentColor = null)
    {
        string path = Folder + "/" + name + ".mat";
        Shader shader = Shader.Find(DarkLightningShaderName);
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

        mat.SetColor("_BoltColor", new Color(0.015f, 0.004f, 0.004f, 1.0f));
        mat.SetColor("_RimColor", new Color(2.4f, 0.35f, 0.04f, 1.0f));
        mat.SetColor("_AccentColor", accentColor ?? new Color(2.6f, 0.55f, 0.05f, 1.0f));
        mat.SetFloat("_BoltCount", boltCount);
        mat.SetFloat("_Thickness", thickness);
        mat.SetFloat("_RimWidth", rimWidth);
        mat.SetFloat("_SegmentLength", segLen);
        mat.SetFloat("_Jitter", jitter);
        mat.SetFloat("_Twist", twist);
        mat.SetFloat("_Speed", speed);
        mat.SetFloat("_FlickerRate", flickerRate);
        mat.SetFloat("_Visible", visible);
        mat.SetFloat("_SubBoltStrength", subStrength);
        mat.SetFloat("_DisplaceAmp", displaceAmp);
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateCrispParticleMaterial(string name, Texture2D texture, Color baseColor, bool additive, int queueOffset)
    {
        string path = Folder + "/" + name + ".mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetTexture("_BaseMap", texture);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", additive ? 2f : 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", (float)CullMode.Off);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static BossBeamVisual ConfigureBossBeamVisual(
        GameObject root, Renderer[] tubes, float[] scales, float width, float startBackOffset,
        Transform muzzle, Transform impact, ParticleSystem muzzleParticles, ParticleSystem impactParticles)
    {
        BossBeamVisual visual = root.AddComponent<BossBeamVisual>();
        SerializedObject serialized = new SerializedObject(visual);
        SerializedProperty tubesProp = serialized.FindProperty("beamTubes");
        tubesProp.arraySize = tubes.Length;
        for (int i = 0; i < tubes.Length; i++) tubesProp.GetArrayElementAtIndex(i).objectReferenceValue = tubes[i];
        SerializedProperty scalesProp = serialized.FindProperty("tubeWidthScales");
        scalesProp.arraySize = scales.Length;
        for (int i = 0; i < scales.Length; i++) scalesProp.GetArrayElementAtIndex(i).floatValue = scales[i];
        serialized.FindProperty("width").floatValue = width;
        serialized.FindProperty("startBackOffset").floatValue = startBackOffset;
        serialized.FindProperty("muzzle").objectReferenceValue = muzzle;
        serialized.FindProperty("impact").objectReferenceValue = impact;
        serialized.FindProperty("muzzleParticles").objectReferenceValue = muzzleParticles;
        serialized.FindProperty("impactParticles").objectReferenceValue = impactParticles;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return visual;
    }

    private static Renderer CreateTube(Transform parent, string name, Mesh mesh, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    private static void AddCylinder(Transform parent, string name, Mesh mesh, float widthScale, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(widthScale, 1f, widthScale);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void CreateSphere(Transform parent, string name, float diameter, Material mat)
    {
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = name;
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.transform.SetParent(parent, false);
        ball.transform.localScale = Vector3.one * diameter;
        Renderer r = ball.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static void CreateQuad(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = localPos;
        quad.transform.localRotation = localRot;
        quad.transform.localScale = localScale;
        Renderer r = quad.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static ParticleSystem CreateRingBurstSystem(
        Transform parent, string name, Mesh quad, Material mat,
        float rate, float lifetime, float speedMin, float speedMax, float sizeStart, float sizeEndMult, Color colorA, Color colorB)
    {
        ParticleSystem ps = CreateParticleSystem(parent, name, mat, worldSpace: false, playOnAwake: false);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = lifetime;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = sizeStart;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.maxParticles = 24;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 0f;
        shape.radius = 0.05f;
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, sizeEndMult));
        SetAnimeHardFade(ps);

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = quad;
        renderer.alignment = ParticleSystemRenderSpace.Local;
        return ps;
    }

    private static void CreateBeamStreakParticles(
        Transform parent, string name, Material mat,
        float radius, float rate, float speedMin, float speedMax, float sizeMin, float sizeMax, Color colorA, Color colorB)
    {
        ParticleSystem ps = CreateParticleSystem(parent, name, mat, worldSpace: false, playOnAwake: false);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.maxParticles = 120;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        // 用窄角圓錐沿本地 +Z (光束方向) 高速向前射出電漿碎片，而不是往上下亂飛！
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 3.5f;
        shape.radius = radius;
        shape.radiusThickness = 0.35f;
        SetCrispScaleFade(ps);

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.08f;
        renderer.lengthScale = 2.6f;
    }

    private static void CreateRecoilRayParticles(Transform parent, string name, Material mat)
    {
        ParticleSystem ps = CreateParticleSystem(parent, name, mat, worldSpace: false, playOnAwake: false);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(34f, 60f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.96f, 1f, 1f), new Color(0.85f, 0.50f, 1f, 1f));
        main.maxParticles = 80;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 65f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 5.5f;
        shape.rotation = new Vector3(0f, 180f, 0f);
        SetCrispScaleFade(ps);

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.09f;
        renderer.lengthScale = 2.4f;
    }

    // Perorozilla 眼周硬邊手繪青藍火舌 (取代模糊圓團！用大小收尾而非半透明霧淡出)
    private static void CreatePeroroEyeFlame(Transform parent, Material mat)
    {
        ParticleSystem ps = CreateParticleSystem(parent, "BlueFlame", mat, worldSpace: true, playOnAwake: false);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, 0.64f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(5.2f, 9.5f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.96f, 1f, 1f), new Color(0.25f, 0.85f, 1f, 1f));
        main.maxParticles = 240;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 135f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.position = new Vector3(0f, 0f, 2f);
        shape.radius = 12.0f;
        shape.radiusThickness = 0.12f;
        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(5f, 10f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 5.5f;
        noise.frequency = 0.15f;
        noise.scrollSpeed = 1.2f;
        noise.octaveCount = 1;
        noise.damping = true;
        SetCrispScaleFade(ps);

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.18f;
        renderer.lengthScale = 1.55f;
    }

    private static ParticleSystem CreateGroundRipples(Transform parent, string name, Material mat, Color color, float rate, float startSize, float endMult, bool softFade = false)
    {
        ParticleSystem ps = CreateParticleSystem(parent, name, mat, worldSpace: true, playOnAwake: false);
        ps.transform.localPosition = new Vector3(0f, 0.22f, 0f);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = 0.54f;
        main.startSpeed = 0f;
        main.startSize = startSize;
        main.startColor = color;
        main.maxParticles = 24;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.75f, 1f, endMult));
        if (softFade) SetSoftFadeOut(ps);
        else SetAnimeHardFade(ps);
        ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        return ps;
    }

    private static void SetSoftFadeOut(ParticleSystem ps)
    {
        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.45f, 0.45f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
    }

    private static void CreateImpactSparks(Transform parent, string name, Material mat, Color color, float rate, float speedMin, float speedMax)
    {
        ParticleSystem ps = CreateParticleSystem(parent, name, mat, worldSpace: true, playOnAwake: false);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.85f);
        main.startColor = color;
        main.gravityModifier = 1.8f;
        main.maxParticles = 100;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 2.4f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        SetCrispScaleFade(ps);
        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.08f;
        renderer.lengthScale = 1.9f;
    }

    private static void CreateImpactStarBurst(Transform parent, string name, Material mat, Color color, float minSize, float maxSize)
    {
        ParticleSystem ps = CreateParticleSystem(parent, name, mat, worldSpace: true, playOnAwake: false);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.10f, 0.20f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI);
        main.startColor = color;
        main.maxParticles = 16;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 24f;
        SetCrispScaleFade(ps);
    }

    private static ParticleSystem CreateParticleSystem(Transform parent, string name, Material mat, bool worldSpace, bool playOnAwake)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = playOnAwake;
        main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = false;
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }

    // 日系動畫粒子經典收尾：維持 100% 不透明直到最後靠「快速縮成 0」消失，絕不產生廉價半透明殘影！
    private static void SetCrispScaleFade(ParticleSystem ps)
    {
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.35f), new Keyframe(0.18f, 1.0f), new Keyframe(0.75f, 0.85f), new Keyframe(1f, 0f)));
    }

    // 衝擊波環：前 75% 保持實色，最後 25% 俐落淡出
    private static void SetAnimeHardFade(ParticleSystem ps)
    {
        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.72f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
    }

    private static Mesh GetOrCreateTubeMesh()
    {
        return PerorozillaBeamBuilder.GetOrCreateTubeMesh();
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "AnimeBeam");
    }
}
#endif
