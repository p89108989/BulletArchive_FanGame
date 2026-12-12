#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Binah 專屬其餘四大特效升級建置器 (Tools/STG/Upgrade Binah Other VFX)：
// 1. 龍車衝浪沙浪 (Boss_Binah/DragonSandTrail)：左右弧形捲浪 3D 沙浪 + 雙側斜向噴沙尾流 + 多尺度賽璐珞沙雲 + 飛濺沙石塊 + 貼地犁沙痕
// 2. 揚起沙塵去廉價化 (FX_SandSplash.prefab + Binah_SandDust.mat + CannonClearingDust)：手繪雙層明暗賽璐珞沙雲 + 大小錯落沙塊 + 衝擊沙環
// 3. 能量球 (Binah_EnergyBall.prefab)：與 Binah 光炮 100% 統一風格 (白金橘紅賽璐珞火球 + 旋轉水墨黑紅彎月弧 + 拖尾火舌火星)
// 4. 焦黑燃燒地板 (Binah_FireZone.prefab)：不規則焦黑龜裂餘燼地面 (STG/ScorchedGround) + 多尺度動漫火舌 (保留 "Flames" / "Binah_ToonFlame" 相容測試) + 火星 + 焦煙
public static class BinahVfxUpgradeBuilder
{
    public const string Folder = "Assets/STG game/resources/prefab/BinahFX";
    private const string WaterFolder = "Assets/STG game/resources/prefab/WaterFX";
    private const string AnimeBeamFolder = "Assets/STG game/resources/prefab/AnimeBeam";

    private const string SandWaveShaderName = "STG/AnimeSandWave";
    private const string DesertSandShaderName = "STG/AnimeDesertSand";
    private const string SandfallShaderName = "STG/AnimeSandfall";
    private const string ScorchedShaderName = "STG/ScorchedGround";
    private const string OrbShaderName = "STG/AnimeOrbFlare";

    private const string EnergyBallPrefabPath = Folder + "/Binah_EnergyBall.prefab";
    private const string FireZonePrefabPath = Folder + "/Binah_FireZone.prefab";
    private const string DunePrefabPath = Folder + "/Binah_Dune.prefab";
    private const string SandSplashPrefabPath = WaterFolder + "/FX_SandSplash.prefab";
    private const string SandDustMaterialPath = Folder + "/Binah_SandDust.mat";
    private const string BinahProfilePath = "Assets/STG game/resources/prefab/BossProfiles/Boss_Binah.asset";
    private const string MainGameScenePath = "Assets/STG game/Scenes/mian game.unity";

    private const string SandCloudTexPath = Folder + "/Anime_SandCloud_Tex.asset";
    private const string SandClodTexPath = Folder + "/Anime_SandClod_Tex.asset";
    private const string SandStreakTexPath = Folder + "/Anime_SandStreak_Tex.asset";
    private const string SparkNeedleTexPath = Folder + "/Anime_SparkNeedle_Tex.asset";
    private const string SandRingTexPath = Folder + "/Anime_SandRing_Tex.asset";
    private const string ToonFlameTexPath = Folder + "/Binah_ToonFlame.asset";

    private const string BowWaveMeshPath = Folder + "/Binah_BowWaveMesh.asset";
    private const string BowWaveMaterialPath = Folder + "/Binah_BowWave.mat";
    private const string AnimeDuneMeshPath = Folder + "/Binah_AnimeDuneMesh.asset";
    private const string AnimeDuneMatPath = Folder + "/Binah_AnimeDune.mat";
    private const string DuneRocksMeshPath = Folder + "/Binah_DuneRocksMesh.asset";
    private const string DuneRocksMatPath = Folder + "/Binah_DuneRocks.mat";
    private const string SandArenaMeshPath = Folder + "/Binah_SandArenaMesh.asset";
    private const string SandArenaMatPath = Folder + "/Binah_SandArena.mat";
    private const string SandfallMeshPath = Folder + "/Binah_SandfallMesh.asset";
    private const string SandfallMatPath = Folder + "/Binah_Sandfall.mat";
    private const string ScorchedGroundMatPath = Folder + "/Binah_ScorchedGround.mat";

    // 落日沙漠統一色盤 (配合 Binah 黃昏 Skybox：落日亮杏金 → 落日橘金沙 → 黃昏暖赭 → 夕陽深紅褐影)
    private static readonly Color SandCrestSrgb = new Color(1.00f, 0.85f, 0.58f, 1f);
    private static readonly Color SandLitSrgb = new Color(0.92f, 0.67f, 0.40f, 1f);
    private static readonly Color SandMidSrgb = new Color(0.80f, 0.54f, 0.32f, 1f);
    private static readonly Color SandShadowSrgb = new Color(0.56f, 0.34f, 0.24f, 1f);

