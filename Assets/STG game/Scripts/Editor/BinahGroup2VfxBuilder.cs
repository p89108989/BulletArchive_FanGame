#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 第二組 Binah 剩餘特效全面升級建置器 (Tools/STG/Upgrade Binah Cannon And Tail VFX)：
// 1. 終極光炮蓄力球 (Boss_Binah/.../ChargeOrb)：移除舊暗濁 Dark/Flame 球與模糊圓點，統一為白金橘紅高能核 + 雙正交水墨黑紅彎月弧 + 銳利內聚針狀火星 + 脈衝聚能環
// 2. 終極光炮光錐 (Binah_CannonCone.mat)：套用升級版 STG/BinahCannonCone (白金嘴核 + 縱向動漫能量條紋 + 節制細絲水墨黑紅雷 + 落地焦灼帶)
// 3. 光炮爆煙 (CannonBeamSmoke) & 清場破壞沙塵 (CannonClearingDust)：升級為落日沙漠賽璐珞沙雲 + 高熱火星 / 飛濺砂岩塊 / 橫掃風沙流線
// 4. 全場流沙 (Quicksand)：升級 SandLayer 為落日沙漠暖金波紋流沙貼圖 + 賽璐珞流沙塵與高速流沙條紋
// 5. 尾巴 (Binah_Tail.prefab)：
//    - AppearDust / DeathDust：多層次落日沙漠破土/沉地沙爆 (賽璐珞沙雲 + 砂岩碎塊 + 飛沙條紋 + 貼地衝擊沙環，保留 DeathDust stopAction=Destroy)
//    - SandWave：從誤用的治療包薄荷綠 Fx_Dust 改為專屬落日沙漠賽璐珞沙浪材質 (Binah_TailSandWave.mat) 並強化浪陣層次
public static class BinahGroup2VfxBuilder
{
    private const string BinahFxFolder = "Assets/STG game/resources/prefab/BinahFX";
    private const string AnimeBeamFolder = "Assets/STG game/resources/prefab/AnimeBeam";
    private const string BossPrefabPath = "Assets/STG game/resources/prefab/Boss_Binah.prefab";
    private const string TailPrefabPath = BinahFxFolder + "/Binah_Tail.prefab";

    // 已升級的共用 Binah 落日沙漠與動畫光束素材
    private const string CelSandCloudMatPath = BinahFxFolder + "/Binah_CelSandCloud.mat";
    private const string SandClodMatPath = BinahFxFolder + "/Binah_SandClod.mat";
    private const string SandStreakMatPath = BinahFxFolder + "/Binah_SandStreak.mat";
    private const string SandRingMatPath = BinahFxFolder + "/Binah_SandRing.mat";
    private const string FireEmbersMatPath = BinahFxFolder + "/Binah_FireEmbers.mat";

    private const string ChargeCoreMatPath = AnimeBeamFolder + "/Binah_ChargeOrbHDR.mat";
    private const string DarkCrescentMatPath = AnimeBeamFolder + "/Binah_MuzzleDarkCrescent.mat";
    private const string CannonConeMatPath = AnimeBeamFolder + "/Binah_CannonCone.mat";
    private const string StarSparkTexPath = AnimeBeamFolder + "/Anime_StarSpark_Tex.asset";
    private const string RingTexPath = AnimeBeamFolder + "/Anime_Ring_Tex.asset";
    private const string SparkNeedleTexPath = BinahFxFolder + "/Anime_SparkNeedle_Tex.asset";

    // 本組新建／升級資產
    private const string ChargeHaloMatPath = BinahFxFolder + "/Binah_ChargeHaloStar.mat";
    private const string ChargeSparksMatPath = BinahFxFolder + "/Binah_ChargeSparksNeedle.mat";
    private const string ChargeRingMatPath = BinahFxFolder + "/Binah_ChargeContractRing.mat";
    private const string SandFlowTexPath = BinahFxFolder + "/Binah_SandFlow.asset";
    private const string SandFlowMatPath = BinahFxFolder + "/Binah_SandFlow.mat";
    private const string TailSandWaveMatPath = BinahFxFolder + "/Binah_TailSandWave.mat";

    // 落日沙漠統一色盤 (與 BinahVfxUpgradeBuilder 一致)
    private static readonly Color SandCrestSrgb = new Color(1.00f, 0.85f, 0.58f, 1f);
    private static readonly Color SandLitSrgb = new Color(0.92f, 0.67f, 0.40f, 1f);
    private static readonly Color SandMidSrgb = new Color(0.80f, 0.54f, 0.32f, 1f);
    private static readonly Color SandShadowSrgb = new Color(0.56f, 0.34f, 0.24f, 1f);
    private static readonly Color ScorchSmokeLight = new Color(0.95f, 0.68f, 0.36f, 0.76f);
    private static readonly Color ScorchSmokeDark = new Color(0.56f, 0.32f, 0.18f, 0.70f);

