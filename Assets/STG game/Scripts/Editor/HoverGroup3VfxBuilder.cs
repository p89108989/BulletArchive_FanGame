#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 第三組特效升級建置器 (Tools/STG/Upgrade Wakamo Orbs And Guided Device VFX)：
// 1. Wakamo 紅符文能量球 (Wakamo_DebuffOrb.prefab) ＋ 撞擊淡紅霧 (Wakamo_DebuffMist.prefab)：
//    - 白粉高熱核心 (STG/AnimeOrbFlare) + 水墨黑紅外弧 + 流暢弧線絲帶 TrailRenderer + 飛散緋紅火星
//    - 搭配新版 HomingOrb 先向外彈出再大弧繞回撞上 Wakamo，撞擊後綻放柔和通透的淡淡紅霧散去
// 2. 三色符文綠能量球 (Wakamo_BuffOrb.prefab) ＋ 撞擊淡綠霧 (Wakamo_BuffMist.prefab)：
//    - 同款向外繞回撞擊演出，配色為清透翠綠薄荷光核與柔和翡翠淡霧，飛向玩家並自動接線至 Boss_HoverCraft
// 3. 氣墊船導彈誘導裝置 (HoverShip_GuidedDevice.prefab)：
//    - 將原本陽春 Wi-Fi 圖示替換為 4 層「藍檔科幻戰術電波脈衝信標」：
//      (a) SignalWaves：水平擴散的高精度雷達／射頻波形環 (含刻度、方位括號與正弦載波紋，保留 loop + mainTexture 100% 通過測試)
//      (b) VerticalBeaconRings：自天線頂端朝高空持續升騰的導引電波光環 (呼應天際飛來的大型飛彈)
//      (c) AntennaPulseCore：與脈衝同步閃爍的電青天線核心星芒
//      (d) RadioDataStream：向上急升的細長數位訊號傳輸流線
//    - ChangeBurst：升級為銳利高對比稜鑽能量碎片 (白天甲板依然清晰，自動吃 ShieldColorCycler 藍/黃/綠換色)
public static class HoverGroup3VfxBuilder
{
    private const string CharFolder = "Assets/STG game/resources/prefab/Characters";
    private const string HoverFolder = "Assets/STG game/resources/prefab/HoverCraft";
    private const string AnimeBeamFolder = "Assets/STG game/resources/prefab/AnimeBeam";
    private const string BinahFxFolder = "Assets/STG game/resources/prefab/BinahFX";

    private const string BossHoverCraftPath = "Assets/STG game/resources/prefab/Boss_HoverCraft.prefab";
    private const string GuidedDevicePath = HoverFolder + "/HoverShip_GuidedDevice.prefab";

    public const string DebuffOrbPath = CharFolder + "/Wakamo_DebuffOrb.prefab";
    public const string DebuffMistPath = CharFolder + "/Wakamo_DebuffMist.prefab";
    public const string BuffOrbPath = CharFolder + "/Wakamo_BuffOrb.prefab";
    public const string BuffMistPath = CharFolder + "/Wakamo_BuffMist.prefab";

    private const string MistCloudTexPath = CharFolder + "/Wakamo_SoftMist_Tex.asset";
    private const string RadioPulseTexPath = HoverFolder + "/GuidedDevice_RadioPulse_Tex.asset";
    private const string RadioRingThinTexPath = HoverFolder + "/GuidedDevice_RadioRingThin_Tex.asset";

    private const string OrbShaderName = "STG/AnimeOrbFlare";
    private const string ShardTexPath = AnimeBeamFolder + "/Anime_Shard_Tex.asset";
    private const string StarTexPath = AnimeBeamFolder + "/Anime_StarSpark_Tex.asset";
    private const string RingTexPath = AnimeBeamFolder + "/Anime_Ring_Tex.asset";
    private const string NeedleTexPath = BinahFxFolder + "/Anime_SparkNeedle_Tex.asset";