    [MenuItem("Tools/STG/Upgrade Binah Other VFX")]
    public static void UpgradeAll()
    {
        EnsureFolders();
        EnsureTextures();
        UpgradeSharedSandDustMaterial();
        BuildEnergyBall();
        BuildFireZone();
        BuildSandSplash();
        BuildAnimeDunePrefab();
        UpgradeBossBinahSandEffects();
        SetupSandArenaInMainScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BinahVfxUpgradeBuilder] 已完成 Binah 龍車沙浪、多尺度沙塵、能量球、焦黑燃燒地板、動畫沙堆與 Boss 戰沙漠覆蓋場地升級");
    }

    // -------------------------------------------------------------------------
    // 1. 能量球 (Binah_EnergyBall.prefab)：與 Binah 光炮統一為白金橘紅 + 水墨黑紅弧
    // -------------------------------------------------------------------------
    public static GameObject BuildEnergyBall()
    {
        EnsureFolders();
        EnsureTextures();
        Texture2D flameTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ToonFlameTexPath);
        Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandCloudTexPath);
        Texture2D sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SparkNeedleTexPath);

        Material coreMat = GetOrCreateMaterial(Folder + "/Binah_EnergyBallCore.mat", OrbShaderName);
        coreMat.SetFloat("_ShapeMode", 0f);
        coreMat.SetColor("_CoreColor", new Color(3.2f, 3.0f, 1.85f, 1f));
        coreMat.SetColor("_RimColor", new Color(2.9f, 1.15f, 0.06f, 1f));
        coreMat.SetColor("_AccentColor", new Color(2.4f, 0.22f, 0.02f, 1f));
        coreMat.SetFloat("_CoreRadius", 0.42f);
        coreMat.SetFloat("_EdgeFade", 0.025f);
        coreMat.SetFloat("_NoiseScale", 6.5f);
        coreMat.SetFloat("_NoiseSpeed", 6.0f);
        coreMat.SetFloat("_NoiseStrength", 0.52f);
        coreMat.SetFloat("_AnimFps", 16f);
        coreMat.SetFloat("_Alpha", 1.0f);
        coreMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        coreMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        coreMat.SetFloat("_Cull", (float)CullMode.Back);
        coreMat.SetFloat("_ZWrite", 0f);
        coreMat.renderQueue = (int)RenderQueue.Transparent + 22;
        EditorUtility.SetDirty(coreMat);

        // 外層水墨黑紅彎月能量弧 (與光炮同色系、零紫光)
        Material arcMat = GetOrCreateMaterial(Folder + "/Binah_EnergyBallDarkArc.mat", OrbShaderName);
        arcMat.SetFloat("_ShapeMode", 2f);
        arcMat.SetColor("_CoreColor", new Color(0.015f, 0.004f, 0.004f, 1f));
        arcMat.SetColor("_RimColor", new Color(2.5f, 0.42f, 0.04f, 1f));
        arcMat.SetColor("_AccentColor", new Color(2.8f, 0.90f, 0.08f, 1f));
        arcMat.SetFloat("_CoreRadius", 0.72f);
        arcMat.SetFloat("_RingWidth", 0.065f);
        arcMat.SetFloat("_EdgeFade", 0.02f);
        arcMat.SetFloat("_NoiseScale", 6f);
        arcMat.SetFloat("_NoiseSpeed", 5.5f);
        arcMat.SetFloat("_NoiseStrength", 0.34f);
        arcMat.SetFloat("_AnimFps", 15f);
        arcMat.SetFloat("_Alpha", 0.96f);
        arcMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        arcMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        arcMat.SetFloat("_Cull", (float)CullMode.Off);
        arcMat.SetFloat("_ZWrite", 0f);
        arcMat.renderQueue = (int)RenderQueue.Transparent + 24;
        EditorUtility.SetDirty(arcMat);

        Material trailFlameMat = CreateParticleMat(Folder + "/Binah_EnergyBallTrail.mat", cloudTex, new Color(2.6f, 1.05f, 0.14f, 1f), true, 21);
        Material cometStreakMat = CreateParticleMat(Folder + "/Binah_EnergyBallComet.mat", null, new Color(2.9f, 1.35f, 0.18f, 1f), true, 23);
        Material sparkMat = CreateParticleMat(Folder + "/Binah_EnergyBallSparks.mat", sparkTex, new Color(3.0f, 1.85f, 0.35f, 1f), true, 25);

        GameObject root = new GameObject("Binah_EnergyBall");
        try
        {
            const float orbSize = 9.0f;
            CreatePrimitiveChild(root.transform, PrimitiveType.Sphere, "CoreOrb", Vector3.zero, Quaternion.identity, Vector3.one * orbSize, coreMat);
            // 兩道正交旋轉的水墨黑紅能量弧，從各個角度看都有黑雷纏繞感
            CreatePrimitiveChild(root.transform, PrimitiveType.Quad, "DarkArc_Horizontal", Vector3.zero, Quaternion.Euler(90f, 0f, 0f), Vector3.one * (orbSize * 1.85f), arcMat);
            CreatePrimitiveChild(root.transform, PrimitiveType.Quad, "DarkArc_Vertical", Vector3.zero, Quaternion.Euler(25f, 35f, 0f), Vector3.one * (orbSize * 1.75f), arcMat);

            // 飛行時的流線型烈焰彗星拖尾 (TrailRenderer，拋物線飛行拉出橘金白熾尾跡)
            TrailRenderer comet = root.AddComponent<TrailRenderer>();
            comet.time = 0.28f;
            comet.minVertexDistance = 0.8f;
            comet.startWidth = orbSize * 0.72f;
            comet.endWidth = 0f;
            comet.sharedMaterial = cometStreakMat;
            comet.shadowCastingMode = ShadowCastingMode.Off;
            comet.receiveShadows = false;
            Gradient cometGrad = new Gradient();
            cometGrad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.94f, 0.68f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.06f), 0.45f), new GradientColorKey(new Color(0.85f, 0.12f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(0.88f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
            comet.colorGradient = cometGrad;

            // 世界座標翻滾烈焰雲尾跡 (取代原本直立排隊的蠟燭火苗，像真正在空中燃燒的彗星火球！)
            ParticleSystem trail = CreatePS(root.transform, "FireTrail", trailFlameMat, worldSpace: true, playOnAwake: true);
            ParticleSystem.MainModule tm = trail.main;
            tm.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            tm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 5f);
            tm.startSize = new ParticleSystem.MinMaxCurve(4.2f, 8.6f);
            tm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.45f, 0.92f), new Color(1f, 0.34f, 0.05f, 0.88f));
            tm.maxParticles = 90;
            ParticleSystem.EmissionModule te = trail.emission;
            te.rateOverTime = 75f;
            ParticleSystem.ShapeModule ts = trail.shape;
            ts.enabled = true;
            ts.shapeType = ParticleSystemShapeType.Sphere;
            ts.radius = orbSize * 0.28f;
            SetSpin(trail, 4.5f);
            SetAnimeSizeCurve(trail, 0.78f, 1.0f, 0.0f);
            SetSmoothAlphaFade(trail, 0.85f);

            // 飛散的高熱金紅針狀火星 (實心尖針，不再是空心方框)
            ParticleSystem sparks = CreatePS(root.transform, "Sparks", sparkMat, worldSpace: true, playOnAwake: true);
            ParticleSystem.MainModule sm = sparks.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(10f, 24f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.1f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.96f, 0.72f, 1f), new Color(1f, 0.38f, 0.06f, 1f));
            sm.maxParticles = 70;
            ParticleSystem.EmissionModule se = sparks.emission;
            se.rateOverTime = 55f;
            ParticleSystem.ShapeModule ss = sparks.shape;
            ss.enabled = true;
            ss.shapeType = ParticleSystemShapeType.Sphere;
            ss.radius = orbSize * 0.45f;
            SetAnimeSizeCurve(sparks, 0.65f, 1.0f, 0.0f);
            ParticleSystemRenderer sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.14f;
            sr.lengthScale = 3.2f;

            ArcProjectile projectile = root.AddComponent<ArcProjectile>();
            SerializedObject serialized = new SerializedObject(projectile);
            serialized.FindProperty("spinSpeed").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(root, EnergyBallPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // -------------------------------------------------------------------------
    // 2. 焦黑燃燒地板 (Binah_FireZone.prefab)：焦黑龜裂餘燼地 + 多層次動漫火焰與黑煙
    // -------------------------------------------------------------------------
    public static GroundFireZone BuildFireZone()
    {
        EnsureFolders();
        EnsureTextures();
        Texture2D flameTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ToonFlameTexPath);
        Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandCloudTexPath);
        Texture2D sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SparkNeedleTexPath);

        Material scorchMat = GetOrCreateMaterial(ScorchedGroundMatPath, ScorchedShaderName);
        scorchMat.SetColor("_CharColor", new Color(0.038f, 0.018f, 0.016f, 0.96f));
        scorchMat.SetColor("_AshColor", new Color(0.22f, 0.12f, 0.07f, 0.74f));
        scorchMat.SetColor("_EmberColor", new Color(2.9f, 0.68f, 0.04f, 1f));
        scorchMat.SetColor("_HotCoreColor", new Color(3.4f, 2.3f, 0.55f, 1f));
        scorchMat.SetVector("_NoiseScale", new Vector4(3.2f, 14f, 0f, 0f));
        scorchMat.SetVector("_CrackScale", new Vector4(5.5f, 24f, 0f, 0f));
        scorchMat.SetFloat("_PulseSpeed", 3.5f);
        scorchMat.SetFloat("_Alpha", 1.0f);
        EditorUtility.SetDirty(scorchMat);

        Material flameMat = CreateParticleMat(Folder + "/Binah_FireFlame.mat", flameTex, new Color(2.1f, 1.65f, 1.18f, 1f), false, 13);
        Material baseGlowMat = CreateParticleMat(Folder + "/Binah_FireBaseGlow.mat", cloudTex, new Color(2.2f, 0.68f, 0.08f, 0.48f), true, 11);
        Material emberMat = CreateParticleMat(Folder + "/Binah_FireEmbers.mat", sparkTex, new Color(3.0f, 1.75f, 0.35f, 1f), true, 15);
        Material smokeMat = CreateParticleMat(Folder + "/Binah_FireSmoke.mat", cloudTex, new Color(0.10f, 0.07f, 0.06f, 0.88f), false, 10);

        GameObject root = new GameObject("Binah_FireZone");
        try
        {
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            // 焦黑龜裂餘燼地面 (不規則爆裂焦土，完全沒有直角矩形硬邊)
            CreatePrimitiveChild(visual.transform, PrimitiveType.Quad, "Scorch", new Vector3(0f, 0.04f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, scorchMat);

            // 貼地火海熱浪發光層 (把獨立火舌融合成一片熊熊燃燒的炙熱火帶！)
            ParticleSystem baseGlow = CreatePS(visual.transform, "FlameBaseGlow", baseGlowMat, worldSpace: true, playOnAwake: true);
            ParticleSystem.MainModule bgm = baseGlow.main;
            bgm.scalingMode = ParticleSystemScalingMode.Shape;
            bgm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            bgm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            bgm.startSize = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
            bgm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.65f, 0.14f, 0.55f), new Color(1f, 0.26f, 0.04f, 0.42f));
            bgm.maxParticles = 180;
            ParticleSystem.EmissionModule bge = baseGlow.emission;
            bge.rateOverTime = 75f;
            ParticleSystem.ShapeModule bgs = baseGlow.shape;
            bgs.enabled = true;
            bgs.shapeType = ParticleSystemShapeType.Box;
            bgs.scale = new Vector3(0.68f, 0.88f, 0.02f);
            bgs.rotation = new Vector3(-90f, 0f, 0f);
            SetSpin(baseGlow, 1.5f);
            SetSmoothAlphaFade(baseGlow, 0.52f);

            // 主動畫火舌 (保留名稱 "Flames" 與 "Binah_ToonFlame" 貼圖以通過 BinahRedesignBuildTests)
            ParticleSystem flames = CreatePS(visual.transform, "Flames", flameMat, worldSpace: true, playOnAwake: true);
            ParticleSystem.MainModule fm = flames.main;
            fm.scalingMode = ParticleSystemScalingMode.Shape;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, 0.68f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 4.2f);
            // 拉開大小落差 (2.4m 小火苗 ~ 9.6m 狂亂大火舌)，搭配擾流搖曳打破重複貼紙感！
            fm.startSize = new ParticleSystem.MinMaxCurve(2.4f, 9.6f);
            fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.98f, 0.88f, 1f), new Color(1f, 0.72f, 0.42f, 1f));
            fm.startRotation = new ParticleSystem.MinMaxCurve(-0.28f, 0.28f);
            fm.flipRotation = 0.5f;
            fm.maxParticles = 600;
            ParticleSystem.EmissionModule fe = flames.emission;
            fe.rateOverTime = 240f;
            ParticleSystem.ShapeModule fs = flames.shape;
            fs.enabled = true;
            fs.shapeType = ParticleSystemShapeType.Box;
            fs.scale = new Vector3(0.66f, 0.86f, 0.02f);
            fs.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.NoiseModule fn = flames.noise;
            fn.enabled = true;
            fn.strength = 1.6f;
            fn.frequency = 0.9f;
            SetAnimeSizeCurve(flames, 0.25f, 1.0f, 0.0f);
            ParticleSystemRenderer fr = flames.GetComponent<ParticleSystemRenderer>();
            fr.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            fr.pivot = new Vector3(0f, 0.44f, 0f);

            // 上竄的 HDR 金橘針狀火星
            ParticleSystem embers = CreatePS(visual.transform, "Embers", emberMat, worldSpace: true, playOnAwake: true);
            ParticleSystem.MainModule em = embers.main;
            em.scalingMode = ParticleSystemScalingMode.Shape;
            em.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            em.startSpeed = new ParticleSystem.MinMaxCurve(7f, 18f);
            em.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            em.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.65f, 1f), new Color(1f, 0.45f, 0.08f, 1f));
            em.maxParticles = 240;
            ParticleSystem.EmissionModule ee = embers.emission;
            ee.rateOverTime = 95f;
            ParticleSystem.ShapeModule es = embers.shape;
            es.enabled = true;
            es.shapeType = ParticleSystemShapeType.Box;
            es.scale = new Vector3(0.72f, 0.88f, 0.02f);
            es.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.NoiseModule en = embers.noise;
            en.enabled = true;
            en.strength = 4.5f;
            en.frequency = 0.6f;
            SetAnimeSizeCurve(embers, 0.6f, 1.0f, 0.0f);
            ParticleSystemRenderer er = embers.GetComponent<ParticleSystemRenderer>();
            er.renderMode = ParticleSystemRenderMode.Stretch;
            er.velocityScale = 0.12f;
            er.lengthScale = 3.2f;

            // 上飄的焦黑炭煙 (還原 Binah 影片 00:08 燃燒地面的黑煙層次)
            ParticleSystem smoke = CreatePS(visual.transform, "ScorchSmoke", smokeMat, worldSpace: true, playOnAwake: true);
            ParticleSystem.MainModule km = smoke.main;
            km.scalingMode = ParticleSystemScalingMode.Shape;
            km.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.75f);
            km.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
            km.startSize = new ParticleSystem.MinMaxCurve(3.6f, 9.2f);
            km.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            km.startColor = new ParticleSystem.MinMaxGradient(new Color(0.18f, 0.13f, 0.12f, 0.82f), new Color(0.06f, 0.05f, 0.05f, 0.68f));
            km.maxParticles = 160;
            ParticleSystem.EmissionModule ke = smoke.emission;
            ke.rateOverTime = 56f;
            ParticleSystem.ShapeModule ks = smoke.shape;
            ks.enabled = true;
            ks.shapeType = ParticleSystemShapeType.Box;
            ks.scale = new Vector3(0.65f, 0.85f, 0.02f);
            ks.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.SizeOverLifetimeModule ksz = smoke.sizeOverLifetime;
            ksz.enabled = true;
            ksz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.65f));
            SetSmoothAlphaFade(smoke, 0.78f);

            GroundFireZone zone = root.AddComponent<GroundFireZone>();
            SerializedObject serialized = new SerializedObject(zone);
            serialized.FindProperty("visual").objectReferenceValue = visual.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);

            return PrefabUtility.SaveAsPrefabAsset(root, FireZonePrefabPath).GetComponent<GroundFireZone>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // -------------------------------------------------------------------------
    // 3. 揚起沙塵大升級 (FX_SandSplash.prefab)：多尺度賽璐珞沙雲 + 沙石塊 + 飛沙條 + 衝擊沙環
    // -------------------------------------------------------------------------
    public static GameObject BuildSandSplash()
    {
        EnsureFolders();
        EnsureTextures();
        Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandCloudTexPath);
        Texture2D clodTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandClodTexPath);
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandRingTexPath);
        Texture2D streakTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandStreakTexPath);

        Material celSandCloudMat = CreateParticleMat(Folder + "/Binah_CelSandCloud.mat", cloudTex, Color.white, false, 6);
        Material clodMat = CreateParticleMat(Folder + "/Binah_SandClod.mat", clodTex, Color.white, false, 8);
        Material sandStreakMat = CreateParticleMat(Folder + "/Binah_SandStreak.mat", streakTex, Color.white, false, 7);
        Material sandRingMat = CreateParticleMat(Folder + "/Binah_SandRing.mat", ringTex, Color.white, false, 5);

        GameObject root = new GameObject("FX_SandSplash");
        try
        {
            // 保留原本的自動銷毀 Root ParticleSystem 結構
            ParticleSystem rootPs = root.AddComponent<ParticleSystem>();
            rootPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule rm = rootPs.main;
            rm.duration = 4.2f;
            rm.loop = false;
            rm.playOnAwake = true;
            rm.stopAction = ParticleSystemStopAction.Destroy;
            ParticleSystem.EmissionModule re = rootPs.emission;
            re.enabled = false;
            rootPs.GetComponent<ParticleSystemRenderer>().enabled = false;

            // (A) 銳利稜角沙塊與沙漠礫石 (大小落差 0.5~2.1m，自然飛濺拋落)
            ParticleSystem clods = CreateOneShotPS(root.transform, "SandClods", clodMat, 1.0f, 1.75f, 36f, 76f, 0.55f, 2.1f, 5.2f, 150);
            SetBursts(clods, new[] { new ParticleSystem.Burst(0f, 85), new ParticleSystem.Burst(0.08f, 35) });
            SetCone(clods, 44f, 11f, new Vector3(-90f, 0f, 0f));
            SetStartColor(clods, new ParticleSystem.MinMaxGradient(SandLitSrgb, SandShadowSrgb));
            SetSpin(clods, 5.0f);
            SetAnimeSizeCurve(clods, 0.75f, 1.0f, 0.0f);

            // (B) 實心流線飛沙水花針線 (炸開一圈動態沙瀑，完全無空心方框)
            ParticleSystem sheets = CreateOneShotPS(root.transform, "SandSheets", sandStreakMat, 0.70f, 1.25f, 36f, 74f, 0.9f, 2.6f, 4.4f, 150);
            SetBursts(sheets, new[] { new ParticleSystem.Burst(0f, 95) });
            SetCone(sheets, 56f, 13f, new Vector3(-90f, 0f, 0f));
            SetStartColor(sheets, new ParticleSystem.MinMaxGradient(new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.96f), new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.92f)));
            SetSmoothAlphaFade(sheets, 0.95f);
            ParticleSystemRenderer sheetR = sheets.GetComponent<ParticleSystemRenderer>();
            sheetR.renderMode = ParticleSystemRenderMode.Stretch;
            sheetR.velocityScale = 0.14f;
            sheetR.lengthScale = 2.6f;

            // (C) 大團賽璐珞滾動沙雲 (14~34m，慢速膨脹、與沙浪 100% 同色系！)
            ParticleSystem bigDust = CreateOneShotPS(root.transform, "CelDustBig", celSandCloudMat, 1.5f, 2.7f, 8f, 24f, 14f, 34f, -0.04f, 60);
            SetBursts(bigDust, new[] { new ParticleSystem.Burst(0.04f, 26), new ParticleSystem.Burst(0.18f, 14) });
            SetCone(bigDust, 58f, 15f, new Vector3(-90f, 0f, 0f));
            SetStartColor(bigDust, new ParticleSystem.MinMaxGradient(new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.94f), new Color(SandMidSrgb.r, SandMidSrgb.g, SandMidSrgb.b, 0.90f)));
            SetSpin(bigDust, 0.7f);
            SetDamping(bigDust, 3.5f, 0.28f);
            SetGrowAndFade(bigDust, 0.55f, 1.55f, 0.90f);

            // (D) 小團高速碎沙煙 (4~12m，往上衝起更高、跟大雲拉開明顯大小層次！)
            ParticleSystem smallDust = CreateOneShotPS(root.transform, "CelDustSmall", celSandCloudMat, 0.9f, 1.7f, 24f, 52f, 4f, 12f, 0.45f, 80);
            SetBursts(smallDust, new[] { new ParticleSystem.Burst(0f, 42), new ParticleSystem.Burst(0.10f, 24) });
            SetCone(smallDust, 54f, 13f, new Vector3(-90f, 0f, 0f));
            SetStartColor(smallDust, new ParticleSystem.MinMaxGradient(new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.95f), new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.92f)));
            SetSpin(smallDust, 1.8f);
            SetDamping(smallDust, 6f, 0.22f);
            SetGrowAndFade(smallDust, 0.6f, 1.35f, 0.92f);

            // (E) 貼地擴散的破沙衝擊環
            ParticleSystem ring = CreateOneShotPS(root.transform, "GroundSandRing", sandRingMat, 0.85f, 1.25f, 0f, 0f, 22f, 34f, 0f, 6);
            ring.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            SetBursts(ring, new[] { new ParticleSystem.Burst(0f, 2), new ParticleSystem.Burst(0.12f, 1) });
            SetStartColor(ring, new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.88f));
            SetSpin(ring, 0.3f);
            SetGrowAndFade(ring, 0.45f, 2.2f, 0.85f);
            ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;

            return PrefabUtility.SaveAsPrefabAsset(root, SandSplashPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // -------------------------------------------------------------------------
    // 4. 升級 Boss_Binah.prefab 內的「龍車衝浪沙浪 (DragonSandTrail)」與清場煙塵
    // -------------------------------------------------------------------------
    public static void UpgradeBossBinahSandEffects()
    {
        EnsureFolders();
        EnsureTextures();
        GameObject binah = PrefabUtility.LoadPrefabContents(BinahPrefabBuilder.PrefabPath);
        try
        {
            // (A) 龍車衝浪沙浪 (保留 DragonSandTrail 物件與其 localPosition，確保 BinahDragonCharge 引用與測試 100% 通過)
            BinahDragonCharge charge = binah.GetComponent<BinahDragonCharge>();
            if (charge != null)
            {
                SerializedObject so = new SerializedObject(charge);
                GameObject trailObj = so.FindProperty("trailEffect").objectReferenceValue as GameObject;
                if (trailObj != null) RebuildDragonSurfingTrail(trailObj);
            }

            // (B) 升級清場煙塵與流沙塵 (多尺度大小落差 + 暖亮到深赭層次)
            BinahCannonMechanic mech = binah.GetComponent<BinahCannonMechanic>();
            if (mech != null)
            {
                SerializedObject mso = new SerializedObject(mech);
                ParticleSystem clearing = mso.FindProperty("clearingDust").objectReferenceValue as ParticleSystem;
                if (clearing != null)
                {
                    ParticleSystem.MainModule cm = clearing.main;
                    cm.startSize = new ParticleSystem.MinMaxCurve(6f, 28f);
                    cm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.99f, 0.93f, 0.80f, 0.92f), new Color(0.80f, 0.65f, 0.43f, 0.85f));
                }
            }

            PrefabUtility.SaveAsPrefabAsset(binah, BinahPrefabBuilder.PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(binah);
        }
    }

    // 龍車「沙漠衝浪」複合特效 (掛在 DragonSandTrail 底下；DragonSandTrail 位於身體入沙處 z ≈ -57.8，頭部約在本地 z = +55)
    private static void RebuildDragonSurfingTrail(GameObject trailObj)
    {
        for (int i = trailObj.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(trailObj.transform.GetChild(i).gameObject);

        Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandCloudTexPath);
        Texture2D clodTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandClodTexPath);
        Texture2D shardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AnimeBeamFolder + "/Anime_Shard_Tex.asset");

        Material celCloudMat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Binah_CelSandCloud.mat");
        Material clodMat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Binah_SandClod.mat");
        Material streakMat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Binah_SandStreak.mat");
        Material waveMat = GetOrCreateBowWaveMaterial();
        Mesh waveMesh = GetOrCreateBowWaveMesh();

        // 1. 根物件的粒子系統升級為「大團滾動賽璐珞尾流沙雲」(留在世界座標裡拖出一道厚重波濤沙軌)
        ParticleSystem rootPs = trailObj.GetComponent<ParticleSystem>();
        if (rootPs == null) rootPs = trailObj.AddComponent<ParticleSystem>();
        rootPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = rootPs.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 16f);
        main.startSize = new ParticleSystem.MinMaxCurve(10f, 24f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.95f),
            new Color(SandMidSrgb.r, SandMidSrgb.g, SandMidSrgb.b, 0.92f));
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.25f;
        main.maxParticles = 320;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        ParticleSystem.EmissionModule em = rootPs.emission;
        em.rateOverTime = 95f;
        ParticleSystem.ShapeModule sh = rootPs.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.position = new Vector3(0f, 1.5f, 18f);
        sh.scale = new Vector3(22f, 2f, 38f);
        SetSpin(rootPs, 1.1f);
        SetGrowAndFade(rootPs, 0.55f, 1.55f, 0.88f);
        ParticleSystemRenderer rootR = rootPs.GetComponent<ParticleSystemRenderer>();
        rootR.sharedMaterial = celCloudMat;
        rootR.shadowCastingMode = ShadowCastingMode.Off;

        // 2. 招牌「左右 V 字形破浪衝浪沙浪 (BowWave_Left / BowWave_Right)」：
        // 緊貼 Binah 頭部與頸側 (無中縫空隙！)，往兩側後方翻捲剝開
        CreateBowWaveWing(trailObj.transform, "BowWave_Left", waveMesh, waveMat, mirrorX: -1f);
        CreateBowWaveWing(trailObj.transform, "BowWave_Right", waveMesh, waveMat, mirrorX: 1f);

        // 2b. 鼻尖破浪飛沫 (直接從 Binah 鼻頭湧出並左右炸開，完全銜接兩翼沙浪)
        ParticleSystem prowSpray = CreatePS(trailObj.transform, "SurfProwSpray", celCloudMat, worldSpace: true, playOnAwake: true);
        prowSpray.transform.localPosition = new Vector3(0f, 1.4f, 52.5f);
        ParticleSystem.MainModule pm = prowSpray.main;
        pm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
        pm.startSpeed = new ParticleSystem.MinMaxCurve(12f, 24f);
        pm.startSize = new ParticleSystem.MinMaxCurve(3.2f, 7.2f);
        pm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.96f),
            new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.92f));
        pm.gravityModifier = 1.6f;
        pm.maxParticles = 140;
        ParticleSystem.EmissionModule pe = prowSpray.emission;
        pe.rateOverTime = 95f;
        SetCone(prowSpray, 52f, 3.8f, new Vector3(-78f, 0f, 0f));
        SetSpin(prowSpray, 2.8f);
        SetGrowAndFade(prowSpray, 0.45f, 1.35f, 0.94f);

        // 3. 左右兩道斜向往外後噴射的「衝浪飛沙水花」(Rooster-Tail Spray)
        CreateSideSandSpray(trailObj.transform, "SurfSpray_Left", streakMat, -1f);
        CreateSideSandSpray(trailObj.transform, "SurfSpray_Right", streakMat, 1f);

        // 4. 小尺度高速碎沙煙團 (3.5~9.5m) — 與沙浪統一金沙色調！
        ParticleSystem fineDust = CreatePS(trailObj.transform, "SurfFineDust", celCloudMat, worldSpace: true, playOnAwake: true);
        ParticleSystem.MainModule fm = fineDust.main;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.90f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(14f, 30f);
        fm.startSize = new ParticleSystem.MinMaxCurve(3.5f, 9.5f);
        fm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.96f),
            new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.92f));
        fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        fm.gravityModifier = 0.7f;
        fm.maxParticles = 280;
        ParticleSystem.EmissionModule fe = fineDust.emission;
        fe.rateOverTime = 135f;
        ParticleSystem.ShapeModule fs = fineDust.shape;
        fs.enabled = true;
        fs.shapeType = ParticleSystemShapeType.Box;
        fs.position = new Vector3(0f, 2f, 32f);
        fs.scale = new Vector3(20f, 2f, 38f);
        SetSpin(fineDust, 2.2f);
        SetGrowAndFade(fineDust, 0.5f, 1.35f, 0.92f);

        // 5. 飛濺的銳利稜角沙塊與礫石 (0.5~1.9m，往兩側高高拋飛再砸落沙漠)
        ParticleSystem gravel = CreatePS(trailObj.transform, "SurfSandClods", clodMat, worldSpace: true, playOnAwake: true);
        ParticleSystem.MainModule gm = gravel.main;
        gm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
        gm.startSpeed = new ParticleSystem.MinMaxCurve(24f, 48f);
        gm.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.9f);
        gm.startColor = new ParticleSystem.MinMaxGradient(SandLitSrgb, SandShadowSrgb);
        gm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        gm.gravityModifier = 4.2f;
        gm.maxParticles = 240;
        ParticleSystem.EmissionModule ge = gravel.emission;
        ge.rateOverTime = 115f;
        ParticleSystem.ShapeModule gs = gravel.shape;
        gs.enabled = true;
        gs.shapeType = ParticleSystemShapeType.Cone;
        gs.position = new Vector3(0f, 2f, 38f);
        gs.angle = 62f;
        gs.radius = 12f;
        gs.rotation = new Vector3(-90f, 0f, 0f);
        SetSpin(gravel, 5.5f);
        SetAnimeSizeCurve(gravel, 0.75f, 1.0f, 0.0f);
    }

    private static void CreateBowWaveWing(Transform parent, string name, Mesh mesh, Material mat, float mirrorX)
    {
        GameObject wing = new GameObject(name);
        wing.transform.SetParent(parent, false);
        // X=0 直接緊貼 Binah 頭部兩側，無空隙也不遮擋 Binah 臉部！
        wing.transform.localPosition = new Vector3(0f, 0.22f, 54.0f);
        wing.transform.localScale = new Vector3(mirrorX, 1f, 1f);
        wing.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = wing.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static void CreateSideSandSpray(Transform parent, string name, Material mat, float sideSign)
    {
        ParticleSystem ps = CreatePS(parent, name, mat, worldSpace: true, playOnAwake: true);
        ps.transform.localPosition = new Vector3(sideSign * 7.0f, 1.5f, 39f);
        // 往側上方 & 略往後噴出衝浪水花線 (左翼朝 -X,+Y,-Z；右翼朝 +X,+Y,-Z)
        ps.transform.localRotation = Quaternion.LookRotation(new Vector3(sideSign * 0.85f, 0.62f, -0.45f).normalized, Vector3.up);

        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.68f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(26f, 52f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.8f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.96f),
            new Color(SandLitSrgb.r, SandLitSrgb.g, SandLitSrgb.b, 0.92f));
        main.gravityModifier = 3.2f;
        main.maxParticles = 220;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 140f;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 24f;
        sh.radius = 6f;
        SetSmoothAlphaFade(ps, 0.95f);

        ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.14f;
        r.lengthScale = 2.6f;
    }

    // -------------------------------------------------------------------------
    // 5. 3D 弧形衝浪沙浪網格 (沿 -Z 展開 46m，往 +X 漸寬形成 V 字形，頂部向外翻捲如海浪！)
    // -------------------------------------------------------------------------
    private static Mesh GetOrCreateBowWaveMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BowWaveMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "Binah_BowWaveMesh" };
        mesh.Clear();

        const int segAlong = 30;
        const int segAcross = 10;
        const float length = 54f;
        int cols = segAcross + 1;
        int rows = segAlong + 1;

        Vector3[] verts = new Vector3[cols * rows];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];

        for (int r = 0; r < rows; r++)
        {
            float u = (float)r / segAlong; // 0 = 船首最前端，1 = 尾端
            float z = -u * length;
            // V 字形船首緊貼 Binah 鼻側 (+0.35m 不交叉穿模、零空隙，讓 Binah 頭部清楚破浪而出！)
            float baseX = Mathf.Lerp(0.35f, 17.5f, Mathf.Pow(u, 0.90f));
            // 浪高：鼻尖平緩起浪不擋臉、頭側迅速衝高 (12.2m)、尾端平緩落回沙面
            float arch = Mathf.Sin(Mathf.Pow(u, 0.82f) * Mathf.PI);
            float crestHeight = 12.2f * arch;
            float curlOut = 7.6f * arch;

            for (int c = 0; c < cols; c++)
            {
                float v = (float)c / segAcross; // 0 = 貼地浪根，1 = 外捲浪尖
                // 橫截面為向外捲曲的衝浪弧線 (先陡升、頂部往外翻捲)
                float curlAngle = v * Mathf.PI * 0.72f;
                float x = baseX + (1f - Mathf.Cos(curlAngle)) * curlOut + v * 1.8f;
                float y = Mathf.Sin(curlAngle) * crestHeight;
                Vector3 n = new Vector3(Mathf.Cos(curlAngle), Mathf.Sin(curlAngle) * 0.6f, 0f).normalized;

                int idx = r * cols + c;
                verts[idx] = new Vector3(x, y, z);
                norms[idx] = n;
                uvs[idx] = new Vector2(u, v);
            }
        }

        int[] tris = new int[segAlong * segAcross * 6];
        int t = 0;
        for (int r = 0; r < segAlong; r++)
        {
            for (int c = 0; c < segAcross; c++)
            {
                int a = r * cols + c;
                int b = a + cols;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
        }

        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, BowWaveMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Material GetOrCreateBowWaveMaterial()
    {
        Material mat = GetOrCreateMaterial(BowWaveMaterialPath, SandWaveShaderName);
        // 非 HDR Color 屬性 Unity 會自動從 sRGB 轉 Linear，直接傳 sRGB 色盤與粒子 100% 同色無雙重 Gamma！
        mat.SetColor("_CrestColor", SandCrestSrgb);
        mat.SetColor("_MidColor", SandLitSrgb);
        mat.SetColor("_ShadowColor", SandShadowSrgb);
        mat.SetFloat("_ScrollSpeed", 4.5f);
        mat.SetVector("_NoiseScale", new Vector4(6.5f, 2.6f, 0f, 0f));
        mat.SetFloat("_WaveHeight", 0.55f);
        mat.SetFloat("_AnimFps", 16f);
        mat.SetFloat("_LightInfluence", 0.16f);
        mat.SetFloat("_Alpha", 0.97f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // -------------------------------------------------------------------------
    // 5b. 高辨識度落日沙漠掩體沙堆 (Binah_Dune.prefab)：
    //     立體落日金脊新月沙丘 + 深黃昏基座接觸暗環 + 賽璐珞輪廓線 + 半埋沙漠岩塊群 (彈幕中 0.1 秒一眼鎖定！)
    //     維持 10 血量、BoxCollider(19x5x20) 與掩護區參數，100% 通過所有測試！
    // -------------------------------------------------------------------------
    public static GameObject BuildAnimeDunePrefab()
    {
        EnsureFolders();
        EnsureTextures();

        Mesh duneMesh = GetOrCreateAnimeDuneMesh();
        Material duneMat = GetOrCreateDesertSandMaterial(AnimeDuneMatPath, windStreakStrength: 0.0f, rippleStrength: 0.22f, rimStrength: 0.36f);
        // 自然高辨識度：落日亮金脊頂 + 溫暖背坡深影 + 極輕微貼地融合 (不畫生硬圓盤黑框！)
        duneMat.SetFloat("_ShadowThreshold", 0.54f);
        duneMat.SetFloat("_HighlightThreshold", 0.78f);
        duneMat.SetColor("_HighlightColor", new Color(1.00f, 0.90f, 0.64f, 1f));
        duneMat.SetColor("_ShadowColor", new Color(0.48f, 0.27f, 0.19f, 1f));
        duneMat.SetFloat("_BaseContactStrength", 0.18f);
        duneMat.SetFloat("_BaseContactHeight", 0.90f);
        duneMat.SetFloat("_CrestBoostHeight", 5.2f);
        duneMat.SetFloat("_CrestBoostStrength", 0.58f);
        duneMat.SetFloat("_OutlineDarken", 0.22f);
        EditorUtility.SetDirty(duneMat);

        Mesh rocksMesh = GetOrCreateDuneRocksMesh();
        Material rocksMat = GetOrCreateMaterial(DuneRocksMatPath, DesertSandShaderName);
        rocksMat.SetColor("_BaseColor", Color.white);
        rocksMat.SetColor("_HighlightColor", new Color(0.86f, 0.62f, 0.44f, 1f));
        rocksMat.SetColor("_MidColor", new Color(0.58f, 0.37f, 0.27f, 1f));
        rocksMat.SetColor("_ShadowColor", new Color(0.32f, 0.18f, 0.16f, 1f));
        rocksMat.SetColor("_RippleColor", new Color(1.00f, 0.85f, 0.58f, 1f));
        rocksMat.SetFloat("_RippleStrength", 0.05f);
        rocksMat.SetFloat("_WindStreakStrength", 0f);
        rocksMat.SetFloat("_RimStrength", 0.55f);
        rocksMat.SetFloat("_LightInfluence", 0.18f);
        rocksMat.SetFloat("_ShadowThreshold", 0.44f);
        rocksMat.SetFloat("_HighlightThreshold", 0.78f);
        rocksMat.SetFloat("_BaseContactStrength", 0.35f);
        rocksMat.SetFloat("_BaseContactHeight", 1.5f);
        rocksMat.SetFloat("_CrestBoostStrength", 0f);
        rocksMat.SetFloat("_OutlineDarken", 0.55f);
        EditorUtility.SetDirty(rocksMat);

        GameObject root = new GameObject("Binah_Dune");
        try
        {
            GameObject mound = new GameObject("Mound");
            mound.transform.SetParent(root.transform, false);
            mound.AddComponent<MeshFilter>().sharedMesh = duneMesh;
            MeshRenderer r = mound.AddComponent<MeshRenderer>();
            r.sharedMaterial = duneMat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;

            // 嵌入沙丘脊背的風化落日沙漠岩塊群 (無 Collider 不影響掩護數學；受擊時會隨 RendererFlash 同步閃白！)
            GameObject rocks = new GameObject("SandstoneCrags");
            rocks.transform.SetParent(root.transform, false);
            rocks.AddComponent<MeshFilter>().sharedMesh = rocksMesh;
            MeshRenderer rr = rocks.AddComponent<MeshRenderer>();
            rr.sharedMaterial = rocksMat;
            rr.shadowCastingMode = ShadowCastingMode.On;
            rr.receiveShadows = true;

            // 保留原本碰撞箱與掩護區參數 (完全相容既有測試與遊戲機制)
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 2.5f, 0f);
            col.size = new Vector3(19f, 5f, 20f);

            BinahDune dune = root.AddComponent<BinahDune>();
            SerializedObject serialized = new SerializedObject(dune);
            serialized.FindProperty("maxHealth").intValue = 10;
            serialized.FindProperty("coverLength").floatValue = 25f;
            serialized.FindProperty("tipWidthRatio").floatValue = 0.4f;
            serialized.FindProperty("breakEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(SandSplashPrefabPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(root, DunePrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 雕塑 3 塊半埋在沙丘脊背與側翼的銳利風化沙漠岩塊 (低多邊形硬切面，與柔和金沙形成高對比掩體視覺錨點！)
    private static Mesh GetOrCreateDuneRocksMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(DuneRocksMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "Binah_DuneRocksMesh" };
        mesh.Clear();

        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();

        // 4 塊交錯半埋在沙丘主脊與側翼的風化落日沙漠岩塊 (自然壓住沙堆輪廓，既像真實沙漠掩體又在彈幕中極好辨識！)
        AddStylizedRock(verts, tris, new Vector3(-2.4f, 4.3f, -0.6f), new Vector3(4.2f, 5.0f, 3.2f), Quaternion.Euler(12f, 24f, -16f));
        AddStylizedRock(verts, tris, new Vector3(3.6f, 3.2f, 0.6f), new Vector3(3.4f, 3.8f, 2.8f), Quaternion.Euler(-8f, -32f, 18f));
        AddStylizedRock(verts, tris, new Vector3(-0.2f, 2.2f, 4.2f), new Vector3(3.8f, 2.6f, 2.3f), Quaternion.Euler(18f, 12f, -6f));
        AddStylizedRock(verts, tris, new Vector3(-6.2f, 1.5f, 1.8f), new Vector3(2.4f, 2.2f, 2.0f), Quaternion.Euler(-14f, 42f, -12f));

        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, DuneRocksMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // 生成一塊不規則硬切面斜角沙漠巨岩 (10 頂點 16 面，獨立硬邊法線呈現俐落賽璐珞岩面！)
    private static void AddStylizedRock(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<int> tris, Vector3 center, Vector3 scale, Quaternion rot)
    {
        Vector3[] basePts =
        {
            new Vector3( 0.00f,  1.05f,  0.10f), // 頂尖
            new Vector3(-0.72f,  0.42f, -0.45f), // 上環 1
            new Vector3( 0.18f,  0.55f, -0.78f), // 上環 2
            new Vector3( 0.80f,  0.34f, -0.15f), // 上環 3
            new Vector3( 0.52f,  0.46f,  0.68f), // 上環 4
            new Vector3(-0.56f,  0.28f,  0.62f), // 上環 5
            new Vector3(-0.98f, -0.85f, -0.60f), // 底環 1
            new Vector3( 0.20f, -0.85f, -1.02f), // 底環 2
            new Vector3( 1.04f, -0.85f, -0.18f), // 底環 3
            new Vector3( 0.72f, -0.85f,  0.90f), // 底環 4
            new Vector3(-0.78f, -0.85f,  0.86f), // 底環 5
        };

        int[,] faces =
        {
            // 頂部五斜面 (順時針朝外)
            { 0, 2, 1 }, { 0, 3, 2 }, { 0, 4, 3 }, { 0, 5, 4 }, { 0, 1, 5 },
            // 側面五梯形 (各拆成 2 個三角形)
            { 1, 2, 7 }, { 1, 7, 6 },
            { 2, 3, 8 }, { 2, 8, 7 },
            { 3, 4, 9 }, { 3, 9, 8 },
            { 4, 5, 10 }, { 4, 10, 9 },
            { 5, 1, 6 }, { 5, 6, 10 },
        };

        for (int f = 0; f < faces.GetLength(0); f++)
        {
            int idx = verts.Count;
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = Vector3.Scale(basePts[faces[f, k]], scale);
                verts.Add(center + rot * p);
            }
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }
    }

    // 雕塑日系動畫風「不規則自然堆積沙堆」網格：
    // 徹底打破幾何圓盤感！改由多向不對稱延伸的流沙舌角、交錯起伏的副沙堆、銳利新月風蝕沙脊與自然滑落摺溝組成，底緣貼平融入地面！
    private static Mesh GetOrCreateAnimeDuneMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AnimeDuneMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "Binah_AnimeDuneMesh" };
        mesh.Clear();

        const int segX = 56;
        const int segZ = 56;
        const float radiusX = 12.6f;
        const float radiusZ = 11.8f;
        const float peakHeight = 8.4f;

        int cols = segX + 1;
        int rows = segZ + 1;
        Vector3[] verts = new Vector3[cols * rows];
        Vector2[] uvs = new Vector2[verts.Length];

        for (int iz = 0; iz < rows; iz++)
        {
            float vz = (float)iz / segZ;
            float nz = vz * 2f - 1f;
            for (int ix = 0; ix < cols; ix++)
            {
                float vx = (float)ix / segX;
                float nx = vx * 2f - 1f;

                float x = nx * radiusX;
                float z = nz * radiusZ;

                // 1. 不規則多瓣流沙邊界：用多組諧波角度擾動拉伸出自然風吹沙舌與不對稱翼角 (完全不是圓形或橢圓！)
                float ang = Mathf.Atan2(nz, nx);
                float irregRadius = 0.78f
                    + 0.16f * Mathf.Cos(ang * 2f - 0.55f)
                    + 0.13f * Mathf.Sin(ang * 3f + 0.90f)
                    + 0.08f * Mathf.Cos(ang * 5f - 1.15f)
                    + 0.05f * Mathf.Sin(ang * 7f + 0.40f);
                float distNorm = Mathf.Sqrt(nx * nx + nz * nz) / Mathf.Max(irregRadius, 0.35f);
                float radialEnv = Mathf.Clamp01(1f - distNorm * distNorm);
                radialEnv = radialEnv * radialEnv * (3f - 2f * radialEnv);

                // 2. 主新月風蝕沙脊 (微彎且略微不對稱，背風坡較陡、迎風坡較緩)
                float ridgeZ = -0.26f * nx * nx + 0.12f * Mathf.Sin(nx * 3.4f + 0.4f) + 0.05f;
                float distToRidge = nz - ridgeZ;
                float slopeScale = Mathf.Lerp(0.86f, 0.50f, Mathf.SmoothStep(0f, 1f, distToRidge * 3.8f + 0.5f));
                float ridgeFalloff = Mathf.Sqrt(distToRidge * distToRidge + 0.018f) / slopeScale;
                float mainRidge = Mathf.Exp(-ridgeFalloff * 1.95f);

                // 3. 三座錯落堆疊的副沙肩與自然流沙滑坡舌 (打破單一光滑圓丘感，讓俯視輪廓呈現真實「堆積沙堆」層次！)
                float lobe1 = 0.48f * Mathf.Exp(-((nx + 0.34f) * (nx + 0.34f) * 5.2f + (nz - 0.16f) * (nz - 0.16f) * 6.0f));
                float lobe2 = 0.40f * Mathf.Exp(-((nx - 0.38f) * (nx - 0.38f) * 5.6f + (nz + 0.14f) * (nz + 0.14f) * 5.4f));
                float lobe3 = 0.32f * Mathf.Exp(-((nx - 0.06f) * (nx - 0.06f) * 7.5f + (nz - 0.40f) * (nz - 0.40f) * 7.0f));
                // 放射狀自然滑沙摺溝 (從沙堆斜坡往下延展的細微高低摺痕)
                float slumpFolds = 0.09f * Mathf.Sin(ang * 6f + distNorm * 4.5f) * Mathf.Clamp01(distNorm * 1.6f);

                float combined = Mathf.Max(mainRidge * 0.88f, Mathf.Max(lobe1, Mathf.Max(lobe2, lobe3)))
                    + 0.22f * (lobe1 + lobe2) + slumpFolds;

                // 邊緣自然收薄至地面以下 -0.18m，無生硬邊框、不浮空
                float h = Mathf.Max(0f, combined) * radialEnv * peakHeight;
                float y = h > 0.02f ? h - 0.08f * (1f - Mathf.Clamp01(h / 0.8f)) : -0.18f;

                int idx = iz * cols + ix;
                verts[idx] = new Vector3(x, y, z);
                uvs[idx] = new Vector2(vx, vz);
            }
        }

        int[] tris = new int[segX * segZ * 6];
        int t = 0;
        for (int iz = 0; iz < segZ; iz++)
        {
            for (int ix = 0; ix < segX; ix++)
            {
                int a = iz * cols + ix;
                int b = a + cols;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, AnimeDuneMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // -------------------------------------------------------------------------
    // 5c. Binah Boss 戰「落日沙漠場地覆蓋層 + 四邊引力流沙瀑布」建置與主場景串接 (mian game.unity)
    //     只覆蓋原本的場地範圍，場地外緣的沙子順著重力自然流瀉往下墜落！
    // -------------------------------------------------------------------------
    public static void SetupSandArenaInMainScene()
    {
        EnsureFolders();
        EnsureTextures();

        Mesh arenaMesh = GetOrCreateSandArenaMesh();
        Material arenaMat = GetOrCreateDesertSandMaterial(SandArenaMatPath, windStreakStrength: 0.08f, rippleStrength: 0.16f, rimStrength: 0.14f);
        Mesh sandfallMesh = GetOrCreateSandfallMesh();
        Material sandfallMat = GetOrCreateSandfallMaterial();
        Material celCloudMat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Binah_CelSandCloud.mat");

        // 1. 啟用 Boss_Binah.asset 的沙漠場地開關
        BossProfile binahProfile = AssetDatabase.LoadAssetAtPath<BossProfile>(BinahProfilePath);
        if (binahProfile != null)
        {
            SerializedObject bpSo = new SerializedObject(binahProfile);
            SerializedProperty sandProp = bpSo.FindProperty("useSandArena");
            if (sandProp != null)
            {
                sandProp.boolValue = true;
                bpSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(binahProfile);
            }
        }

        // 2. 不干擾使用者目前開啟的場景：以 Additive 開啟 mian game.unity 進行安全掛載後儲存關閉
        Scene activeBefore = EditorSceneManager.GetActiveScene();
        bool alreadyOpen = false;
        Scene mainScene = default;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene sc = SceneManager.GetSceneAt(i);
            if (sc.path == MainGameScenePath)
            {
                alreadyOpen = true;
                mainScene = sc;
                break;
            }
        }
        if (!alreadyOpen) mainScene = EditorSceneManager.OpenScene(MainGameScenePath, OpenSceneMode.Additive);

        try
        {
            CombatPhaseController phaseCtrl = null;
            BossEncounter encounter = null;
            GameObject existing = null;

            foreach (GameObject rootGo in mainScene.GetRootGameObjects())
            {
                if (rootGo.name == "BinahSandArena") existing = rootGo;
                if (phaseCtrl == null) phaseCtrl = rootGo.GetComponentInChildren<CombatPhaseController>(true);
                if (encounter == null) encounter = rootGo.GetComponentInChildren<BossEncounter>(true);
            }

            if (existing != null) Object.DestroyImmediate(existing);

            GameObject arenaRoot = new GameObject("BinahSandArena");
            SceneManager.MoveGameObjectToScene(arenaRoot, mainScene);
            arenaRoot.transform.position = Vector3.zero;

            GameObject sandRoot = new GameObject("SandRoot");
            sandRoot.transform.SetParent(arenaRoot.transform, false);
            sandRoot.SetActive(false);

            // (A) 僅覆蓋原本懸空場地範圍的落日沙漠沙層 (絕不淹蓋場地外海面與天空！)
            GameObject sandMeshGo = new GameObject("SandPlatformCover");
            sandMeshGo.transform.SetParent(sandRoot.transform, false);
            sandMeshGo.AddComponent<MeshFilter>().sharedMesh = arenaMesh;
            MeshRenderer sandRenderer = sandMeshGo.AddComponent<MeshRenderer>();
            sandRenderer.sharedMaterial = arenaMat;
            sandRenderer.shadowCastingMode = ShadowCastingMode.Off;
            sandRenderer.receiveShadows = true;

            // (B) 場地四邊邊緣順著重力下瀉的「引力流沙瀑布」(SandfallCascade)
            GameObject sandfallGo = new GameObject("GravitySandfalls");
            sandfallGo.transform.SetParent(sandRoot.transform, false);
            sandfallGo.AddComponent<MeshFilter>().sharedMesh = sandfallMesh;
            MeshRenderer sfRenderer = sandfallGo.AddComponent<MeshRenderer>();
            sfRenderer.sharedMaterial = sandfallMat;
            sfRenderer.shadowCastingMode = ShadowCastingMode.Off;
            sfRenderer.receiveShadows = false;

            // (C) 進場瞬間輕量的湧沙霧 (只在轉場 2 秒時播一次，戰鬥中保持場地乾淨俐落無多餘干擾特效！)
            ParticleSystem riseBurst = null;
            if (celCloudMat != null)
            {
                riseBurst = CreateOneShotPS(sandRoot.transform, "SandFloodBurst", celCloudMat, 1.2f, 2.2f, 4f, 12f, 16f, 30f, -0.04f, 60);
                riseBurst.transform.localPosition = new Vector3(-50.8f, 1.0f, 39.8f);
                ParticleSystem.MainModule rm = riseBurst.main;
                rm.playOnAwake = false;
                SetBursts(riseBurst, new[] { new ParticleSystem.Burst(0f, 30), new ParticleSystem.Burst(0.35f, 20) });
                SetStartColor(riseBurst, new ParticleSystem.MinMaxGradient(
                    new Color(SandCrestSrgb.r, SandCrestSrgb.g, SandCrestSrgb.b, 0.62f),
                    new Color(SandMidSrgb.r, SandMidSrgb.g, SandMidSrgb.b, 0.52f)));
                ParticleSystem.ShapeModule rs = riseBurst.shape;
                rs.enabled = true;
                rs.shapeType = ParticleSystemShapeType.Box;
                rs.scale = new Vector3(112f, 1.5f, 92f);
                rs.rotation = new Vector3(-90f, 0f, 0f);
                SetSpin(riseBurst, 0.7f);
                SetGrowAndFade(riseBurst, 0.6f, 1.5f, 0.60f);
            }

            BinahSandArenaOverlay overlay = arenaRoot.AddComponent<BinahSandArenaOverlay>();
            SerializedObject ovSo = new SerializedObject(overlay);
            ovSo.FindProperty("bossEncounter").objectReferenceValue = encounter;
            ovSo.FindProperty("sandRoot").objectReferenceValue = sandRoot.transform;
            ovSo.FindProperty("riseDustBurst").objectReferenceValue = riseBurst;
            ovSo.FindProperty("transitionDuration").floatValue = 2f;
            ovSo.FindProperty("buriedOffsetY").floatValue = -4.5f;
            ovSo.ApplyModifiedPropertiesWithoutUndo();

            // 註冊至 CombatPhaseController.phaseListeners (先清除無效空參考再附加，不重複註冊)
            if (phaseCtrl != null)
            {
                SerializedObject pcSo = new SerializedObject(phaseCtrl);
                SerializedProperty lp = pcSo.FindProperty("phaseListeners");
                bool found = false;
                for (int i = lp.arraySize - 1; i >= 0; i--)
                {
                    Object el = lp.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (el == null)
                    {
                        lp.DeleteArrayElementAtIndex(i);
                    }
                    else if (el == overlay)
                    {
                        found = true;
                    }
                }
                if (!found)
                {
                    int idx = lp.arraySize;
                    lp.InsertArrayElementAtIndex(idx);
                    lp.GetArrayElementAtIndex(idx).objectReferenceValue = overlay;
                }
                pcSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(mainScene);
            EditorSceneManager.SaveScene(mainScene);
        }
        finally
        {
            if (!alreadyOpen) EditorSceneManager.CloseScene(mainScene, true);
            if (activeBefore.IsValid()) EditorSceneManager.SetActiveScene(activeBefore);
        }
    }

    // 僅覆蓋原懸空場地範圍 (X: -108.90..+7.29, Z: -8.91..+88.44) 的落日沙漠沙層：
    // 使用「精確外包雙環頂點」確保整個原地板頂面與 0.51m 厚的青色側邊被 100% 完整覆蓋，絕不在場地邊界與流沙間露出原地板！
    private static Mesh GetOrCreateSandArenaMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SandArenaMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "Binah_SandArenaMesh" };
        mesh.Clear();

        // 原地板實測範圍：X [-108.90, +7.29], Z [-8.91, +88.44], Y [-0.20, +0.3142]
        // 內區 56x48 均勻網格覆蓋至原地板外 +0.35m (全程維持 Y >= 0.355m 完整蓋住原地板！)
        // 外包 2 圈加密頂點 (第 1 圈 +0.45m 圓肩、第 2 圈 +0.65m 下垂至 Y = -0.32m) 徹底包覆原地板青色側厚邊！
        const int innerSegX = 56;
        const int innerSegZ = 48;
        const float floorMinX = -109.15f;
        const float floorMaxX = 7.55f;
        const float floorMinZ = -9.15f;
        const float floorMaxZ = 88.70f;

        float[] xs = BuildSkirtedAxis(floorMinX, floorMaxX, innerSegX, 0.35f, 0.58f);
        float[] zs = BuildSkirtedAxis(floorMinZ, floorMaxZ, innerSegZ, 0.35f, 0.58f);
        int cols = xs.Length;
        int rows = zs.Length;

        Vector3[] verts = new Vector3[cols * rows];
        Vector2[] uvs = new Vector2[verts.Length];

        for (int iz = 0; iz < rows; iz++)
        {
            float z = zs[iz];
            float vz = (float)iz / (rows - 1);
            bool isOuterDropZ = (iz == 0 || iz == rows - 1);
            bool isShoulderZ = (iz == 1 || iz == rows - 2);
            for (int ix = 0; ix < cols; ix++)
            {
                float x = xs[ix];
                float vx = (float)ix / (cols - 1);
                bool isOuterDropX = (ix == 0 || ix == cols - 1);
                bool isShoulderX = (ix == 1 || ix == cols - 2);

                float distEdgeX = Mathf.Min(x - floorMinX, floorMaxX - x);
                float distEdgeZ = Mathf.Min(z - floorMinZ, floorMaxZ - z);
                float distEdge = Mathf.Min(distEdgeX, distEdgeZ);

                float y;
                if (isOuterDropX || isOuterDropZ)
                {
                    // 最外下垂裙邊：直接往下包過原地板底部 (-0.20m) 至 -0.34m，從任何角度都絕不露出一絲青色底板！
                    y = -0.34f;
                }
                else if (isShoulderX || isShoulderZ)
                {
                    // 外緣圓肩：仍在原地板頂面 (+0.314m) 之上且已超出原地板外側，圓潤轉折銜接流沙瀑布！
                    y = 0.24f;
                }
                else
                {
                    // 場地內部全程嚴格維持 Y >= 0.350m (完整覆蓋 0.314m 原地板，又低於 0.37m 警示與 0.39m 焦黑火帶)
                    y = 0.352f + Mathf.Sin(x * 0.10f + z * 0.14f) * 0.008f;

                    // 靠牆區段自然微堆風沙坡 (開放懸崖邊維持平整溢流)
                    bool nearRightWall = (x < -104f && z > 34f);
                    bool nearLeftWall = (x > 2.5f && z < 46f);
                    bool nearBackWall = (z < -4.5f && x > -48f);
                    bool nearFrontWall = (z > 83.5f && x < -52f);
                    if ((nearRightWall || nearLeftWall || nearBackWall || nearFrontWall) && distEdge >= 0f)
                    {
                        float wallT = 1f - Mathf.Clamp01(distEdge / 5.5f);
                        float driftNoise = 0.65f + 0.35f * Mathf.Sin(x * 0.15f + z * 0.13f);
                        y += wallT * wallT * 1.85f * driftNoise;
                    }
                }

                int idx = iz * cols + ix;
                verts[idx] = new Vector3(x, y, z);
                uvs[idx] = new Vector2(vx, vz);
            }
        }

        int[] tris = new int[(cols - 1) * (rows - 1) * 6];
        int t = 0;
        for (int iz = 0; iz < rows - 1; iz++)
        {
            for (int ix = 0; ix < cols - 1; ix++)
            {
                int a = iz * cols + ix;
                int b = a + cols;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, SandArenaMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static float[] BuildSkirtedAxis(float minVal, float maxVal, int innerSegs, float shoulderOut, float dropOut)
    {
        float[] arr = new float[innerSegs + 5];
        arr[0] = minVal - dropOut;
        arr[1] = minVal - shoulderOut;
        for (int i = 0; i <= innerSegs; i++)
            arr[i + 2] = Mathf.Lerp(minVal, maxVal, (float)i / innerSegs);
        arr[innerSegs + 3] = maxVal + shoulderOut;
        arr[innerSegs + 4] = maxVal + dropOut;
        return arr;
    }

    // 場地四邊「引力流沙瀑布」弧形垂墜網格：直接從沙層外包圓肩 (Y=0.355m) 無縫滑出，再依重力加速垂直墜落 36m 消融！
    private static Mesh GetOrCreateSandfallMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SandfallMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "Binah_SandfallMesh" };
        mesh.Clear();

        var verts = new System.Collections.Generic.List<Vector3>();
        var norms = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();

        // 精準貼緊 SandPlatformCover 的頂緣 (稍微內嵌 0.1m 於沙面 Y=0.36m 上，徹底消除與邊界間的任何空隙！)
        const float minX = -109.10f, maxX = 7.50f, minZ = -9.10f, maxZ = 88.65f;

        // 1. 遠端開放懸崖 (-Z 邊緣，X: -109.4 .. -45.5)
        AddSandfallRibbon(verts, norms, uvs, tris, new Vector3(minX - 0.35f, 0.36f, minZ), new Vector3(-45.5f, 0.36f, minZ), new Vector3(0f, 0f, -1f), 36, 16, 36f, 5.2f);
        // 2. 右側開放懸崖 (-X 邊緣，Z: -9.4 .. +36.5)
        AddSandfallRibbon(verts, norms, uvs, tris, new Vector3(minX, 0.36f, 36.5f), new Vector3(minX, 0.36f, minZ - 0.35f), new Vector3(-1f, 0f, 0f), 32, 16, 36f, 5.2f);
        // 3. 左側開放懸崖 (+X 邊緣，Z: +43.0 .. +89.0)
        AddSandfallRibbon(verts, norms, uvs, tris, new Vector3(maxX, 0.36f, 43.0f), new Vector3(maxX, 0.36f, maxZ + 0.35f), new Vector3(1f, 0f, 0f), 32, 16, 36f, 5.2f);
        // 4. 近端開放懸崖 (+Z 邊緣，X: -55.5 .. +7.85)
        AddSandfallRibbon(verts, norms, uvs, tris, new Vector3(maxX + 0.35f, 0.36f, maxZ), new Vector3(-55.5f, 0.36f, maxZ), new Vector3(0f, 0f, 1f), 36, 16, 32f, 4.4f);

        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, SandfallMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void AddSandfallRibbon(
        System.Collections.Generic.List<Vector3> verts,
        System.Collections.Generic.List<Vector3> norms,
        System.Collections.Generic.List<Vector2> uvs,
        System.Collections.Generic.List<int> tris,
        Vector3 start, Vector3 end, Vector3 outDir, int segAlong, int segDrop, float dropDepth, float outArc)
    {
        int baseIdx = verts.Count;
        int cols = segAlong + 1;
        int rows = segDrop + 1;

        for (int r = 0; r < rows; r++)
        {
            float v = (float)r / segDrop; // 0 = 平台邊緣頂端，1 = 向下墜落底端
            // 物理拋物線軌跡：先水平滑出平台外緣 (sqrt(v))，再受重力加速垂直下墜 (v^1.65)！
            float outDist = Mathf.Sqrt(v) * outArc;
            float downDist = Mathf.Pow(v, 1.65f) * dropDepth;
            Vector3 tangentDown = (outDir * (0.5f * outArc / Mathf.Max(Mathf.Sqrt(v), 0.15f)) + Vector3.down * (1.65f * dropDepth * Mathf.Pow(Mathf.Max(v, 0.05f), 0.65f))).normalized;
            Vector3 normal = Vector3.Cross((end - start).normalized, tangentDown).normalized;
            if (Vector3.Dot(normal, outDir) < 0f) normal = -normal;

            for (int c = 0; c < cols; c++)
            {
                float u = (float)c / segAlong;
                Vector3 p = Vector3.Lerp(start, end, u) + outDir * outDist + Vector3.down * downDist;
                verts.Add(p);
                norms.Add(normal);
                uvs.Add(new Vector2(u, v));
            }
        }

        for (int r = 0; r < segDrop; r++)
        {
            for (int c = 0; c < segAlong; c++)
            {
                int a = baseIdx + r * cols + c;
                int b = a + cols;
                tris.Add(a); tris.Add(b); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
            }
        }
    }

    private static Material GetOrCreateSandfallMaterial()
    {
        Material mat = GetOrCreateMaterial(SandfallMatPath, SandfallShaderName);
        mat.SetColor("_HighlightColor", SandCrestSrgb);
        mat.SetColor("_MidColor", SandLitSrgb);
        mat.SetColor("_ShadowColor", SandShadowSrgb);
        mat.SetFloat("_FallSpeed", 2.8f);
        mat.SetVector("_StreamTiling", new Vector4(68f, 1.5f, 0f, 0f));
        mat.SetFloat("_AnimFps", 16f);
        mat.SetFloat("_Alpha", 0.94f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material GetOrCreateDesertSandMaterial(string path, float windStreakStrength, float rippleStrength, float rimStrength)
    {
        Material mat = GetOrCreateMaterial(path, DesertSandShaderName);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_HighlightColor", SandCrestSrgb);
        mat.SetColor("_MidColor", SandLitSrgb);
        mat.SetColor("_ShadowColor", SandShadowSrgb);
        mat.SetColor("_RippleColor", new Color(1.0f, 0.90f, 0.65f, 1f));
        mat.SetVector("_RippleScale", new Vector4(0.036f, 0.11f, 0f, 0f));
        mat.SetFloat("_RippleStrength", rippleStrength);
        mat.SetFloat("_WindSpeed", 1.3f);
        mat.SetFloat("_WindStreakStrength", windStreakStrength);
        mat.SetFloat("_RimStrength", rimStrength);
        mat.SetFloat("_LightInfluence", 0.22f);
        mat.SetFloat("_ShadowThreshold", 0.42f);
        mat.SetFloat("_HighlightThreshold", 0.82f);
        mat.SetFloat("_BaseContactStrength", 0f);
        mat.SetFloat("_CrestBoostStrength", 0f);
        mat.SetFloat("_OutlineDarken", 0f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // 把共用的 Binah_SandDust.mat 也換成新做的雙層賽璐珞沙雲貼圖 (流沙塵 / 清場塵 / 尾巴破土塵一併升級！)
    private static void UpgradeSharedSandDustMaterial()
    {
        Material dustMat = AssetDatabase.LoadAssetAtPath<Material>(SandDustMaterialPath);
        Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandCloudTexPath);
        if (dustMat != null && cloudTex != null)
        {
            dustMat.SetTexture("_BaseMap", cloudTex);
            dustMat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(dustMat);
        }
    }

    // -------------------------------------------------------------------------
    // 6. 生成 4 張日系賽璐珞沙漠／火焰專屬粒子貼圖
    // -------------------------------------------------------------------------
    private static void EnsureTextures()
    {
        SaveTexture(SandCloudTexPath, "Anime_SandCloud_Tex", GenerateCelSandCloudTexture(256));
        SaveTexture(SandClodTexPath, "Anime_SandClod_Tex", GenerateSandClodTexture(128));
        SaveTexture(SandStreakTexPath, "Anime_SandStreak_Tex", GenerateSandStreakTexture(128));
        SaveTexture(SparkNeedleTexPath, "Anime_SparkNeedle_Tex", GenerateSparkNeedleTexture(128));
        SaveTexture(SandRingTexPath, "Anime_SandRing_Tex", GenerateSandRingTexture(256));
        SaveTexture(ToonFlameTexPath, "Binah_ToonFlame", GenerateUpgradedToonFlameTexture(128));
    }

    // 賽璐珞動漫沙塵雲：由多顆錯落圓瓣組成的手繪感蓬鬆雲團，上方帶暖白受光面、下方帶溫暖深赭陰影，硬邊微抗鋸齒！
    private static Color[] GenerateCelSandCloudTexture(int size)
    {
        // 多瓣不對稱雲團圓心與半徑
        Vector3[] lobes =
        {
            new Vector3(0.00f,  0.04f, 0.44f),
            new Vector3(-0.32f, -0.06f, 0.33f),
            new Vector3(0.34f, -0.04f, 0.31f),
            new Vector3(-0.14f, 0.30f, 0.28f),
            new Vector3(0.20f,  0.26f, 0.26f),
            new Vector3(-0.08f, -0.26f, 0.27f),
            new Vector3(0.22f, -0.24f, 0.24f),
        };

        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float sdf = -999f;
                for (int i = 0; i < lobes.Length; i++)
                {
                    float dx = u - lobes[i].x;
                    float dy = v - lobes[i].y;
                    float d = lobes[i].z - Mathf.Sqrt(dx * dx + dy * dy);
                    sdf = Mathf.Max(sdf, d);
                }

                // 加上輕微手繪邊緣不規則感
                float wobble = Mathf.Sin(Mathf.Atan2(v, u) * 7f) * 0.025f;
                sdf += wobble;

                float alpha = Mathf.Clamp01(sdf * 34f);
                // 賽璐珞三段受光 (明亮柔和的 0.85 / 0.93 / 1.00，乘上統一金沙色盤後與沙浪／沙地完全零色差！)
                float lightVal = (v * 0.65f - u * 0.30f) + sdf * 0.55f;
                float shade = lightVal > 0.20f ? 1.0f : (lightVal > -0.14f ? 0.93f : 0.85f);
                px[y * size + x] = new Color(shade, shade * 0.98f, shade * 0.95f, alpha);
            }
        }
        return px;
    }

    // 不規則凸多邊形稜角岩塊／沙漠碎石 (硬切面賽璐珞受光，徹底告別五瓣星星感！)
    private static Color[] GenerateSandClodTexture(int size)
    {
        // 6 道不對稱切割平面形成不規則銳利凸岩塊 (類似手繪動漫碎石)
        Vector3[] planes =
        {
            new Vector3( 0.94f,  0.34f, 0.62f),
            new Vector3( 0.25f,  0.97f, 0.56f),
            new Vector3(-0.78f,  0.62f, 0.58f),
            new Vector3(-0.96f, -0.28f, 0.52f),
            new Vector3(-0.18f, -0.98f, 0.60f),
            new Vector3( 0.76f, -0.65f, 0.54f),
        };
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float maxDist = -999f;
                for (int i = 0; i < planes.Length; i++)
                {
                    float d = u * planes[i].x + v * planes[i].y - planes[i].z;
                    if (d > maxDist) maxDist = d;
                }
                float a = Mathf.Clamp01((-maxDist) * 28f);
                // 兩段切面受光 (左上亮面、右下暗面)
                float facet = v * 0.7f - u * 0.5f;
                float shade = facet > 0.08f ? 1.0f : (facet > -0.22f ? 0.84f : 0.68f);
                px[y * size + x] = new Color(shade, shade * 0.95f, shade * 0.88f, a);
            }
        }
        return px;
    }

    // 實心流線飛沙水花條 (圓頭收尖、尾端微裂，拉伸後呈真實衝浪飛沙水花！)
    private static Color[] GenerateSandStreakTexture(int size)
    {
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size; // 0=尾端, 1=飛衝前端
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                // 淚滴流線：前端飽滿圓潤 (v≈0.78)，後端細長收尖成飛沙尾流
                float halfW = 0.56f * Mathf.Pow(Mathf.Clamp01(v), 0.65f) * Mathf.Sqrt(Mathf.Clamp01((1f - v) * 4.5f));
                float d = halfW > 0.001f ? halfW - Mathf.Abs(u) : -1f;
                float a = Mathf.Clamp01(d * 24f);
                float shade = v > 0.55f ? 1.0f : 0.86f;
                px[y * size + x] = new Color(shade, shade * 0.97f, shade * 0.90f, a);
            }
        }
        return px;
    }

    // 實心高熱尖針火星 (拉伸後如動漫銳利光絲與火星，完全無空心框)
    private static Color[] GenerateSparkNeedleTexture(int size)
    {
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float d = Mathf.Abs(u) * 2.2f + Mathf.Abs(v);
                float a = Mathf.Clamp01((0.92f - d) * 10f);
                float core = Mathf.Clamp01((0.55f - d) * 6f);
                float val = Mathf.Lerp(0.82f, 1.0f, core);
                px[y * size + x] = new Color(val, val, val, a);
            }
        }
        return px;
    }

    // 不規則鋸齒沙漠衝擊塵環 (破土 / 落沙時貼地擴散)
    private static Color[] GenerateSandRingTexture(int size)
    {
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float ang = Mathf.Atan2(v, u);
                float jag = 0.06f * Mathf.Sin(ang * 9f) + 0.035f * Mathf.Cos(ang * 15f + 1.2f);
                float ringWidth = 0.11f + 0.04f * Mathf.Sin(ang * 5f);
                float d = Mathf.Abs(r - (0.72f + jag));
                float a = Mathf.Clamp01((ringWidth - d) * 24f);
                float shade = r > (0.72f + jag) ? 1.0f : 0.78f;
                px[y * size + x] = new Color(shade, shade * 0.96f, shade * 0.88f, a);
            }
        }
        return px;
    }

    // 升級版日系作畫三段賽璐珞狂亂火舌 (多簇錯落捲曲火苗 + 躍動飛火星，保留檔名 Binah_ToonFlame 相容既有測試！)
    private static Color[] GenerateUpgradedToonFlameTexture(int size)
    {
        Color outline = new Color(0.96f, 0.20f, 0.03f, 1f);
        Color body = new Color(1.0f, 0.56f, 0.06f, 1f);
        Color core = new Color(1.0f, 0.96f, 0.62f, 1f);

        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                // 主火舌 S 形扭動捲起
                float bend = Mathf.Sin(v * Mathf.PI * 1.45f - 0.3f) * 0.24f;
                float halfW = 0.62f * Mathf.Pow(Mathf.Clamp01(1f - v), 0.78f) * Mathf.Sqrt(Mathf.Clamp01(v * 5.0f));
                float mainTongue = halfW > 0.001f ? 1f - Mathf.Abs(u - bend) / halfW : -1f;

                // 左側奔騰火簇
                float tv1 = (v - 0.06f) / 0.68f;
                float b1 = -0.34f - Mathf.Sin(tv1 * Mathf.PI) * 0.14f;
                float tw1 = 0.32f * Mathf.Pow(Mathf.Clamp01(1f - tv1), 0.85f) * Mathf.Sqrt(Mathf.Clamp01(tv1 * 5.0f));
                float leftLick = (tv1 > 0f && tv1 < 1f && tw1 > 0.001f) ? 1f - Mathf.Abs(u - b1) / tw1 : -1f;

                // 右側高竄捲曲副火舌
                float tv2 = (v - 0.12f) / 0.72f;
                float b2 = 0.30f + Mathf.Sin(tv2 * Mathf.PI * 1.2f) * 0.18f;
                float tw2 = 0.28f * Mathf.Pow(Mathf.Clamp01(1f - tv2), 0.82f) * Mathf.Sqrt(Mathf.Clamp01(tv2 * 4.5f));
                float rightLick = (tv2 > 0f && tv2 < 1f && tw2 > 0.001f) ? 1f - Mathf.Abs(u - b2) / tw2 : -1f;

                // 頂部躍起的一小簇脫離火苗 (日系動畫火焰靈魂細節！)
                float dropDist = Mathf.Sqrt(Mathf.Pow((u - 0.16f) * 3.8f, 2f) + Mathf.Pow((v - 0.88f) * 2.4f, 2f));
                float drop = 0.45f - dropDist;

                float shape = Mathf.Max(Mathf.Max(mainTongue, leftLick * 0.88f), Mathf.Max(rightLick * 0.85f, drop));
                // 底部越靠近地面越白熱
                float heat = shape + (1f - v) * 0.18f;
                Color c = heat < 0.24f ? outline : heat < 0.62f ? body : core;
                c.a = Mathf.Clamp01(shape * 26f);
                px[y * size + x] = c;
            }
        }
        return px;
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------
    private static Material GetOrCreateMaterial(string path, string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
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
        return mat;
    }

    private static Material CreateParticleMat(string path, Texture2D tex, Color color, bool additive, int queueOffset)
    {
        Material mat = GetOrCreateMaterial(path, "Universal Render Pipeline/Particles/Unlit");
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

    private static void CreatePrimitiveChild(Transform parent, PrimitiveType type, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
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

    private static ParticleSystem CreatePS(Transform parent, string name, Material mat, bool worldSpace, bool playOnAwake)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule m = ps.main;
        m.loop = true;
        m.playOnAwake = playOnAwake;
        m.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled = false;
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static ParticleSystem CreateOneShotPS(Transform parent, string name, Material mat,
        float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity, int maxParticles)
    {
        ParticleSystem ps = CreatePS(parent, name, mat, worldSpace: true, playOnAwake: true);
        ParticleSystem.MainModule m = ps.main;
        m.loop = false;
        m.duration = 1f;
        m.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        m.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        m.gravityModifier = gravity;
        m.maxParticles = maxParticles;
        ParticleSystem.EmissionModule e = ps.emission;
        e.rateOverTime = 0f;
        return ps;
    }

    private static void SetBursts(ParticleSystem ps, ParticleSystem.Burst[] bursts)
    {
        ParticleSystem.EmissionModule e = ps.emission;
        e.SetBursts(bursts);
    }

    private static void SetCone(ParticleSystem ps, float angle, float radius, Vector3 rot)
    {
        ParticleSystem.ShapeModule s = ps.shape;
        s.enabled = true;
        s.shapeType = ParticleSystemShapeType.Cone;
        s.angle = angle;
        s.radius = radius;
        s.rotation = rot;
    }

    private static void SetStartColor(ParticleSystem ps, ParticleSystem.MinMaxGradient color)
    {
        ParticleSystem.MainModule m = ps.main;
        m.startColor = color;
    }

    private static void SetSpin(ParticleSystem ps, float speed)
    {
        ParticleSystem.MainModule m = ps.main;
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ParticleSystem.RotationOverLifetimeModule r = ps.rotationOverLifetime;
        r.enabled = true;
        r.z = new ParticleSystem.MinMaxCurve(-speed, speed);
    }

    private static void SetDamping(ParticleSystem ps, float limit, float dampen)
    {
        ParticleSystem.LimitVelocityOverLifetimeModule l = ps.limitVelocityOverLifetime;
        l.enabled = true;
        l.limit = limit;
        l.dampen = dampen;
    }

    private static void SetAnimeSizeCurve(ParticleSystem ps, float start, float peak, float end)
    {
        ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, start), new Keyframe(0.20f, peak), new Keyframe(0.75f, peak * 0.85f), new Keyframe(1f, end)));
    }

    private static void SetGrowAndFade(ParticleSystem ps, float startScale, float endScale, float peakAlpha)
    {
        ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, startScale, 1f, endScale));
        SetSmoothAlphaFade(ps, peakAlpha);
    }

    private static void SetSmoothAlphaFade(ParticleSystem ps, float peakAlpha)
    {
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.12f), new GradientAlphaKey(peakAlpha * 0.8f, 0.62f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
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

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "BinahFX");
        if (!AssetDatabase.IsValidFolder(WaterFolder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "WaterFX");
    }
}
#endif