    [MenuItem("Tools/STG/Upgrade Binah Cannon And Tail VFX")]
    public static void UpgradeAll()
    {
        UpgradeCannonConeMaterial();
        UpgradeSandFlowAssets();
        Material tailWaveMat = GetOrCreateTailSandWaveMaterial();
        UpgradeBossBinahCannonAndQuicksand();
        UpgradeBinahTailPrefab(tailWaveMat);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BinahGroup2VfxBuilder] 已完成 Binah 終極光炮(蓄力球/光錐/爆煙/清場沙塵/流沙) 與尾巴(破土/死亡揚沙/拍地沙浪) 全面升級");
    }

    // -------------------------------------------------------------------------
    // 1. 升級終極光炮光錐材質 (STG/BinahCannonCone)
    // -------------------------------------------------------------------------
    private static void UpgradeCannonConeMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(CannonConeMatPath);
        Shader shader = Shader.Find("STG/BinahCannonCone");
        if (mat == null || shader == null)
        {
            Debug.LogWarning("[BinahGroup2VfxBuilder] 找不到 Binah_CannonCone.mat 或 STG/BinahCannonCone");
            return;
        }

        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_CoreColor", new Color(3.5f, 3.15f, 1.95f, 1f));
        mat.SetColor("_BeamColor", new Color(2.85f, 1.28f, 0.12f, 1f));
        mat.SetColor("_EdgeColor", new Color(2.15f, 0.28f, 0.04f, 1f));
        mat.SetColor("_DarkBoltColor", new Color(0.012f, 0.004f, 0.004f, 1f));
        mat.SetColor("_AccentColor", new Color(2.65f, 0.48f, 0.05f, 1f));
        mat.SetFloat("_StreamSpeed", 7.2f);
        mat.SetVector("_StreamTiling", new Vector4(14f, 3.2f, 0f, 0f));
        mat.SetFloat("_BoltCount", 3f);
        mat.SetFloat("_FlickerRate", 16f);
        EditorUtility.SetDirty(mat);
    }

    // -------------------------------------------------------------------------
    // 2. 升級全場流沙貼圖與材質 (落日沙漠暖金賽璐珞波紋，告別灰白噪點)
    // -------------------------------------------------------------------------
    private static void UpgradeSandFlowAssets()
    {
        const int size = 256;
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandFlowTexPath);
        bool isNew = tex == null;
        if (isNew) tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "Binah_SandFlow";
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;

        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (float)y / size;
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                // 無縫週期沙漠波紋 + 順流風蝕沙脊 (uv 往 +Z 捲動時呈現奔湧流沙層次)
                float waveA = Mathf.Sin((v * 5f + Mathf.Sin(u * Mathf.PI * 4f) * 0.24f + Mathf.Cos(u * Mathf.PI * 2f) * 0.14f) * Mathf.PI * 2f);
                float waveB = Mathf.Sin((v * 11f - Mathf.Cos(u * Mathf.PI * 6f) * 0.18f + u * 2f) * Mathf.PI * 2f);
                float streak = Mathf.Sin((u * 12f + Mathf.Sin(v * Mathf.PI * 4f) * 0.35f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float grain = Mathf.Sin(u * 97f + v * 53f) * Mathf.Cos(u * 41f - v * 89f) * 0.08f;

                float h = Mathf.Clamp01(0.50f + waveA * 0.28f + waveB * 0.12f + (streak - 0.5f) * 0.14f + grain);

                // 三階柔和賽璐珞落日金沙漸層 (亮金沙脊 → 暖橘金流沙 → 黃昏赭影)
                Color c;
                if (h > 0.72f)
                {
                    float t = Mathf.Clamp01((h - 0.72f) / 0.20f);
                    c = Color.Lerp(SandLitSrgb, SandCrestSrgb, t);
                    c.a = Mathf.Lerp(0.56f, 0.84f, t);
                }
                else if (h > 0.36f)
                {
                    float t = Mathf.Clamp01((h - 0.36f) / 0.36f);
                    c = Color.Lerp(SandMidSrgb, SandLitSrgb, t);
                    c.a = Mathf.Lerp(0.36f, 0.56f, t);
                }
                else
                {
                    float t = Mathf.Clamp01(h / 0.36f);
                    c = Color.Lerp(SandShadowSrgb, SandMidSrgb, t);
                    c.a = Mathf.Lerp(0.24f, 0.36f, t);
                }

                // 順流亮沙細線強調流動速度感
                float flowLine = Mathf.Pow(Mathf.Clamp01(streak * (0.5f + 0.5f * waveA)), 4.5f);
                c = Color.Lerp(c, SandCrestSrgb, flowLine * 0.48f);
                c.a = Mathf.Clamp01(c.a + flowLine * 0.22f);
                px[y * size + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply(true);
        if (isNew) AssetDatabase.CreateAsset(tex, SandFlowTexPath);
        else EditorUtility.SetDirty(tex);

        Material mat = GetOrCreateParticleMat(SandFlowMatPath, tex, Color.white, additive: false, queueOffset: 1);
        EditorUtility.SetDirty(mat);
    }

    // -------------------------------------------------------------------------
    // 3. 建立 Binah 尾巴拍地專屬落日沙漠波沙材質 (STG/ToonDust，徹底脫離 HealPack 薄荷綠!)
    // -------------------------------------------------------------------------
    private static Material GetOrCreateTailSandWaveMaterial()
    {
        Shader shader = Shader.Find("STG/ToonDust");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(TailSandWaveMatPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, TailSandWaveMatPath);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        // 落日沙漠三階賽璐珞沙團配色 (與 Binah 沙浪、破土沙塵 100% 一致)
        mat.SetColor("_LightColor", SandCrestSrgb);
        mat.SetColor("_MidColor", SandLitSrgb);
        mat.SetColor("_ShadeColor", SandShadowSrgb);
        mat.SetColor("_RimColor", new Color(1.00f, 0.90f, 0.64f, 1f));
        mat.SetColor("_Color", Color.white);
        mat.SetFloat("_Alpha", 1f);
        mat.SetFloat("_Erode", 0f);
        mat.SetFloat("_Lumps", 0.22f);
        mat.renderQueue = (int)RenderQueue.Transparent + 7;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // -------------------------------------------------------------------------
    // 4. 升級 Boss_Binah.prefab 內的 ChargeOrb / CannonBeamSmoke / CannonClearingDust / Quicksand
    // -------------------------------------------------------------------------
    private static void UpgradeBossBinahCannonAndQuicksand()
    {
        Material celCloudMat = AssetDatabase.LoadAssetAtPath<Material>(CelSandCloudMatPath);
        Material clodMat = AssetDatabase.LoadAssetAtPath<Material>(SandClodMatPath);
        Material streakMat = AssetDatabase.LoadAssetAtPath<Material>(SandStreakMatPath);
        Material emberMat = AssetDatabase.LoadAssetAtPath<Material>(FireEmbersMatPath);
        Material sandFlowMat = AssetDatabase.LoadAssetAtPath<Material>(SandFlowMatPath);
        Material coneMat = AssetDatabase.LoadAssetAtPath<Material>(CannonConeMatPath);

        GameObject binah = PrefabUtility.LoadPrefabContents(BossPrefabPath);
        try
        {
            BinahCannonMechanic mech = binah.GetComponent<BinahCannonMechanic>();
            if (mech == null)
            {
                Debug.LogError("[BinahGroup2VfxBuilder] Boss_Binah 找不到 BinahCannonMechanic");
                return;
            }

            SerializedObject mso = new SerializedObject(mech);

            // (A) CannonBeam 材質同步
            GameObject beamObj = mso.FindProperty("beamEffect").objectReferenceValue as GameObject;
            if (beamObj != null && coneMat != null)
            {
                Renderer r = beamObj.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = coneMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
            mso.FindProperty("beamColor").colorValue = Color.white;
            mso.ApplyModifiedPropertiesWithoutUndo();

            // (B) ChargeOrb 徹底升級
            GameObject chargeObj = mso.FindProperty("chargeEffect").objectReferenceValue as GameObject;
            if (chargeObj != null) RebuildChargeOrb(chargeObj.transform);

            // (C) CannonBeamSmoke 升級 (焦灼沙塵雲 + 飛散高熱火星)
            ParticleSystem beamSmoke = mso.FindProperty("beamSmoke").objectReferenceValue as ParticleSystem;
            if (beamSmoke != null) UpgradeCannonBeamSmoke(beamSmoke, celCloudMat, emberMat);

            // (D) CannonClearingDust 升級 (橫掃沙暴雲 + 飛濺砂岩塊 + 高速風沙流線)
            ParticleSystem clearingDust = mso.FindProperty("clearingDust").objectReferenceValue as ParticleSystem;
            if (clearingDust != null) UpgradeCannonClearingDust(clearingDust, celCloudMat, clodMat, streakMat);

            // (E) Quicksand 升級 (落日金流沙層 + 賽璐珞流沙塵 + 高速流沙條紋)
            GameObject quicksandObj = mso.FindProperty("quicksand").objectReferenceValue as GameObject;
            if (quicksandObj != null) UpgradeQuicksand(quicksandObj.transform, sandFlowMat, celCloudMat, streakMat);

            PrefabUtility.SaveAsPrefabAsset(binah, BossPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(binah);
        }
    }

    private static void RebuildChargeOrb(Transform orb)
    {
        for (int i = orb.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(orb.GetChild(i).gameObject);

        Material coreMat = AssetDatabase.LoadAssetAtPath<Material>(ChargeCoreMatPath);
        Material darkArcMat = AssetDatabase.LoadAssetAtPath<Material>(DarkCrescentMatPath);
        Texture2D starTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StarSparkTexPath);
        Texture2D needleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SparkNeedleTexPath);
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexPath);

        Material haloStarMat = GetOrCreateParticleMat(ChargeHaloMatPath, starTex, new Color(3.0f, 1.45f, 0.22f, 1f), additive: true, queueOffset: 24);
        Material sparksNeedleMat = GetOrCreateParticleMat(ChargeSparksMatPath, needleTex, new Color(3.2f, 1.95f, 0.35f, 1f), additive: true, queueOffset: 26);
        Material contractRingMat = GetOrCreateParticleMat(ChargeRingMatPath, ringTex, new Color(2.8f, 1.15f, 0.14f, 1f), additive: true, queueOffset: 25);

        // 1. 高熱白金橘核心球 (STG/AnimeOrbFlare)
        CreatePrimitive(orb, PrimitiveType.Sphere, "Core", Vector3.zero, Quaternion.identity, Vector3.one * 1.12f, coreMat);

        // 2. 兩道正交水墨黑紅彎月能量弧 (與 Binah 光炮與能量球 100% 統一風格)
        CreatePrimitive(orb, PrimitiveType.Quad, "ChargeDarkArc_A", Vector3.zero, Quaternion.Euler(18f, 0f, 12f), Vector3.one * 2.35f, darkArcMat);
        CreatePrimitive(orb, PrimitiveType.Quad, "ChargeDarkArc_B", Vector3.zero, Quaternion.Euler(78f, 45f, -25f), Vector3.one * 2.15f, darkArcMat);

        // 3. 銳利四芒星芒脈衝光環 (取代舊糊圓點 Halo)
        ParticleSystem halo = CreateLocalChargePS(orb, "Halo", haloStarMat);
        ParticleSystem.MainModule hm = halo.main;
        hm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.45f);
        hm.startSpeed = 0f;
        hm.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.3f);
        hm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        hm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.55f, 0.95f), new Color(1f, 0.46f, 0.08f, 0.85f));
        hm.maxParticles = 24;
        ParticleSystem.EmissionModule he = halo.emission;
        he.rateOverTime = 18f;
        SetSpin(halo, 3.2f);
        SetSizePulseCurve(halo, 0.65f, 1.15f, 0.45f);
        SetSmoothFade(halo, 0.88f);

        // 4. 往球心急速抽吸的銳利白金針狀火花 (Sparks)
        ParticleSystem sparks = CreateLocalChargePS(orb, "Sparks", sparksNeedleMat);
        ParticleSystem.MainModule sm = sparks.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.34f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(-9.5f, -7.2f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.24f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.96f, 0.72f, 1f), new Color(1f, 0.42f, 0.06f, 1f));
        sm.maxParticles = 120;
        ParticleSystem.EmissionModule se = sparks.emission;
        se.rateOverTime = 85f;
        ParticleSystem.ShapeModule ss = sparks.shape;
        ss.enabled = true;
        ss.shapeType = ParticleSystemShapeType.Sphere;
        ss.radius = 2.65f;
        ss.radiusThickness = 0.08f;
        SetSmoothFade(sparks, 1f);
        ParticleSystemRenderer sr = sparks.GetComponent<ParticleSystemRenderer>();
        sr.renderMode = ParticleSystemRenderMode.Stretch;
        sr.velocityScale = 0.09f;
        sr.lengthScale = 2.6f;

        // 5. 向內急速收縮的聚能壓縮光環 (表現極高能量的收束感)
        ParticleSystem rings = CreateLocalChargePS(orb, "ChargeRings", contractRingMat);
        ParticleSystem.MainModule rm = rings.main;
        rm.startLifetime = 0.36f;
        rm.startSpeed = 0f;
        rm.startSize = 3.2f;
        rm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        rm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.45f, 0.90f), new Color(1f, 0.38f, 0.05f, 0.85f));
        rm.maxParticles = 12;
        ParticleSystem.EmissionModule re = rings.emission;
        re.rateOverTime = 7.5f;
        SetSpin(rings, 2.5f);
        ParticleSystem.SizeOverLifetimeModule rsol = rings.sizeOverLifetime;
        rsol.enabled = true;
        rsol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1.0f),
            new Keyframe(0.75f, 0.35f),
            new Keyframe(1f, 0.08f)));
        SetSmoothFade(rings, 0.90f);
    }

    private static void UpgradeCannonBeamSmoke(ParticleSystem smoke, Material celCloudMat, Material emberMat)
    {
        ClearChildren(smoke.transform);
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule m = smoke.main;
        m.loop = true;
        m.playOnAwake = false;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.scalingMode = ParticleSystemScalingMode.Shape;
        m.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
        m.startSpeed = 0f;
        m.startSize = new ParticleSystem.MinMaxCurve(8f, 22f);
        m.startColor = new ParticleSystem.MinMaxGradient(ScorchSmokeLight, ScorchSmokeDark);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.maxParticles = 450;
        ParticleSystem.EmissionModule e = smoke.emission;
        e.rateOverTime = 110f;
        ParticleSystem.VelocityOverLifetimeModule v = smoke.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(-4f, 4f);
        v.y = new ParticleSystem.MinMaxCurve(6f, 15f);
        v.z = new ParticleSystem.MinMaxCurve(2f, 10f);
        SetSpin(smoke, 1.2f);
        SetGrowAndFade(smoke, 0.55f, 1.50f, 0.64f);

        ParticleSystemRenderer r = smoke.GetComponent<ParticleSystemRenderer>();
        if (celCloudMat != null) r.sharedMaterial = celCloudMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingOrder = 2;

        // 子層：整片戰場在光炮高熱下騰起的炙熱火星
        if (emberMat != null)
        {
            ParticleSystem embers = CreateChildLoopPS(smoke.transform, "CannonBlastEmbers", emberMat, worldSpace: true, playOnAwake: false);
            ParticleSystem.MainModule em = embers.main;
            em.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            em.startSpeed = 0f;
            em.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.35f);
            em.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.58f, 1f), new Color(1f, 0.42f, 0.06f, 1f));
            em.maxParticles = 260;
            ParticleSystem.EmissionModule ee = embers.emission;
            ee.rateOverTime = 140f;
            ParticleSystem.ShapeModule es = embers.shape;
            es.enabled = true;
            es.shapeType = ParticleSystemShapeType.Box;
            es.scale = smoke.shape.scale;
            ParticleSystem.VelocityOverLifetimeModule ev = embers.velocityOverLifetime;
            ev.enabled = true;
            ev.space = ParticleSystemSimulationSpace.World;
            ev.x = new ParticleSystem.MinMaxCurve(-8f, 8f);
            ev.y = new ParticleSystem.MinMaxCurve(14f, 34f);
            ev.z = new ParticleSystem.MinMaxCurve(6f, 22f);
            SetSizePulseCurve(embers, 0.7f, 1.0f, 0.0f);
            ParticleSystemRenderer er = embers.GetComponent<ParticleSystemRenderer>();
            er.renderMode = ParticleSystemRenderMode.Stretch;
            er.velocityScale = 0.08f;
            er.lengthScale = 2.4f;
            er.sortingOrder = 5;
        }
    }

    private static void UpgradeCannonClearingDust(ParticleSystem clearing, Material celCloudMat, Material clodMat, Material streakMat)
    {
        ClearChildren(clearing.transform);
        clearing.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // 保留測試約束：World Space + playOnAwake = false
        ParticleSystem.MainModule m = clearing.main;
        m.loop = true;
        m.playOnAwake = false;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.scalingMode = ParticleSystemScalingMode.Shape;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.55f);
        m.startSpeed = 0f;
        m.startSize = new ParticleSystem.MinMaxCurve(7f, 26f);
        m.startColor = new ParticleSystem.MinMaxGradient(
            new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.94f),
            new Color(SandMidSrgb.r, SandMidSrgb.g, SandMidSrgb.b, 0.88f));
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.maxParticles = 650;
        ParticleSystem.EmissionModule e = clearing.emission;
        e.rateOverTime = 240f;
        ParticleSystem.VelocityOverLifetimeModule v = clearing.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
        v.y = new ParticleSystem.MinMaxCurve(8f, 22f);
        v.z = new ParticleSystem.MinMaxCurve(10f, 28f);
        SetSpin(clearing, 1.8f);
        SetGrowAndFade(clearing, 0.55f, 1.48f, 0.88f);

        ParticleSystemRenderer r = clearing.GetComponent<ParticleSystemRenderer>();
        if (celCloudMat != null) r.sharedMaterial = celCloudMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingOrder = 3;

        Vector3 frontScale = clearing.shape.scale;

        // 子層 1：清場衝擊波掀飛的砂岩碎塊
        if (clodMat != null)
        {
            ParticleSystem clods = CreateChildLoopPS(clearing.transform, "ClearingClods", clodMat, worldSpace: true, playOnAwake: false);
            ParticleSystem.MainModule cm = clods.main;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            cm.startSpeed = new ParticleSystem.MinMaxCurve(18f, 38f);
            cm.startSize = new ParticleSystem.MinMaxCurve(0.65f, 2.2f);
            cm.startColor = new ParticleSystem.MinMaxGradient(SandLitSrgb, SandShadowSrgb);
            cm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            cm.gravityModifier = 3.8f;
            cm.maxParticles = 240;
            ParticleSystem.EmissionModule ce = clods.emission;
            ce.rateOverTime = 160f;
            ParticleSystem.ShapeModule cs = clods.shape;
            cs.enabled = true;
            cs.shapeType = ParticleSystemShapeType.Box;
            cs.scale = frontScale;
            ParticleSystem.VelocityOverLifetimeModule cv = clods.velocityOverLifetime;
            cv.enabled = true;
            cv.space = ParticleSystemSimulationSpace.World;
            cv.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
            cv.y = new ParticleSystem.MinMaxCurve(16f, 34f);
            cv.z = new ParticleSystem.MinMaxCurve(18f, 44f);
            SetSpin(clods, 5.5f);
            SetSizePulseCurve(clods, 0.8f, 1.0f, 0.0f);
            clods.GetComponent<ParticleSystemRenderer>().sortingOrder = 4;
        }

        // 子層 2：橫掃全場的高速風沙衝擊流線
        if (streakMat != null)
        {
            ParticleSystem streaks = CreateChildLoopPS(clearing.transform, "ClearingStreaks", streakMat, worldSpace: true, playOnAwake: false);
            ParticleSystem.MainModule stm = streaks.main;
            stm.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
            stm.startSpeed = 0f;
            stm.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.8f);
            stm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.92f),
                new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.82f));
            stm.maxParticles = 220;
            ParticleSystem.EmissionModule ste = streaks.emission;
            ste.rateOverTime = 170f;
            ParticleSystem.ShapeModule sts = streaks.shape;
            sts.enabled = true;
            sts.shapeType = ParticleSystemShapeType.Box;
            sts.scale = new Vector3(frontScale.x, 3f, frontScale.z);
            sts.position = new Vector3(0f, 2.2f, 0f);
            ParticleSystem.VelocityOverLifetimeModule stv = streaks.velocityOverLifetime;
            stv.enabled = true;
            stv.space = ParticleSystemSimulationSpace.World;
            stv.x = new ParticleSystem.MinMaxCurve(-4f, 4f);
            stv.y = new ParticleSystem.MinMaxCurve(3f, 11f);
            stv.z = new ParticleSystem.MinMaxCurve(42f, 76f);
            SetSmoothFade(streaks, 0.90f);
            ParticleSystemRenderer str = streaks.GetComponent<ParticleSystemRenderer>();
            str.renderMode = ParticleSystemRenderMode.Stretch;
            str.velocityScale = 0.12f;
            str.lengthScale = 2.8f;
            str.sortingOrder = 4;
        }
    }

    private static void UpgradeQuicksand(Transform quicksand, Material sandFlowMat, Material celCloudMat, Material streakMat)
    {
        Transform layer = quicksand.Find("SandLayer");
        if (layer != null && sandFlowMat != null)
        {
            Renderer lr = layer.GetComponent<Renderer>();
            if (lr != null)
            {
                lr.sharedMaterial = sandFlowMat;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.receiveShadows = false;
            }
        }

        Transform dustTr = quicksand.Find("SandDust");
        if (dustTr == null) return;
        ClearChildren(dustTr);

        ParticleSystem dust = dustTr.GetComponent<ParticleSystem>();
        if (dust == null) return;
        dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule dm = dust.main;
        dm.loop = true;
        dm.playOnAwake = true;
        dm.prewarm = true;
        dm.simulationSpace = ParticleSystemSimulationSpace.World;
        dm.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
        dm.startSpeed = 0f;
        dm.startSize = new ParticleSystem.MinMaxCurve(5.5f, 15.5f);
        dm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.80f),
            new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.72f));
        dm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        dm.maxParticles = 280;
        ParticleSystem.EmissionModule de = dust.emission;
        de.rateOverTime = 110f;
        SetSpin(dust, 1.4f);
        SetGrowAndFade(dust, 0.6f, 1.35f, 0.52f);

        ParticleSystemRenderer dr = dust.GetComponent<ParticleSystemRenderer>();
        if (celCloudMat != null) dr.sharedMaterial = celCloudMat;
        dr.shadowCastingMode = ShadowCastingMode.Off;
        dr.receiveShadows = false;
        dr.sortingOrder = 2;

        // 子層：往下急沖的高速流沙絲線，一眼看出流沙方向 (+Z)
        if (streakMat != null)
        {
            ParticleSystem streaks = CreateChildLoopPS(dustTr, "QuicksandStreaks", streakMat, worldSpace: true, playOnAwake: true);
            ParticleSystem.MainModule stm = streaks.main;
            stm.prewarm = true;
            stm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            stm.startSpeed = 0f;
            stm.startSize = new ParticleSystem.MinMaxCurve(0.95f, 2.2f);
            stm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.85f),
                new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.75f));
            stm.maxParticles = 220;
            ParticleSystem.EmissionModule ste = streaks.emission;
            ste.rateOverTime = 135f;
            ParticleSystem.ShapeModule sts = streaks.shape;
            sts.enabled = true;
            sts.shapeType = ParticleSystemShapeType.Box;
            sts.scale = dust.shape.scale;
            sts.position = new Vector3(0f, 1.2f, 0f);
            ParticleSystem.VelocityOverLifetimeModule stv = streaks.velocityOverLifetime;
            stv.enabled = true;
            stv.space = ParticleSystemSimulationSpace.World;
            stv.x = new ParticleSystem.MinMaxCurve(-2f, 2f);
            stv.y = new ParticleSystem.MinMaxCurve(0f, 1.2f);
            stv.z = new ParticleSystem.MinMaxCurve(42f, 68f);
            SetSmoothFade(streaks, 0.78f);
            ParticleSystemRenderer str = streaks.GetComponent<ParticleSystemRenderer>();
            str.renderMode = ParticleSystemRenderMode.Stretch;
            str.velocityScale = 0.14f;
            str.lengthScale = 3.0f;
            str.sortingOrder = 3;
        }
    }

    // -------------------------------------------------------------------------
    // 5. 升級 Binah_Tail.prefab：AppearDust / DeathDust / SandWave
    // -------------------------------------------------------------------------
    private static void UpgradeBinahTailPrefab(Material tailWaveMat)
    {
        Material celCloudMat = AssetDatabase.LoadAssetAtPath<Material>(CelSandCloudMatPath);
        Material clodMat = AssetDatabase.LoadAssetAtPath<Material>(SandClodMatPath);
        Material streakMat = AssetDatabase.LoadAssetAtPath<Material>(SandStreakMatPath);
        Material ringMat = AssetDatabase.LoadAssetAtPath<Material>(SandRingMatPath);

        GameObject tail = PrefabUtility.LoadPrefabContents(TailPrefabPath);
        try
        {
            // (A) 破土揚沙 AppearDust (保留 playOnAwake=true, loop=false)
            Transform appearTr = tail.transform.Find("AppearDust");
            if (appearTr != null)
            {
                UpgradeTailBurstDust(appearTr.GetComponent<ParticleSystem>(), isDeath: false, celCloudMat, clodMat, streakMat, ringMat);
            }

            // (B) 縮回地底死亡揚沙 DeathDust (保留 playOnAwake=false, loop=false, stopAction=Destroy 與 BinahTail.deathDust 參照)
            BinahTail tailComp = tail.GetComponent<BinahTail>();
            if (tailComp != null)
            {
                SerializedObject tso = new SerializedObject(tailComp);
                ParticleSystem deathDust = tso.FindProperty("deathDust").objectReferenceValue as ParticleSystem;
                if (deathDust != null)
                {
                    UpgradeTailBurstDust(deathDust, isDeath: true, celCloudMat, clodMat, streakMat, ringMat);
                }

                // (C) 拍地扇形波沙 SandWave：套用專屬落日沙漠賽璐珞沙浪材質並強化浪陣氣勢
                BinahSandWave sandWave = tso.FindProperty("sandWave").objectReferenceValue as BinahSandWave;
                if (sandWave != null && tailWaveMat != null)
                {
                    SerializedObject wso = new SerializedObject(sandWave);
                    wso.FindProperty("puffMaterial").objectReferenceValue = tailWaveMat;
                    wso.FindProperty("puffsPerRow").intValue = 10;
                    wso.FindProperty("rows").intValue = 2;
                    wso.FindProperty("rowSpacing").floatValue = 5.2f;
                    wso.FindProperty("puffSize").vector2Value = new Vector2(6.0f, 12.5f);
                    wso.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(tail, TailPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(tail);
        }
    }

    private static void UpgradeTailBurstDust(
        ParticleSystem rootPs, bool isDeath,
        Material celCloudMat, Material clodMat, Material streakMat, Material ringMat)
    {
        if (rootPs == null) return;
        ClearChildren(rootPs.transform);
        rootPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // 1. 根系統：多尺度落日沙漠賽璐珞翻騰沙雲
        ParticleSystem.MainModule m = rootPs.main;
        m.loop = false;
        m.playOnAwake = !isDeath;
        m.duration = isDeath ? 0.6f : 0.45f;
        m.startLifetime = isDeath ? new ParticleSystem.MinMaxCurve(1.35f, 2.20f) : new ParticleSystem.MinMaxCurve(1.05f, 1.75f);
        m.startSpeed = isDeath ? new ParticleSystem.MinMaxCurve(9f, 22f) : new ParticleSystem.MinMaxCurve(14f, 34f);
        m.startSize = isDeath ? new ParticleSystem.MinMaxCurve(10f, 28f) : new ParticleSystem.MinMaxCurve(7f, 22f);
        m.startColor = new ParticleSystem.MinMaxGradient(
            new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.95f),
            new Color(SandMidSrgb.r, SandMidSrgb.g, SandMidSrgb.b, 0.90f));
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.gravityModifier = isDeath ? 0.20f : 0.35f;
        m.maxParticles = 140;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        m.stopAction = isDeath ? ParticleSystemStopAction.Destroy : ParticleSystemStopAction.None;

        ParticleSystem.EmissionModule e = rootPs.emission;
        e.rateOverTime = 0f;
        e.SetBursts(isDeath
            ? new[] { new ParticleSystem.Burst(0f, 44), new ParticleSystem.Burst(0.14f, 26), new ParticleSystem.Burst(0.28f, 14) }
            : new[] { new ParticleSystem.Burst(0f, 38), new ParticleSystem.Burst(0.12f, 22) });

        ParticleSystem.ShapeModule sh = rootPs.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 64f;
        sh.radius = isDeath ? 12f : 9.5f;
        sh.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.LimitVelocityOverLifetimeModule lim = rootPs.limitVelocityOverLifetime;
        lim.enabled = true;
        lim.limit = 3.2f;
        lim.dampen = 0.18f;
        SetSpin(rootPs, 1.4f);
        SetGrowAndFade(rootPs, 0.55f, 1.50f, 0.90f);

        ParticleSystemRenderer r = rootPs.GetComponent<ParticleSystemRenderer>();
        if (celCloudMat != null) r.sharedMaterial = celCloudMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingOrder = 2;

        // 2. 子層：飛濺砂岩碎塊 (讓破土與塌陷都有實質感)
        if (clodMat != null)
        {
            ParticleSystem clods = CreateChildOneShotPS(rootPs.transform, "TailSandClods", clodMat, playOnAwake: !isDeath);
            ParticleSystem.MainModule cm = clods.main;
            cm.duration = 0.35f;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
            cm.startSpeed = isDeath ? new ParticleSystem.MinMaxCurve(22f, 46f) : new ParticleSystem.MinMaxCurve(30f, 62f);
            cm.startSize = new ParticleSystem.MinMaxCurve(0.65f, 2.2f);
            cm.startColor = new ParticleSystem.MinMaxGradient(SandLitSrgb, SandShadowSrgb);
            cm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            cm.gravityModifier = 4.6f;
            cm.maxParticles = 120;
            ParticleSystem.EmissionModule ce = clods.emission;
            ce.SetBursts(new[] { new ParticleSystem.Burst(0f, isDeath ? (short)65 : (short)55), new ParticleSystem.Burst(0.08f, (short)24) });
            ParticleSystem.ShapeModule csh = clods.shape;
            csh.enabled = true;
            csh.shapeType = ParticleSystemShapeType.Cone;
            csh.angle = 46f;
            csh.radius = isDeath ? 10.5f : 8.5f;
            csh.rotation = new Vector3(-90f, 0f, 0f);
            SetSpin(clods, 5.2f);
            SetSizePulseCurve(clods, 0.78f, 1.0f, 0.0f);
            clods.GetComponent<ParticleSystemRenderer>().sortingOrder = 4;
        }

        // 3. 子層：向上炸開的流線飛沙水花針線
        if (streakMat != null)
        {
            ParticleSystem streaks = CreateChildOneShotPS(rootPs.transform, "TailSandStreaks", streakMat, playOnAwake: !isDeath);
            ParticleSystem.MainModule stm = streaks.main;
            stm.duration = 0.3f;
            stm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            stm.startSpeed = isDeath ? new ParticleSystem.MinMaxCurve(24f, 50f) : new ParticleSystem.MinMaxCurve(32f, 66f);
            stm.startSize = new ParticleSystem.MinMaxCurve(0.95f, 2.4f);
            stm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.96f),
                new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.90f));
            stm.gravityModifier = 3.8f;
            stm.maxParticles = 100;
            ParticleSystem.EmissionModule ste = streaks.emission;
            ste.SetBursts(new[] { new ParticleSystem.Burst(0f, isDeath ? (short)62 : (short)55) });
            ParticleSystem.ShapeModule stsh = streaks.shape;
            stsh.enabled = true;
            stsh.shapeType = ParticleSystemShapeType.Cone;
            stsh.angle = 52f;
            stsh.radius = isDeath ? 11f : 9f;
            stsh.rotation = new Vector3(-90f, 0f, 0f);
            SetSmoothFade(streaks, 0.94f);
            ParticleSystemRenderer str = streaks.GetComponent<ParticleSystemRenderer>();
            str.renderMode = ParticleSystemRenderMode.Stretch;
            str.velocityScale = 0.13f;
            str.lengthScale = 2.5f;
            str.sortingOrder = 3;
        }

        // 4. 子層：貼地向外擴散的破沙衝擊環
        if (ringMat != null)
        {
            ParticleSystem ring = CreateChildOneShotPS(rootPs.transform, "TailSandRing", ringMat, playOnAwake: !isDeath);
            ring.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            ParticleSystem.MainModule rm = ring.main;
            rm.duration = 0.25f;
            rm.startLifetime = isDeath ? new ParticleSystem.MinMaxCurve(0.95f, 1.35f) : new ParticleSystem.MinMaxCurve(0.75f, 1.05f);
            rm.startSpeed = 0f;
            rm.startSize = isDeath ? new ParticleSystem.MinMaxCurve(22f, 34f) : new ParticleSystem.MinMaxCurve(18f, 26f);
            rm.startColor = new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.88f);
            rm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            rm.maxParticles = 6;
            ParticleSystem.EmissionModule re = ring.emission;
            re.SetBursts(new[] { new ParticleSystem.Burst(0f, 2), new ParticleSystem.Burst(0.12f, 1) });
            SetSpin(ring, 0.35f);
            SetGrowAndFade(ring, 0.45f, 2.15f, 0.86f);
            ParticleSystemRenderer rr = ring.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            rr.sortingOrder = 1;
        }
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------
    private static Material GetOrCreateParticleMat(string path, Texture2D tex, Color color, bool additive, int queueOffset)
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
        mat.SetColor("_BaseColor", color);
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

    private static void CreatePrimitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static ParticleSystem CreateLocalChargePS(Transform parent, string name, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule m = ps.main;
        m.loop = true;
        m.playOnAwake = true;
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled = false;
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static ParticleSystem CreateChildLoopPS(Transform parent, string name, Material mat, bool worldSpace, bool playOnAwake)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule m = ps.main;
        m.loop = true;
        m.playOnAwake = playOnAwake;
        m.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Shape;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled = false;
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static ParticleSystem CreateChildOneShotPS(Transform parent, string name, Material mat, bool playOnAwake)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule m = ps.main;
        m.loop = false;
        m.playOnAwake = playOnAwake;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = 0f;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled = false;
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(t.GetChild(i).gameObject);
    }

    private static void SetSpin(ParticleSystem ps, float maxRadPerSec)
    {
        ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-maxRadPerSec, maxRadPerSec);
    }

    private static void SetSizePulseCurve(ParticleSystem ps, float start, float peak, float end)
    {
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, start),
            new Keyframe(0.28f, peak),
            new Keyframe(1f, end)));
    }

    private static void SetGrowAndFade(ParticleSystem ps, float startScale, float endScale, float peakAlpha)
    {
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, startScale),
            new Keyframe(0.28f, Mathf.Lerp(startScale, endScale, 0.60f)),
            new Keyframe(1f, endScale)));

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.14f), new GradientAlphaKey(peakAlpha * 0.72f, 0.58f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    private static void SetSmoothFade(ParticleSystem ps, float peakAlpha)
    {
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.20f), new GradientAlphaKey(peakAlpha * 0.70f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }
}
#endif
