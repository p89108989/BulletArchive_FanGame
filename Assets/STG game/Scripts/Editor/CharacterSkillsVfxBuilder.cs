#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 全角色專屬技能特效全面升級建置器 (Tools/STG/Upgrade All Character Skill VFX)：
// 1. Arisu F (Arisu_BurstOrb / Arisu_BurstWave)：升級為「綠色光束能量球＋立體光束擴散衝擊波」
// 2. Toki Q 四大特效 (Toki_ArmorTransformFx / Toki_CannonChargeOrb / Toki_ReleasedArmorShell / Toki_CannonBeam)
// 3. Wakamo 玩家與 Boss 特效 (Wakamo_MarkSmoke 櫻花花瓣 / Wakamo_Detonation 黑紅爆裂 / Wakamo_FootLightning 腳下黑紅閃電 /
//    Wakamo_RuneSmoke 符文召喚霧與花瓣 / HoverRune_Buff & HoverRune_Debuff 賽璐珞神秘符文上色)
// 4. Rio F 雷射 (PlayerLaserBeam)：升級為多層日系動畫 HDR 光束＋電漿外鞘＋星芒槍口與命中爆裂
public static class CharacterSkillsVfxBuilder
{
    private const string FxFolder = "Assets/STG game/resources/prefab/SkillFX";
    private const string CharFolder = "Assets/STG game/resources/prefab/Characters";
    private const string HoverFolder = "Assets/STG game/resources/prefab/HoverCraft";
    private const string BinahFxFolder = "Assets/STG game/resources/prefab/BinahFX";

    private const string SakuraPetalTexPath = FxFolder + "/Wakamo_SakuraPetal_Tex.asset";
    private const string InkSlashTexPath = FxFolder + "/Wakamo_InkSlash_Tex.asset";
    private const string LightningForkTexPath = FxFolder + "/Wakamo_LightningFork_Tex.asset";
    private const string CloudPuffTexPath = FxFolder + "/Anime_CloudPuff_Tex.asset";
    private const string EnergyRingTexPath = FxFolder + "/Anime_EnergyRing_Tex.asset";
    private const string GlintStarTexPath = FxFolder + "/Wakamo_GlintStar_Tex.asset";
    private const string CrimsonAuraTexPath = FxFolder + "/Wakamo_CrimsonAura_Tex.asset";
    private const string SakuraFlowerTexPath = FxFolder + "/Wakamo_SakuraFlower_Tex.asset";
    private const string SparkNeedleTexPath = BinahFxFolder + "/Anime_SparkNeedle_Tex.asset";

    private const string PolarDiscMeshPath = FxFolder + "/Anime_PolarDiscMesh.asset";
    private const string PlasmaWallMeshPath = FxFolder + "/Anime_PlasmaWallMesh.asset";
    private const string UnitBeamCylMeshPath = FxFolder + "/Anime_UnitBeamCylMesh.asset";
    private const string BeamBoltMeshPath = FxFolder + "/Arisu_BeamBoltMesh.asset";
    private const string ThinRingMeshPath = FxFolder + "/Anime_ThinRingMesh.asset";
    private const string HemisphereMeshPath = FxFolder + "/Wakamo_BurstDomeMesh.asset";
    private const string WhipMeshPrefix = FxFolder + "/Wakamo_WhipMesh_";
    private const string InkBranchMeshPrefix = FxFolder + "/Wakamo_InkBranchMesh_";
    public const string WakamoQCastPrefabPath = CharFolder + "/Wakamo_QCastFx.prefab";