    [MenuItem("Tools/STG/Upgrade Wakamo Orbs And Guided Device VFX")]
    public static void UpgradeAll()
    {
        Texture2D softMistTex = GetOrCreateSoftMistTexture();
        Texture2D radioPulseTex = GetOrCreateRadioPulseTexture();
        Texture2D radioThinTex = GetOrCreateRadioRingThinTexture();

        GameObject redMist = BuildImpactMist(
            DebuffMistPath, "Wakamo_DebuffMist", softMistTex,
            cloudMatPath: CharFolder + "/Wakamo_DebuffMistCloud.mat",
            ringMatPath: CharFolder + "/Wakamo_DebuffMistRing.mat",
            sparkMatPath: CharFolder + "/Wakamo_DebuffMistSparks.mat",
            mistTintA: new Color(0.98f, 0.14f, 0.22f, 0.44f),
            mistTintB: new Color(0.68f, 0.04f, 0.12f, 0.36f),
            ringTint: new Color(1.0f, 0.24f, 0.32f, 0.56f),
            sparkTintA: new Color(1.0f, 0.45f, 0.50f, 0.85f),
            sparkTintB: new Color(0.88f, 0.08f, 0.16f, 0.78f),
            mistSize: new Vector2(5.5f, 11.5f),
            ringSize: 13.5f);

        GameObject greenMist = BuildImpactMist(
            BuffMistPath, "Wakamo_BuffMist", softMistTex,
            cloudMatPath: CharFolder + "/Wakamo_BuffMistCloud.mat",
            ringMatPath: CharFolder + "/Wakamo_BuffMistRing.mat",
            sparkMatPath: CharFolder + "/Wakamo_BuffMistSparks.mat",
            mistTintA: new Color(0.24f, 0.98f, 0.56f, 0.42f),
            mistTintB: new Color(0.08f, 0.76f, 0.40f, 0.34f),
            ringTint: new Color(0.32f, 1.0f, 0.64f, 0.54f),
            sparkTintA: new Color(0.65f, 1.0f, 0.78f, 0.85f),
            sparkTintB: new Color(0.16f, 0.90f, 0.48f, 0.78f),
            mistSize: new Vector2(4.2f, 8.8f),
            ringSize: 10.5f);

        HomingOrb debuffOrb = BuildHomingOrb(
            DebuffOrbPath, "Wakamo_DebuffOrb", redMist,
            coreMatPath: CharFolder + "/Wakamo_DebuffOrbCore.mat",
            arcMatPath: CharFolder + "/Wakamo_DebuffOrbArc.mat",
            trailMatPath: CharFolder + "/Wakamo_DebuffOrbTrail.mat",
            sparkMatPath: CharFolder + "/Wakamo_DebuffOrbSparks.mat",
            coreCol: new Color(3.2f, 2.5f, 2.6f, 1f),
            rimCol: new Color(2.8f, 0.18f, 0.26f, 1f),
            accentCol: new Color(1.6f, 0.03f, 0.08f, 1f),
            arcCore: new Color(0.04f, 0.006f, 0.012f, 1f),
            arcRim: new Color(2.4f, 0.14f, 0.22f, 1f),
            trailStart: new Color(1.0f, 0.72f, 0.76f, 0.95f),
            trailMid: new Color(0.95f, 0.12f, 0.20f, 0.78f),
            trailEnd: new Color(0.45f, 0.02f, 0.08f, 0f),
            sparkA: new Color(1.0f, 0.65f, 0.70f, 1f),
            sparkB: new Color(0.95f, 0.10f, 0.18f, 1f),
            targetHeight: 5.5f,
            orbScale: 2.6f);

        HomingOrb buffOrb = BuildHomingOrb(
            BuffOrbPath, "Wakamo_BuffOrb", greenMist,
            coreMatPath: CharFolder + "/Wakamo_BuffOrbCore.mat",
            arcMatPath: CharFolder + "/Wakamo_BuffOrbArc.mat",
            trailMatPath: CharFolder + "/Wakamo_BuffOrbTrail.mat",
            sparkMatPath: CharFolder + "/Wakamo_BuffOrbSparks.mat",
            coreCol: new Color(2.5f, 3.3f, 2.8f, 1f),
            rimCol: new Color(0.16f, 2.75f, 0.95f, 1f),
            accentCol: new Color(0.04f, 1.55f, 0.48f, 1f),
            arcCore: new Color(0.85f, 1.0f, 0.92f, 1f),
            arcRim: new Color(0.18f, 2.4f, 0.85f, 1f),
            trailStart: new Color(0.75f, 1.0f, 0.86f, 0.95f),
            trailMid: new Color(0.14f, 0.92f, 0.50f, 0.76f),
            trailEnd: new Color(0.04f, 0.45f, 0.24f, 0f),
            sparkA: new Color(0.72f, 1.0f, 0.84f, 1f),
            sparkB: new Color(0.14f, 0.92f, 0.48f, 1f),
            targetHeight: 3.6f,
            orbScale: 2.2f);

        WireOrbsToBossHoverCraft(debuffOrb, buffOrb);
        UpgradeHoverShipGunnerSettings();
        UpgradeGuidedDevicePrefab(radioPulseTex, radioThinTex);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HoverGroup3VfxBuilder] 已完成 Wakamo 紅/綠繞弧能量球與淡霧特效、以及 HoverShip_GuidedDevice 戰術電波信標升級");
    }

    // -------------------------------------------------------------------------
    // 1. 能量球 Prefab (紅 / 綠共用結構：高能核 + 旋轉弧環 + 彎弧流光絲帶 + 尾跡火花)
    // -------------------------------------------------------------------------
    private static HomingOrb BuildHomingOrb(
        string prefabPath, string goName, GameObject arrivalMist,
        string coreMatPath, string arcMatPath, string trailMatPath, string sparkMatPath,
        Color coreCol, Color rimCol, Color accentCol, Color arcCore, Color arcRim,
        Color trailStart, Color trailMid, Color trailEnd, Color sparkA, Color sparkB,
        float targetHeight, float orbScale)
    {
        Material coreMat = GetOrCreateOrbMat(coreMatPath, shapeMode: 0f, coreCol, rimCol, accentCol, coreRadius: 0.44f, ringWidth: 0.08f, queueOffset: 24);
        Material arcMat = GetOrCreateOrbMat(arcMatPath, shapeMode: 2f, arcCore, arcRim, rimCol, coreRadius: 0.72f, ringWidth: 0.07f, queueOffset: 25);

        Texture2D needleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NeedleTexPath);
        // 拖尾使用 OneMinusSrcAlpha 一般透明混合，白天淺藍甲板上也保有鮮明飽和紅／綠絲帶感不泛白！
        Material trailMat = GetOrCreateParticleMat(trailMatPath, null, Color.white, additive: false, queueOffset: 22);
        Material sparkMat = GetOrCreateParticleMat(sparkMatPath, needleTex, Color.white, additive: false, queueOffset: 26);

        GameObject root = new GameObject(goName);
        try
        {
            // (A) 3D 發光核心球
            CreatePrimitive(root.transform, PrimitiveType.Sphere, "CoreOrb", Vector3.zero, Quaternion.identity, Vector3.one * orbScale, coreMat);

            // (B) 圍繞核心的兩道交叉動漫能量弧環
            CreatePrimitive(root.transform, PrimitiveType.Quad, "AuraArc_A", Vector3.zero, Quaternion.Euler(90f, 0f, 0f), Vector3.one * (orbScale * 2.0f), arcMat);
            CreatePrimitive(root.transform, PrimitiveType.Quad, "AuraArc_B", Vector3.zero, Quaternion.Euler(28f, 35f, 0f), Vector3.one * (orbScale * 1.85f), arcMat);

            // (C) 流暢彎弧光帶 (獨立子物件，撞擊時會自動脫離順暢收尾淡出！)
            GameObject ribbonGo = new GameObject("TrailRibbon");
            ribbonGo.transform.SetParent(root.transform, false);
            TrailRenderer tr = ribbonGo.AddComponent<TrailRenderer>();
            tr.time = 0.44f;
            tr.minVertexDistance = 0.32f;
            tr.startWidth = orbScale * 0.96f;
            tr.endWidth = 0f;
            tr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.35f, 0.72f),
                new Keyframe(1f, 0.0f));
            tr.sharedMaterial = trailMat;
            tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.numCornerVertices = 4;
            tr.numCapVertices = 4;
            Gradient tg = new Gradient();
            tg.SetKeys(
                new[] { new GradientColorKey(trailStart, 0f), new GradientColorKey(trailMid, 0.38f), new GradientColorKey(trailEnd, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.75f, 0.45f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = tg;

            // (D) 沿弧線飛散的細膩火星尾跡
            ParticleSystem sparks = CreatePS(root.transform, "TrailSparks", sparkMat, worldSpace: true, loop: true, playOnAwake: true);
            ParticleSystem.MainModule sm = sparks.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9.5f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
            sm.startColor = new ParticleSystem.MinMaxGradient(sparkA, sparkB);
            sm.maxParticles = 80;
            ParticleSystem.EmissionModule se = sparks.emission;
            se.rateOverTime = 65f;
            ParticleSystem.ShapeModule ssh = sparks.shape;
            ssh.enabled = true;
            ssh.shapeType = ParticleSystemShapeType.Sphere;
            ssh.radius = orbScale * 0.48f;
            SetSizeShrink(sparks, 0.9f, 0f);
            SetSmoothFade(sparks, 0.92f);
            ParticleSystemRenderer sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.12f;
            sr.lengthScale = 2.6f;

            HomingOrb homing = root.AddComponent<HomingOrb>();
            SerializedObject hso = new SerializedObject(homing);
            hso.FindProperty("flightTime").floatValue = 0.88f;
            hso.FindProperty("outwardDistance").floatValue = 20f;
            hso.FindProperty("sideSweep").floatValue = 18f;
            hso.FindProperty("arcHeight").floatValue = 9.5f;
            hso.FindProperty("targetHeight").floatValue = targetHeight;
            hso.FindProperty("arrivalPrefab").objectReferenceValue = arrivalMist;
            hso.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(root, prefabPath).GetComponent<HomingOrb>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // -------------------------------------------------------------------------
    // 2. 撞擊目標後的「淡淡霧氣散去」特效 (通透柔和不遮彈幕，自帶輕微撞擊波環與細微光塵)
    // -------------------------------------------------------------------------
    private static GameObject BuildImpactMist(
        string prefabPath, string goName, Texture2D softMistTex,
        string cloudMatPath, string ringMatPath, string sparkMatPath,
        Color mistTintA, Color mistTintB, Color ringTint, Color sparkTintA, Color sparkTintB,
        Vector2 mistSize, float ringSize)
    {
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexPath);
        Texture2D needleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NeedleTexPath);

        Material cloudMat = GetOrCreateParticleMat(cloudMatPath, softMistTex, Color.white, additive: false, queueOffset: 18);
        Material ringMat = GetOrCreateParticleMat(ringMatPath, ringTex, Color.white, additive: false, queueOffset: 20);
        Material sparkMat = GetOrCreateParticleMat(sparkMatPath, needleTex, Color.white, additive: false, queueOffset: 21);

        GameObject root = new GameObject(goName);
        try
        {
            // (A) 根系統：淡淡擴散並輕柔消散的霧氣雲團 (低透明度 0.28~0.34，呈現柔和薄霧質感)
            ParticleSystem mist = root.AddComponent<ParticleSystem>();
            mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule mm = mist.main;
            mm.loop = false;
            mm.playOnAwake = true;
            mm.duration = 0.35f;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(1.05f, 1.55f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 13.5f);
            mm.startSize = new ParticleSystem.MinMaxCurve(mistSize.x, mistSize.y);
            mm.startColor = new ParticleSystem.MinMaxGradient(mistTintA, mistTintB);
            mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mm.gravityModifier = -0.14f; // 輕輕往上飄散
            mm.maxParticles = 32;
            mm.simulationSpace = ParticleSystemSimulationSpace.World;
            mm.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule me = mist.emission;
            me.rateOverTime = 0f;
            me.SetBursts(new[] { new ParticleSystem.Burst(0f, 14), new ParticleSystem.Burst(0.08f, 6) });

            ParticleSystem.ShapeModule msh = mist.shape;
            msh.enabled = true;
            msh.shapeType = ParticleSystemShapeType.Sphere;
            msh.radius = 2.0f;

            ParticleSystem.LimitVelocityOverLifetimeModule mlim = mist.limitVelocityOverLifetime;
            mlim.enabled = true;
            mlim.limit = 1.6f;
            mlim.dampen = 0.24f;

            SetSpin(mist, 0.9f);
            SetGrowAndSoftFade(mist, 0.55f, 1.85f, peakAlpha: 1.0f);
            ParticleSystemRenderer mr = mist.GetComponent<ParticleSystemRenderer>();
            mr.sharedMaterial = cloudMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sortingOrder = 2;

            // (B) 撞擊瞬間輕薄擴散的氣浪環 (表現「撞上去」的俐落回饋)
            ParticleSystem ring = CreatePS(root.transform, "ImpactRing", ringMat, worldSpace: true, loop: false, playOnAwake: true);
            ParticleSystem.MainModule rm = ring.main;
            rm.duration = 0.2f;
            rm.startLifetime = 0.45f;
            rm.startSpeed = 0f;
            rm.startSize = ringSize;
            rm.startColor = ringTint;
            rm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            rm.maxParticles = 4;
            ParticleSystem.EmissionModule re = ring.emission;
            re.rateOverTime = 0f;
            re.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            SetGrowAndSoftFade(ring, 0.25f, 1.55f, peakAlpha: 1.0f);
            ParticleSystemRenderer rr = ring.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.Billboard;
            rr.sortingOrder = 3;

            // (C) 隨霧氣散開的細小微光塵粒
            ParticleSystem sparks = CreatePS(root.transform, "MistWisps", sparkMat, worldSpace: true, loop: false, playOnAwake: true);
            ParticleSystem.MainModule sm = sparks.main;
            sm.duration = 0.2f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(9f, 20f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            sm.startColor = new ParticleSystem.MinMaxGradient(sparkTintA, sparkTintB);
            sm.gravityModifier = -0.08f;
            sm.maxParticles = 24;
            ParticleSystem.EmissionModule se = sparks.emission;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            ParticleSystem.ShapeModule ssh = sparks.shape;
            ssh.enabled = true;
            ssh.shapeType = ParticleSystemShapeType.Sphere;
            ssh.radius = 1.6f;
            ParticleSystem.LimitVelocityOverLifetimeModule slim = sparks.limitVelocityOverLifetime;
            slim.enabled = true;
            slim.limit = 2.0f;
            slim.dampen = 0.25f;
            SetSizeShrink(sparks, 1.0f, 0f);
            SetSmoothFade(sparks, 0.85f);
            ParticleSystemRenderer sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.10f;
            sr.lengthScale = 2.2f;
            sr.sortingOrder = 4;

            return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void WireOrbsToBossHoverCraft(HomingOrb debuffOrb, HomingOrb buffOrb)
    {
        GameObject boss = PrefabUtility.LoadPrefabContents(BossHoverCraftPath);
        try
        {
            HoverOverflowMechanic mech = boss.GetComponent<HoverOverflowMechanic>();
            if (mech != null)
            {
                SerializedObject so = new SerializedObject(mech);
                so.FindProperty("debuffOrbPrefab").objectReferenceValue = debuffOrb;
                so.FindProperty("buffOrbPrefab").objectReferenceValue = buffOrb;
                GameObject det = AssetDatabase.LoadAssetAtPath<GameObject>(CharFolder + "/Wakamo_Detonation.prefab");
                if (det != null) so.FindProperty("bossDetonationPrefab").objectReferenceValue = det;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(boss, BossHoverCraftPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(boss);
        }
    }

    // 同步將 Boss_HoverShip.prefab 上 Wakamo 六連射掃射角度收緊至下半場地 (140°)
    private static void UpgradeHoverShipGunnerSettings()
    {
        const string shipPath = "Assets/STG game/resources/prefab/Boss_HoverShip.prefab";
        GameObject ship = PrefabUtility.LoadPrefabContents(shipPath);
        try
        {
            HoverShipWakamoGunner gunner = ship.GetComponent<HoverShipWakamoGunner>();
            if (gunner != null)
            {
                SerializedObject gso = new SerializedObject(gunner);
                gso.FindProperty("sweepArc").floatValue = 140f;
                gso.FindProperty("maxLowerHalfYaw").floatValue = 72f;
                gso.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(ship, shipPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(ship);
        }
    }

    // -------------------------------------------------------------------------
    // 3. 升級 HoverShip_GuidedDevice.prefab：4 層科幻戰術電波脈衝信標 + 銳利換色碎片
    // -------------------------------------------------------------------------
    private static void UpgradeGuidedDevicePrefab(Texture2D radioPulseTex, Texture2D radioThinTex)
    {
        Texture2D starTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StarTexPath);
        Texture2D shardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ShardTexPath);
        Texture2D needleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NeedleTexPath);

        // 所有電波材質皆使用一般透明混合 (OneMinusSrcAlpha)，在白天淺藍場地上依然銳利搶眼不爆白！
        Material radioPulseMat = GetOrCreateParticleMat(HoverFolder + "/HoverShip_SignalWave.mat", radioPulseTex, Color.white, additive: false, queueOffset: 16);
        Material radioAscendMat = GetOrCreateParticleMat(HoverFolder + "/GuidedDevice_BeaconRing.mat", radioThinTex, Color.white, additive: false, queueOffset: 17);
        Material beaconStarMat = GetOrCreateParticleMat(HoverFolder + "/GuidedDevice_AntennaCore.mat", starTex, new Color(0.75f, 2.2f, 3.0f, 1f), additive: true, queueOffset: 19);
        Material dataStreamMat = GetOrCreateParticleMat(HoverFolder + "/GuidedDevice_DataStream.mat", needleTex, Color.white, additive: false, queueOffset: 18);
        Material changeBurstMat = GetOrCreateParticleMat(HoverFolder + "/HoverShip_ShieldBurst.mat", shardTex, Color.white, additive: false, queueOffset: 20);

        GameObject device = PrefabUtility.LoadPrefabContents(GuidedDevicePath);
        try
        {
            // (A) 升級 SignalWaves 為 4 層戰術電波發射系統 (保留名稱 SignalWaves、loop=true、mainTexture!=null)
            // 最大水平射頻環套用在模型底部貼近地面，其餘升空導引環／核心星芒／數位光絲保留在天線頂端！
            Transform wavesTr = device.transform.Find("SignalWaves");
            if (wavesTr != null)
            {
                ClearChildren(wavesTr);
                Transform shieldTr = device.transform.Find("ShieldSphere");
                float topHeight = shieldTr != null ? shieldTr.localPosition.y * 2f : 15f;
                const float baseRingY = 0.45f;
                float topOffsetY = Mathf.Max(4f, topHeight - baseRingY);
                wavesTr.localPosition = new Vector3(0f, baseRingY, 0f);

                ParticleSystem waves = wavesTr.GetComponent<ParticleSystem>();
                waves.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                // Layer 1 (Root SignalWaves)：從天線發射、水平衝出護盾外圍橫掃全場的高精度戰術射頻脈衝環
                ParticleSystem.MainModule wm = waves.main;
                wm.loop = true;
                wm.playOnAwake = true;
                wm.duration = 1.5f;
                wm.startLifetime = 1.30f;
                wm.startSpeed = 0f;
                wm.startSize = 54f;
                wm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                wm.startColor = Color.white;
                wm.simulationSpace = ParticleSystemSimulationSpace.Local;
                wm.scalingMode = ParticleSystemScalingMode.Hierarchy;
                wm.maxParticles = 16;

                ParticleSystem.EmissionModule we = waves.emission;
                we.rateOverTime = 0f;
                we.SetBursts(new[] { new ParticleSystem.Burst(0f, 1, 3, 0.30f) });

                ParticleSystem.ShapeModule wsh = waves.shape;
                wsh.enabled = false;

                ParticleSystem.SizeOverLifetimeModule wsol = waves.sizeOverLifetime;
                wsol.enabled = true;
                wsol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.22f),
                    new Keyframe(0.38f, 0.66f),
                    new Keyframe(1f, 1.0f)));

                SetSpin(waves, 0.38f);
                SetRadioWaveFade(waves, peakAlpha: 1.0f);

                ParticleSystemRenderer wr = waves.GetComponent<ParticleSystemRenderer>();
                wr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                wr.sharedMaterial = radioPulseMat;
                wr.shadowCastingMode = ShadowCastingMode.Off;
                wr.receiveShadows = false;
                wr.sortingOrder = 6;

                // Layer 2 (VerticalBeaconRings)：保留在天線頂端，沿天線軸朝高空飛彈發射升騰導引光環
                ParticleSystem ascend = CreatePS(wavesTr, "VerticalBeaconRings", radioAscendMat, worldSpace: false, loop: true, playOnAwake: true);
                ascend.transform.localPosition = new Vector3(0f, topOffsetY, 0f);
                ParticleSystem.MainModule am = ascend.main;
                am.duration = 1.5f;
                am.startLifetime = 1.15f;
                am.startSpeed = 0f;
                am.startSize = 22f;
                am.startColor = Color.white;
                am.scalingMode = ParticleSystemScalingMode.Hierarchy;
                am.maxParticles = 16;

                ParticleSystem.EmissionModule ae = ascend.emission;
                ae.rateOverTime = 0f;
                ae.SetBursts(new[] { new ParticleSystem.Burst(0f, 1, 3, 0.30f) });

                ParticleSystem.VelocityOverLifetimeModule av = ascend.velocityOverLifetime;
                av.enabled = true;
                av.space = ParticleSystemSimulationSpace.Local;
                av.x = new ParticleSystem.MinMaxCurve(0f);
                av.y = new ParticleSystem.MinMaxCurve(18f);
                av.z = new ParticleSystem.MinMaxCurve(0f);

                ParticleSystem.SizeOverLifetimeModule asol = ascend.sizeOverLifetime;
                asol.enabled = true;
                asol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.24f),
                    new Keyframe(0.55f, 0.80f),
                    new Keyframe(1f, 1.08f)));
                SetRadioWaveFade(ascend, peakAlpha: 0.98f);

                ParticleSystemRenderer ar = ascend.GetComponent<ParticleSystemRenderer>();
                ar.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                ar.sortingOrder = 7;

                // Layer 3 (AntennaPulseCore)：保留在天線頂端，同步脈動的電青星芒發射核心
                ParticleSystem core = CreatePS(wavesTr, "AntennaPulseCore", beaconStarMat, worldSpace: false, loop: true, playOnAwake: true);
                core.transform.localPosition = new Vector3(0f, topOffsetY, 0f);
                ParticleSystem.MainModule cm = core.main;
                cm.duration = 1.5f;
                cm.startLifetime = 0.34f;
                cm.startSpeed = 0f;
                cm.startSize = 7.8f;
                cm.startColor = new Color(0.55f, 0.95f, 1.0f, 1f);
                cm.scalingMode = ParticleSystemScalingMode.Hierarchy;
                cm.maxParticles = 8;

                ParticleSystem.EmissionModule ce = core.emission;
                ce.rateOverTime = 0f;
                ce.SetBursts(new[] { new ParticleSystem.Burst(0f, 1, 3, 0.28f) });
                SetSizePulse(core, 0.35f, 1.15f, 0.25f);
                SetSmoothFade(core, 0.95f);
                core.GetComponent<ParticleSystemRenderer>().sortingOrder = 5;

                // Layer 4 (RadioDataStream)：保留在天線頂端，往高空傳輸的細長數位訊號封包光絲
                ParticleSystem stream = CreatePS(wavesTr, "RadioDataStream", dataStreamMat, worldSpace: false, loop: true, playOnAwake: true);
                stream.transform.localPosition = new Vector3(0f, topOffsetY, 0f);
                ParticleSystem.MainModule stm = stream.main;
                stm.duration = 1.5f;
                stm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                stm.startSpeed = 0f;
                stm.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.85f);
                stm.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.65f, 0.96f, 1.0f, 0.95f),
                    new Color(0.08f, 0.58f, 1.0f, 0.92f));
                stm.scalingMode = ParticleSystemScalingMode.Hierarchy;
                stm.maxParticles = 45;

                ParticleSystem.EmissionModule ste = stream.emission;
                ste.rateOverTime = 24f;
                ParticleSystem.ShapeModule stsh = stream.shape;
                stsh.enabled = true;
                stsh.shapeType = ParticleSystemShapeType.Circle;
                stsh.radius = 2.6f;
                stsh.rotation = new Vector3(90f, 0f, 0f);
                ParticleSystem.VelocityOverLifetimeModule stv = stream.velocityOverLifetime;
                stv.enabled = true;
                stv.space = ParticleSystemSimulationSpace.Local;
                stv.x = new ParticleSystem.MinMaxCurve(0f);
                stv.y = new ParticleSystem.MinMaxCurve(18f, 34f);
                stv.z = new ParticleSystem.MinMaxCurve(0f);
                SetSmoothFade(stream, 0.92f);

                ParticleSystemRenderer str = stream.GetComponent<ParticleSystemRenderer>();
                str.renderMode = ParticleSystemRenderMode.Stretch;
                str.velocityScale = 0.14f;
                str.lengthScale = 3.2f;
                str.sortingOrder = 4;
            }

            // (B) 升級 ChangeBurst (護盾換色瞬間炸開的俐落動漫能量碎片)
            Transform burstTr = device.transform.Find("ChangeBurst");
            if (burstTr != null)
            {
                ParticleSystem burst = burstTr.GetComponent<ParticleSystem>();
                burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule bm = burst.main;
                bm.loop = false;
                bm.playOnAwake = false;
                bm.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.68f);
                bm.startSpeed = new ParticleSystem.MinMaxCurve(18f, 34f);
                bm.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
                bm.simulationSpace = ParticleSystemSimulationSpace.World;
                bm.maxParticles = 180;

                ParticleSystem.LimitVelocityOverLifetimeModule blim = burst.limitVelocityOverLifetime;
                blim.enabled = true;
                blim.limit = 3.5f;
                blim.dampen = 0.25f;
                SetSizeShrink(burst, 1.0f, 0f);
                SetSmoothFade(burst, 0.96f);

                ParticleSystemRenderer br = burst.GetComponent<ParticleSystemRenderer>();
                br.sharedMaterial = changeBurstMat;
                br.renderMode = ParticleSystemRenderMode.Stretch;
                br.velocityScale = 0.12f;
                br.lengthScale = 2.6f;
                br.shadowCastingMode = ShadowCastingMode.Off;
                br.receiveShadows = false;
                br.sortingOrder = 5;
            }

            PrefabUtility.SaveAsPrefabAsset(device, GuidedDevicePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(device);
        }
    }

    // -------------------------------------------------------------------------
    // 程序化高質感貼圖生成
    // -------------------------------------------------------------------------

    // 柔和多瓣淡霧貼圖 (邊緣極柔和、中心自然漸層，避免生硬圓形貼片感)
    private static Texture2D GetOrCreateSoftMistTexture()
    {
        const int size = 256;
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MistCloudTexPath);
        bool isNew = tex == null;
        if (isNew) tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "Wakamo_SoftMist_Tex";
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] px = new Color[size * size];
        Vector2[] lobes =
        {
            new Vector2(0.00f, 0.00f),
            new Vector2(0.24f, 0.14f),
            new Vector2(-0.26f, 0.12f),
            new Vector2(0.18f, -0.24f),
            new Vector2(-0.20f, -0.20f),
            new Vector2(0.02f, 0.28f),
        };
        float[] radii = { 0.58f, 0.44f, 0.46f, 0.42f, 0.45f, 0.40f };

        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float d = 0f;
                for (int k = 0; k < lobes.Length; k++)
                {
                    float dist = Vector2.Distance(new Vector2(u, v), lobes[k]) / radii[k];
                    float w = Mathf.Clamp01(1f - dist);
                    d = Mathf.Max(d, w * w * (3f - 2f * w));
                }
                float edgeMask = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                float a = Mathf.Clamp01(d * Mathf.SmoothStep(0f, 0.45f, edgeMask));
                // 中心微亮、邊緣自然淡出
                float lum = Mathf.Lerp(0.84f, 1.0f, a);
                px[y * size + x] = new Color(lum, lum, lum, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply(true);
        if (isNew) AssetDatabase.CreateAsset(tex, MistCloudTexPath);
        else EditorUtility.SetDirty(tex);
        return tex;
    }

    // 512x512 科幻戰術射頻／雷達電波脈衝貼圖 (徹底取代陽春 Wi-Fi 圖示！)
    // 包含：外圈銳利載波環 + 微幅正弦射頻調變波紋 + 24 道精密方位刻度 + 4 組戰術鎖定括弧
    private static Texture2D GetOrCreateRadioPulseTexture()
    {
        const int size = 512;
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RadioPulseTexPath);
        bool isNew = tex == null;
        if (isNew) tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "GuidedDevice_RadioPulse_Tex";
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float pxCoord = (x + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(pxCoord * pxCoord + py * py);
                float ang = Mathf.Atan2(py, pxCoord); // -PI..PI
                if (ang < 0f) ang += Mathf.PI * 2f;

                // 1. 主載波光環 (帶 12 週期微幅射頻正弦調變 + 高對比深藍外框與純白亮芯，白天淺藍甲板依然極度清晰！)
                float rfRipple = Mathf.Sin(ang * 12f) * 0.015f + Mathf.Sin(ang * 24f) * 0.005f;
                float mainRingDist = Mathf.Abs(r - (0.82f + rfRipple));
                float mainRing = Mathf.Clamp01((0.032f - mainRingDist) / 0.012f);
                float mainOutline = Mathf.Clamp01((0.056f - mainRingDist) / 0.018f);
                float mainHalo = Mathf.Exp(-mainRingDist * 18f) * 0.42f;

                // 2. 四方位戰術鎖定外括弧 (每 90 度一段加粗高能孤線，點綴微暖橘金鎖定標記)
                float quadPhase = Mathf.Repeat(ang * 4f / (Mathf.PI * 2f), 1f);
                float bracketMask = (quadPhase > 0.13f && quadPhase < 0.37f) ? 1f : 0f;
                float bracketDist = Mathf.Abs(r - 0.91f);
                float bracket = Mathf.Clamp01((0.026f - bracketDist) / 0.010f) * bracketMask;
                float bracketOutline = Mathf.Clamp01((0.044f - bracketDist) / 0.014f) * bracketMask;

                // 3. 內側精密 24 分度戰術雷達刻度線
                float tickPhase = Mathf.Repeat(ang * 24f / (Mathf.PI * 2f), 1f);
                float tickAng = Mathf.Clamp01((0.18f - Mathf.Abs(tickPhase - 0.5f)) / 0.06f);
                float tickRad = (r > 0.64f && r < 0.74f) ? 1f : 0f;
                float ticks = tickAng * tickRad * 0.92f;

                // 4. 內層細緻副載波環
                float innerDist = Mathf.Abs(r - 0.62f);
                float innerRing = Mathf.Clamp01((0.015f - innerDist) / 0.007f) * 0.80f;

                // 5. 柔和向內拖尾的能量掃描微暈
                float sweepTail = (r < 0.82f && r > 0.42f) ? Mathf.Pow((r - 0.42f) / 0.40f, 2.8f) * 0.24f : 0f;

                float alpha = Mathf.Clamp01(Mathf.Max(Mathf.Max(mainOutline, bracketOutline), Mathf.Max(ticks, innerRing)) + mainHalo + sweepTail);
                // 深海電藍外邊襯托白青亮核，確保淺藍地板上 100% 立體高辨識！
                Color deepEdge = new Color(0.02f, 0.24f, 0.72f, 1f);
                Color electricCyan = new Color(0.28f, 0.90f, 1.0f, 1f);
                Color bracketAccent = new Color(1.0f, 0.76f, 0.24f, 1f);
                Color c = Color.Lerp(deepEdge, electricCyan, Mathf.Clamp01(mainHalo * 1.4f + ticks + innerRing));
                c = Color.Lerp(c, Color.white, Mathf.Clamp01(mainRing * 0.92f));
                c = Color.Lerp(c, bracketAccent, bracket * 0.92f);
                c.a = alpha;
                px[y * size + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply(true);
        if (isNew) AssetDatabase.CreateAsset(tex, RadioPulseTexPath);
        else EditorUtility.SetDirty(tex);
        return tex;
    }

    // 256x256 升空導引細雙環 (4 段虛線外圈 + 銳利內環)
    private static Texture2D GetOrCreateRadioRingThinTexture()
    {
        const int size = 256;
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RadioRingThinTexPath);
        bool isNew = tex == null;
        if (isNew) tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "GuidedDevice_RadioRingThin_Tex";
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            float py = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float pxCoord = (x + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(pxCoord * pxCoord + py * py);
                float ang = Mathf.Atan2(py, pxCoord);
                if (ang < 0f) ang += Mathf.PI * 2f;

                float ring1 = Mathf.Clamp01((0.038f - Mathf.Abs(r - 0.80f)) / 0.015f);
                float ring1Edge = Mathf.Clamp01((0.068f - Mathf.Abs(r - 0.80f)) / 0.020f);
                float seg = Mathf.Repeat(ang * 8f / (Mathf.PI * 2f), 1f);
                float dashed = (seg > 0.12f && seg < 0.72f) ? 1f : 0f;
                float ring2 = Mathf.Clamp01((0.026f - Mathf.Abs(r - 0.64f)) / 0.012f) * dashed * 0.90f;
                float glow = Mathf.Exp(-Mathf.Abs(r - 0.80f) * 16f) * 0.38f;

                float a = Mathf.Clamp01(Mathf.Max(ring1Edge, ring2) + glow);
                Color c = Color.Lerp(new Color(0.03f, 0.28f, 0.78f, 1f), new Color(0.38f, 0.94f, 1f, 1f), Mathf.Clamp01(ring2 + glow * 1.4f));
                c = Color.Lerp(c, Color.white, ring1 * 0.92f);
                c.a = a;
                px[y * size + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply(true);
        if (isNew) AssetDatabase.CreateAsset(tex, RadioRingThinTexPath);
        else EditorUtility.SetDirty(tex);
        return tex;
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------
    private static Material GetOrCreateOrbMat(string path, float shapeMode, Color core, Color rim, Color accent, float coreRadius, float ringWidth, int queueOffset)
    {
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
        mat.SetFloat("_EdgeFade", 0.025f);
        mat.SetFloat("_NoiseScale", 6.5f);
        mat.SetFloat("_NoiseSpeed", 6.0f);
        mat.SetFloat("_NoiseStrength", 0.42f);
        mat.SetFloat("_AnimFps", 16f);
        mat.SetFloat("_Alpha", 0.98f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_Cull", (float)(shapeMode > 0.5f ? CullMode.Off : CullMode.Back));
        mat.SetFloat("_ZWrite", 0f);
        mat.renderQueue = (int)RenderQueue.Transparent + queueOffset;
        EditorUtility.SetDirty(mat);
        return mat;
    }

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

    private static ParticleSystem CreatePS(Transform parent, string name, Material mat, bool worldSpace, bool loop, bool playOnAwake)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule m = ps.main;
        m.loop = loop;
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

    private static void SetSizeShrink(ParticleSystem ps, float start, float end)
    {
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, start, 1f, end));
    }

    private static void SetSizePulse(ParticleSystem ps, float start, float peak, float end)
    {
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, start),
            new Keyframe(0.25f, peak),
            new Keyframe(1f, end)));
    }

    private static void SetGrowAndSoftFade(ParticleSystem ps, float startScale, float endScale, float peakAlpha)
    {
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, startScale),
            new Keyframe(0.32f, Mathf.Lerp(startScale, endScale, 0.58f)),
            new Keyframe(1f, endScale)));

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.16f), new GradientAlphaKey(peakAlpha * 0.55f, 0.62f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    private static void SetSmoothFade(ParticleSystem ps, float peakAlpha)
    {
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.18f), new GradientAlphaKey(peakAlpha * 0.65f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    private static void SetRadioWaveFade(ParticleSystem ps, float peakAlpha)
    {
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 0.65f), new GradientColorKey(new Color(0.80f, 0.92f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.10f), new GradientAlphaKey(peakAlpha * 0.82f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }
}
#endif