    [MenuItem("Tools/STG/Upgrade All Character Skill VFX")]
    public static void UpgradeAll()
    {
        EnsureFolder(FxFolder);
        EnsureTextures();
        EnsureMeshes();

        UpgradeArisuOrbAndWave();
        UpgradeTokiFourEffects();
        UpgradeWakamoPlayerAndBossEffects();
        BuildWakamoQCastVfx();
        UpgradeRioFLaser();
        UpgradePlayerWeaponShotsAndArisuOrb();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CharacterSkillsVfxBuilder] 已完成 Arisu、Toki、Wakamo (含 Boss 符文) 與 Rio F 雷射全部技能特效升級！");
    }

    // =========================================================================
    // 1. ARISU F-SKILL: 綠色光束能量球 + 光束能量擴散衝擊波
    // =========================================================================
    public static void UpgradeArisuOrbAndWave()
    {
        EnsureFolder(FxFolder);
        Texture2D sparkTex = LoadSparkNeedleTex();
        Texture2D ringTex = GetOrCreateEnergyRingTex();
        Mesh polarDisc = GetOrCreatePolarDiscMesh();
        Mesh plasmaWall = GetOrCreatePlasmaWallMesh();
        Mesh thinRing = GetOrCreateThinRingMesh();

        // --- A) Arisu_BurstOrb.prefab (高飽和翡翠綠光束能量球 + 雙環 + 能量尾跡，絕不發白!) ---
        Material orbCoreMat = GetOrCreateMat(FxFolder + "/Arisu_GreenOrbCore.mat", "STG/AnimeOrbFlare");
        orbCoreMat.SetFloat("_ShapeMode", 0f);
        orbCoreMat.SetColor("_CoreColor", new Color(1.65f, 3.2f, 2.0f, 1f));
        orbCoreMat.SetColor("_RimColor", new Color(0.12f, 2.25f, 0.45f, 1f));
        orbCoreMat.SetColor("_AccentColor", new Color(0.03f, 0.85f, 0.22f, 1f));
        orbCoreMat.SetFloat("_CoreRadius", 0.34f);
        orbCoreMat.SetFloat("_EdgeFade", 0.03f);
        orbCoreMat.SetFloat("_NoiseScale", 7f);
        orbCoreMat.SetFloat("_NoiseSpeed", 6f);
        orbCoreMat.SetFloat("_NoiseStrength", 0.32f);
        orbCoreMat.SetFloat("_AnimFps", 18f);
        orbCoreMat.SetFloat("_Alpha", 0.98f);
        orbCoreMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        orbCoreMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        orbCoreMat.SetFloat("_Cull", (float)CullMode.Off);
        orbCoreMat.SetFloat("_ZWrite", 0f);
        orbCoreMat.renderQueue = (int)RenderQueue.Transparent + 26;
        EditorUtility.SetDirty(orbCoreMat);

        // 外層翠綠帶深玉邊的測地線電漿球外殼 (沿用玩家偏好的電漿能量球版本!)
        Material orbShellMat = GetOrCreateMat(FxFolder + "/Arisu_GreenOrbShell.mat", "STG/AnimeShieldSphere");
        orbShellMat.SetColor("_BaseColor", new Color(0.04f, 0.62f, 0.22f, 1f));
        orbShellMat.SetColor("_RimColor", new Color(0.18f, 2.15f, 0.58f, 1f));
        orbShellMat.SetColor("_GridColor", new Color(0.08f, 1.55f, 0.38f, 1f));
        orbShellMat.SetFloat("_FillAlpha", 0.22f);
        orbShellMat.SetFloat("_RimPower", 1.85f);
        orbShellMat.SetFloat("_RimAlpha", 0.88f);
        orbShellMat.SetFloat("_GridWidth", 0.045f);
        orbShellMat.SetFloat("_GridStrength", 0.90f);
        orbShellMat.SetFloat("_ScanSpeed", 2.8f);
        orbShellMat.SetFloat("_PulseSpeed", 5.5f);
        EditorUtility.SetDirty(orbShellMat);

        Material orbRingMat = GetOrCreateMat(FxFolder + "/Arisu_GreenOrbRing.mat", "STG/AnimeOrbFlare");
        orbRingMat.SetFloat("_ShapeMode", 1f);
        orbRingMat.SetColor("_CoreColor", new Color(1.4f, 2.8f, 1.6f, 1f));
        orbRingMat.SetColor("_RimColor", new Color(0.10f, 1.95f, 0.42f, 1f));
        orbRingMat.SetColor("_AccentColor", new Color(0.03f, 0.72f, 0.20f, 1f));
        orbRingMat.SetFloat("_CoreRadius", 0.78f);
        orbRingMat.SetFloat("_RingWidth", 0.10f);
        orbRingMat.SetFloat("_EdgeFade", 0.025f);
        orbRingMat.SetFloat("_NoiseScale", 8f);
        orbRingMat.SetFloat("_NoiseSpeed", 7f);
        orbRingMat.SetFloat("_NoiseStrength", 0.22f);
        orbRingMat.SetFloat("_AnimFps", 18f);
        orbRingMat.SetFloat("_Alpha", 0.94f);
        orbRingMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        orbRingMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        orbRingMat.SetFloat("_Cull", (float)CullMode.Off);
        orbRingMat.SetFloat("_ZWrite", 0f);
        orbRingMat.renderQueue = (int)RenderQueue.Transparent + 27;
        EditorUtility.SetDirty(orbRingMat);

        Material greenSparkMat = MakeParticleMat(FxFolder + "/Arisu_GreenSpark.mat", sparkTex, new Color(0.35f, 2.2f, 0.65f, 1f), false, 28);
        Material greenRingPartMat = MakeParticleMat(FxFolder + "/Arisu_GreenRingPart.mat", ringTex, new Color(0.22f, 2.0f, 0.55f, 1f), false, 26);

        Mesh shieldMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/STG game/resources/prefab/Shield/AnimeShieldSphereMesh.asset");

        GameObject orbRoot = new GameObject("Arisu_BurstOrb");
        try
        {
            // 1. 熾亮白綠核心球
            GameObject coreBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coreBall.name = "Ball";
            Object.DestroyImmediate(coreBall.GetComponent<Collider>());
            coreBall.transform.SetParent(orbRoot.transform, false);
            coreBall.transform.localScale = Vector3.one * 2.4f;
            SetupRenderer(coreBall.GetComponent<Renderer>(), orbCoreMat);

            // 2. 外層測地線電漿能量籠
            GameObject shell = new GameObject("EnergyCage");
            shell.transform.SetParent(orbRoot.transform, false);
            shell.transform.localScale = Vector3.one * 3.35f;
            shell.AddComponent<MeshFilter>().sharedMesh = shieldMesh != null ? shieldMesh : coreBall.GetComponent<MeshFilter>().sharedMesh;
            SetupRenderer(shell.AddComponent<MeshRenderer>(), orbShellMat);

            // 3. 兩組交叉斜傾光束能量環
            AddMeshChild(orbRoot.transform, "OrbitRingA", thinRing, orbRingMat, Vector3.zero, Quaternion.Euler(28f, 0f, 18f), Vector3.one * 4.4f);
            AddMeshChild(orbRoot.transform, "OrbitRingB", thinRing, orbRingMat, Vector3.zero, Quaternion.Euler(-34f, 45f, -22f), Vector3.one * 4.0f);

            // 4. 飛行拖尾綠色電漿能量絲 (使用 World 空間 rateOverDistance，物件池重複取用絕不拉絲！)
            GameObject trailGo = new GameObject("EnergyTrail");
            trailGo.transform.SetParent(orbRoot.transform, false);
            ParticleSystem tps = trailGo.AddComponent<ParticleSystem>();
            tps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var tm = tps.main;
            tm.loop = true;
            tm.playOnAwake = true;
            tm.simulationSpace = ParticleSystemSimulationSpace.World;
            tm.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            tm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.5f);
            tm.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.65f);
            tm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 1f, 0.88f, 1f), new Color(0.18f, 0.95f, 0.42f, 0.9f));
            tm.maxParticles = 64;
            var te = tps.emission;
            te.rateOverTime = 16f;
            te.rateOverDistance = 1.6f;
            var tsh = tps.shape;
            tsh.enabled = true;
            tsh.shapeType = ParticleSystemShapeType.Sphere;
            tsh.radius = 1.2f;
            var tsz = tps.sizeOverLifetime;
            tsz.enabled = true;
            tsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var tpsr = trailGo.GetComponent<ParticleSystemRenderer>();
            tpsr.sharedMaterial = greenSparkMat;
            tpsr.renderMode = ParticleSystemRenderMode.Stretch;
            tpsr.velocityScale = 0.08f;
            tpsr.lengthScale = 3.2f;
            tpsr.shadowCastingMode = ShadowCastingMode.Off;
            tpsr.receiveShadows = false;

            PrefabUtility.SaveAsPrefabAsset(orbRoot, CharFolder + "/Arisu_BurstOrb.prefab");
        }
        finally
        {
            Object.DestroyImmediate(orbRoot);
        }

        // --- B) Arisu_BurstWave.prefab (高飽和翠綠光束能量衝擊波圓盤 + 立體電漿光牆 + 落地爆發星芒) ---
        Material waveDiscMat = GetOrCreateMat(FxFolder + "/Arisu_GreenBeamWaveDisc.mat", "STG/AnimeShockwave");
        waveDiscMat.SetColor("_BaseColor", new Color(0.10f, 1.85f, 0.42f, 1f));
        waveDiscMat.SetColor("_CoreColor", new Color(1.75f, 3.1f, 2.0f, 1f));
        waveDiscMat.SetColor("_EdgeOutline", new Color(0.02f, 0.36f, 0.10f, 1f));
        waveDiscMat.SetFloat("_Mode", 0f);
        waveDiscMat.SetFloat("_AnimFps", 18f);
        waveDiscMat.SetFloat("_StreakCount", 28f);
        waveDiscMat.SetFloat("_RingThickness", 0.26f);
        EditorUtility.SetDirty(waveDiscMat);

        Material waveWallMat = GetOrCreateMat(FxFolder + "/Arisu_GreenBeamWaveWall.mat", "STG/AnimeShockwave");
        waveWallMat.SetColor("_BaseColor", new Color(0.08f, 1.72f, 0.38f, 0.92f));
        waveWallMat.SetColor("_CoreColor", new Color(1.55f, 2.95f, 1.85f, 1f));
        waveWallMat.SetColor("_EdgeOutline", new Color(0.02f, 0.38f, 0.12f, 1f));
        waveWallMat.SetFloat("_Mode", 1f);
        waveWallMat.SetFloat("_AnimFps", 18f);
        waveWallMat.SetFloat("_StreakCount", 22f);
        EditorUtility.SetDirty(waveWallMat);

        GameObject waveRoot = new GameObject("Arisu_BurstWave");
        try
        {
            Transform ring = new GameObject("Ring").transform;
            ring.SetParent(waveRoot.transform, false);
            ring.localPosition = new Vector3(0f, 0.42f, 0f);

            Renderer discRen = AddMeshChild(ring, "BeamWaveDisc", polarDisc, waveDiscMat, Vector3.zero, Quaternion.identity, Vector3.one);
            Renderer wallRen = AddMeshChild(ring, "PlasmaCurtain", plasmaWall, waveWallMat, Vector3.zero, Quaternion.identity, new Vector3(1f, 3.2f, 1f));

            // 落地中心瞬間爆發綠色光柱閃光 + 放射狀電漿火星 (物件池 SetActive(true) 自動重播!)
            GameObject impactFlashGo = new GameObject("ImpactFlash");
            impactFlashGo.transform.SetParent(waveRoot.transform, false);
            impactFlashGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            ParticleSystem fps = impactFlashGo.AddComponent<ParticleSystem>();
            fps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var fm = fps.main;
            fm.loop = false;
            fm.duration = 0.45f;
            fm.playOnAwake = true;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.42f);
            fm.startSpeed = 0f;
            fm.startSize = new ParticleSystem.MinMaxCurve(10f, 15f);
            fm.startColor = new Color(0.85f, 1f, 0.90f, 1f);
            fm.maxParticles = 4;
            var fe = fps.emission;
            fe.rateOverTime = 0f;
            fe.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
            var fsh = fps.shape; fsh.enabled = false;
            var fsz = fps.sizeOverLifetime; fsz.enabled = true;
            fsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1.55f));
            var fcol = fps.colorOverLifetime; fcol.enabled = true;
            fcol.color = FadeOutGradient(Color.white);
            var fpsr = impactFlashGo.GetComponent<ParticleSystemRenderer>();
            fpsr.sharedMaterial = greenRingPartMat;
            fpsr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            fpsr.shadowCastingMode = ShadowCastingMode.Off;

            GameObject sparkGo = new GameObject("ImpactSparks");
            sparkGo.transform.SetParent(waveRoot.transform, false);
            sparkGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            ParticleSystem sps = sparkGo.AddComponent<ParticleSystem>();
            sps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = sps.main;
            sm.loop = false;
            sm.duration = 0.55f;
            sm.playOnAwake = true;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.48f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(22f, 48f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.9f, 1f, 0.92f, 1f), new Color(0.2f, 1f, 0.45f, 1f));
            sm.maxParticles = 32;
            var se = sps.emission;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
            var ssh = sps.shape;
            ssh.enabled = true;
            ssh.shapeType = ParticleSystemShapeType.Circle;
            ssh.radius = 2.0f;
            ssh.rotation = new Vector3(90f, 0f, 0f);
            var ssz = sps.sizeOverLifetime; ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var spsr = sparkGo.GetComponent<ParticleSystemRenderer>();
            spsr.sharedMaterial = greenSparkMat;
            spsr.renderMode = ParticleSystemRenderMode.Stretch;
            spsr.velocityScale = 0.06f;
            spsr.lengthScale = 3.2f;
            spsr.shadowCastingMode = ShadowCastingMode.Off;

            ShockwaveRing wave = waveRoot.AddComponent<ShockwaveRing>();
            SerializedObject settings = new SerializedObject(wave);
            settings.FindProperty("ring").objectReferenceValue = ring;
            SerializedProperty renderers = settings.FindProperty("renderers");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = discRen;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = wallRen;
            settings.FindProperty("colorProperty").stringValue = "_BaseColor";
            settings.FindProperty("fadeStart").floatValue = 0.45f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(waveRoot, CharFolder + "/Arisu_BurstWave.prefab");
        }
        finally
        {
            Object.DestroyImmediate(waveRoot);
        }
    }

    // =========================================================================
    // 2. TOKI 四大專屬技能特效全面優化：
    //    (1) Toki_ArmorTransformFx (外骨骼降臨光柱 + 科技展開環 + 能量光束)
    //    (2) Toki_CannonChargeOrb (高能蓄力球 + 雙交叉聚能環 + 內吸光絲)
    //    (3) Toki_ReleasedArmorShell (卸甲外骨骼冷卻蒸氣 + 數位消散粒子)
    //    (4) Toki_CannonBeam (補上砲口紫藍尖刺爆炎皇冠，與蓄力球風格統一)
    // =========================================================================
    public static void UpgradeTokiFourEffects()
    {
        EnsureFolder(FxFolder);
        Texture2D sparkTex = LoadSparkNeedleTex();
        Texture2D ringTex = GetOrCreateEnergyRingTex();
        Texture2D cloudTex = GetOrCreateCloudPuffTex();
        Mesh thinRing = GetOrCreateThinRingMesh();
        Mesh unitCyl = GetOrCreateUnitBeamCylinderMesh();

        // --- (1) Toki_ArmorTransformFx.prefab ---
        string transformPath = CharFolder + "/Toki_ArmorTransformFx.prefab";
        Material tokiBeamDropMat = GetOrCreateMat(FxFolder + "/Toki_TransformBeamCore.mat", "STG/AnimeBeamCore");
        tokiBeamDropMat.SetColor("_CoreColor", new Color(3.2f, 3.6f, 4.2f, 1f));
        tokiBeamDropMat.SetColor("_MidColor", new Color(0.45f, 1.35f, 3.6f, 1f));
        tokiBeamDropMat.SetColor("_OuterColor", new Color(0.85f, 0.35f, 3.2f, 1f));
        tokiBeamDropMat.SetFloat("_CoreSize", 0.44f);
        tokiBeamDropMat.SetFloat("_CoreSoftness", 0.035f);
        tokiBeamDropMat.SetFloat("_MidPos", 0.36f);
        tokiBeamDropMat.SetFloat("_CutoutThreshold", 0.22f);
        tokiBeamDropMat.SetFloat("_AnimFps", 18f);
        tokiBeamDropMat.SetFloat("_AxisMode", 0f);
        tokiBeamDropMat.SetFloat("_Alpha", 0.92f);
        EditorUtility.SetDirty(tokiBeamDropMat);

        Material tokiRingPartMat = MakeParticleMat(FxFolder + "/Toki_DeployRing.mat", ringTex, new Color(0.45f, 1.05f, 2.6f, 1f), false, 26);
        Material tokiSparkMat = MakeParticleMat(FxFolder + "/Toki_DeploySparks.mat", sparkTex, new Color(0.58f, 1.25f, 2.8f, 1f), false, 27);

        GameObject tfRoot = PrefabUtility.LoadPrefabContents(transformPath);
        try
        {
            // 調粗 FxBeamDrop 光柱並保留原有組件結構
            FxBeamDrop drop = tfRoot.GetComponent<FxBeamDrop>();
            if (drop != null)
            {
                SerializedObject so = new SerializedObject(drop);
                so.FindProperty("width").floatValue = 6.2f;
                so.FindProperty("height").floatValue = 85f;
                so.FindProperty("holdTime").floatValue = 0.28f;
                so.FindProperty("fadeTime").floatValue = 0.26f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 清理舊升級子物件避免重複
            DestroyChildIfExists(tfRoot.transform, "Toki_DeployRings");
            DestroyChildIfExists(tfRoot.transform, "Toki_DeploySparks");
            DestroyChildIfExists(tfRoot.transform, "Toki_EnergyPillar");

            // 加上高密度科幻展開地面光環 (3 道連環擴散靛藍/冰青光環)
            GameObject ringGo = new GameObject("Toki_DeployRings");
            ringGo.transform.SetParent(tfRoot.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            ParticleSystem rps = ringGo.AddComponent<ParticleSystem>();
            rps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rm = rps.main;
            rm.loop = false;
            rm.duration = 0.9f;
            rm.playOnAwake = true;
            rm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.65f);
            rm.startSpeed = 0f;
            rm.startSize = new ParticleSystem.MinMaxCurve(14f, 22f);
            rm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.85f, 1f, 1f), new Color(0.62f, 0.42f, 1f, 1f));
            rm.maxParticles = 8;
            var re = rps.emission;
            re.rateOverTime = 0f;
            re.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.08f, 2),
                new ParticleSystem.Burst(0.22f, 2),
                new ParticleSystem.Burst(0.38f, 2),
            });
            var rsh = rps.shape; rsh.enabled = false;
            var rsz = rps.sizeOverLifetime; rsz.enabled = true;
            rsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1.35f));
            var rcol = rps.colorOverLifetime; rcol.enabled = true;
            rcol.color = FadeOutGradient(Color.white);
            var rpsr = ringGo.GetComponent<ParticleSystemRenderer>();
            rpsr.sharedMaterial = tokiRingPartMat;
            rpsr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            rpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 上升電漿能量光絲柱 (圍繞 Toki 向上沖天而起!)
            GameObject spGo = new GameObject("Toki_DeploySparks");
            spGo.transform.SetParent(tfRoot.transform, false);
            spGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            ParticleSystem sps = spGo.AddComponent<ParticleSystem>();
            sps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = sps.main;
            sm.loop = false;
            sm.duration = 0.85f;
            sm.playOnAwake = true;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(18f, 36f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.35f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.82f, 0.96f, 1f, 1f), new Color(0.58f, 0.45f, 1f, 1f));
            sm.maxParticles = 48;
            var se = sps.emission;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0.05f, 22), new ParticleSystem.Burst(0.22f, 18) });
            var ssh = sps.shape;
            ssh.enabled = true;
            ssh.shapeType = ParticleSystemShapeType.Circle;
            ssh.radius = 5.2f;
            ssh.rotation = new Vector3(-90f, 0f, 0f);
            var svel = sps.velocityOverLifetime;
            svel.enabled = true;
            svel.orbitalY = new ParticleSystem.MinMaxCurve(2.2f);
            var ssz = sps.sizeOverLifetime; ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var spsr = spGo.GetComponent<ParticleSystemRenderer>();
            spsr.sharedMaterial = tokiSparkMat;
            spsr.renderMode = ParticleSystemRenderMode.Stretch;
            spsr.velocityScale = 0.08f;
            spsr.lengthScale = 3.5f;
            spsr.shadowCastingMode = ShadowCastingMode.Off;

            PrefabUtility.SaveAsPrefabAsset(tfRoot, transformPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(tfRoot);
        }

        // --- (2) Toki_CannonChargeOrb.prefab (皇室深紫藍蓄力核 + 清晰雙交叉聚能環 + 高密內吸能量絲，絕不過曝死白!) ---
        string chargeOrbPath = CharFolder + "/Toki_CannonChargeOrb.prefab";
        Material chargeCoreMat = GetOrCreateMat(FxFolder + "/Toki_ChargeCore.mat", "STG/AnimeOrbFlare");
        chargeCoreMat.SetFloat("_ShapeMode", 0f);
        chargeCoreMat.SetColor("_CoreColor", new Color(2.1f, 2.0f, 3.0f, 1f));
        chargeCoreMat.SetColor("_RimColor", new Color(0.75f, 0.25f, 2.65f, 1f));
        chargeCoreMat.SetColor("_AccentColor", new Color(0.18f, 0.85f, 2.4f, 1f));
        chargeCoreMat.SetFloat("_CoreRadius", 0.34f);
        chargeCoreMat.SetFloat("_EdgeFade", 0.04f);
        chargeCoreMat.SetFloat("_NoiseScale", 7f);
        chargeCoreMat.SetFloat("_NoiseSpeed", 8f);
        chargeCoreMat.SetFloat("_NoiseStrength", 0.32f);
        chargeCoreMat.SetFloat("_AnimFps", 18f);
        chargeCoreMat.SetFloat("_Alpha", 0.96f);
        chargeCoreMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        chargeCoreMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        chargeCoreMat.SetFloat("_Cull", (float)CullMode.Off);
        chargeCoreMat.SetFloat("_ZWrite", 0f);
        chargeCoreMat.renderQueue = (int)RenderQueue.Transparent + 26;
        EditorUtility.SetDirty(chargeCoreMat);

        Material chargeRingMat = GetOrCreateMat(FxFolder + "/Toki_ChargeRing.mat", "STG/AnimeOrbFlare");
        chargeRingMat.SetFloat("_ShapeMode", 1f);
        chargeRingMat.SetColor("_CoreColor", new Color(1.9f, 1.85f, 2.9f, 1f));
        chargeRingMat.SetColor("_RimColor", new Color(0.72f, 0.24f, 2.6f, 1f));
        chargeRingMat.SetColor("_AccentColor", new Color(0.22f, 1.15f, 2.6f, 1f));
        chargeRingMat.SetFloat("_CoreRadius", 0.80f);
        chargeRingMat.SetFloat("_RingWidth", 0.095f);
        chargeRingMat.SetFloat("_EdgeFade", 0.025f);
        chargeRingMat.SetFloat("_NoiseScale", 9f);
        chargeRingMat.SetFloat("_NoiseSpeed", 10f);
        chargeRingMat.SetFloat("_NoiseStrength", 0.22f);
        chargeRingMat.SetFloat("_RayCount", 8f);
        chargeRingMat.SetFloat("_RayStrength", 0.85f);
        chargeRingMat.SetFloat("_AnimFps", 18f);
        chargeRingMat.SetFloat("_Alpha", 0.95f);
        chargeRingMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        chargeRingMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        chargeRingMat.SetFloat("_Cull", (float)CullMode.Off);
        chargeRingMat.SetFloat("_ZWrite", 0f);
        chargeRingMat.renderQueue = (int)RenderQueue.Transparent + 27;
        EditorUtility.SetDirty(chargeRingMat);

        GameObject orbPf = PrefabUtility.LoadPrefabContents(chargeOrbPath);
        try
        {
            Transform ballTr = orbPf.transform.Find("Ball");
            if (ballTr != null && ballTr.TryGetComponent(out Renderer br))
            {
                br.sharedMaterial = chargeCoreMat;
                ballTr.localScale = Vector3.one * 0.85f;
            }
            DestroyChildIfExists(orbPf.transform, "ChargeRingA");
            DestroyChildIfExists(orbPf.transform, "ChargeRingB");
            AddMeshChild(orbPf.transform, "ChargeRingA", thinRing, chargeRingMat, Vector3.zero, Quaternion.Euler(26f, 0f, 18f), Vector3.one * 1.62f);
            AddMeshChild(orbPf.transform, "ChargeRingB", thinRing, chargeRingMat, Vector3.zero, Quaternion.Euler(-30f, 52f, -22f), Vector3.one * 1.42f);

            // 強化內吸能量絲密度與拉伸感
            Transform inwardTr = orbPf.transform.Find("InwardSparks");
            if (inwardTr != null && inwardTr.TryGetComponent(out ParticleSystem ips))
            {
                var em = ips.emission;
                em.rateOverTime = 55f;
                var psr = inwardTr.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = tokiSparkMat;
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.velocityScale = 0.10f;
                psr.lengthScale = 3.2f;
            }
            PrefabUtility.SaveAsPrefabAsset(orbPf, chargeOrbPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(orbPf);
        }

        // --- (3) Toki_ReleasedArmorShell.prefab (保留原模型與 ReleasedArmorShell 腳本，加上卸甲冷卻蒸氣 + 數位消散粒子!) ---
        string shellPath = CharFolder + "/Toki_ReleasedArmorShell.prefab";
        Material steamMat = MakeParticleMat(FxFolder + "/Toki_PurgeSteam.mat", cloudTex, new Color(0.84f, 0.94f, 1.0f, 0.72f), false, 24);
        GameObject shellPf = PrefabUtility.LoadPrefabContents(shellPath);
        try
        {
            DestroyChildIfExists(shellPf.transform, "PurgeSteam");
            DestroyChildIfExists(shellPf.transform, "DissolveMotes");

            // 卸甲瞬間高壓白色冰藍冷卻蒸氣噴洩
            GameObject stGo = new GameObject("PurgeSteam");
            stGo.transform.SetParent(shellPf.transform, false);
            stGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            ParticleSystem stPs = stGo.AddComponent<ParticleSystem>();
            stPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var stm = stPs.main;
            stm.loop = false;
            stm.duration = 0.8f;
            stm.playOnAwake = true;
            stm.simulationSpace = ParticleSystemSimulationSpace.World;
            stm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            stm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            stm.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            stm.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.65f);
            stm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            stm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.97f, 1f, 0.68f), new Color(0.55f, 0.82f, 1f, 0.50f));
            stm.gravityModifier = -0.08f;
            stm.maxParticles = 24;
            var ste = stPs.emission;
            ste.rateOverTime = 0f;
            ste.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            var stsh = stPs.shape;
            stsh.enabled = true;
            stsh.shapeType = ParticleSystemShapeType.Sphere;
            stsh.radius = 0.45f;
            var stsz = stPs.sizeOverLifetime; stsz.enabled = true;
            stsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.45f));
            var stcol = stPs.colorOverLifetime; stcol.enabled = true;
            stcol.color = FadeOutGradient(Color.white);
            var stpsr = stGo.GetComponent<ParticleSystemRenderer>();
            stpsr.sharedMaterial = steamMat;
            stpsr.renderMode = ParticleSystemRenderMode.Billboard;
            stpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 外骨骼淡出階段 (0.45s 起) 向上消散的靛藍數位能量微粒
            GameObject dmGo = new GameObject("DissolveMotes");
            dmGo.transform.SetParent(shellPf.transform, false);
            dmGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            ParticleSystem dmPs = dmGo.AddComponent<ParticleSystem>();
            dmPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var dmm = dmPs.main;
            dmm.loop = false;
            dmm.duration = 1.25f;
            dmm.playOnAwake = true;
            dmm.simulationSpace = ParticleSystemSimulationSpace.World;
            dmm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            dmm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.80f);
            dmm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            dmm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            dmm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.92f, 1f, 1f), new Color(0.55f, 0.42f, 1f, 1f));
            dmm.gravityModifier = -0.18f;
            dmm.maxParticles = 40;
            var dme = dmPs.emission;
            dme.rateOverTime = 28f;
            var dmsh = dmPs.shape;
            dmsh.enabled = true;
            dmsh.shapeType = ParticleSystemShapeType.Box;
            dmsh.scale = new Vector3(0.85f, 0.95f, 0.85f);
            var dmsz = dmPs.sizeOverLifetime; dmsz.enabled = true;
            dmsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var dmpsr = dmGo.GetComponent<ParticleSystemRenderer>();
            dmpsr.sharedMaterial = tokiSparkMat;
            dmpsr.renderMode = ParticleSystemRenderMode.Stretch;
            dmpsr.velocityScale = 0.08f;
            dmpsr.lengthScale = 2.4f;
            dmpsr.shadowCastingMode = ShadowCastingMode.Off;

            PrefabUtility.SaveAsPrefabAsset(shellPf, shellPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(shellPf);
        }

        // --- (4) Toki_CannonBeam.prefab (於砲口光球加上皇室紫藍星芒衝擊環，強化大招張力!) ---
        string cannonBeamPath = CharFolder + "/Toki_CannonBeam.prefab";
        GameObject cbPf = PrefabUtility.LoadPrefabContents(cannonBeamPath);
        try
        {
            Transform muzzleBall = cbPf.transform.Find("MuzzleBall");
            if (muzzleBall != null)
            {
                DestroyChildIfExists(muzzleBall, "MuzzleShockRing");
                AddMeshChild(muzzleBall, "MuzzleShockRing", thinRing, chargeRingMat, new Vector3(0f, 0f, 0.2f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 1.45f);
            }
            PrefabUtility.SaveAsPrefabAsset(cbPf, cannonBeamPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(cbPf);
        }
    }

    // =========================================================================
    // 3. WAKAMO 玩家與 Boss 專屬技能特效：
    //    - Wakamo_MarkSmoke (參考影片 2：緋紅櫻花花瓣圍繞標記敵人旋轉飛舞)
    //    - Wakamo_Detonation (參考影片 3：黑紅筆觸爆裂＋緋紅櫻花散開於目標)
    //    - Wakamo_FootLightning (參考影片 1 5s：召喚符文腳下炸出濃黑筆觸與緋紅閃電)
    //    - Wakamo_RuneSmoke (符文生成高質感賽璐珞暗紅煙團＋召喚法陣＋櫻花火星)
    //    - HoverRune_Buff & HoverRune_Debuff (升級 STG/AnimeRune 賽璐珞靈光符文上色)
    // =========================================================================
    public static void UpgradeWakamoPlayerAndBossEffects()
    {
        EnsureFolder(FxFolder);
        Texture2D petalTex = GetOrCreateSakuraPetalTex();
        Texture2D inkSlashTex = GetOrCreateInkSlashTex();
        Texture2D boltTex = GetOrCreateLightningForkTex();
        Texture2D cloudTex = GetOrCreateCloudPuffTex();
        Texture2D ringTex = GetOrCreateEnergyRingTex();
        Texture2D sparkTex = LoadSparkNeedleTex();

        Material petalMat = MakeParticleMat(FxFolder + "/Wakamo_SakuraPetal.mat", petalTex, Color.white, false, 26);
        Material inkSlashMat = MakeParticleMat(FxFolder + "/Wakamo_InkSlash.mat", inkSlashTex, Color.white, false, 25);
        Material crimsonSlashMat = MakeParticleMat(FxFolder + "/Wakamo_CrimsonSlash.mat", inkSlashTex, new Color(2.4f, 0.16f, 0.34f, 1f), false, 27);
        Material inkBoltMat = MakeParticleMat(FxFolder + "/Wakamo_InkBolt.mat", boltTex, new Color(0.04f, 0.01f, 0.02f, 0.98f), false, 26);
        Material crimsonBoltMat = MakeParticleMat(FxFolder + "/Wakamo_CrimsonBolt.mat", boltTex, new Color(2.8f, 0.18f, 0.40f, 1f), false, 28);
        Material darkMistMat = MakeParticleMat(FxFolder + "/Wakamo_InkCloud.mat", cloudTex, Color.white, false, 24);
        Material crimsonRingMat = MakeParticleMat(FxFolder + "/Wakamo_CrimsonRing.mat", ringTex, new Color(2.2f, 0.14f, 0.32f, 1f), false, 26);
        Material crimsonSparkMat = MakeParticleMat(FxFolder + "/Wakamo_CrimsonSpark.mat", sparkTex, new Color(2.6f, 0.25f, 0.42f, 1f), false, 28);

        // --- A) Wakamo_MarkSmoke.prefab (櫻花花瓣圍繞被標記敵人旋舞!) ---
        GameObject markRoot = new GameObject("Wakamo_MarkSmoke");
        try
        {
            // 主層：亮緋紅與櫻花粉花瓣 (Alpha 混合，3D 翻轉飄舞、繞著敵人旋轉上升)
            ParticleSystem petals = markRoot.AddComponent<ParticleSystem>();
            petals.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pm = petals.main;
            pm.loop = true;
            pm.duration = 1.5f;
            pm.playOnAwake = true;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            pm.startRotation3D = true;
            pm.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pm.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pm.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.98f, 0.08f, 0.26f, 0.98f), new Color(1.0f, 0.36f, 0.52f, 0.95f));
            pm.simulationSpace = ParticleSystemSimulationSpace.Local;
            pm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            pm.maxParticles = 72;
            var pe = petals.emission;
            pe.rateOverTime = 28f;
            var psh = petals.shape;
            psh.enabled = true;
            psh.shapeType = ParticleSystemShapeType.Circle;
            psh.radius = 2.25f;
            psh.radiusThickness = 0.35f;
            psh.rotation = new Vector3(90f, 0f, 0f);
            var pvel = petals.velocityOverLifetime;
            pvel.enabled = true;
            pvel.space = ParticleSystemSimulationSpace.Local;
            pvel.orbitalY = new ParticleSystem.MinMaxCurve(2.8f);
            pvel.y = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            pvel.radial = new ParticleSystem.MinMaxCurve(-0.15f, 0.25f);
            var prot = petals.rotationOverLifetime;
            prot.enabled = true;
            prot.separateAxes = true;
            prot.x = new ParticleSystem.MinMaxCurve(-3.5f, 3.5f);
            prot.y = new ParticleSystem.MinMaxCurve(-4.0f, 4.0f);
            prot.z = new ParticleSystem.MinMaxCurve(-3.0f, 3.0f);
            var pcol = petals.colorOverLifetime;
            pcol.enabled = true;
            pcol.color = FadeInOutGradient(Color.white);
            var ppsr = markRoot.GetComponent<ParticleSystemRenderer>();
            ppsr.sharedMaterial = petalMat;
            ppsr.renderMode = ParticleSystemRenderMode.Billboard;
            ppsr.shadowCastingMode = ShadowCastingMode.Off;

            // 副層：深酒紅／墨紅花瓣 (在亮色地板與背景上提供高對比層次!)
            GameObject darkGo = new GameObject("DarkSakuraPetals");
            darkGo.transform.SetParent(markRoot.transform, false);
            ParticleSystem dp = darkGo.AddComponent<ParticleSystem>();
            dp.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var dm = dp.main;
            dm.loop = true;
            dm.duration = 1.5f;
            dm.playOnAwake = true;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            dm.startSpeed = 0.2f;
            dm.startSize = new ParticleSystem.MinMaxCurve(0.48f, 0.88f);
            dm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            dm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.02f, 0.14f, 0.95f), new Color(0.82f, 0.05f, 0.20f, 0.95f));
            dm.simulationSpace = ParticleSystemSimulationSpace.Local;
            dm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            dm.maxParticles = 32;
            var de = dp.emission;
            de.rateOverTime = 12f;
            var dsh = dp.shape;
            dsh.enabled = true;
            dsh.shapeType = ParticleSystemShapeType.Circle;
            dsh.radius = 2.45f;
            dsh.radiusThickness = 0.30f;
            dsh.rotation = new Vector3(90f, 0f, 0f);
            var dvel = dp.velocityOverLifetime;
            dvel.enabled = true;
            dvel.space = ParticleSystemSimulationSpace.Local;
            dvel.orbitalY = new ParticleSystem.MinMaxCurve(3.2f);
            dvel.y = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
            var drot = dp.rotationOverLifetime;
            drot.enabled = true;
            drot.z = new ParticleSystem.MinMaxCurve(-4.2f, 4.2f);
            var dcol = dp.colorOverLifetime;
            dcol.enabled = true;
            dcol.color = FadeInOutGradient(Color.white);
            var dpsr = darkGo.GetComponent<ParticleSystemRenderer>();
            dpsr.sharedMaterial = petalMat;
            dpsr.renderMode = ParticleSystemRenderMode.Billboard;
            dpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 微細緋紅靈光星點：強化俯視鏡頭下的標記辨識度
            GameObject emGo = new GameObject("MarkEmbers");
            emGo.transform.SetParent(markRoot.transform, false);
            ParticleSystem ep = emGo.AddComponent<ParticleSystem>();
            ep.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var emm = ep.main;
            emm.loop = true;
            emm.playOnAwake = true;
            emm.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
            emm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.0f);
            emm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            emm.startColor = new Color(1f, 0.28f, 0.45f, 1f);
            emm.simulationSpace = ParticleSystemSimulationSpace.Local;
            emm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            emm.maxParticles = 24;
            var eme = ep.emission; eme.rateOverTime = 12f;
            var emsh = ep.shape;
            emsh.enabled = true;
            emsh.shapeType = ParticleSystemShapeType.Circle;
            emsh.radius = 1.35f;
            emsh.rotation = new Vector3(90f, 0f, 0f);
            var emv = ep.velocityOverLifetime;
            emv.enabled = true;
            emv.space = ParticleSystemSimulationSpace.Local;
            emv.orbitalY = new ParticleSystem.MinMaxCurve(3.4f);
            emv.y = new ParticleSystem.MinMaxCurve(0.9f);
            var emsz = ep.sizeOverLifetime; emsz.enabled = true;
            emsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var empsr = emGo.GetComponent<ParticleSystemRenderer>();
            empsr.sharedMaterial = petalMat;
            empsr.renderMode = ParticleSystemRenderMode.Billboard;
            empsr.shadowCastingMode = ShadowCastingMode.Off;

            PrefabUtility.SaveAsPrefabAsset(markRoot, WakamoFxBuilder.SmokePath);
        }
        finally
        {
            Object.DestroyImmediate(markRoot);
        }

        // --- B) Wakamo_Detonation.prefab (參考影片 3：黑紅筆觸從目標身上四散炸開 + 櫻花暴風!) ---
        GameObject detRoot = new GameObject("Wakamo_Detonation");
        try
        {
            // 1. 濃黑墨筆爆裂弧 (Pitch-black calligraphic ink ribbons bursting outward!)
            ParticleSystem inkPs = detRoot.AddComponent<ParticleSystem>();
            inkPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var im = inkPs.main;
            im.loop = false;
            im.duration = 0.9f;
            im.playOnAwake = true;
            im.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.68f);
            im.startSpeed = new ParticleSystem.MinMaxCurve(9.5f, 20.0f);
            im.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
            im.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            im.startColor = new ParticleSystem.MinMaxGradient(new Color(0.03f, 0.01f, 0.02f, 0.98f), new Color(0.18f, 0.01f, 0.05f, 0.95f));
            im.scalingMode = ParticleSystemScalingMode.Hierarchy;
            im.maxParticles = 48;
            var ie = inkPs.emission;
            ie.rateOverTime = 0f;
            ie.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var ish = inkPs.shape;
            ish.enabled = true;
            ish.shapeType = ParticleSystemShapeType.Sphere;
            ish.radius = 1.6f;
            var idrag = inkPs.limitVelocityOverLifetime;
            idrag.enabled = true;
            idrag.dampen = 0.25f;
            idrag.limit = 1.5f;
            var isz = inkPs.sizeOverLifetime; isz.enabled = true;
            isz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.45f));
            var icol = inkPs.colorOverLifetime; icol.enabled = true;
            icol.color = FadeOutGradient(Color.white);
            var ipsr = detRoot.GetComponent<ParticleSystemRenderer>();
            ipsr.sharedMaterial = inkSlashMat;
            ipsr.renderMode = ParticleSystemRenderMode.Stretch;
            ipsr.velocityScale = 0.04f;
            ipsr.lengthScale = 1.65f;
            ipsr.shadowCastingMode = ShadowCastingMode.Off;

            // 2. 熾烈緋紅筆觸能量爆散 (交錯於濃黑墨弧之間!)
            GameObject crGo = new GameObject("CrimsonSlashes");
            crGo.transform.SetParent(detRoot.transform, false);
            ParticleSystem crPs = crGo.AddComponent<ParticleSystem>();
            crPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var cm = crPs.main;
            cm.loop = false;
            cm.duration = 0.85f;
            cm.playOnAwake = true;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
            cm.startSpeed = new ParticleSystem.MinMaxCurve(11.0f, 23.0f);
            cm.startSize = new ParticleSystem.MinMaxCurve(1.9f, 3.6f);
            cm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.10f, 0.28f, 1f), new Color(1.0f, 0.42f, 0.56f, 1f));
            cm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            cm.maxParticles = 40;
            var ce = crPs.emission; ce.rateOverTime = 0f;
            ce.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });
            var csh = crPs.shape; csh.enabled = true; csh.shapeType = ParticleSystemShapeType.Sphere; csh.radius = 1.4f;
            var csz = crPs.sizeOverLifetime; csz.enabled = true;
            csz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.9f, 1f, 0.15f));
            var ccol = crPs.colorOverLifetime; ccol.enabled = true; ccol.color = FadeOutGradient(Color.white);
            var cpsr = crGo.GetComponent<ParticleSystemRenderer>();
            cpsr.sharedMaterial = crimsonSlashMat;
            cpsr.renderMode = ParticleSystemRenderMode.Stretch;
            cpsr.velocityScale = 0.05f;
            cpsr.lengthScale = 1.85f;
            cpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 3. 四散狂舞的緋紅櫻花花瓣爆風
            GameObject pbGo = new GameObject("PetalStorm");
            pbGo.transform.SetParent(detRoot.transform, false);
            ParticleSystem pbPs = pbGo.AddComponent<ParticleSystem>();
            pbPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pbm = pbPs.main;
            pbm.loop = false;
            pbm.duration = 1.4f;
            pbm.playOnAwake = true;
            pbm.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
            pbm.startSpeed = new ParticleSystem.MinMaxCurve(8.0f, 18.0f);
            pbm.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.30f);
            pbm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pbm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.08f, 0.26f, 1f), new Color(0.28f, 0.01f, 0.07f, 1f));
            pbm.gravityModifier = 0.32f;
            pbm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            pbm.maxParticles = 56;
            var pbe = pbPs.emission; pbe.rateOverTime = 0f;
            pbe.SetBursts(new[] { new ParticleSystem.Burst(0f, 42) });
            var pbsh = pbPs.shape; pbsh.enabled = true; pbsh.shapeType = ParticleSystemShapeType.Sphere; pbsh.radius = 1.5f;
            var pbdrag = pbPs.limitVelocityOverLifetime; pbdrag.enabled = true; pbdrag.dampen = 0.16f; pbdrag.limit = 2.2f;
            var pbrot = pbPs.rotationOverLifetime; pbrot.enabled = true; pbrot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var pbcol = pbPs.colorOverLifetime; pbcol.enabled = true; pbcol.color = FadeOutGradient(Color.white);
            var pbpsr = pbGo.GetComponent<ParticleSystemRenderer>();
            pbpsr.sharedMaterial = petalMat;
            pbpsr.renderMode = ParticleSystemRenderMode.Billboard;
            pbpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 4. 緋紅擴散衝擊光環 (水平 + 正對鏡頭雙層閃光)
            GameObject ringGo = new GameObject("CrimsonShockRing");
            ringGo.transform.SetParent(detRoot.transform, false);
            ParticleSystem rgPs = ringGo.AddComponent<ParticleSystem>();
            rgPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rgm = rgPs.main;
            rgm.loop = false;
            rgm.duration = 0.55f;
            rgm.playOnAwake = true;
            rgm.startLifetime = 0.36f;
            rgm.startSpeed = 0f;
            rgm.startSize = 7.5f;
            rgm.startColor = new Color(1.0f, 0.20f, 0.40f, 1f);
            rgm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            rgm.maxParticles = 4;
            var rge = rgPs.emission; rge.rateOverTime = 0f; rge.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
            var rgsh = rgPs.shape; rgsh.enabled = false;
            var rgsz = rgPs.sizeOverLifetime; rgsz.enabled = true;
            rgsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1.55f));
            var rgcol = rgPs.colorOverLifetime; rgcol.enabled = true; rgcol.color = FadeOutGradient(Color.white);
            var rgpsr = ringGo.GetComponent<ParticleSystemRenderer>();
            rgpsr.sharedMaterial = crimsonRingMat;
            rgpsr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            rgpsr.shadowCastingMode = ShadowCastingMode.Off;

            PrefabUtility.SaveAsPrefabAsset(detRoot, WakamoFxBuilder.DetonationPath);
        }
        finally
        {
            Object.DestroyImmediate(detRoot);
        }

        // --- C) Wakamo_FootLightning.prefab (1:1 還原使用者 4 張截圖：3D 爆發紅白球罩 + 純白四角星芒 + 地面柔白氣壓波 + 非對稱濃黑墨跡潑濺 + 8 道 3D 向上捲騰緋紅/濃黑狐火鞭帶!) ---
        Mesh domeMesh = GetOrCreateHemisphereMesh();
        Mesh quadMesh = GetOrCreateThinRingMesh();
        Texture2D glintTex = GetOrCreateGlintStarTex();

        Material domeMat = GetOrCreateMat(FxFolder + "/Wakamo_BurstDome.mat", "STG/WakamoInkWhip");
        domeMat.SetColor("_MainColor", new Color(1.75f, 0.14f, 0.34f, 1f));
        domeMat.SetColor("_RimColor", new Color(3.2f, 3.0f, 3.1f, 1f));
        domeMat.SetColor("_DarkColor", new Color(0.05f, 0.01f, 0.03f, 1f));
        domeMat.SetFloat("_Mode", 0f);
        domeMat.SetFloat("_Progress", 0.2f);
        domeMat.SetFloat("_Alpha", 0.95f);
        domeMat.SetFloat("_AnimFps", 16f);
        EditorUtility.SetDirty(domeMat);

        Material crimsonWhipMat = GetOrCreateMat(FxFolder + "/Wakamo_CrimsonWhip.mat", "STG/WakamoInkWhip");
        crimsonWhipMat.SetColor("_MainColor", new Color(2.45f, 0.08f, 0.24f, 1f));
        crimsonWhipMat.SetColor("_RimColor", new Color(3.2f, 0.85f, 1.0f, 1f));
        crimsonWhipMat.SetColor("_DarkColor", new Color(0.45f, 0.01f, 0.08f, 1f));
        crimsonWhipMat.SetFloat("_Mode", 1f);
        crimsonWhipMat.SetFloat("_Progress", 0.25f);
        crimsonWhipMat.SetFloat("_Alpha", 0.98f);
        crimsonWhipMat.SetFloat("_AnimFps", 16f);
        EditorUtility.SetDirty(crimsonWhipMat);

        Material blackWhipMat = GetOrCreateMat(FxFolder + "/Wakamo_BlackWhip.mat", "STG/WakamoInkWhip");
        blackWhipMat.SetColor("_MainColor", new Color(0.05f, 0.01f, 0.025f, 1f));
        blackWhipMat.SetColor("_RimColor", new Color(0.75f, 0.04f, 0.14f, 1f));
        blackWhipMat.SetColor("_DarkColor", new Color(0.02f, 0.004f, 0.01f, 1f));
        blackWhipMat.SetFloat("_Mode", 1f);
        blackWhipMat.SetFloat("_Progress", 0.25f);
        blackWhipMat.SetFloat("_Alpha", 0.98f);
        blackWhipMat.SetFloat("_AnimFps", 16f);
        EditorUtility.SetDirty(blackWhipMat);

        Material inkPoolMat = GetOrCreateMat(FxFolder + "/Wakamo_GroundInkPool.mat", "STG/WakamoInkWhip");
        inkPoolMat.SetColor("_MainColor", new Color(1.55f, 0.06f, 0.18f, 1f));
        inkPoolMat.SetColor("_RimColor", new Color(2.2f, 0.20f, 0.35f, 1f));
        inkPoolMat.SetColor("_DarkColor", new Color(0.025f, 0.005f, 0.015f, 1f));
        inkPoolMat.SetFloat("_Mode", 2f);
        inkPoolMat.SetFloat("_Progress", 0.15f);
        inkPoolMat.SetFloat("_Alpha", 0.98f);
        inkPoolMat.SetFloat("_AnimFps", 16f);
        EditorUtility.SetDirty(inkPoolMat);

        Material windWaveMat = GetOrCreateMat(FxFolder + "/Wakamo_GroundWindWave.mat", "STG/WakamoInkWhip");
        windWaveMat.SetColor("_MainColor", new Color(1.0f, 0.95f, 0.96f, 1f));
        windWaveMat.SetColor("_RimColor", new Color(1.25f, 1.20f, 1.22f, 1f));
        windWaveMat.SetColor("_DarkColor", new Color(0.8f, 0.78f, 0.8f, 1f));
        windWaveMat.SetFloat("_Mode", 3f);
        windWaveMat.SetFloat("_Progress", 0.2f);
        windWaveMat.SetFloat("_Alpha", 0.85f);
        EditorUtility.SetDirty(windWaveMat);

        Material glintStarMat = MakeParticleMat(FxFolder + "/Wakamo_GlintStar.mat", glintTex, new Color(2.8f, 2.75f, 2.85f, 1f), false, 29);

        GameObject footRoot = new GameObject("Wakamo_FootLightning");
        try
        {
            // 1. 3D 爆發玻璃衝擊半圓球罩 (圖 1)
            Renderer domeRen = AddMeshChild(footRoot.transform, "BurstDome", domeMesh, domeMat, new Vector3(0f, 0.15f, 0f), Quaternion.identity, Vector3.one * 7.5f);

            // 2. 中心純白銳利四角星芒閃光 (圖 1)
            Renderer starRen = AddMeshChild(footRoot.transform, "CenterStar", quadMesh, glintStarMat, new Vector3(0f, 3.2f, 0f), Quaternion.Euler(65f, 0f, 12f), Vector3.one * 5.0f);

            // 3. 地面柔白氣壓衝擊波 (圖 2 & 圖 3)
            Renderer windRen = AddMeshChild(footRoot.transform, "WindWave", quadMesh, windWaveMat, new Vector3(0f, 0.16f, 0f), Quaternion.identity, new Vector3(13f, 1f, 13f));

            // 4. 地面非對稱濃黑水墨潑濺環 (圖 1~3，有機手繪墨跡、絕不旋轉!)
            Renderer inkRen = AddMeshChild(footRoot.transform, "InkSplash", quadMesh, inkPoolMat, new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(11.5f, 1f, 11.5f));

            // 5. 8 道 3D 向外向上張狂捲曲的緋紅／濃黑狐火鞭帶 (圖 1~4!)
            GameObject whipsRoot = new GameObject("WhipsRoot");
            whipsRoot.transform.SetParent(footRoot.transform, false);
            whipsRoot.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            List<Renderer> whipRenderers = new List<Renderer>();
            // 5 條亮緋紅高高翻騰的狐火鞭 + 3 條濃黑貼地／斜捲水墨鞭 (覆蓋若藻全身到頭頂上方，還原圖 1~3 張力!)
            float[] whipAngles = { 18f, 76f, 140f, 208f, 292f, 44f, 168f, 248f };
            float[] whipReach = { 7.8f, 6.8f, 8.5f, 7.2f, 8.0f, 7.4f, 6.9f, 7.6f };
            float[] whipHeight = { 9.2f, 11.2f, 8.2f, 10.4f, 8.8f, 5.4f, 6.4f, 4.8f };
            float[] whipWidth = { 1.55f, 1.35f, 1.65f, 1.45f, 1.50f, 1.20f, 1.10f, 1.25f };
            for (int i = 0; i < whipAngles.Length; i++)
            {
                bool isBlack = i >= 5;
                Mesh wMesh = GetOrCreate3DWhipMesh(i, whipAngles[i], whipReach[i], whipHeight[i], whipWidth[i], isBlack ? -1f : 1f);
                Renderer wr = AddMeshChild(whipsRoot.transform, (isBlack ? "InkWhip_" : "CrimsonWhip_") + i, wMesh, isBlack ? blackWhipMat : crimsonWhipMat, Vector3.zero, Quaternion.identity, Vector3.one);
                whipRenderers.Add(wr);
            }

            // 6. 圖 4 持續環繞若藻周圍向上捲動的柔美緋紅狐火氣焰與零星櫻花 (30 秒機制期間常駐，優雅不廉價!)
            GameObject auraGo = new GameObject("LingeringFoxfire");
            auraGo.transform.SetParent(footRoot.transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            ParticleSystem auraPs = auraGo.AddComponent<ParticleSystem>();
            auraPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var am = auraPs.main;
            am.loop = true;
            am.playOnAwake = true;
            am.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            am.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.8f);
            am.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            am.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            am.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.06f, 0.22f, 0.88f), new Color(0.18f, 0.01f, 0.05f, 0.85f));
            am.scalingMode = ParticleSystemScalingMode.Hierarchy;
            am.maxParticles = 28;
            var ae = auraPs.emission; ae.rateOverTime = 14f;
            var ash = auraPs.shape; ash.enabled = true; ash.shapeType = ParticleSystemShapeType.Circle; ash.radius = 2.6f; ash.rotation = new Vector3(-80f, 0f, 0f);
            var avel = auraPs.velocityOverLifetime; avel.enabled = true; avel.orbitalY = new ParticleSystem.MinMaxCurve(1.4f); avel.y = new ParticleSystem.MinMaxCurve(3.5f, 6.2f);
            var acol = auraPs.colorOverLifetime; acol.enabled = true; acol.color = FadeInOutGradient(Color.white);
            var asz = auraPs.sizeOverLifetime; asz.enabled = true; asz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.25f));
            var apsr = auraGo.GetComponent<ParticleSystemRenderer>();
            apsr.sharedMaterial = inkSlashMat;
            apsr.renderMode = ParticleSystemRenderMode.Stretch;
            apsr.velocityScale = 0.05f;
            apsr.lengthScale = 1.9f;
            apsr.shadowCastingMode = ShadowCastingMode.Off;

            GameObject petGo = new GameObject("SummonPetals");
            petGo.transform.SetParent(footRoot.transform, false);
            petGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            ParticleSystem petPs = petGo.AddComponent<ParticleSystem>();
            petPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var spm = petPs.main;
            spm.loop = true;
            spm.playOnAwake = true;
            spm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            spm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f);
            spm.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
            spm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            spm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.12f, 0.30f, 0.96f), new Color(0.35f, 0.01f, 0.08f, 0.92f));
            spm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            spm.maxParticles = 32;
            var spe = petPs.emission; spe.rateOverTime = 14f;
            var spsh = petPs.shape; spsh.enabled = true; spsh.shapeType = ParticleSystemShapeType.Circle; spsh.radius = 3.2f; spsh.rotation = new Vector3(-75f, 0f, 0f);
            var sprot = petPs.rotationOverLifetime; sprot.enabled = true; sprot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var spcol = petPs.colorOverLifetime; spcol.enabled = true; spcol.color = FadeOutGradient(Color.white);
            var sppsr = petGo.GetComponent<ParticleSystemRenderer>();
            sppsr.sharedMaterial = petalMat;
            sppsr.renderMode = ParticleSystemRenderMode.Billboard;
            sppsr.shadowCastingMode = ShadowCastingMode.Off;

            // 掛載 WakamoSummonBurst 驅動 4 幀 3D 爆發動畫時序!
            WakamoSummonBurst burst = footRoot.AddComponent<WakamoSummonBurst>();
            SerializedObject bso = new SerializedObject(burst);
            bso.FindProperty("burstDome").objectReferenceValue = domeRen.transform;
            bso.FindProperty("domeRenderer").objectReferenceValue = domeRen;
            bso.FindProperty("centerStar").objectReferenceValue = starRen.transform;
            bso.FindProperty("starRenderer").objectReferenceValue = starRen;
            bso.FindProperty("windWave").objectReferenceValue = windRen.transform;
            bso.FindProperty("windRenderer").objectReferenceValue = windRen;
            bso.FindProperty("inkSplash").objectReferenceValue = inkRen.transform;
            bso.FindProperty("inkRenderer").objectReferenceValue = inkRen;
            bso.FindProperty("whipsRoot").objectReferenceValue = whipsRoot.transform;
            SerializedProperty wArr = bso.FindProperty("whipRenderers");
            wArr.arraySize = whipRenderers.Count;
            for (int i = 0; i < whipRenderers.Count; i++) wArr.GetArrayElementAtIndex(i).objectReferenceValue = whipRenderers[i];
            bso.FindProperty("burstDuration").floatValue = 1.45f;
            bso.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(footRoot, WakamoFxBuilder.FootLightningPath);
        }
        finally
        {
            Object.DestroyImmediate(footRoot);
        }

        // --- D) Wakamo_RuneSmoke.prefab (符文召喚高質感賽璐珞黑紅煙雲 + 地面召喚環 + 櫻花火星) ---
        GameObject rsRoot = new GameObject("Wakamo_RuneSmoke");
        try
        {
            // 1. 多尺度賽璐珞暗墨緋紅雲霧 (取代原本單調模糊紅煙)
            ParticleSystem mist = rsRoot.AddComponent<ParticleSystem>();
            mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mm = mist.main;
            mm.loop = false;
            mm.duration = 1.4f;
            mm.playOnAwake = true;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.35f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9.5f);
            mm.startSize = new ParticleSystem.MinMaxCurve(3.2f, 8.5f);
            mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.14f, 0.02f, 0.06f, 0.88f), new Color(0.68f, 0.06f, 0.18f, 0.78f));
            mm.gravityModifier = -0.18f;
            mm.stopAction = ParticleSystemStopAction.Destroy;
            mm.maxParticles = 28;
            var me = mist.emission; me.rateOverTime = 0f; me.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });
            var msh = mist.shape; msh.enabled = true; msh.shapeType = ParticleSystemShapeType.Hemisphere; msh.radius = 2.6f;
            var msz = mist.sizeOverLifetime; msz.enabled = true;
            msz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.35f));
            var mcol = mist.colorOverLifetime; mcol.enabled = true; mcol.color = FadeOutGradient(Color.white);
            var mpsr = rsRoot.GetComponent<ParticleSystemRenderer>();
            mpsr.sharedMaterial = darkMistMat;
            mpsr.renderMode = ParticleSystemRenderMode.Billboard;
            mpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 2. 地面緋紅召喚光環
            GameObject srGo = new GameObject("SummonRing");
            srGo.transform.SetParent(rsRoot.transform, false);
            srGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            ParticleSystem srPs = srGo.AddComponent<ParticleSystem>();
            srPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var srm = srPs.main;
            srm.loop = false;
            srm.duration = 0.7f;
            srm.playOnAwake = true;
            srm.startLifetime = 0.55f;
            srm.startSpeed = 0f;
            srm.startSize = 11.5f;
            srm.startColor = new Color(1f, 0.20f, 0.38f, 1f);
            srm.maxParticles = 4;
            var sre = srPs.emission; sre.rateOverTime = 0f; sre.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
            var srsh = srPs.shape; srsh.enabled = false;
            var srsz = srPs.sizeOverLifetime; srsz.enabled = true;
            srsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1.25f));
            var srcol = srPs.colorOverLifetime; srcol.enabled = true; srcol.color = FadeOutGradient(Color.white);
            var srpsr = srGo.GetComponent<ParticleSystemRenderer>();
            srpsr.sharedMaterial = crimsonRingMat;
            srpsr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            srpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 3. 符文升起瞬間揚起的櫻花花瓣與緋紅火星
            GameObject rpGo = new GameObject("RunePetals");
            rpGo.transform.SetParent(rsRoot.transform, false);
            ParticleSystem rpPs = rpGo.AddComponent<ParticleSystem>();
            rpPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rpm = rpPs.main;
            rpm.loop = false;
            rpm.duration = 1.2f;
            rpm.playOnAwake = true;
            rpm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            rpm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 12f);
            rpm.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.35f);
            rpm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            rpm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.16f, 0.36f, 1f), new Color(1f, 0.52f, 0.65f, 1f));
            rpm.maxParticles = 24;
            var rpe = rpPs.emission; rpe.rateOverTime = 0f; rpe.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            var rpsh = rpPs.shape; rpsh.enabled = true; rpsh.shapeType = ParticleSystemShapeType.Cone; rpsh.angle = 32f; rpsh.radius = 2.4f; rpsh.rotation = new Vector3(-90f, 0f, 0f);
            var rprot = rpPs.rotationOverLifetime; rprot.enabled = true; rprot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var rpcol = rpPs.colorOverLifetime; rpcol.enabled = true; rpcol.color = FadeOutGradient(Color.white);
            var rppsr = rpGo.GetComponent<ParticleSystemRenderer>();
            rppsr.sharedMaterial = petalMat;
            rppsr.renderMode = ParticleSystemRenderMode.Billboard;
            rppsr.shadowCastingMode = ShadowCastingMode.Off;

            PrefabUtility.SaveAsPrefabAsset(rsRoot, WakamoFxBuilder.RuneSmokePath);
        }
        finally
        {
            Object.DestroyImmediate(rsRoot);
        }

        // --- E) HoverRune.mat + HoverRune_Buff.prefab & HoverRune_Debuff.prefab (賽璐珞神秘靈光符文上色!) ---
        string runeMatPath = HoverFolder + "/HoverRune.mat";
        Material runeMat = AssetDatabase.LoadAssetAtPath<Material>(runeMatPath);
        Shader runeShader = Shader.Find("STG/AnimeRune");
        if (runeMat != null && runeShader != null)
        {
            Texture runeTex = runeMat.GetTexture("_BaseMap");
            runeMat.shader = runeShader;
            if (runeTex != null) runeMat.SetTexture("_BaseMap", runeTex);
            runeMat.SetColor("_BaseColor", Color.white);
            runeMat.SetColor("_Color", Color.white);
            runeMat.SetColor("_EmissionColor", new Color(0.25f, 0.72f, 1.45f, 1f));
            runeMat.SetFloat("_ShadowTint", 0.42f);
            runeMat.SetFloat("_RimPower", 2.35f);
            runeMat.SetFloat("_RimStrength", 1.18f);
            runeMat.SetFloat("_ScanSpeed", 1.55f);
            EditorUtility.SetDirty(runeMat);
        }

        // 調校兩組符文 Prefab 的 OverflowRune 色彩參數 (高質感藍/金/翠綠/緋紅，不再過曝死白!)
        Color[] refinedRuneColors =
        {
            new Color(0.22f, 0.62f, 1.00f, 1f), // Blue: 蒼藍靈玉
            new Color(1.00f, 0.78f, 0.16f, 1f), // Yellow: 鎏金符印
            new Color(0.18f, 0.92f, 0.46f, 1f), // Green: 翡翠靈紋
            new Color(0.98f, 0.16f, 0.24f, 1f), // Red: 緋紅厄印
        };
        foreach (string runePath in new[] { HoverFolder + "/HoverRune_Buff.prefab", HoverFolder + "/HoverRune_Debuff.prefab" })
        {
            GameObject rPf = PrefabUtility.LoadPrefabContents(runePath);
            try
            {
                OverflowRune comp = rPf.GetComponent<OverflowRune>();
                if (comp != null)
                {
                    SerializedObject rso = new SerializedObject(comp);
                    SerializedProperty cols = rso.FindProperty("colors");
                    cols.arraySize = 4;
                    for (int i = 0; i < 4; i++) cols.GetArrayElementAtIndex(i).colorValue = refinedRuneColors[i];
                    rso.FindProperty("tintBrightness").floatValue = 1.25f;
                    rso.FindProperty("glowStrength").floatValue = 1.35f;
                    rso.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(rPf, runePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rPf);
            }
        }
    }

    // =========================================================================
    // 3B. WAKAMO 施放 Q 技能「亂れ散る花吹雪」專屬特效 (Wakamo_QCastFx.prefab) + 自動接上 mian game.unity！
    //     還原參考影片：初瞬粉白爆發閃光 → 腳下黑墨影池 → 背後漆黑金邊水墨櫻花樹枝生長 →
    //     枝梢綻放發光五瓣粉白櫻花 → 前方緋紅彎月斬弧＋濃墨賽璐珞煙團！
    // =========================================================================
    public static GameObject BuildWakamoQCastVfx()
    {
        EnsureFolder(FxFolder);
        Texture2D flowerTex = GetOrCreateSakuraFlowerTex();
        Texture2D petalTex = GetOrCreateSakuraPetalTex();
        Texture2D cloudTex = GetOrCreateCloudPuffTex();
        Mesh quadMesh = GetOrCreateThinRingMesh();

        Material flashMat = GetOrCreateMat(FxFolder + "/Wakamo_QFlashSphere.mat", "STG/AnimeOrbFlare");
        flashMat.SetFloat("_ShapeMode", 0f);
        flashMat.SetColor("_CoreColor", new Color(3.6f, 3.4f, 3.5f, 1f));
        flashMat.SetColor("_RimColor", new Color(2.4f, 1.45f, 1.85f, 1f));
        flashMat.SetColor("_AccentColor", new Color(1.8f, 0.45f, 0.78f, 1f));
        flashMat.SetFloat("_CoreRadius", 0.62f);
        flashMat.SetFloat("_EdgeFade", 0.20f);
        flashMat.SetFloat("_NoiseStrength", 0.08f);
        flashMat.SetFloat("_Alpha", 0.92f);
        flashMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        flashMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        flashMat.SetFloat("_Cull", (float)CullMode.Off);
        flashMat.SetFloat("_ZWrite", 0f);
        flashMat.renderQueue = (int)RenderQueue.Transparent + 28;
        EditorUtility.SetDirty(flashMat);

        Material branchMat = GetOrCreateMat(FxFolder + "/Wakamo_InkBranch.mat", "STG/WakamoInkBranch");
        branchMat.SetColor("_InkColor", new Color(0.03f, 0.015f, 0.025f, 1f));
        branchMat.SetColor("_TrimColor", new Color(1.38f, 1.26f, 0.96f, 1f));
        branchMat.SetColor("_TipGlow", new Color(2.4f, 0.55f, 0.78f, 1f));
        branchMat.SetFloat("_TrimWidth", 0.14f);
        branchMat.SetFloat("_Grow", 1f);
        branchMat.SetFloat("_Alpha", 1f);
        EditorUtility.SetDirty(branchMat);

        Material shadowMat = GetOrCreateMat(FxFolder + "/Wakamo_QShadowPool.mat", "STG/WakamoInkWhip");
        shadowMat.SetColor("_MainColor", new Color(0.25f, 0.02f, 0.06f, 1f));
        shadowMat.SetColor("_RimColor", new Color(0.85f, 0.15f, 0.25f, 1f));
        shadowMat.SetColor("_DarkColor", new Color(0.02f, 0.008f, 0.015f, 1f));
        shadowMat.SetFloat("_Mode", 2f);
        shadowMat.SetFloat("_Progress", 0.05f);
        shadowMat.SetFloat("_Alpha", 0.92f);
        EditorUtility.SetDirty(shadowMat);

        Material crescentMat = GetOrCreateMat(FxFolder + "/Wakamo_QCrescent.mat", "STG/AnimeOrbFlare");
        crescentMat.SetFloat("_ShapeMode", 2f);
        crescentMat.SetColor("_CoreColor", new Color(3.4f, 1.4f, 1.8f, 1f));
        crescentMat.SetColor("_RimColor", new Color(2.6f, 0.14f, 0.30f, 1f));
        crescentMat.SetColor("_AccentColor", new Color(0.18f, 0.01f, 0.04f, 1f));
        crescentMat.SetFloat("_CoreRadius", 0.70f);
        crescentMat.SetFloat("_RingWidth", 0.22f);
        crescentMat.SetFloat("_EdgeFade", 0.04f);
        crescentMat.SetFloat("_NoiseScale", 5f);
        crescentMat.SetFloat("_NoiseSpeed", 6f);
        crescentMat.SetFloat("_NoiseStrength", 0.26f);
        crescentMat.SetFloat("_AnimFps", 16f);
        crescentMat.SetFloat("_Alpha", 0.96f);
        crescentMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        crescentMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        crescentMat.SetFloat("_Cull", (float)CullMode.Off);
        crescentMat.SetFloat("_ZWrite", 0f);
        crescentMat.renderQueue = (int)RenderQueue.Transparent + 27;
        EditorUtility.SetDirty(crescentMat);

        Material flowerMat = MakeParticleMat(FxFolder + "/Wakamo_SakuraFlower.mat", flowerTex, new Color(2.4f, 1.55f, 1.78f, 1f), false, 29);
        Material petalMat = AssetDatabase.LoadAssetAtPath<Material>(FxFolder + "/Wakamo_SakuraPetal.mat");
        if (petalMat == null) petalMat = MakeParticleMat(FxFolder + "/Wakamo_SakuraPetal.mat", petalTex, Color.white, false, 26);
        Material inkPuffMat = MakeParticleMat(FxFolder + "/Wakamo_QInkPuff.mat", cloudTex, new Color(0.16f, 0.13f, 0.16f, 0.92f), false, 26);

        // 主幹與兩條側枝 (角狀曲折的和風水墨櫻花樹枝，從腳下背後扭轉長至 14m 高處!)
        Vector3[] mainTrunkPts =
        {
            new Vector3( 0.0f,  0.1f, -0.5f),
            new Vector3(-1.4f,  2.8f, -1.8f),
            new Vector3(-3.8f,  5.6f, -3.2f),
            new Vector3(-1.6f,  8.4f, -3.8f),
            new Vector3(-4.2f, 11.2f, -4.4f),
            new Vector3(-1.8f, 13.6f, -4.6f),
            new Vector3( 2.2f, 14.8f, -4.2f),
        };
        Vector3[] subBranch1Pts =
        {
            new Vector3(-2.6f,  7.2f, -3.5f),
            new Vector3(-5.8f,  9.2f, -4.0f),
            new Vector3(-8.4f, 11.0f, -3.6f),
        };
        Vector3[] subBranch2Pts =
        {
            new Vector3(-2.5f, 12.6f, -4.5f),
            new Vector3( 0.8f, 15.6f, -4.4f),
            new Vector3( 4.6f, 16.4f, -3.8f),
        };
        Mesh mMain = GetOrCreateInkBranchMesh(0, mainTrunkPts, 2.35f, 0.35f);
        Mesh mSub1 = GetOrCreateInkBranchMesh(1, subBranch1Pts, 1.15f, 0.22f);
        Mesh mSub2 = GetOrCreateInkBranchMesh(2, subBranch2Pts, 0.95f, 0.18f);

        GameObject root = new GameObject("Wakamo_QCastFx");
        GameObject savedPrefab;
        try
        {
            // 1. 初瞬粉白爆發閃光球 (圖 1)
            GameObject flashGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flashGo.name = "FlashSphere";
            Object.DestroyImmediate(flashGo.GetComponent<Collider>());
            flashGo.transform.SetParent(root.transform, false);
            flashGo.transform.localPosition = new Vector3(0f, 5.0f, 0f);
            flashGo.transform.localScale = Vector3.one * 8f;
            Renderer flashRen = flashGo.GetComponent<Renderer>();
            SetupRenderer(flashRen, flashMat);

            // 2. 腳下漆黑水墨影池
            Renderer shadowRen = AddMeshChild(root.transform, "ShadowPool", quadMesh, shadowMat, new Vector3(0f, 0.22f, -0.8f), Quaternion.identity, new Vector3(8.5f, 1f, 8.5f));

            // 3. 背後 3D 和風水墨金邊櫻花樹枝 (主幹 + 兩條分枝)
            GameObject branchesGo = new GameObject("InkSakuraBranches");
            branchesGo.transform.SetParent(root.transform, false);
            Renderer br0 = AddMeshChild(branchesGo.transform, "MainTrunk", mMain, branchMat, Vector3.zero, Quaternion.identity, Vector3.one);
            Renderer br1 = AddMeshChild(branchesGo.transform, "SubBranchLeft", mSub1, branchMat, Vector3.zero, Quaternion.identity, Vector3.one);
            Renderer br2 = AddMeshChild(branchesGo.transform, "SubBranchTop", mSub2, branchMat, Vector3.zero, Quaternion.identity, Vector3.one);

            // 4. 枝梢綻放的發光五瓣粉白櫻花 (沿樹梢簇生閃耀!)
            GameObject blGo = new GameObject("SakuraBlossoms");
            blGo.transform.SetParent(root.transform, false);
            blGo.transform.localPosition = new Vector3(-1.5f, 13.5f, -4.0f);
            ParticleSystem blPs = blGo.AddComponent<ParticleSystem>();
            blPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var bm = blPs.main;
            bm.loop = false;
            bm.duration = 1.6f;
            bm.startDelay = 0.18f;
            bm.playOnAwake = true;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.75f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.8f);
            bm.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
            bm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            bm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.94f, 1f), new Color(1f, 0.48f, 0.65f, 1f));
            bm.maxParticles = 24;
            var be = blPs.emission; be.rateOverTime = 0f;
            be.SetBursts(new[] { new ParticleSystem.Burst(0f, 12), new ParticleSystem.Burst(0.18f, 8) });
            var bsh = blPs.shape; bsh.enabled = true; bsh.shapeType = ParticleSystemShapeType.Box; bsh.scale = new Vector3(11.5f, 4.8f, 2.5f);
            var bsz = blPs.sizeOverLifetime; bsz.enabled = true;
            AnimationCurve bloomCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.22f, 1.15f), new Keyframe(0.75f, 1.0f), new Keyframe(1f, 0.0f));
            bsz.size = new ParticleSystem.MinMaxCurve(1f, bloomCurve);
            var bcol = blPs.colorOverLifetime; bcol.enabled = true; bcol.color = FadeInOutGradient(Color.white);
            var bpsr = blGo.GetComponent<ParticleSystemRenderer>();
            bpsr.sharedMaterial = flowerMat;
            bpsr.renderMode = ParticleSystemRenderMode.Billboard;
            bpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 5. 四散飛舞的緋紅與櫻粉花吹雪
            GameObject petGo = new GameObject("BlossomFlurry");
            petGo.transform.SetParent(root.transform, false);
            petGo.transform.localPosition = new Vector3(0f, 7.5f, -1.5f);
            ParticleSystem petPs = petGo.AddComponent<ParticleSystem>();
            petPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pm = petPs.main;
            pm.loop = false;
            pm.duration = 1.6f;
            pm.startDelay = 0.15f;
            pm.playOnAwake = true;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 12.0f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.65f);
            pm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.20f, 0.40f, 1f), new Color(1f, 0.72f, 0.82f, 1f));
            pm.gravityModifier = 0.25f;
            pm.maxParticles = 44;
            var pe = petPs.emission; pe.rateOverTime = 0f;
            pe.SetBursts(new[] { new ParticleSystem.Burst(0f, 22), new ParticleSystem.Burst(0.25f, 16) });
            var psh = petPs.shape; psh.enabled = true; psh.shapeType = ParticleSystemShapeType.Sphere; psh.radius = 4.5f;
            var prot = petPs.rotationOverLifetime; prot.enabled = true; prot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var pcol = petPs.colorOverLifetime; pcol.enabled = true; pcol.color = FadeOutGradient(Color.white);
            var ppsr = petGo.GetComponent<ParticleSystemRenderer>();
            ppsr.sharedMaterial = petalMat;
            ppsr.renderMode = ParticleSystemRenderMode.Billboard;
            ppsr.shadowCastingMode = ShadowCastingMode.Off;

            // 6. 前方緋紅彎月斬弧 (圖 4 舉槍瞬間的鮮紅月弧!)
            Renderer crescentRen = AddMeshChild(root.transform, "CrimsonCrescent", quadMesh, crescentMat, new Vector3(0f, 6.2f, 5.8f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 6.5f);

            // 7. 前方濃墨賽璐珞煙團 (圖 5 釋放後的風格化黑灰雲團!)
            GameObject puffGo = new GameObject("InkCloudPuff");
            puffGo.transform.SetParent(root.transform, false);
            puffGo.transform.localPosition = new Vector3(0f, 5.8f, 6.2f);
            ParticleSystem puffPs = puffGo.AddComponent<ParticleSystem>();
            puffPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var ufm = puffPs.main;
            ufm.loop = false;
            ufm.duration = 0.9f;
            ufm.startDelay = 0.45f;
            ufm.playOnAwake = true;
            ufm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            ufm.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.5f);
            ufm.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            ufm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ufm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.18f, 0.14f, 0.18f, 0.92f), new Color(0.32f, 0.26f, 0.30f, 0.85f));
            ufm.gravityModifier = -0.15f;
            ufm.maxParticles = 14;
            var ufe = puffPs.emission; ufe.rateOverTime = 0f; ufe.SetBursts(new[] { new ParticleSystem.Burst(0f, 9) });
            var ufsh = puffPs.shape; ufsh.enabled = true; ufsh.shapeType = ParticleSystemShapeType.Sphere; ufsh.radius = 1.6f;
            var ufsz = puffPs.sizeOverLifetime; ufsz.enabled = true; ufsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.35f));
            var ufcol = puffPs.colorOverLifetime; ufcol.enabled = true; ufcol.color = FadeOutGradient(Color.white);
            var ufpsr = puffGo.GetComponent<ParticleSystemRenderer>();
            ufpsr.sharedMaterial = inkPuffMat;
            ufpsr.renderMode = ParticleSystemRenderMode.Billboard;
            ufpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 掛載 WakamoQCastVfx 控制完整時序!
            WakamoQCastVfx ctrl = root.AddComponent<WakamoQCastVfx>();
            SerializedObject cso = new SerializedObject(ctrl);
            cso.FindProperty("flashSphere").objectReferenceValue = flashGo.transform;
            cso.FindProperty("flashRenderer").objectReferenceValue = flashRen;
            cso.FindProperty("shadowPool").objectReferenceValue = shadowRen.transform;
            cso.FindProperty("shadowRenderer").objectReferenceValue = shadowRen;
            SerializedProperty bArr = cso.FindProperty("branchRenderers");
            bArr.arraySize = 3;
            bArr.GetArrayElementAtIndex(0).objectReferenceValue = br0;
            bArr.GetArrayElementAtIndex(1).objectReferenceValue = br1;
            bArr.GetArrayElementAtIndex(2).objectReferenceValue = br2;
            cso.FindProperty("crescentArc").objectReferenceValue = crescentRen.transform;
            cso.FindProperty("crescentRenderer").objectReferenceValue = crescentRen;
            cso.FindProperty("totalDuration").floatValue = 2.1f;
            cso.ApplyModifiedPropertiesWithoutUndo();

            savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, WakamoQCastPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        // 自動接上 mian game.unity 中 PlayerDetonationMark.castEffectPrefab！
        WireWakamoQCastInMainScene(savedPrefab);
        return savedPrefab;
    }

    private static void WireWakamoQCastInMainScene(GameObject castPrefab)
    {
        if (castPrefab == null) return;
        const string scenePath = "Assets/STG game/Scenes/mian game.unity";
        var activeBefore = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        bool alreadyOpen = false;
        UnityEngine.SceneManagement.Scene mainScene = default;
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (sc.path == scenePath) { alreadyOpen = true; mainScene = sc; break; }
        }
        if (!alreadyOpen) mainScene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);

        try
        {
            foreach (GameObject rootGo in mainScene.GetRootGameObjects())
            {
                PlayerDetonationMark mark = rootGo.GetComponentInChildren<PlayerDetonationMark>(true);
                if (mark != null)
                {
                    SerializedObject so = new SerializedObject(mark);
                    so.FindProperty("castEffectPrefab").objectReferenceValue = castPrefab;
                    so.FindProperty("castEffectLifetime").floatValue = 2.4f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(mark);
                }
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mainScene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(mainScene);
        }
        finally
        {
            if (!alreadyOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(mainScene, true);
            if (activeBefore.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.SetActiveScene(activeBefore);
        }
    }

    // 7. 發光五瓣日系櫻花花朵貼圖 (用於 Wakamo Q 樹梢綻放櫻花，背景 100% 透明!)
    private static Texture2D GetOrCreateSakuraFlowerTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            float py = ((y + 0.5f) / sz) * 2f - 1f;
            for (int x = 0; x < sz; x++)
            {
                float pxCoord = ((x + 0.5f) / sz) * 2f - 1f;
                float r = Mathf.Sqrt(pxCoord * pxCoord + py * py);
                float ang = Mathf.Atan2(py, pxCoord);
                // 5 瓣櫻花極座標輪廓 + 每瓣外緣微凹心形缺口
                float sector = Mathf.Repeat((ang + Mathf.PI) / (Mathf.PI * 2f) * 5f, 1f) * 2f - 1f; // -1..1
                float absS = Mathf.Abs(sector);
                float petalMaxR = 0.88f * (1f - 0.16f * Mathf.Exp(-absS * 6.5f)) * (1f - 0.52f * Mathf.Pow(absS, 2.2f));
                float alpha = HlslSmoothStep(petalMaxR + 0.05f, petalMaxR - 0.04f, r);
                // 花蕊中心帶溫柔緋紅，花瓣外緣透白粉亮
                float centerPink = HlslSmoothStep(0.38f, 0.05f, r);
                float cr = 1.0f;
                float cg = Mathf.Lerp(0.86f, 0.35f, centerPink);
                float cb = Mathf.Lerp(0.92f, 0.48f, centerPink);
                px[y * sz + x] = alpha > 0.005f ? new Color(cr, cg, cb, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(SakuraFlowerTexPath, "Wakamo_SakuraFlower_Tex", sz, sz, px);
    }

    // 7. 3D 雙交叉面角狀水墨櫻樹枝網格 (從任意俯視與斜視角度皆厚實清晰!)
    private static Mesh GetOrCreateInkBranchMesh(int index, Vector3[] pts, float baseWidth, float tipWidth)
    {
        int n = pts.Length;
        // 建置兩片正交面片 (主寬面 + 90 度縱深面) 讓樹枝在 3D 視角永不變薄片
        List<Vector3> verts = new List<Vector3>(n * 4);
        List<Vector3> norms = new List<Vector3>(n * 4);
        List<Vector2> uvs = new List<Vector2>(n * 4);
        List<int> tris = new List<int>((n - 1) * 12);

        Vector3[] sideAxes = { Vector3.forward, Vector3.right };
        for (int plane = 0; plane < 2; plane++)
        {
            int baseIdx = verts.Count;
            for (int i = 0; i < n; i++)
            {
                float v = (float)i / (n - 1);
                Vector3 tangent = i == 0 ? (pts[1] - pts[0]) : (i == n - 1 ? (pts[n - 1] - pts[n - 2]) : (pts[i + 1] - pts[i - 1]));
                tangent.Normalize();
                Vector3 side = Vector3.Cross(tangent, sideAxes[plane]);
                if (side.sqrMagnitude < 0.01f) side = Vector3.Cross(tangent, Vector3.up);
                side.Normalize();
                Vector3 normal = Vector3.Cross(side, tangent).normalized;
                float halfW = Mathf.Lerp(baseWidth, tipWidth, Mathf.Pow(v, 0.85f)) * 0.5f;

                verts.Add(pts[i] - side * halfW);
                verts.Add(pts[i] + side * halfW);
                norms.Add(normal);
                norms.Add(normal);
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = baseIdx + i * 2;
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
            }
        }
        return SaveMesh(InkBranchMeshPrefix + index + ".asset", "Wakamo_InkBranchMesh_" + index, verts.ToArray(), norms.ToArray(), uvs.ToArray(), tris.ToArray());
    }

    // =========================================================================
    // 4. RIO F-SKILL LASER (PlayerLaserBeam.prefab)：
    //    升級為多層日系動畫 HDR 光束＋電漿外鞘＋星芒槍口與命中爆裂！(相容 LaserBeamVisual 動態變色)
    // =========================================================================
    public static void UpgradeRioFLaser()
    {
        EnsureFolder(FxFolder);
        Texture2D sparkTex = LoadSparkNeedleTex();
        Mesh unitCyl = GetOrCreateUnitBeamCylinderMesh();
        Mesh thinRing = GetOrCreateThinRingMesh();

        // --- 4. RIO F-SKILL LASER (鮮明翡翠綠多層動畫 HDR 光束＋電漿外鞘＋俐落星芒槍口，絕不發白糊掉!) ---
        Material coreMat = GetOrCreateMat(FxFolder + "/Rio_LaserCore.mat", "STG/AnimeBeamCore");
        coreMat.SetColor("_CoreColor", new Color(2.4f, 3.2f, 2.6f, 1f));
        coreMat.SetColor("_MidColor", new Color(0.10f, 2.15f, 0.48f, 1f));
        coreMat.SetColor("_OuterColor", new Color(0.03f, 0.85f, 0.24f, 1f));
        coreMat.SetFloat("_CoreSize", 0.30f);
        coreMat.SetFloat("_CoreSoftness", 0.02f);
        coreMat.SetFloat("_MidPos", 0.56f);
        coreMat.SetFloat("_EdgePower", 0.55f);
        coreMat.SetFloat("_CutoutThreshold", 0.0f);
        coreMat.SetFloat("_AnimFps", 18f);
        coreMat.SetFloat("_AxisMode", 0f);
        coreMat.SetFloat("_Alpha", 0.98f);
        coreMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        coreMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        EditorUtility.SetDirty(coreMat);

        Material sheathMat = GetOrCreateMat(FxFolder + "/Rio_LaserSheath.mat", "STG/AnimeBeamCore");
        sheathMat.SetColor("_CoreColor", new Color(1.6f, 3.0f, 1.9f, 1f));
        sheathMat.SetColor("_MidColor", new Color(0.12f, 2.10f, 0.50f, 1f));
        sheathMat.SetColor("_OuterColor", new Color(0.03f, 0.95f, 0.28f, 1f));
        sheathMat.SetFloat("_CoreSize", 0.26f);
        sheathMat.SetFloat("_CoreSoftness", 0.025f);
        sheathMat.SetFloat("_MidPos", 0.50f);
        sheathMat.SetFloat("_CutoutThreshold", 0.36f);
        sheathMat.SetFloat("_AnimFps", 18f);
        sheathMat.SetFloat("_AxisMode", 0f);
        sheathMat.SetFloat("_Alpha", 0.92f);
        sheathMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        sheathMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        EditorUtility.SetDirty(sheathMat);

        Material muzzleMat = GetOrCreateMat(FxFolder + "/Rio_LaserMuzzleFlare.mat", "STG/AnimeOrbFlare");
        muzzleMat.SetFloat("_ShapeMode", 0f);
        muzzleMat.SetColor("_CoreColor", new Color(2.4f, 3.2f, 2.6f, 1f));
        muzzleMat.SetColor("_RimColor", new Color(0.14f, 2.10f, 0.54f, 1f));
        muzzleMat.SetColor("_AccentColor", new Color(0.04f, 0.95f, 0.30f, 1f));
        muzzleMat.SetFloat("_CoreRadius", 0.38f);
        muzzleMat.SetFloat("_EdgeFade", 0.14f);
        muzzleMat.SetFloat("_NoiseScale", 4f);
        muzzleMat.SetFloat("_NoiseSpeed", 8f);
        muzzleMat.SetFloat("_NoiseStrength", 0.06f);
        muzzleMat.SetFloat("_AnimFps", 18f);
        muzzleMat.SetFloat("_Alpha", 0.94f);
        muzzleMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        muzzleMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        muzzleMat.SetFloat("_Cull", (float)CullMode.Off);
        muzzleMat.SetFloat("_ZWrite", 0f);
        muzzleMat.renderQueue = (int)RenderQueue.Transparent + 26;
        EditorUtility.SetDirty(muzzleMat);

        // 俐落平滑的千年科技光學準心環 (完全拿掉廉價尖刺皇冠!)
        Material muzzleRingMat = GetOrCreateMat(FxFolder + "/Rio_LaserMuzzleRing.mat", "STG/AnimeOrbFlare");
        muzzleRingMat.SetFloat("_ShapeMode", 1f);
        muzzleRingMat.SetColor("_CoreColor", new Color(2.2f, 3.1f, 2.5f, 1f));
        muzzleRingMat.SetColor("_RimColor", new Color(0.14f, 2.15f, 0.55f, 1f));
        muzzleRingMat.SetColor("_AccentColor", new Color(0.05f, 1.05f, 0.34f, 1f));
        muzzleRingMat.SetFloat("_CoreRadius", 0.78f);
        muzzleRingMat.SetFloat("_RingWidth", 0.055f);
        muzzleRingMat.SetFloat("_EdgeFade", 0.025f);
        muzzleRingMat.SetFloat("_NoiseScale", 4f);
        muzzleRingMat.SetFloat("_NoiseSpeed", 4f);
        muzzleRingMat.SetFloat("_NoiseStrength", 0.02f);
        muzzleRingMat.SetFloat("_RayCount", 0f);
        muzzleRingMat.SetFloat("_RayStrength", 0f);
        muzzleRingMat.SetFloat("_SpikyCrown", 0f);
        muzzleRingMat.SetFloat("_AnimFps", 0f);
        muzzleRingMat.SetFloat("_Alpha", 0.88f);
        muzzleRingMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        muzzleRingMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        muzzleRingMat.SetFloat("_Cull", (float)CullMode.Off);
        muzzleRingMat.SetFloat("_ZWrite", 0f);
        muzzleRingMat.renderQueue = (int)RenderQueue.Transparent + 27;
        EditorUtility.SetDirty(muzzleRingMat);

        Material laserSparkMat = MakeParticleMat(FxFolder + "/Rio_LaserSparks.mat", sparkTex, new Color(1.8f, 1.8f, 1.8f, 1f), false, 28);

        string beamPath = "Assets/STG game/resources/prefab/PlayerLaserBeam.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(beamPath);
        try
        {
            DestroyChildIfExists(root.transform, "AnimeCoreBeam");
            DestroyChildIfExists(root.transform, "AnimeSheathBeam");
            DestroyChildIfExists(root.transform, "AnimeMuzzleFlare");
            DestroyChildIfExists(root.transform, "AnimeImpactFlare");

            // 1. 3D HDR 光束主芯 (沿 +Z 長度 1，直徑 1)
            Transform coreTr = AddMeshChild(root.transform, "AnimeCoreBeam", unitCyl, coreMat, Vector3.zero, Quaternion.identity, Vector3.one).transform;
            // 2. 3D 電漿絲帶切割外鞘
            Transform sheathTr = AddMeshChild(root.transform, "AnimeSheathBeam", unitCyl, sheathMat, Vector3.zero, Quaternion.identity, Vector3.one).transform;

            // 3. 精巧手槍槍口光核 + 兩道俐落光學聚焦環 (高精密千年科技感、零廉價尖刺!)
            GameObject mfGo = new GameObject("AnimeMuzzleFlare");
            mfGo.transform.SetParent(root.transform, false);
            GameObject mfSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mfSphere.name = "Core";
            Object.DestroyImmediate(mfSphere.GetComponent<Collider>());
            mfSphere.transform.SetParent(mfGo.transform, false);
            mfSphere.transform.localScale = Vector3.one * 0.55f;
            SetupRenderer(mfSphere.GetComponent<Renderer>(), muzzleMat);
            AddMeshChild(mfGo.transform, "FocusRingA", thinRing, muzzleRingMat, new Vector3(0f, 0f, 0.20f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 1.15f);
            AddMeshChild(mfGo.transform, "FocusRingB", thinRing, muzzleRingMat, new Vector3(0f, 0f, 0.58f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 0.80f);

            // 4. 命中點緊緻高熱焦點 + 俐落同心衝擊光環 (零尖刺星芒!)
            GameObject ifGo = new GameObject("AnimeImpactFlare");
            ifGo.transform.SetParent(root.transform, false);
            GameObject ifSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ifSphere.name = "ImpactCore";
            Object.DestroyImmediate(ifSphere.GetComponent<Collider>());
            ifSphere.transform.SetParent(ifGo.transform, false);
            ifSphere.transform.localScale = Vector3.one * 0.62f;
            SetupRenderer(ifSphere.GetComponent<Renderer>(), muzzleMat);
            AddMeshChild(ifGo.transform, "ImpactRing", thinRing, muzzleRingMat, new Vector3(0f, 0f, 0.10f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 1.25f);

            // 升級原本 Impact 粒子為銳利拉伸電漿火花
            Transform impactTr = root.transform.Find("Impact");
            if (impactTr != null && impactTr.TryGetComponent(out ParticleSystemRenderer ipsr))
            {
                ipsr.sharedMaterial = laserSparkMat;
                ipsr.renderMode = ParticleSystemRenderMode.Stretch;
                ipsr.velocityScale = 0.08f;
                ipsr.lengthScale = 2.8f;
            }

            // 接上 LaserBeamVisual 欄位 (保留原有 line / muzzleParticles / impactParticles / tintedParticles!)
            LaserBeamVisual vis = root.GetComponent<LaserBeamVisual>();
            if (vis != null)
            {
                SerializedObject so = new SerializedObject(vis);
                so.FindProperty("animeCoreBeam").objectReferenceValue = coreTr;
                so.FindProperty("animeSheathBeam").objectReferenceValue = sheathTr;
                so.FindProperty("animeMuzzleFlare").objectReferenceValue = mfGo.transform;
                so.FindProperty("animeImpactFlare").objectReferenceValue = ifGo.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, beamPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 5. 四位角色武器火光細線差異化 + Arisu F 光束步槍集束彈重做與命中修復 + Wakamo 第 4 發紅櫻尾跡
    // =========================================================================
    [MenuItem("Tools/STG/Upgrade Player Weapon Shots & Arisu Orb")]
    public static void UpgradePlayerWeaponShotsAndArisuOrb()
    {
        EnsureFolder(FxFolder);
        EnsureTextures();
        EnsureMeshes();

        // 1) 建立四把武器專屬 STG/AnimeWeaponShot 材質 (保留火光細線語彙，呈現四把武器鮮明個性!)
        Material rioMat = GetOrCreateMat(FxFolder + "/Shot_Rio_Handgun.mat", "STG/AnimeWeaponShot");
        rioMat.SetFloat("_WeaponStyle", 0f);
        rioMat.SetFloat("_Brightness", 1.70f);
        rioMat.SetFloat("_CoreTightness", 0.28f);
        rioMat.SetFloat("_OutlineStrength", 0.45f);
        rioMat.SetFloat("_AnimFps", 18f);
        rioMat.renderQueue = (int)RenderQueue.Transparent + 24;
        EditorUtility.SetDirty(rioMat);

        Material tokiMat = GetOrCreateMat(FxFolder + "/Shot_Toki_Rifle.mat", "STG/AnimeWeaponShot");
        tokiMat.SetFloat("_WeaponStyle", 1f);
        tokiMat.SetFloat("_Brightness", 1.75f);
        tokiMat.SetFloat("_CoreTightness", 0.30f);
        tokiMat.SetFloat("_OutlineStrength", 0.48f);
        tokiMat.SetFloat("_AnimFps", 18f);
        tokiMat.renderQueue = (int)RenderQueue.Transparent + 24;
        EditorUtility.SetDirty(tokiMat);

        Material arisuMat = GetOrCreateMat(FxFolder + "/Shot_Arisu_BeamRifle.mat", "STG/AnimeWeaponShot");
        arisuMat.SetFloat("_WeaponStyle", 2f);
        arisuMat.SetFloat("_Brightness", 1.85f);
        arisuMat.SetFloat("_CoreTightness", 0.38f);
        arisuMat.SetFloat("_OutlineStrength", 0.72f);
        arisuMat.SetFloat("_AnimFps", 18f);
        arisuMat.renderQueue = (int)RenderQueue.Transparent + 24;
        EditorUtility.SetDirty(arisuMat);

        Material wakamoMat = GetOrCreateMat(FxFolder + "/Shot_Wakamo_Sniper.mat", "STG/AnimeWeaponShot");
        wakamoMat.SetFloat("_WeaponStyle", 3f);
        wakamoMat.SetFloat("_Brightness", 1.78f);
        wakamoMat.SetFloat("_CoreTightness", 0.26f);
        wakamoMat.SetFloat("_OutlineStrength", 0.52f);
        wakamoMat.SetColor("_AccentColor", new Color(2.45f, 0.14f, 0.36f, 1f));
        wakamoMat.SetFloat("_AnimFps", 18f);
        wakamoMat.renderQueue = (int)RenderQueue.Transparent + 24;
        EditorUtility.SetDirty(wakamoMat);

        // 2) 設定四位角色的 weapon.shotStyle (嚴格保持 shotMaterial == null 與 shotLength == 0 以相容既有測試契約!)
        SetProfileShotStyle(CharFolder + "/CharacterProfile_Rio.asset", PlayerShotStyle.Handgun);
        SetProfileShotStyle(CharFolder + "/CharacterProfile_Toki.asset", PlayerShotStyle.AssaultRifle);
        SetProfileShotStyle(CharFolder + "/CharacterProfile_Arisu.asset", PlayerShotStyle.BeamRifle);
        SetProfileShotStyle(CharFolder + "/CharacterProfile_Wakamo.asset", PlayerShotStyle.SniperPiercing);

        // 3) 同步重做 Arisu_BurstOrb.prefab (鋼彈光束步槍集束彈外觀)
        UpgradeArisuOrbAndWave();

        // 4) 升級 Wakamo 第 4 發強化彈尾跡 (Wakamo_EmpoweredTrail.prefab)：銳利緋紅櫻瓣 + 針狀火星 (單一紅 startColor + World space!)
        UpgradeWakamoEmpoweredTrail();

        // 5) 接上 mian game.unity 的 PlayerLaser.styleMaterials 並修復 PlayerOrbLauncher 射程/飛時/弧高!
        WireWeaponShotsAndOrbInMainScene(rioMat, tokiMat, arisuMat, wakamoMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CharacterSkillsVfxBuilder] 已完成四把武器火光細線差異化、Arisu 光束步槍彈與 F 集束彈重做＋命中修復、Wakamo 第 4 發強化尾跡升級！");
    }

    private static void SetProfileShotStyle(string assetPath, PlayerShotStyle style)
    {
        CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(assetPath);
        if (profile == null) return;
        SerializedObject so = new SerializedObject(profile);
        SerializedProperty weaponProp = so.FindProperty("weapon");
        if (weaponProp != null)
        {
            SerializedProperty styleProp = weaponProp.FindPropertyRelative("shotStyle");
            if (styleProp != null) styleProp.enumValueIndex = (int)style;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(profile);
    }

    // 強化子彈 (第 4 發 1.5× 傷害)：沿用原版「中心密集紅光包覆＋外圈圓環擾動纏繞」結構，全面升級為日系緋紅狐火光焰＋流線弧紋＋櫻瓣！
    private static void UpgradeWakamoEmpoweredTrail()
    {
        Texture2D auraTex = GetOrCreateCrimsonAuraTex();
        Texture2D slashTex = GetOrCreateInkSlashTex();
        Texture2D petalTex = GetOrCreateSakuraPetalTex();
        Texture2D sparkTex = LoadSparkNeedleTex();

        // Alpha 混合高飽和緋紅光焰材質 (在亮青地板也能清晰包覆綠色狙擊彈，呈現強烈 1.5 倍威壓感!)
        Material auraMat = MakeParticleMat(FxFolder + "/Wakamo_TrailAuraCore.mat", auraTex, new Color(2.15f, 0.16f, 0.24f, 0.92f), false, 26);
        Material swirlArcMat = MakeParticleMat(FxFolder + "/Wakamo_TrailSwirlArc.mat", slashTex, new Color(2.45f, 0.14f, 0.28f, 1f), false, 28);
        Material sparkMat = MakeParticleMat(FxFolder + "/Wakamo_TrailCrimsonSpark.mat", sparkTex, new Color(2.60f, 0.22f, 0.34f, 1f), false, 29);
        Material petalMat = MakeParticleMat(FxFolder + "/Wakamo_TrailPetal.mat", petalTex, new Color(1.35f, 0.45f, 0.60f, 1f), false, 27);

        string trailPath = CharFolder + "/Wakamo_EmpoweredTrail.prefab";
        GameObject root = new GameObject("Wakamo_EmpoweredTrail");
        try
        {
            // 1) Core (位於 Root 上，PlayerMagazine 取 GetComponent<ParticleSystem>())：
            //    沿用原版核心設計 — 連續密集的緋紅狐火氣場緊緊包覆整發子彈 (rateOverDistance = 1.9, size = 1.8..2.4)
            ParticleSystem core = root.AddComponent<ParticleSystem>();
            core.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var cm = core.main;
            cm.loop = true;
            cm.playOnAwake = false;
            cm.duration = 1f;
            cm.simulationSpace = ParticleSystemSimulationSpace.World;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.32f);
            cm.startSpeed = 0f;
            cm.startSize = new ParticleSystem.MinMaxCurve(1.85f, 2.45f);
            cm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            cm.startColor = new Color(1.0f, 0.10f, 0.14f, 0.78f); // 單色紅 (r > g + 0.3)
            cm.maxParticles = 160;
            var ce = core.emission;
            ce.rateOverTime = 0f;
            ce.rateOverDistance = 1.9f;
            var csh = core.shape;
            csh.enabled = false;
            var csz = core.sizeOverLifetime;
            csz.enabled = true;
            csz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.0f, 1f, 0.22f));
            var ccol = core.colorOverLifetime;
            ccol.enabled = true;
            ccol.color = FadeOutGradient(new Color(1.0f, 0.16f, 0.22f, 0.85f));
            var cpsr = root.GetComponent<ParticleSystemRenderer>();
            cpsr.sharedMaterial = auraMat;
            cpsr.renderMode = ParticleSystemRenderMode.Billboard;
            cpsr.shadowCastingMode = ShadowCastingMode.Off;
            cpsr.receiveShadows = false;

            // 2) Swirl (子物件)：沿用原版垂直於飛行方向的 Circle 圓環 + Noise 擾動纏繞，
            //    改用銳利日系緋紅狐火氣弧 (Wakamo_InkSlash_Tex) 密集螺旋包覆子彈周圍!
            GameObject swirlGo = new GameObject("Swirl");
            swirlGo.transform.SetParent(root.transform, false);
            ParticleSystem swirl = swirlGo.AddComponent<ParticleSystem>();
            swirl.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = swirl.main;
            sm.loop = true;
            sm.playOnAwake = false;
            sm.duration = 1f;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.44f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.95f, 1.55f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sm.startColor = new Color(1.0f, 0.14f, 0.20f, 0.95f); // 單色紅 (r > g + 0.3)
            sm.maxParticles = 240;
            var se = swirl.emission;
            se.rateOverTime = 0f;
            se.rateOverDistance = 3.2f;
            var ssh = swirl.shape;
            ssh.enabled = true;
            ssh.shapeType = ParticleSystemShapeType.Circle;
            ssh.radius = 0.80f;
            ssh.radiusThickness = 0f;
            var snoise = swirl.noise;
            snoise.enabled = true;
            snoise.strength = 1.65f;
            snoise.frequency = 2.2f;
            snoise.scrollSpeed = 1.4f;
            var srot = swirl.rotationOverLifetime;
            srot.enabled = true;
            srot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var ssz = swirl.sizeOverLifetime;
            ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.0f, 1f, 0.15f));
            var scol = swirl.colorOverLifetime;
            scol.enabled = true;
            scol.color = FadeOutGradient(new Color(1.0f, 0.16f, 0.26f, 1f));
            var spsr = swirlGo.GetComponent<ParticleSystemRenderer>();
            spsr.sharedMaterial = swirlArcMat;
            spsr.renderMode = ParticleSystemRenderMode.Billboard;
            spsr.shadowCastingMode = ShadowCastingMode.Off;
            spsr.receiveShadows = false;

            // 3) CrimsonSparks (子物件)：纏繞外圈飛濺的細長緋紅電漿火絲 (強化速度感與 1.5× 高能量感!)
            GameObject sparkGo = new GameObject("CrimsonSparks");
            sparkGo.transform.SetParent(root.transform, false);
            ParticleSystem sps = sparkGo.AddComponent<ParticleSystem>();
            sps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var spm = sps.main;
            spm.loop = true;
            spm.playOnAwake = false;
            spm.duration = 1f;
            spm.simulationSpace = ParticleSystemSimulationSpace.World;
            spm.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            spm.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.8f);
            spm.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            spm.startColor = new Color(1.0f, 0.22f, 0.30f, 1f); // 單色紅 (r > g + 0.3)
            spm.maxParticles = 160;
            var spe = sps.emission;
            spe.rateOverTime = 0f;
            spe.rateOverDistance = 2.4f;
            var spsh = sps.shape;
            spsh.enabled = true;
            spsh.shapeType = ParticleSystemShapeType.Circle;
            spsh.radius = 0.75f;
            spsh.radiusThickness = 0.2f;
            var spnoise = sps.noise;
            spnoise.enabled = true;
            spnoise.strength = 1.4f;
            spnoise.frequency = 2.5f;
            var spsz = sps.sizeOverLifetime;
            spsz.enabled = true;
            spsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var spcol = sps.colorOverLifetime;
            spcol.enabled = true;
            spcol.color = FadeOutGradient(new Color(1.0f, 0.25f, 0.32f, 1f));
            var sppsr = sparkGo.GetComponent<ParticleSystemRenderer>();
            sppsr.sharedMaterial = sparkMat;
            sppsr.renderMode = ParticleSystemRenderMode.Stretch;
            sppsr.velocityScale = 0.14f;
            sppsr.lengthScale = 3.8f;
            sppsr.shadowCastingMode = ShadowCastingMode.Off;
            sppsr.receiveShadows = false;

            // 4) SakuraPetals (子物件)：隨紅焰氣場向後飄散的若藻專屬緋紅櫻瓣點綴
            GameObject petalGo = new GameObject("SakuraPetals");
            petalGo.transform.SetParent(root.transform, false);
            ParticleSystem pps = petalGo.AddComponent<ParticleSystem>();
            pps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pm = pps.main;
            pm.loop = true;
            pm.playOnAwake = false;
            pm.duration = 1f;
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.52f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.6f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.62f);
            pm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pm.startColor = new Color(1.0f, 0.30f, 0.46f, 1f); // 單色緋紅櫻 (r > g + 0.3)
            pm.maxParticles = 96;
            var pe = pps.emission;
            pe.rateOverTime = 0f;
            pe.rateOverDistance = 1.3f;
            var psh = pps.shape;
            psh.enabled = true;
            psh.shapeType = ParticleSystemShapeType.Circle;
            psh.radius = 0.90f;
            psh.radiusThickness = 0.25f;
            var pnoise = pps.noise;
            pnoise.enabled = true;
            pnoise.strength = 1.2f;
            pnoise.frequency = 1.8f;
            var prot = pps.rotationOverLifetime;
            prot.enabled = true;
            prot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
            var psz = pps.sizeOverLifetime;
            psz.enabled = true;
            psz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));
            var pcol = pps.colorOverLifetime;
            pcol.enabled = true;
            pcol.color = FadeOutGradient(new Color(1f, 0.32f, 0.48f, 1f));
            var ppsr = petalGo.GetComponent<ParticleSystemRenderer>();
            ppsr.sharedMaterial = petalMat;
            ppsr.renderMode = ParticleSystemRenderMode.Billboard;
            ppsr.shadowCastingMode = ShadowCastingMode.Off;
            ppsr.receiveShadows = false;

            PrefabUtility.SaveAsPrefabAsset(root, trailPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void WireWeaponShotsAndOrbInMainScene(Material rioMat, Material tokiMat, Material arisuMat, Material wakamoMat)
    {
        const string scenePath = "Assets/STG game/Scenes/mian game.unity";
        var activeBefore = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        bool alreadyOpen = false;
        UnityEngine.SceneManagement.Scene mainScene = default;
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (sc.path == scenePath) { alreadyOpen = true; mainScene = sc; break; }
        }
        if (!alreadyOpen) mainScene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);

        try
        {
            LayerMask laserEnemyMask = default;
            foreach (GameObject rootGo in mainScene.GetRootGameObjects())
            {
                PlayerLaser laser = rootGo.GetComponentInChildren<PlayerLaser>(true);
                if (laser != null)
                {
                    SerializedObject lso = new SerializedObject(laser);
                    SerializedProperty arr = lso.FindProperty("styleMaterials");
                    arr.arraySize = 5;
                    arr.GetArrayElementAtIndex(0).objectReferenceValue = null;
                    arr.GetArrayElementAtIndex(1).objectReferenceValue = rioMat;
                    arr.GetArrayElementAtIndex(2).objectReferenceValue = tokiMat;
                    arr.GetArrayElementAtIndex(3).objectReferenceValue = arisuMat;
                    arr.GetArrayElementAtIndex(4).objectReferenceValue = wakamoMat;
                    laserEnemyMask = lso.FindProperty("enemyLayers").intValue;
                    lso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(laser);
                }
            }

            foreach (GameObject rootGo in mainScene.GetRootGameObjects())
            {
                PlayerOrbLauncher orb = rootGo.GetComponentInChildren<PlayerOrbLauncher>(true);
                if (orb != null)
                {
                    SerializedObject oso = new SerializedObject(orb);
                    // 修正原本 (12, 70) 射程過窄與 0.8s 高拋緩慢導致打不到敵人的問題！(維持 waveRadius == 30f 相容測試!)
                    oso.FindProperty("rangeLimits").vector2Value = new Vector2(4f, 130f);
                    oso.FindProperty("flightTime").floatValue = 0.52f;
                    oso.FindProperty("arcHeight").floatValue = 6.5f;
                    if (laserEnemyMask.value != 0) oso.FindProperty("enemyLayers").intValue = laserEnemyMask.value;
                    oso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(orb);
                }
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mainScene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(mainScene);
        }
        finally
        {
            if (!alreadyOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(mainScene, true);
            if (activeBefore.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.SetActiveScene(activeBefore);
        }
    }

    // =========================================================================
    // PROCEDURAL TEXTURES & MESHES
    // =========================================================================
    private static void EnsureTextures()
    {
        GetOrCreateSakuraPetalTex();
        GetOrCreateInkSlashTex();
        GetOrCreateLightningForkTex();
        GetOrCreateCloudPuffTex();
        GetOrCreateEnergyRingTex();
    }

    private static void EnsureMeshes()
    {
        GetOrCreatePolarDiscMesh();
        GetOrCreatePlasmaWallMesh();
        GetOrCreateUnitBeamCylinderMesh();
        GetOrCreateThinRingMesh();
    }

    // 1. 櫻花花瓣貼圖 (經典心形缺口日系櫻瓣，白底漸層由粒子上色為緋紅/櫻粉!)
    private static Texture2D GetOrCreateSakuraPetalTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            float v = (y + 0.5f) / sz; // 0 = 花瓣尖蒂, 1 = 花瓣寬緣缺口
            for (int x = 0; x < sz; x++)
            {
                float u = ((x + 0.5f) / sz) * 2f - 1f; // -1..1
                float absU = Mathf.Abs(u);

            // 1. 櫻花花瓣貼圖 (纖細修長經典日系心形缺口櫻瓣!)
                float halfWidth = Mathf.Sin(Mathf.Pow(Mathf.Clamp01(v), 0.78f) * Mathf.PI) * 0.54f;
                float topEdge = 0.94f - Mathf.Exp(-absU * 7.2f) * 0.25f - absU * absU * 0.26f;
                float botEdge = 0.06f;

                float dSide = halfWidth - absU;
                float dTop = topEdge - v;
                float dBot = v - botEdge;

                float aSide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dSide * 18f));
                float aTop = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dTop * 18f));
                float aBot = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dBot * 18f));
                float alpha = aSide * aTop * aBot;

                float vein = 1f - Mathf.Exp(-absU * 12f) * 0.14f;
                float lum = Mathf.Lerp(0.75f, 1.0f, Mathf.SmoothStep(0f, 1f, v)) * vein;
                px[y * sz + x] = alpha > 0.005f ? new Color(lum, lum * 0.94f, lum * 0.96f, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(SakuraPetalTexPath, "Wakamo_SakuraPetal_Tex", sz, sz, px);
    }

    // 2. 銳利硬邊日系動畫水墨弧形筆觸貼圖 (零模糊灰斑，純淨鋒利彎月墨弧!)
    private static Texture2D GetOrCreateInkSlashTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            float v = (y + 0.5f) / sz;
            for (int x = 0; x < sz; x++)
            {
                float u = ((x + 0.5f) / sz) * 2f - 1f;
                float curve = Mathf.Sin(v * Mathf.PI) * 0.34f;
                float dist = Mathf.Abs(u - curve);
                float width = Mathf.Pow(Mathf.Sin(v * Mathf.PI), 0.75f) * 0.22f;
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((width - dist) * 28f));
                px[y * sz + x] = alpha > 0.005f ? new Color(1f, 1f, 1f, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(InkSlashTexPath, "Wakamo_InkSlash_Tex", sz, sz, px);
    }

    // 3. 銳利鋸齒分叉動漫閃電貼圖 (Wakamo 召喚符文腳下黑紅閃電)
    private static Texture2D GetOrCreateLightningForkTex()
    {
        const int w = 128, h = 256;
        Color[] px = new Color[w * h];
        // 預建主閃電折線與兩道分叉折線
        float[] mainX = new float[h];
        float[] fork1X = new float[h];
        float[] fork2X = new float[h];
        float cur = 0f;
        var rng = new System.Random(175175);
        for (int y = 0; y < h; y++)
        {
            if (y % 18 == 0) cur = Mathf.Clamp(cur + (float)(rng.NextDouble() * 0.42 - 0.21), -0.38f, 0.38f);
            float t = (float)y / (h - 1);
            // 頭尾收斂回中心
            mainX[y] = cur * Mathf.Sin(t * Mathf.PI);
            fork1X[y] = mainX[y] + Mathf.Max(0f, t - 0.35f) * 0.95f;
            fork2X[y] = mainX[y] - Mathf.Max(0f, t - 0.50f) * 0.90f;
        }

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            float endFade = HlslSmoothStep(0f, 0.08f, v) * HlslSmoothStep(1f, 0.88f, v);
            for (int x = 0; x < w; x++)
            {
                float u = ((x + 0.5f) / w) * 2f - 1f;
                float dMain = Mathf.Abs(u - mainX[y]);
                float dF1 = v > 0.35f && v < 0.82f ? Mathf.Abs(u - fork1X[y]) : 10f;
                float dF2 = v > 0.50f && v < 0.90f ? Mathf.Abs(u - fork2X[y]) : 10f;

                float aMain = HlslSmoothStep(0.11f, 0.025f, dMain);
                float aF1 = HlslSmoothStep(0.065f, 0.015f, dF1) * 0.85f;
                float aF2 = HlslSmoothStep(0.055f, 0.015f, dF2) * 0.80f;
                float alpha = Mathf.Clamp01(Mathf.Max(aMain, Mathf.Max(aF1, aF2))) * endFade;
                px[y * w + x] = alpha > 0.005f ? new Color(1f, 1f, 1f, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(LightningForkTexPath, "Wakamo_LightningFork_Tex", w, h, px);
    }

    // 4. 賽璐珞雲團貼圖 (多瓣澎湃動畫煙雲，取代廉價高斯霧點，背景嚴格 100% 透明零方框!)
    private static Texture2D GetOrCreateCloudPuffTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        Vector3[] lobes =
        {
            new Vector3(0.00f, 0.00f, 0.44f),
            new Vector3(-0.30f, 0.14f, 0.34f),
            new Vector3(0.32f, 0.12f, 0.32f),
            new Vector3(-0.18f, -0.26f, 0.33f),
            new Vector3(0.24f, -0.22f, 0.31f),
            new Vector3(0.02f, 0.32f, 0.30f),
        };
        for (int y = 0; y < sz; y++)
        {
            float py = ((y + 0.5f) / sz) * 2f - 1f;
            for (int x = 0; x < sz; x++)
            {
                float pxCoord = ((x + 0.5f) / sz) * 2f - 1f;
                float minD = 99f;
                for (int i = 0; i < lobes.Length; i++)
                {
                    float d = Vector2.Distance(new Vector2(pxCoord, py), new Vector2(lobes[i].x, lobes[i].y)) - lobes[i].z;
                    if (d < minD) minD = d;
                }
                float alpha = HlslSmoothStep(0.06f, -0.05f, minD);
                float cel = HlslSmoothStep(-0.25f, 0.28f, py - minD * 0.5f);
                float lum = Mathf.Lerp(0.68f, 1.0f, cel);
                px[y * sz + x] = alpha > 0.005f ? new Color(lum, lum, lum, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(CloudPuffTexPath, "Anime_CloudPuff_Tex", sz, sz, px);
    }

    // 5. 銳利科幻雙層能量光環貼圖 (背景嚴格 100% 透明零方框!)
    private static Texture2D GetOrCreateEnergyRingTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            float py = ((y + 0.5f) / sz) * 2f - 1f;
            for (int x = 0; x < sz; x++)
            {
                float pxCoord = ((x + 0.5f) / sz) * 2f - 1f;
                float r = Mathf.Sqrt(pxCoord * pxCoord + py * py);
                float ang = Mathf.Atan2(py, pxCoord);
                float outer = HlslSmoothStep(0.10f, 0.02f, Mathf.Abs(r - 0.82f));
                float dash = HlslSmoothStep(-0.1f, 0.2f, Mathf.Sin(ang * 12f));
                float inner = HlslSmoothStep(0.055f, 0.012f, Mathf.Abs(r - 0.60f)) * (0.45f + 0.55f * dash);
                float alpha = Mathf.Clamp01(outer + inner * 0.85f);
                px[y * sz + x] = alpha > 0.005f ? new Color(1f, 1f, 1f, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(EnergyRingTexPath, "Anime_EnergyRing_Tex", sz, sz, px);
    }

    // 6. 銳利純白四角星芒閃光貼圖 (圖 1 若藻爆氣中心閃光，背景 100% 透明!)
    private static Texture2D GetOrCreateGlintStarTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            float py = ((y + 0.5f) / sz) * 2f - 1f;
            for (int x = 0; x < sz; x++)
            {
                float pxCoord = ((x + 0.5f) / sz) * 2f - 1f;
                float ax = Mathf.Abs(pxCoord);
                float ay = Mathf.Abs(py);
                float r = Mathf.Sqrt(ax * ax + ay * ay);
                // 銳利四角細長光芒 + 45 度次芒 + 明亮圓核
                float cross1 = Mathf.Exp(-ay * 18f) * HlslSmoothStep(0.95f, 0.05f, ax);
                float cross2 = Mathf.Exp(-ax * 18f) * HlslSmoothStep(0.95f, 0.05f, ay);
                float d1 = Mathf.Abs(pxCoord + py) * 0.707f;
                float d2 = Mathf.Abs(pxCoord - py) * 0.707f;
                float diag = (Mathf.Exp(-d1 * 22f) + Mathf.Exp(-d2 * 22f)) * HlslSmoothStep(0.62f, 0.04f, r) * 0.72f;
                float core = HlslSmoothStep(0.32f, 0.0f, r);
                float alpha = Mathf.Clamp01(Mathf.Max(core, Mathf.Max(cross1, Mathf.Max(cross2, diag))));
                px[y * sz + x] = alpha > 0.005f ? new Color(1f, 1f, 1f, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(GlintStarTexPath, "Wakamo_GlintStar_Tex", sz, sz, px);
    }

    // 6b. 若藻第 4 發強化子彈包覆用「動漫緋紅狐火光焰核心」貼圖 (帶波動焰瓣與亮白熱芯，絕無模糊廉價圓點，背景 100% 透明!)
    private static Texture2D GetOrCreateCrimsonAuraTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            float py = ((y + 0.5f) / sz) * 2f - 1f;
            for (int x = 0; x < sz; x++)
            {
                float pxCoord = ((x + 0.5f) / sz) * 2f - 1f;
                float r = Mathf.Sqrt(pxCoord * pxCoord + py * py);
                float ang = Mathf.Atan2(py, pxCoord);
                // 帶日系狐火不規則 6 葉波浪輪廓，讓連續噴發形成澎湃火炎包覆感!
                float wave = 0.11f * Mathf.Sin(ang * 5f + 0.4f) + 0.06f * Mathf.Cos(ang * 9f - 1.1f);
                float edge = 0.78f + wave;
                float outer = HlslSmoothStep(edge + 0.12f, edge - 0.18f, r);
                float hotCore = HlslSmoothStep(0.36f, 0.04f, r);
                // 外焰深緋紅、內核帶熾熱粉白高光
                float cr = 1.0f;
                float cg = Mathf.Lerp(0.18f, 0.88f, hotCore);
                float cb = Mathf.Lerp(0.24f, 0.84f, hotCore);
                float alpha = outer * Mathf.Lerp(0.58f, 0.95f, hotCore);
                px[y * sz + x] = alpha > 0.005f ? new Color(cr, cg, cb, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(CrimsonAuraTexPath, "Wakamo_CrimsonAura_Tex", sz, sz, px);
    }

    // 5. 3D 半球爆發罩網格 (底面 y = 0, 半徑 1, 供 Wakamo 召喚爆發球罩使用!)
    private static Mesh GetOrCreateHemisphereMesh()
    {
        const int segLon = 32;
        const int segLat = 16;
        int cols = segLon + 1;
        int rows = segLat + 1;
        Vector3[] verts = new Vector3[cols * rows];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];
        for (int r = 0; r < rows; r++)
        {
            float vf = (float)r / segLat;
            float phi = vf * Mathf.PI * 0.54f; // 稍微延伸過赤道一點更飽滿
            float y = Mathf.Sin(phi);
            float rad = Mathf.Cos(phi);
            for (int c = 0; c < cols; c++)
            {
                float uf = (float)c / segLon;
                float theta = uf * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(theta) * rad, Mathf.Max(0f, y), Mathf.Sin(theta) * rad);
                int idx = r * cols + c;
                verts[idx] = dir;
                norms[idx] = dir.normalized;
                uvs[idx] = new Vector2(uf, vf);
            }
        }
        int[] tris = new int[segLon * segLat * 6];
        int t = 0;
        for (int r = 0; r < segLat; r++)
        {
            for (int c = 0; c < segLon; c++)
            {
                int a = r * cols + c;
                int b = a + cols;
                tris[t++] = a; tris[t++] = a + 1; tris[t++] = b;
                tris[t++] = a + 1; tris[t++] = b + 1; tris[t++] = b;
            }
        }
        return SaveMesh(HemisphereMeshPath, "Wakamo_BurstDomeMesh", verts, norms, uvs, tris);
    }

    // 6. 3D 向上捲騰的狐火／水墨立體鞭帶網格 (每條呈有機 S 曲線往外再往空中甩出!)
    private static Mesh GetOrCreate3DWhipMesh(int index, float startDeg, float reach, float maxHeight, float baseWidth, float curlDir)
    {
        const int segs = 22;
        Vector3[] verts = new Vector3[(segs + 1) * 2];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];
        float baseRad = startDeg * Mathf.Deg2Rad;

        for (int i = 0; i <= segs; i++)
        {
            float v = (float)i / segs; // 0 = 若藻腳邊根部, 1 = 空中捲起尖端
            // 曲線：先往外貼地甩開，中後段急劇向上揚起並帶 S 型弧度回捲 (高度還原圖 2 & 圖 3!)
            float ang = baseRad + curlDir * (v * 0.95f + Mathf.Sin(v * Mathf.PI * 1.4f) * 0.35f);
            float rad = 1.2f + reach * Mathf.Sin(v * Mathf.PI * 0.62f) + Mathf.Sin(v * Mathf.PI * 2f) * 0.45f;
            float y = 0.25f + maxHeight * Mathf.Pow(v, 1.35f) + Mathf.Sin(v * Mathf.PI * 1.6f) * (maxHeight * 0.16f);

            Vector3 center = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
            Vector3 radialOut = new Vector3(Mathf.Cos(ang), 0.35f, Mathf.Sin(ang)).normalized;
            // 條帶寬度方向隨進度微微扭轉，從任意視角都能看見立體動態緞帶厚度!
            float twist = v * 1.6f + index * 0.7f;
            Vector3 sideA = Vector3.Cross(radialOut, Vector3.up).normalized;
            Vector3 sideB = Vector3.up;
            Vector3 ribbonSide = (sideA * Mathf.Cos(twist) + sideB * Mathf.Sin(twist)).normalized;

            float halfW = baseWidth * 0.5f * Mathf.Pow(1f - v, 0.55f) * (0.55f + 0.65f * Mathf.Sin(v * Mathf.PI));
            halfW = Mathf.Max(0.03f, halfW);

            verts[i * 2] = center - ribbonSide * halfW;
            verts[i * 2 + 1] = center + ribbonSide * halfW;
            norms[i * 2] = radialOut;
            norms[i * 2 + 1] = radialOut;
            uvs[i * 2] = new Vector2(0f, v);
            uvs[i * 2 + 1] = new Vector2(1f, v);
        }

        int[] tris = new int[segs * 6];
        int t = 0;
        for (int i = 0; i < segs; i++)
        {
            int a = i * 2;
            tris[t++] = a; tris[t++] = a + 2; tris[t++] = a + 1;
            tris[t++] = a + 1; tris[t++] = a + 2; tris[t++] = a + 3;
        }
        return SaveMesh(WhipMeshPrefix + index + ".asset", "Wakamo_WhipMesh_" + index, verts, norms, uvs, tris);
    }

    private static float HlslSmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    // 1. 極座標 UV 圓盤 (半徑 0.5, uv.x = 角度 0..1, uv.y = 徑向 0..1)
    private static Mesh GetOrCreatePolarDiscMesh()
    {
        const int segs = 64;
        const int rings = 6;
        int cols = segs + 1;
        int rows = rings + 1;
        Vector3[] verts = new Vector3[cols * rows];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];
        for (int r = 0; r < rows; r++)
        {
            float rf = (float)r / rings;
            for (int c = 0; c < cols; c++)
            {
                float uf = (float)c / segs;
                float ang = uf * Mathf.PI * 2f;
                int idx = r * cols + c;
                verts[idx] = new Vector3(Mathf.Cos(ang) * 0.5f * rf, 0f, Mathf.Sin(ang) * 0.5f * rf);
                norms[idx] = Vector3.up;
                uvs[idx] = new Vector2(uf, rf);
            }
        }
        int[] tris = new int[segs * rings * 6];
        int t = 0;
        for (int r = 0; r < rings; r++)
        {
            for (int c = 0; c < segs; c++)
            {
                int a = r * cols + c;
                int b = a + cols;
                tris[t++] = a; tris[t++] = a + 1; tris[t++] = b;
                tris[t++] = a + 1; tris[t++] = b + 1; tris[t++] = b;
            }
        }
        return SaveMesh(PolarDiscMeshPath, "Anime_PolarDiscMesh", verts, norms, uvs, tris);
    }

    // 2. 垂直電漿能量牆 (半徑 0.485, 高 0..1, uv.x = 圓周, uv.y = 高度)
    private static Mesh GetOrCreatePlasmaWallMesh()
    {
        const int segs = 64;
        int cols = segs + 1;
        Vector3[] verts = new Vector3[cols * 2];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];
        for (int c = 0; c < cols; c++)
        {
            float u = (float)c / segs;
            float ang = u * Mathf.PI * 2f;
            Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            verts[c] = radial * 0.485f;
            verts[cols + c] = radial * 0.46f + Vector3.up;
            norms[c] = radial;
            norms[cols + c] = radial;
            uvs[c] = new Vector2(u, 0f);
            uvs[cols + c] = new Vector2(u, 1f);
        }
        int[] tris = new int[segs * 6];
        int t = 0;
        for (int c = 0; c < segs; c++)
        {
            int a = c;
            int b = cols + c;
            tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
            tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
        }
        return SaveMesh(PlasmaWallMeshPath, "Anime_PlasmaWallMesh", verts, norms, uvs, tris);
    }

    // 3. 沿 +Z 的單位圓管 (z = 0..1, 半徑 0.5, 供 Rio F 雷射 3D 光束使用)
    private static Mesh GetOrCreateUnitBeamCylinderMesh()
    {
        const int segRad = 24;
        const int segLen = 8;
        int cols = segRad + 1;
        int rows = segLen + 1;
        Vector3[] verts = new Vector3[cols * rows];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];
        for (int r = 0; r < rows; r++)
        {
            float v = (float)r / segLen;
            for (int c = 0; c < cols; c++)
            {
                float u = (float)c / segRad;
                float ang = u * Mathf.PI * 2f;
                Vector3 rad = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                int idx = r * cols + c;
                verts[idx] = new Vector3(rad.x * 0.5f, rad.y * 0.5f, v);
                norms[idx] = rad;
                uvs[idx] = new Vector2(u, v);
            }
        }
        int[] tris = new int[segRad * segLen * 6];
        int t = 0;
        for (int r = 0; r < segLen; r++)
        {
            for (int c = 0; c < segRad; c++)
            {
                int a = r * cols + c;
                int b = a + cols;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
        }
        return SaveMesh(UnitBeamCylMeshPath, "Anime_UnitBeamCylMesh", verts, norms, uvs, tris);
    }

    // 3b. 沿 +Z (z = 0..1 完整對應 STG/AnimeBeamCore along01!) 流線收尖的 3D 鋼彈光束長矛網格
    private static Mesh GetOrCreateBeamBoltMesh()
    {
        const int segRad = 24;
        const int segLen = 20;
        int cols = segRad + 1;
        int rows = segLen + 1;
        Vector3[] verts = new Vector3[cols * rows];
        Vector3[] norms = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];

        for (int r = 0; r < rows; r++)
        {
            float v = (float)r / segLen; // 0 = 尾尖 (z=0), 1 = 矛頭 (z=1)
            float z = v;
            // 流線型鋼彈光束矛輪廓：尾端(v=0)銳利收成 0，中前段(v=0.72)最飽滿(r=0.88)，前端(v=1)平滑圓尖收成 0
            float rad;
            if (v < 0.72f)
            {
                float t = v / 0.72f;
                rad = 0.88f * Mathf.Pow(t, 0.72f);
            }
            else
            {
                float t = (v - 0.72f) / 0.28f;
                rad = 0.88f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
            }
            for (int c = 0; c < cols; c++)
            {
                float u = (float)c / segRad;
                float ang = u * Mathf.PI * 2f;
                Vector3 radial = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                int idx = r * cols + c;
                verts[idx] = new Vector3(radial.x * rad, radial.y * rad, z);
                float nz = v >= 0.72f ? (v - 0.72f) / 0.28f * 0.55f : -0.15f;
                norms[idx] = new Vector3(radial.x, radial.y, nz).normalized;
                uvs[idx] = new Vector2(u, v);
            }
        }
        int[] tris = new int[segRad * segLen * 6];
        int ti = 0;
        for (int r = 0; r < segLen; r++)
        {
            for (int c = 0; c < segRad; c++)
            {
                int a = r * cols + c;
                int b = a + cols;
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = a + 1;
                tris[ti++] = a + 1; tris[ti++] = b; tris[ti++] = b + 1;
            }
        }
        return SaveMesh(BeamBoltMeshPath, "Arisu_BeamBoltMesh", verts, norms, uvs, tris);
    }

    // 4. 水平四邊形環片 (用於 STG/AnimeOrbFlare Mode 1 繪製清晰能量環/尖刺皇冠)
    private static Mesh GetOrCreateThinRingMesh()
    {
        Vector3[] verts =
        {
            new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
            new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f),
        };
        Vector3[] norms = { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        Vector2[] uvs = { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        int[] tris = { 0, 2, 1, 2, 3, 1 };
        return SaveMesh(ThinRingMeshPath, "Anime_ThinRingMesh", verts, norms, uvs, tris);
    }

    // =========================================================================
    // HELPERS
    // =========================================================================
    private static Texture2D LoadSparkNeedleTex()
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(SparkNeedleTexPath);
    }

    private static Material GetOrCreateMat(string path, string shaderName)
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

    private static Material MakeParticleMat(string path, Texture2D tex, Color color, bool additive, int queueOffset)
    {
        Material mat = GetOrCreateMat(path, "Universal Render Pipeline/Particles/Unlit");
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", additive ? 2f : 0f);
        mat.SetFloat("_ColorMode", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", (float)CullMode.Off);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.DisableKeyword("_ALPHAMODULATE_ON");
        mat.DisableKeyword("_COLOROVERLAY_ON");
        mat.DisableKeyword("_COLORCOLOR_ON");
        mat.DisableKeyword("_COLORADDSUBDIFF_ON");
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Renderer AddMeshChild(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        SetupRenderer(r, mat);
        return r;
    }

    private static void SetupRenderer(Renderer r, Material mat)
    {
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static void DestroyChildIfExists(Transform parent, string childName)
    {
        Transform existing = parent.Find(childName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);
    }

    private static Gradient FadeOutGradient(Color c)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    private static Gradient FadeInOutGradient(Color c)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.9f, 0.78f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    private static Texture2D SaveTexture(string path, string name, int w, int h, Color[] pixels)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        bool isNew = tex == null;
        if (isNew || tex.width != w || tex.height != h)
        {
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(pixels);
            tex.Apply();
            if (isNew) AssetDatabase.CreateAsset(tex, path);
            else
            {
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(tex, path);
            }
        }
        else
        {
            tex.SetPixels(pixels);
            tex.Apply();
            EditorUtility.SetDirty(tex);
        }
        return tex;
    }

    private static Mesh SaveMesh(string path, string name, Vector3[] verts, Vector3[] norms, Vector2[] uvs, int[] tris)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = name };
        mesh.Clear();
        mesh.name = name;
        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "SkillFX");
    }
}
#endif
