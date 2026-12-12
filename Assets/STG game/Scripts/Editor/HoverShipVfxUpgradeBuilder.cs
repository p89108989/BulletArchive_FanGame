#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// HoverCraft / HoverShip 全方位特效升級建置器 (Tools/STG/Upgrade HoverShip VFX)：
// 1. 潮汐海面場地 (HoverShip_TidalArena.prefab + HoverShipTidalArena 掛載至 Boss_HoverShip)
// 2. 氣墊船破浪浪花與動態航行尾波 (WaterSpray / Wake / BowSplash / WakeRipples + HoverShipWakeController)
// 3. 迫擊砲圓形燃燒地形 (HoverShip_FireCircle.prefab 套用 Binah 焦黑裂縫＋賽璐璐火焰＋餘燼＋焦煙，保留全 Circle 契約與 Flames<=60)
// 4. 電漿球蓄力 (EmpCharge)、飛行電漿球 (HoverShip_EmpOrb)、落地節點 (HoverShip_NetNode)、雷射電網連線 (HoverShip_ElectricNet)
// 5. 船上 Wakamo 射擊紅彈放大強化 (BossLineShooter + HoverShip_DarkRedTrail 非加亮深紅拖尾)
public static class HoverShipVfxUpgradeBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/HoverCraft/VFXUpgrade";
    private const string ShipPath = "Assets/STG game/resources/prefab/Boss_HoverShip.prefab";
    private const string TidalArenaPath = Folder + "/HoverShip_TidalArena.prefab";
    private const string TidalMeshPath = Folder + "/HoverShip_TidalOcean_Mesh.asset";
    private const string FireCirclePath = "Assets/STG game/resources/prefab/HoverCraft/HoverShip_FireCircle.prefab";
    private const string EmpOrbPath = "Assets/STG game/resources/prefab/HoverCraft/HoverShip_EmpOrb.prefab";
    private const string NetNodePath = "Assets/STG game/resources/prefab/HoverCraft/HoverShip_NetNode.prefab";
    private const string ElectricNetPath = "Assets/STG game/resources/prefab/HoverCraft/HoverShip_ElectricNet.prefab";
    private const string DarkRedTrailPath = "Assets/STG game/resources/prefab/HoverCraft/HoverShip_DarkRedTrail.prefab";

    private const string BinahFlameMatPath = "Assets/STG game/resources/prefab/BinahFX/Binah_FireFlame.mat";
    private const string BinahBaseGlowMatPath = "Assets/STG game/resources/prefab/BinahFX/Binah_FireBaseGlow.mat";
    private const string BinahEmbersMatPath = "Assets/STG game/resources/prefab/BinahFX/Binah_FireEmbers.mat";
    private const string BinahSmokeMatPath = "Assets/STG game/resources/prefab/BinahFX/Binah_FireSmoke.mat";
    private const string EnergyRingTexPath = "Assets/STG game/resources/prefab/SkillFX/Anime_EnergyRing_Tex.asset";

    [MenuItem("Tools/STG/Upgrade HoverShip VFX")]
    public static void UpgradeAll()
    {
        EnsureFolder(Folder);

        // 1. 建立潮汐海面場地 Prefab
        GameObject tidalPrefab = BuildTidalArenaPrefab();

        // 2. 產生專屬高質感動漫貼圖與材質 (浪花改用 2x2 多變體動漫圖集，徹底消除單張貼圖重複感!)
        Texture2D waveFoamTex = GenerateWaveFoamAtlasTexture(Folder + "/Hover_WaveFoam_Tex.asset", 512);
        Texture2D wakeSwirlTex = GenerateWakeSwirlAtlasTexture(Folder + "/Hover_WakeSwirl_Tex.asset", 512);
        Texture2D splashPlumeTex = GenerateSplashSheetAtlasTexture(Folder + "/Hover_SplashPlume_Tex.asset", 512);
        Texture2D wakeRippleTex = GenerateWakeRippleTexture(Folder + "/Hover_WakeRipple_Tex.asset", 256);
        Texture2D lightningTex = GenerateLightningBoltTexture(Folder + "/Hover_LightningBolt_Tex.asset", 256);
        Texture2D plasmaFlareTex = GeneratePlasmaFlareTexture(Folder + "/Hover_PlasmaFlare_Tex.asset", 256);
        Texture2D redStreakTex = GenerateRedBulletTrailTexture(Folder + "/Hover_RedBulletAura_Tex.asset", 128);
        Texture2D energyRingTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnergyRingTexPath);

        Material waveFoamMat = CreateParticleMat(Folder + "/Hover_WaveFoam.mat", waveFoamTex, new Color(1.10f, 1.14f, 1.18f, 1f), additive: false, queueOffset: 7, softFade: 0.75f);
        Material wakeSwirlMat = CreateParticleMat(Folder + "/Hover_WakeSwirl.mat", wakeSwirlTex, new Color(1.06f, 1.12f, 1.18f, 1f), additive: false, queueOffset: 5, softFade: 0.9f);
        Material bowSplashMat = CreateParticleMat(Folder + "/Hover_BowSplash.mat", splashPlumeTex, new Color(1.14f, 1.18f, 1.22f, 1f), additive: false, queueOffset: 9, softFade: 0.55f);
        Material wakeRippleMat = CreateParticleMat(Folder + "/Hover_WakeRipple.mat", wakeRippleTex, new Color(1.08f, 1.14f, 1.18f, 0.88f), additive: false, queueOffset: 2, softFade: 0f);

        Material plasmaOrbMat = CreateShaderMat(Folder + "/Hover_PlasmaOrb.mat", "STG/AnimePlasmaOrb");
        plasmaOrbMat.SetColor("_CoreColor", new Color(2.9f, 2.0f, 2.1f, 1f));
        plasmaOrbMat.SetColor("_PlasmaColor", new Color(2.4f, 0.14f, 0.20f, 1f));
        plasmaOrbMat.SetColor("_RimColor", new Color(3.2f, 0.34f, 0.44f, 1f));
        plasmaOrbMat.SetFloat("_PulseSpeed", 7.0f);
        plasmaOrbMat.SetFloat("_ArcSpeed", 4.2f);
        plasmaOrbMat.SetFloat("_Alpha", 0.96f);
        EditorUtility.SetDirty(plasmaOrbMat);

        Material electricArcMat = CreateShaderMat(Folder + "/Hover_ElectricArcLine.mat", "STG/AnimeElectricArc");
        electricArcMat.SetColor("_CoreColor", new Color(3.2f, 2.4f, 2.5f, 1f));
        electricArcMat.SetColor("_OuterColor", new Color(2.5f, 0.10f, 0.15f, 1f));
        electricArcMat.SetFloat("_ScrollSpeed", 7.2f);
        electricArcMat.SetFloat("_BoltFrequency", 11.0f);
        EditorUtility.SetDirty(electricArcMat);

        Material lightningMat = CreateParticleMat(Folder + "/Hover_PlasmaLightning.mat", lightningTex, new Color(2.8f, 0.95f, 1.05f, 1f), additive: false, queueOffset: 16, softFade: 0f);
        Material plasmaFlareMat = CreateParticleMat(Folder + "/Hover_PlasmaFlare.mat", plasmaFlareTex, new Color(2.5f, 0.45f, 0.52f, 1f), additive: false, queueOffset: 15, softFade: 0f);
        Material plasmaRingMat = CreateParticleMat(Folder + "/Hover_PlasmaRing.mat", energyRingTex != null ? energyRingTex : plasmaFlareTex, new Color(2.4f, 0.22f, 0.28f, 0.95f), additive: false, queueOffset: 13, softFade: 0f);
        // 船上 Wakamo 子彈拖尾：必須維持 OneMinusSrcAlpha (非加亮混合) 符合 HoverShipBuildTests！
        Material darkRedTrailMat = CreateParticleMat(Folder + "/Hover_DarkRedAura.mat", redStreakTex, new Color(1.15f, 0.22f, 0.24f, 0.95f), additive: false, queueOffset: 12, softFade: 0f);

        // 3. 升級迫擊砲圓形燃燒地形 (套用 Binah 焦黑＋賽璐璐火焰風格)
        UpgradeMortarFireCircle();

        // 4. 升級電漿球、落地節點、雷射電網連線
        UpgradeEmpOrb(plasmaOrbMat, lightningMat, plasmaFlareMat);
        UpgradeNetNode(plasmaOrbMat, lightningMat, plasmaRingMat, plasmaFlareMat);
        UpgradeElectricNet(electricArcMat);

        // 5. 升級船上 Wakamo 紅彈拖尾
        UpgradeDarkRedTrail(darkRedTrailMat);

        // 6. 升級 Boss_HoverShip.prefab (潮汐場地、破浪浪花＋動態航行、蓄力電漿、Wakamo 大號紅彈)
        UpgradeHoverShipPrefab(tidalPrefab, waveFoamMat, wakeSwirlMat, bowSplashMat, wakeRippleMat, plasmaFlareMat, lightningMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HoverShipVfxUpgradeBuilder] 已完成 HoverShip 潮汐海面、破浪浪花、迫擊砲焦土火焰、電漿球電網與 Wakamo 紅彈全方位升級！");
    }

    // =========================================================================
    // 1. 潮汐海面場地 Prefab (覆蓋場地上半區 Z < 49)
    // =========================================================================

    private static GameObject BuildTidalArenaPrefab()
    {
        Mesh grid = CreateSubdividedGridMesh(TidalMeshPath, width: 124f, length: 224f, segX: 48, segZ: 56);

        Material waterMat = CreateShaderMat(Folder + "/HoverShip_TidalWater.mat", "STG/AnimeTidalWater");
        waterMat.SetColor("_ShallowColor", new Color(0.26f, 0.84f, 0.95f, 0.62f));
        waterMat.SetColor("_MidColor", new Color(0.11f, 0.60f, 0.92f, 0.82f));
        waterMat.SetColor("_DeepColor", new Color(0.06f, 0.40f, 0.78f, 0.92f));
        waterMat.SetColor("_FoamColor", new Color(1.0f, 1.0f, 1.0f, 0.97f));
        waterMat.SetColor("_CausticColor", new Color(0.80f, 0.98f, 1.0f, 1f));
        waterMat.SetFloat("_ShoreZ", 48.2f);
        waterMat.SetFloat("_TideAmplitude", 3.2f);
        waterMat.SetFloat("_TideSpeed", 1.15f);
        waterMat.SetFloat("_FloodProgress", 1.0f);
        waterMat.SetFloat("_ShallowMode", 0.0f);
        EditorUtility.SetDirty(waterMat);

        GameObject root = new GameObject("HoverShip_TidalArena");
        try
        {
            GameObject waterGo = new GameObject("TidalSurface");
            waterGo.transform.SetParent(root.transform, false);
            // X: [-113, +11] (中心 -51), Z: [-168, +56] (中心 -56)
            waterGo.transform.localPosition = new Vector3(-51f, 0f, -56f);
            waterGo.AddComponent<MeshFilter>().sharedMesh = grid;
            MeshRenderer mr = waterGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = waterMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            return PrefabUtility.SaveAsPrefabAsset(root, TidalArenaPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Mesh CreateSubdividedGridMesh(string path, float width, float length, int segX, int segZ)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "HoverShip_TidalOcean" };
        else mesh.Clear();

        int vx = segX + 1;
        int vz = segZ + 1;
        Vector3[] verts = new Vector3[vx * vz];
        Vector2[] uvs = new Vector2[vx * vz];
        Vector3[] norms = new Vector3[vx * vz];
        int[] tris = new int[segX * segZ * 6];

        for (int z = 0; z < vz; z++)
        {
            float tz = (float)z / segZ;
            float pz = (tz - 0.5f) * length;
            for (int x = 0; x < vx; x++)
            {
                float tx = (float)x / segX;
                float px = (tx - 0.5f) * width;
                int i = z * vx + x;
                verts[i] = new Vector3(px, 0f, pz);
                uvs[i] = new Vector2(tx, tz);
                norms[i] = Vector3.up;
            }
        }

        int ti = 0;
        for (int z = 0; z < segZ; z++)
        {
            for (int x = 0; x < segX; x++)
            {
                int i0 = z * vx + x;
                int i1 = i0 + 1;
                int i2 = i0 + vx;
                int i3 = i2 + 1;
                tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.normals = norms;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // =========================================================================
    // 2. 迫擊砲圓形燃燒地形 (套用 Binah 焦黑裂縫＋賽璐璐火焰)
    // =========================================================================

    private static void UpgradeMortarFireCircle()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(FireCirclePath);
        try
        {
            Material scorchCircleMat = CreateShaderMat(Folder + "/HoverShip_ScorchedCircle.mat", "STG/ScorchedGround");
            scorchCircleMat.SetColor("_CharColor", new Color(0.032f, 0.016f, 0.014f, 0.98f));
            scorchCircleMat.SetColor("_AshColor", new Color(0.20f, 0.11f, 0.06f, 0.82f));
            scorchCircleMat.SetColor("_EmberColor", new Color(3.1f, 0.72f, 0.05f, 1.0f));
            scorchCircleMat.SetColor("_HotCoreColor", new Color(3.6f, 2.4f, 0.58f, 1.0f));
            scorchCircleMat.SetVector("_NoiseScale", new Vector4(4.0f, 4.0f, 0f, 0f));
            scorchCircleMat.SetVector("_CrackScale", new Vector4(6.5f, 6.5f, 0f, 0f));
            scorchCircleMat.SetFloat("_PulseSpeed", 3.5f);
            scorchCircleMat.SetFloat("_Alpha", 1.0f);
            scorchCircleMat.SetFloat("_CircleMode", 1.0f);
            EditorUtility.SetDirty(scorchCircleMat);

            Transform visual = root.transform.Find("Visual");
            if (visual == null) visual = root.transform;

            // 焦黑龜裂餘燼彈坑 (完整覆蓋整個燃燒圓盤並略超出邊緣)
            Transform scorchTf = FindDeep(root.transform, "Scorch");
            if (scorchTf != null)
            {
                MeshRenderer mr = scorchTf.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = scorchCircleMat;
                scorchTf.localPosition = new Vector3(0f, 0.05f, 0f);
                scorchTf.localRotation = Quaternion.Euler(90f, 0f, 0f);
                scorchTf.localScale = new Vector3(1.38f, 1.38f, 1f);
            }

            // 隱藏舊版廉價圓形 Glow 貼片
            Transform oldGlow = FindDeep(root.transform, "Glow");
            if (oldGlow != null) oldGlow.gameObject.SetActive(false);

            Material binahFlameMat = AssetDatabase.LoadAssetAtPath<Material>(BinahFlameMatPath);
            Material binahEmbersMat = AssetDatabase.LoadAssetAtPath<Material>(BinahEmbersMatPath);
            Texture2D roundCloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/STG game/resources/prefab/SmokeVFX/Explo_SootCloud_Tex.asset");
            Material binahGlowMat = roundCloudTex != null
                ? CreateParticleMat(Folder + "/HoverShip_FireBaseGlow.mat", roundCloudTex, new Color(2.4f, 0.72f, 0.10f, 0.50f), additive: true, queueOffset: 11, softFade: 0.6f)
                : AssetDatabase.LoadAssetAtPath<Material>(BinahBaseGlowMatPath);
            Material binahSmokeMat = roundCloudTex != null
                ? CreateParticleMat(Folder + "/HoverShip_FireSmoke.mat", roundCloudTex, new Color(0.11f, 0.08f, 0.08f, 0.86f), additive: false, queueOffset: 10, softFade: 0.9f)
                : AssetDatabase.LoadAssetAtPath<Material>(BinahSmokeMatPath);

            Transform flamesTf = FindDeep(root.transform, "Flames");
            Transform psParent = flamesTf != null ? flamesTf.parent : visual;

            // (A) 貼地火海熱浪發光層 (FlameBaseGlow — 完全比照 Binah，transform 不旋轉、由 shape.rotation=(-90,0,0) 保持正圓不壓扁!)
            if (binahGlowMat != null)
            {
                ParticleSystem glow = GetOrCreateChildPs(psParent, "FlameBaseGlow");
                glow.transform.localPosition = Vector3.zero;
                glow.transform.localRotation = Quaternion.identity;
                glow.transform.localScale = Vector3.one;
                var main = glow.main;
                main.duration = 5f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.0f);
                main.startSize = new ParticleSystem.MinMaxCurve(4.8f, 9.6f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.65f, 0.14f, 0.62f), new Color(1f, 0.26f, 0.04f, 0.48f));
                main.maxParticles = 120;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Shape;

                var em = glow.emission;
                em.enabled = true;
                em.rateOverTime = 38f;

                var sh = glow.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.42f;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var rot = glow.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);

                var col = glow.colorOverLifetime;
                col.enabled = true;
                Gradient gg = new Gradient();
                gg.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.25f), new GradientAlphaKey(0.55f, 0.65f), new GradientAlphaKey(0f, 1f) });
                col.color = gg;

                var r = SetupRenderer(glow, binahGlowMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 1;
            }

            // (B) 主動畫火舌 (Flames — 完全複製 Binah_FireZone 的 VerticalBillboard + pivot(0,0.44,0) + flipRotation + Noise 貼地狂燃火舌，且保持 rate <= 60 符合測試!)
            if (flamesTf != null)
            {
                flamesTf.localPosition = Vector3.zero;
                flamesTf.localRotation = Quaternion.identity;
                flamesTf.localScale = Vector3.one;
                ParticleSystem flames = flamesTf.GetComponent<ParticleSystem>();
                var main = flames.main;
                main.duration = 5f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, 0.68f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 4.0f);
                main.startSize = new ParticleSystem.MinMaxCurve(2.4f, 8.8f);
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.28f, 0.28f);
                main.flipRotation = 0.5f;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.98f, 0.88f, 1f), new Color(1f, 0.72f, 0.42f, 1f));
                main.maxParticles = 240;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Shape;

                var em = flames.emission;
                em.enabled = true;
                em.rateOverTime = 58f; // 測試合約要求 <= 60

                var sh = flames.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.40f;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var noise = flames.noise;
                noise.enabled = true;
                noise.strength = 1.6f;
                noise.frequency = 0.9f;

                var sz = flames.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.25f, 0f, 3.2f),
                    new Keyframe(0.28f, 1.0f, 0f, 0f),
                    new Keyframe(1f, 0.0f, -1.5f, 0f)));

                var col = flames.colorOverLifetime;
                col.enabled = true;
                Gradient fg = new Gradient();
                fg.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.85f, 0.65f), 0.7f), new GradientColorKey(new Color(0.85f, 0.35f, 0.15f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.95f, 0.68f), new GradientAlphaKey(0f, 1f) });
                col.color = fg;

                if (binahFlameMat != null)
                {
                    var r = SetupRenderer(flames, binahFlameMat, ParticleSystemRenderMode.VerticalBillboard);
                    r.pivot = new Vector3(0f, 0.44f, 0f);
                    r.sortingOrder = 2;
                }
            }

            // (C) 上竄 HDR 金橘針狀火星 (Embers — 完全比照 Binah_FireEmbers + Noise 飄散)
            Transform embersTf = FindDeep(root.transform, "Embers");
            if (embersTf != null)
            {
                embersTf.localPosition = Vector3.zero;
                embersTf.localRotation = Quaternion.identity;
                embersTf.localScale = Vector3.one;
                ParticleSystem embers = embersTf.GetComponent<ParticleSystem>();
                var main = embers.main;
                main.duration = 5f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(7.0f, 18.0f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.65f, 1f), new Color(1f, 0.45f, 0.08f, 1f));
                main.maxParticles = 140;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Shape;

                var em = embers.emission;
                em.enabled = true;
                em.rateOverTime = 42f;

                var sh = embers.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.44f;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var noise = embers.noise;
                noise.enabled = true;
                noise.strength = 4.5f;
                noise.frequency = 0.6f;

                var col = embers.colorOverLifetime;
                col.enabled = true;
                Gradient eg = new Gradient();
                eg.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
                col.color = eg;

                if (binahEmbersMat != null)
                {
                    var r = SetupRenderer(embers, binahEmbersMat, ParticleSystemRenderMode.Stretch);
                    r.velocityScale = 0.06f;
                    r.lengthScale = 2.4f;
                    r.sortingOrder = 3;
                }
            }

            // (D) 焦黑翻湧濃煙 (ScorchSmoke — 使用 Binah_FireSmoke 並維持 transform 不旋轉、shape.rotation=(-90,0,0) 正圓!)
            if (binahSmokeMat != null)
            {
                ParticleSystem smoke = GetOrCreateChildPs(psParent, "ScorchSmoke");
                smoke.transform.localPosition = Vector3.zero;
                smoke.transform.localRotation = Quaternion.identity;
                smoke.transform.localScale = Vector3.one;
                var main = smoke.main;
                main.duration = 5f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.75f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(3.6f, 8.8f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = Color.white;
                main.maxParticles = 100;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Shape;

                var em = smoke.emission;
                em.enabled = true;
                em.rateOverTime = 24f;

                var sh = smoke.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 0.38f;
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var rot = smoke.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);

                var sz = smoke.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.50f, 1f, 1.55f));

                var col = smoke.colorOverLifetime;
                col.enabled = true;
                Gradient sg = new Gradient();
                sg.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.22f), new GradientAlphaKey(0.45f, 0.65f), new GradientAlphaKey(0f, 1f) });
                col.color = sg;

                var r = SetupRenderer(smoke, binahSmokeMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 0;
            }

            PrefabUtility.SaveAsPrefabAsset(root, FireCirclePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 3. 電漿球 / 落地節點 / 雷射電網連線
    // =========================================================================

    private static void UpgradeEmpOrb(Material plasmaOrbMat, Material lightningMat, Material plasmaFlareMat)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(EmpOrbPath);
        try
        {
            // 核心 3D 電漿球本體 (STG/AnimePlasmaOrb)
            Mesh sphereMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            Transform sphereTf = root.transform.Find("PlasmaSphere");
            if (sphereTf == null)
            {
                GameObject sGo = new GameObject("PlasmaSphere");
                sGo.transform.SetParent(root.transform, false);
                sphereTf = sGo.transform;
                sGo.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
                MeshRenderer mr = sGo.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            sphereTf.localPosition = Vector3.zero;
            sphereTf.localScale = Vector3.one * 4.4f;
            sphereTf.GetComponent<MeshRenderer>().sharedMaterial = plasmaOrbMat;

            // Root PS 改為環繞光暈
            ParticleSystem rootPs = root.GetComponent<ParticleSystem>();
            if (rootPs != null)
            {
                var main = rootPs.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.30f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(6.2f, 8.4f);
                main.startColor = new Color(1.0f, 0.32f, 0.38f, 0.72f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var em = rootPs.emission;
                em.rateOverTime = 22f;
                var sh = rootPs.shape;
                sh.enabled = false;
                var r = SetupRenderer(rootPs, plasmaFlareMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 1;
            }

            // Trail：銳利赤白高壓電光拖尾
            ParticleSystem trail = GetOrCreateChildPs(root.transform, "Trail");
            {
                var main = trail.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.42f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.0f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.85f, 0.88f, 0.95f), new Color(1.0f, 0.16f, 0.24f, 0.90f));
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = trail.emission;
                em.rateOverTime = 55f;
                var sh = trail.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Sphere;
                sh.radius = 1.6f;
                var sz = trail.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.0f, 1f, 0.1f));
                var col = trail.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.9f, 0.92f), 0f), new GradientColorKey(new Color(1f, 0.14f, 0.22f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var r = SetupRenderer(trail, plasmaFlareMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 2;
            }

            // 新增 ElectricArcs：環繞飛行電漿球劈啪作響的銳利閃電弧
            ParticleSystem arcs = GetOrCreateChildPs(root.transform, "ElectricArcs");
            ConfigureCracklingArcs(arcs, lightningMat, radius: 2.3f, sizeMin: 3.2f, sizeMax: 5.4f, rate: 26f);

            PrefabUtility.SaveAsPrefabAsset(root, EmpOrbPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeNetNode(Material plasmaOrbMat, Material lightningMat, Material plasmaRingMat, Material plasmaFlareMat)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(NetNodePath);
        try
        {
            Mesh sphereMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            Transform coreTf = root.transform.Find("PlasmaCore");
            if (coreTf == null)
            {
                GameObject sGo = new GameObject("PlasmaCore");
                sGo.transform.SetParent(root.transform, false);
                coreTf = sGo.transform;
                sGo.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
                MeshRenderer mr = sGo.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            coreTf.localPosition = Vector3.zero;
            coreTf.localScale = Vector3.one * 3.8f;
            coreTf.GetComponent<MeshRenderer>().sharedMaterial = plasmaOrbMat;

            // Root PS：節點脈動能量光暈
            ParticleSystem rootPs = root.GetComponent<ParticleSystem>();
            if (rootPs != null)
            {
                var main = rootPs.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.45f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(5.8f, 7.6f);
                main.startColor = new Color(1.0f, 0.25f, 0.32f, 0.72f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var em = rootPs.emission;
                em.rateOverTime = 16f;
                var sh = rootPs.shape;
                sh.enabled = false;
                var r = SetupRenderer(rootPs, plasmaFlareMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 1;
            }

            // Lightning：高張力環繞閃電弧
            ParticleSystem lightning = GetOrCreateChildPs(root.transform, "Lightning");
            ConfigureCracklingArcs(lightning, lightningMat, radius: 2.1f, sizeMin: 3.0f, sizeMax: 5.2f, rate: 28f);

            // 新增 EnergyRing：地面水平旋轉高壓能量環
            ParticleSystem ring = GetOrCreateChildPs(root.transform, "EnergyRing");
            {
                ring.transform.localPosition = new Vector3(0f, -1.6f, 0f);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var main = ring.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = 0.65f;
                main.startSpeed = 0f;
                main.startSize = 7.5f;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(1.0f, 0.24f, 0.30f, 0.88f);
                main.maxParticles = 6;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var em = ring.emission;
                em.enabled = true;
                em.rateOverTime = 2.8f;
                var sh = ring.shape;
                sh.enabled = false;
                var sz = ring.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.45f, 1f, 1.35f));
                var col = ring.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.82f, 0.85f), 0f), new GradientColorKey(new Color(1f, 0.14f, 0.20f), 1f) },
                    new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var r = SetupRenderer(ring, plasmaRingMat, ParticleSystemRenderMode.Mesh);
                r.mesh = FxSpriteBurst.QuadMesh();
                r.alignment = ParticleSystemRenderSpace.Local;
                r.sortingOrder = 0;
            }

            PrefabUtility.SaveAsPrefabAsset(root, NetNodePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeElectricNet(Material electricArcMat)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ElectricNetPath);
        try
        {
            HoverShipElectricNet net = root.GetComponent<HoverShipElectricNet>();
            if (net != null)
            {
                SerializedObject so = new SerializedObject(net);
                so.FindProperty("lineMaterial").objectReferenceValue = electricArcMat;
                so.FindProperty("lineColor").colorValue = new Color(1.0f, 0.96f, 0.98f, 1.0f);
                so.FindProperty("lineWidth").floatValue = 2.5f;
                so.FindProperty("pointsPerLine").intValue = 14;
                so.FindProperty("jitter").floatValue = 0.72f;
                so.FindProperty("jitterInterval").floatValue = 0.05f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, ElectricNetPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 4. 船上 Wakamo 紅彈拖尾 (保持 OneMinusSrcAlpha 非加亮深紅!)
    // =========================================================================

    private static void UpgradeDarkRedTrail(Material darkRedTrailMat)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(DarkRedTrailPath);
        try
        {
            ParticleSystem mainPs = root.GetComponent<ParticleSystem>();
            if (mainPs != null)
            {
                var main = mainPs.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.0f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.85f, 0.06f, 0.09f, 0.92f),
                    new Color(0.55f, 0.02f, 0.04f, 0.86f));
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = mainPs.emission;
                em.rateOverDistance = 1.6f;
                em.rateOverTime = 24f;
                var sz = mainPs.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.0f, 1f, 0.2f));
                var col = mainPs.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1.0f, 0.22f, 0.22f), 0f), new GradientColorKey(new Color(0.45f, 0.02f, 0.04f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                SetupRenderer(mainPs, darkRedTrailMat, ParticleSystemRenderMode.Billboard);
            }

            ParticleSystem swirl = root.transform.Find("Swirl")?.GetComponent<ParticleSystem>();
            if (swirl != null)
            {
                var main = swirl.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.35f);
                main.startColor = new Color(0.95f, 0.14f, 0.16f, 0.90f);
                var em = swirl.emission;
                em.rateOverDistance = 1.8f;
                em.rateOverTime = 26f;
                SetupRenderer(swirl, darkRedTrailMat, ParticleSystemRenderMode.Billboard);
            }

            PrefabUtility.SaveAsPrefabAsset(root, DarkRedTrailPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 5. Boss_HoverShip.prefab 全方位整合
    // =========================================================================

    private static void UpgradeHoverShipPrefab(
        GameObject tidalPrefab, Material waveFoamMat, Material wakeSwirlMat, Material bowSplashMat, Material wakeRippleMat,
        Material plasmaFlareMat, Material lightningMat)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ShipPath);
        try
        {
            // (A) 潮汐海面場地控制器
            HoverShipTidalArena tidal = root.GetComponent<HoverShipTidalArena>();
            if (tidal == null) tidal = root.AddComponent<HoverShipTidalArena>();
            SerializedObject tidalSo = new SerializedObject(tidal);
            tidalSo.FindProperty("tidalArenaPrefab").objectReferenceValue = tidalPrefab;
            tidalSo.FindProperty("floodDuration").floatValue = 2.2f;
            tidalSo.FindProperty("waterHeight").floatValue = 0.56f;
            tidalSo.ApplyModifiedPropertiesWithoutUndo();

            // (B) 船上 Wakamo 射擊紅彈放大 (保持深紅且通過 HoverShipBuildTests!)
            BossLineShooter shooter = root.GetComponent<BossLineShooter>();
            if (shooter != null)
            {
                SerializedObject blsSo = new SerializedObject(shooter);
                blsSo.FindProperty("length").floatValue = 11.5f;
                blsSo.FindProperty("widthScale").floatValue = 3.85f;
                blsSo.FindProperty("trailScale").floatValue = 2.65f;
                blsSo.FindProperty("color").colorValue = new Color(0.65f, 0.03f, 0.04f, 1.0f); // r < 0.7 && r > g * 4
                blsSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // (C) 砲口電漿蓄力 (EmpCharge on fire_01 & fire_003)
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps.name == "EmpCharge")
                {
                    UpgradeEmpChargeSystem(ps, plasmaFlareMat, lightningMat);
                }
            }

            // (D) 船身破浪浪花與動態航行尾波 (保持 WaterSpray 名稱、位置與 World/Loop 契約!)
            Transform waterSprayTf = FindDeep(root.transform, "WaterSpray");
            if (waterSprayTf != null)
            {
                ParticleSystem waterSpray = waterSprayTf.GetComponent<ParticleSystem>();
                // 1. 船身兩側氣墊裙邊破浪泡沫 (WaterSpray — 2x2 四種手繪浪形隨機切換＋向左右後方帶流，不往前方玩家區亂濺!)
                {
                    var main = waterSpray.main;
                    main.loop = true;
                    main.playOnAwake = true;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 13f);
                    main.startSize = new ParticleSystem.MinMaxCurve(7.5f, 14.5f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.flipRotation = 0.5f;
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(1.00f, 1.00f, 1.00f, 0.92f),
                        new Color(0.84f, 0.97f, 1.00f, 0.85f));
                    main.gravityModifier = 0.25f;
                    main.maxParticles = 240;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.scalingMode = ParticleSystemScalingMode.Shape;

                    var em = waterSpray.emission;
                    em.enabled = true;
                    em.rateOverTime = 46f;
                    em.rateOverDistance = 1.1f;

                    // 縮收至船身左右與中後段 (Z ∈ [-40, +30])，避免覆蓋船頭前方玩家活動區
                    var sh = waterSpray.shape;
                    sh.enabled = true;
                    sh.shapeType = ParticleSystemShapeType.BoxEdge;
                    sh.scale = new Vector3(46f, 0.4f, 70f);
                    sh.position = new Vector3(0f, -0.2f, -5f);
                    sh.randomDirectionAmount = 0.12f;

                    // 向船身兩側微幅推開並沿流體向後方 (-Z) 帶走，絕不往玩家區 (+Z) 噴飛
                    var vel = waterSpray.velocityOverLifetime;
                    vel.enabled = true;
                    vel.space = ParticleSystemSimulationSpace.Local;
                    vel.x = new ParticleSystem.MinMaxCurve(0f);
                    vel.y = new ParticleSystem.MinMaxCurve(0f);
                    vel.z = new ParticleSystem.MinMaxCurve(-13f);
                    vel.radial = new ParticleSystem.MinMaxCurve(9f);

                    var sz = waterSpray.sizeOverLifetime;
                    sz.enabled = true;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                        new Keyframe(0f, 0.42f, 0f, 2.5f),
                        new Keyframe(0.35f, 1.18f),
                        new Keyframe(1f, 1.48f)));

                    var col = waterSpray.colorOverLifetime;
                    col.enabled = true;
                    Gradient g = new Gradient();
                    g.SetKeys(
                        new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.80f, 0.96f, 1.0f), 1f) },
                        new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.90f, 0.14f), new GradientAlphaKey(0.72f, 0.56f), new GradientAlphaKey(0f, 1f) });
                    col.color = g;

                    var rot = waterSpray.rotationOverLifetime;
                    rot.enabled = true;
                    rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);

                    SetupRandomAtlas2x2(waterSpray);
                    var r = SetupRenderer(waterSpray, waveFoamMat, ParticleSystemRenderMode.Billboard);
                    r.sortingOrder = 2;
                }

                // 2. 船尾推進器翻湧白浪尾流 (Wake — 專屬 2x2 渦流白沫圖集，集中在船尾後方形成強勁航跡!)
                ParticleSystem wake = GetOrCreateChildPs(waterSprayTf, "Wake");
                {
                    wake.transform.localPosition = Vector3.zero;
                    var main = wake.main;
                    main.loop = true;
                    main.playOnAwake = true;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 2.1f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 18f);
                    main.startSize = new ParticleSystem.MinMaxCurve(13f, 23f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.flipRotation = 0.5f;
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(0.98f, 1.00f, 1.00f, 0.88f),
                        new Color(0.76f, 0.94f, 1.00f, 0.80f));
                    main.maxParticles = 200;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.scalingMode = ParticleSystemScalingMode.Shape;

                    var em = wake.emission;
                    em.enabled = true;
                    em.rateOverTime = 34f;
                    em.rateOverDistance = 1.4f;

                    var sh = wake.shape;
                    sh.enabled = true;
                    sh.shapeType = ParticleSystemShapeType.Box;
                    sh.scale = new Vector3(44f, 0.5f, 14f);
                    sh.position = new Vector3(0f, -0.2f, -44f); // 船尾正後方

                    var vel = wake.velocityOverLifetime;
                    vel.enabled = true;
                    vel.space = ParticleSystemSimulationSpace.Local;
                    vel.x = new ParticleSystem.MinMaxCurve(0f);
                    vel.y = new ParticleSystem.MinMaxCurve(0f);
                    vel.z = new ParticleSystem.MinMaxCurve(-16f);
                    vel.radial = new ParticleSystem.MinMaxCurve(5f);

                    var sz = wake.sizeOverLifetime;
                    sz.enabled = true;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.55f, 1f, 1.75f));

                    var col = wake.colorOverLifetime;
                    col.enabled = true;
                    Gradient g = new Gradient();
                    g.SetKeys(
                        new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.72f, 0.92f, 1.0f), 1f) },
                        new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.84f, 0.16f), new GradientAlphaKey(0f, 1f) });
                    col.color = g;

                    var rot = wake.rotationOverLifetime;
                    rot.enabled = true;
                    rot.z = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);

                    SetupRandomAtlas2x2(wake);
                    var r = SetupRenderer(wake, wakeSwirlMat, ParticleSystemRenderMode.Billboard);
                    r.sortingOrder = 1;
                }

                // 3. 船頭破浪水簾與飛濺水珠 (BowSplash — 2x2 四種水簾浪花圖集，精準向左右兩舷破開並往後帶，大幅減少濺入玩家活動區!)
                ParticleSystem bowSplash = GetOrCreateChildPs(waterSprayTf, "BowSplash");
                {
                    bowSplash.transform.localPosition = Vector3.zero;
                    bowSplash.transform.localRotation = Quaternion.identity;
                    var main = bowSplash.main;
                    main.loop = true;
                    main.playOnAwake = true;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.72f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f);
                    main.startSize = new ParticleSystem.MinMaxCurve(6.0f, 11.5f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.flipRotation = 0.5f;
                    main.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(1.00f, 1.00f, 1.00f, 0.95f),
                        new Color(0.84f, 0.98f, 1.00f, 0.88f));
                    main.gravityModifier = 1.2f;
                    main.maxParticles = 160;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.scalingMode = ParticleSystemScalingMode.Shape;

                    var em = bowSplash.emission;
                    em.enabled = true;
                    em.rateOverTime = 34f;
                    em.rateOverDistance = 1.4f;

                    // 收緊至船頭兩側前緣 (Z ≈ 20..41)，遠離玩家區邊界 (Z = 49)
                    var sh = bowSplash.shape;
                    sh.enabled = true;
                    sh.shapeType = ParticleSystemShapeType.Circle;
                    sh.radius = 21f;
                    sh.radiusThickness = 0f;
                    sh.arc = 140f;
                    sh.position = new Vector3(0f, -0.1f, 20f);
                    sh.rotation = new Vector3(90f, 0f, 20f);

                    // 關鍵水動力學：破浪水花往左右兩舷炸開同時受氣流向後 (-Z) 捲去，不會衝進玩家躲避區！
                    var vel = bowSplash.velocityOverLifetime;
                    vel.enabled = true;
                    vel.space = ParticleSystemSimulationSpace.Local;
                    vel.x = new ParticleSystem.MinMaxCurve(0f);
                    vel.y = new ParticleSystem.MinMaxCurve(3.5f);
                    vel.z = new ParticleSystem.MinMaxCurve(-16f);
                    vel.radial = new ParticleSystem.MinMaxCurve(10f);

                    var sz = bowSplash.sizeOverLifetime;
                    sz.enabled = true;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                        new Keyframe(0f, 0.38f), new Keyframe(0.32f, 1.18f), new Keyframe(1f, 0.62f)));

                    var col = bowSplash.colorOverLifetime;
                    col.enabled = true;
                    Gradient g = new Gradient();
                    g.SetKeys(
                        new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.84f, 0.97f, 1.0f), 1f) },
                        new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.14f), new GradientAlphaKey(0f, 1f) });
                    col.color = g;

                    var rot = bowSplash.rotationOverLifetime;
                    rot.enabled = true;
                    rot.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);

                    SetupRandomAtlas2x2(bowSplash);
                    var r = SetupRenderer(bowSplash, bowSplashMat, ParticleSystemRenderMode.Billboard);
                    r.sortingOrder = 3;
                }

                // 4. 水面水平擴散白波紋環 (WakeRipples — 集中於船體中後段水域，不溢出到玩家區)
                ParticleSystem ripples = GetOrCreateChildPs(waterSprayTf, "WakeRipples");
                {
                    ripples.transform.localPosition = Vector3.zero;
                    ripples.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    var main = ripples.main;
                    main.loop = true;
                    main.playOnAwake = true;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.55f);
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(26f, 38f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = new Color(0.95f, 0.99f, 1.0f, 0.72f);
                    main.maxParticles = 28;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.scalingMode = ParticleSystemScalingMode.Shape;

                    var em = ripples.emission;
                    em.enabled = true;
                    em.rateOverTime = 4.0f;
                    em.rateOverDistance = 0.12f;

                    var sh = ripples.shape;
                    sh.enabled = true;
                    sh.shapeType = ParticleSystemShapeType.Box;
                    sh.scale = new Vector3(14f, 38f, 0.5f);
                    sh.position = new Vector3(0f, -12f, 0f); // 由於物件繞 X 轉 90 度，本地 Y 對應世界 -Z/+Z (往船尾收)

                    var sz = ripples.sizeOverLifetime;
                    sz.enabled = true;
                    sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                        new Keyframe(0f, 0.55f, 0f, 1.8f), new Keyframe(1f, 1.45f, 0.25f, 0f)));

                    var col = ripples.colorOverLifetime;
                    col.enabled = true;
                    Gradient g = new Gradient();
                    g.SetKeys(
                        new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.75f, 0.95f, 1.0f), 1f) },
                        new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.72f, 0.18f), new GradientAlphaKey(0f, 1f) });
                    col.color = g;

                    var r = SetupRenderer(ripples, wakeRippleMat, ParticleSystemRenderMode.Mesh);
                    r.mesh = FxSpriteBurst.QuadMesh();
                    r.alignment = ParticleSystemRenderSpace.World;
                    r.sortingOrder = 0;
                }

                // 掛載動態航行破浪控制器
                HoverShipWakeController wakeCtrl = root.GetComponent<HoverShipWakeController>();
                if (wakeCtrl == null) wakeCtrl = root.AddComponent<HoverShipWakeController>();
                SerializedObject wakeSo = new SerializedObject(wakeCtrl);
                SerializedProperty arr = wakeSo.FindProperty("wakeSystems");
                arr.arraySize = 4;
                arr.GetArrayElementAtIndex(0).objectReferenceValue = waterSpray;
                arr.GetArrayElementAtIndex(1).objectReferenceValue = wake;
                arr.GetArrayElementAtIndex(2).objectReferenceValue = bowSplash;
                arr.GetArrayElementAtIndex(3).objectReferenceValue = ripples;
                wakeSo.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, ShipPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpgradeEmpChargeSystem(ParticleSystem rootPs, Material plasmaFlareMat, Material lightningMat)
    {
        // 1. 內吸高壓電光粒子 (從外往砲口高速匯聚)
        {
            var main = rootPs.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(-22f, -14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.65f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.88f, 0.90f, 1f), new Color(1.0f, 0.16f, 0.24f, 1f));
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = rootPs.emission;
            em.enabled = true;
            em.rateOverTime = 48f;

            var sh = rootPs.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 6.5f;
            sh.radiusThickness = 0f;

            var sz = rootPs.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.1f, 1f, 0.2f));

            var col = rootPs.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.22f, 0.28f), 0f), new GradientColorKey(new Color(1f, 0.95f, 0.96f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = SetupRenderer(rootPs, plasmaFlareMat, ParticleSystemRenderMode.Stretch);
            r.velocityScale = 0.06f;
            r.lengthScale = 2.2f;
            r.sortingOrder = 2;
        }

        // 2. 砲口膨脹電漿光核 (ChargeCore)
        ParticleSystem core = GetOrCreateChildPs(rootPs.transform, "ChargeCore");
        {
            core.transform.localPosition = Vector3.zero;
            var main = core.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.35f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(4.2f, 6.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1.0f, 0.42f, 0.46f, 0.92f);
            main.maxParticles = 12;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = core.emission;
            em.enabled = true;
            em.rateOverTime = 14f;

            var sh = core.shape;
            sh.enabled = false;

            var sz = core.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f), new Keyframe(0.5f, 1.15f), new Keyframe(1f, 0.7f)));

            var r = SetupRenderer(core, plasmaFlareMat, ParticleSystemRenderMode.Billboard);
            r.sortingOrder = 3;
        }

        // 3. 砲口高壓閃電弧 (ChargeArcs — 必須 playOnAwake=false，只在 Exs_01 集氣時由 HoverShipEmpOrbs 播放！)
        ParticleSystem arcs = GetOrCreateChildPs(rootPs.transform, "ChargeArcs");
        ConfigureCracklingArcs(arcs, lightningMat, radius: 2.8f, sizeMin: 3.4f, sizeMax: 5.8f, rate: 26f);
        var arcsMain = arcs.main;
        arcsMain.playOnAwake = false;
        rootPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static void ConfigureCracklingArcs(ParticleSystem ps, Material lightningMat, float radius, float sizeMin, float sizeMax, float rate)
    {
        ps.transform.localPosition = Vector3.zero;
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.92f, 0.95f, 1f), new Color(1.0f, 0.24f, 0.30f, 0.95f));
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = rate;

        var sh = ps.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = radius;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.96f, 0.98f), 0f), new GradientColorKey(new Color(1f, 0.16f, 0.22f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = SetupRenderer(ps, lightningMat, ParticleSystemRenderMode.Billboard);
        r.sortingOrder = 4;
    }

    // =========================================================================
    // 程序化高質感動漫貼圖產生器
    // =========================================================================

    private static void SetupRandomAtlas2x2(ParticleSystem ps)
    {
        var tsa = ps.textureSheetAnimation;
        tsa.enabled = true;
        tsa.mode = ParticleSystemAnimationMode.Grid;
        tsa.numTilesX = 2;
        tsa.numTilesY = 2;
        tsa.animation = ParticleSystemAnimationType.WholeSheet;
        tsa.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
        // 每個粒子出生時固定隨機挑 4 格之一 (不閃爍跳幀，配合 flipRotation 變成 8 種不同動漫浪花輪廓!)
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);
        tsa.cycleCount = 1;
    }

    // 氣墊船破浪白沫 2x2 多變體動漫圖集 (4 種完全不同的非對稱捲浪泡沫輪廓＋清爽泡沫鏤空＋青藍賽璐璐陰影)
    private static Texture2D GenerateWaveFoamAtlasTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        int cell = size / 2;
        float[] seeds = { 1.3f, 4.7f, 8.9f, 13.5f };

        for (int ty = 0; ty < 2; ty++)
        {
            for (int tx = 0; tx < 2; tx++)
            {
                float seed = seeds[ty * 2 + tx];
                int ox = tx * cell;
                int oy = ty * cell;
                // 為每一格建立獨特的非對稱泡沫雲團群
                Vector2[] lobes = new Vector2[7];
                float[] rads = new float[7];
                lobes[0] = new Vector2(Mathf.Sin(seed) * 0.08f, Mathf.Cos(seed * 1.3f) * 0.08f);
                rads[0] = 0.34f + 0.05f * Mathf.Sin(seed * 2.1f);
                for (int i = 1; i < 7; i++)
                {
                    float a = (i - 1) * 1.05f + seed * 1.7f + Mathf.Sin(seed + i * 2.4f) * 0.35f;
                    float dist = 0.24f + 0.16f * Mathf.Abs(Mathf.Sin(seed * 1.9f + i * 3.1f));
                    // 刻意拉出些許長橢圓捲浪傾向，避免四格都是正圓
                    lobes[i] = new Vector2(Mathf.Cos(a) * dist * 1.15f, Mathf.Sin(a) * dist * 0.88f);
                    rads[i] = 0.18f + 0.11f * (0.5f + 0.5f * Mathf.Cos(seed * 2.7f + i * 1.8f));
                }
                // 外圍 3 顆輕巧飛沫小氣泡
                Vector2[] drops = new Vector2[4];
                float[] drads = new float[4];
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.57f + seed * 2.3f;
                    drops[i] = new Vector2(Mathf.Cos(a) * 0.68f, Mathf.Sin(a) * 0.62f);
                    drads[i] = 0.055f + 0.03f * Mathf.Abs(Mathf.Sin(seed + i * 4.1f));
                }

                float inv = 1f / (cell - 1);
                for (int y = 0; y < cell; y++)
                {
                    for (int x = 0; x < cell; x++)
                    {
                        Vector2 p = new Vector2(x * inv * 2f - 1f, y * inv * 2f - 1f);
                        float r = p.magnitude;
                        if (r > 0.96f) { tex.SetPixel(ox + x, oy + y, Color.clear); continue; }

                        float minD = 99f;
                        for (int i = 0; i < lobes.Length; i++)
                            minD = Mathf.Min(minD, Vector2.Distance(p, lobes[i]) - rads[i]);
                        for (int i = 0; i < drops.Length; i++)
                            minD = Mathf.Min(minD, Vector2.Distance(p, drops[i]) - drads[i]);

                        float ang = Mathf.Atan2(p.y, p.x);
                        minD -= 0.022f * Mathf.Sin(ang * 7f + seed * 3.2f);

                        // 泡沫蕾絲鏤空 (集中在邊緣帶，讓海沫輕盈有層次、不像實心棉花球!)
                        float lace = Mathf.Sin(p.x * 13f + seed * 2.5f) * Mathf.Cos(p.y * 13f - seed * 1.9f);
                        float edgeBand = HlslSmoothStep(-0.14f, -0.01f, minD);
                        float cutout = 1f - HlslSmoothStep(0.45f, 0.78f, lace * edgeBand);

                        float borderFade = 1f - HlslSmoothStep(0.84f, 0.95f, r);
                        float alpha = (1f - HlslSmoothStep(-0.02f, 0.045f, minD)) * cutout * borderFade;
                        if (alpha <= 0.005f) { tex.SetPixel(ox + x, oy + y, Color.clear); continue; }

                        float ndl = Vector2.Dot(p, new Vector2(-0.48f, 0.88f));
                        float hi = HlslSmoothStep(-0.14f, 0.14f, ndl - minD * 0.6f);
                        Color aquaShadow = new Color(0.68f, 0.91f, 0.99f, alpha);
                        Color crispWhite = new Color(1.00f, 1.00f, 1.00f, alpha);
                        tex.SetPixel(ox + x, oy + y, Color.Lerp(aquaShadow, crispWhite, hi));
                    }
                }
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 船尾翻湧尾波 2x2 多變體動漫圖集 (4 種拉長渦流泡沫弧與細碎浪絲，呈現推進器攪動海面質感!)
    private static Texture2D GenerateWakeSwirlAtlasTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        int cell = size / 2;
        float[] seeds = { 2.1f, 6.4f, 10.2f, 15.8f };

        for (int ty = 0; ty < 2; ty++)
        {
            for (int tx = 0; tx < 2; tx++)
            {
                float seed = seeds[ty * 2 + tx];
                int ox = tx * cell;
                int oy = ty * cell;
                float inv = 1f / (cell - 1);

                for (int y = 0; y < cell; y++)
                {
                    for (int x = 0; x < cell; x++)
                    {
                        Vector2 p = new Vector2(x * inv * 2f - 1f, y * inv * 2f - 1f);
                        float r = p.magnitude;
                        if (r > 0.95f) { tex.SetPixel(ox + x, oy + y, Color.clear); continue; }

                        // 月牙捲浪渦流：外弧較濃白、內側鏤空出清澈海面
                        float ang = Mathf.Atan2(p.y, p.x) + seed;
                        float swirl = r - (0.48f + 0.16f * Mathf.Sin(ang * 2f + seed) + 0.08f * Mathf.Cos(ang * 5f - seed * 1.4f));
                        float arcBand = Mathf.Exp(-Mathf.Pow(swirl / 0.17f, 2f));
                        float breakGap = HlslSmoothStep(-0.35f, 0.35f, Mathf.Sin(ang + seed * 1.7f));
                        float bubbly = 0.65f + 0.35f * Mathf.Sin(p.x * 16f + seed) * Mathf.Cos(p.y * 16f - seed);

                        float borderFade = 1f - HlslSmoothStep(0.80f, 0.94f, r);
                        float alpha = Mathf.Clamp01(arcBand * (0.35f + 0.65f * breakGap) * bubbly * borderFade);
                        alpha = HlslSmoothStep(0.18f, 0.58f, alpha);
                        if (alpha <= 0.005f) { tex.SetPixel(ox + x, oy + y, Color.clear); continue; }

                        float crest = HlslSmoothStep(0.45f, 0.85f, arcBand);
                        Color col = Color.Lerp(new Color(0.66f, 0.90f, 0.99f, alpha * 0.85f), new Color(1.0f, 1.0f, 1.0f, alpha), crest);
                        tex.SetPixel(ox + x, oy + y, col);
                    }
                }
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 船頭破浪水簾＋飛散水珠 2x2 多變體動漫圖集 (4 種動感扇形液態水花浪頭＋晶亮水滴)
    private static Texture2D GenerateSplashSheetAtlasTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        int cell = size / 2;
        float[] seeds = { 0.9f, 3.8f, 7.2f, 12.1f };

        for (int ty = 0; ty < 2; ty++)
        {
            for (int tx = 0; tx < 2; tx++)
            {
                float seed = seeds[ty * 2 + tx];
                int ox = tx * cell;
                int oy = ty * cell;
                // 弧形水簾基底 + 飛散在弧緣外側的晶亮水滴
                Vector2[] arcBlobs = new Vector2[6];
                float[] arcRads = new float[6];
                for (int i = 0; i < 6; i++)
                {
                    float t = (i / 5f - 0.5f) * 2.1f; // 弧線分佈
                    float a = t + seed * 0.6f;
                    float radDist = 0.24f + 0.14f * Mathf.Cos(t * 1.4f);
                    arcBlobs[i] = new Vector2(Mathf.Sin(a) * radDist * 1.35f, Mathf.Cos(a) * radDist - 0.12f);
                    arcRads[i] = (0.20f - 0.05f * Mathf.Abs(t)) + 0.04f * Mathf.Sin(seed * 3f + i * 2.1f);
                }
                Vector2[] droplets = new Vector2[8];
                float[] dropRads = new float[8];
                for (int i = 0; i < 8; i++)
                {
                    float a = (i / 7f - 0.5f) * 2.8f + seed * 0.6f;
                    float d = 0.52f + 0.24f * Mathf.Abs(Mathf.Sin(seed * 2.3f + i * 3.7f));
                    droplets[i] = new Vector2(Mathf.Sin(a) * d, Mathf.Cos(a) * d - 0.08f);
                    dropRads[i] = 0.045f + 0.040f * Mathf.Abs(Mathf.Cos(seed * 1.9f + i * 2.9f));
                }

                float inv = 1f / (cell - 1);
                for (int y = 0; y < cell; y++)
                {
                    for (int x = 0; x < cell; x++)
                    {
                        Vector2 p = new Vector2(x * inv * 2f - 1f, y * inv * 2f - 1f);
                        float r = p.magnitude;
                        if (r > 0.95f) { tex.SetPixel(ox + x, oy + y, Color.clear); continue; }

                        float minD = 99f;
                        for (int i = 0; i < arcBlobs.Length; i++)
                            minD = Mathf.Min(minD, Vector2.Distance(p, arcBlobs[i]) - arcRads[i]);
                        for (int i = 0; i < droplets.Length; i++)
                            minD = Mathf.Min(minD, Vector2.Distance(p, droplets[i]) - dropRads[i]);

                        // 水簾下方微凹切口，形成動漫破浪弧形感
                        float innerCut = Vector2.Distance(p, new Vector2(0f, -0.34f)) - 0.24f;
                        float shapeD = Mathf.Max(minD, -innerCut);

                        float borderFade = 1f - HlslSmoothStep(0.84f, 0.95f, r);
                        float alpha = (1f - HlslSmoothStep(-0.018f, 0.042f, shapeD)) * borderFade;
                        if (alpha <= 0.005f) { tex.SetPixel(ox + x, oy + y, Color.clear); continue; }

                        float hi = HlslSmoothStep(-0.15f, 0.20f, Vector2.Dot(p, new Vector2(-0.42f, 0.91f)));
                        Color col = Color.Lerp(new Color(0.72f, 0.94f, 1.0f, alpha), new Color(1f, 1f, 1f, alpha), hi);
                        tex.SetPixel(ox + x, oy + y, col);
                    }
                }
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 水面雙層白浪擴散波紋環
    private static Texture2D GenerateWakeRippleTexture(string path, int size)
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
                float wobble = 0.03f * Mathf.Sin(ang * 6f + 0.5f) + 0.018f * Mathf.Cos(ang * 11f);
                float rw = r + wobble;

                float outerRing = Mathf.Exp(-Mathf.Pow((rw - 0.80f) / 0.075f, 2f));
                float innerRing = Mathf.Exp(-Mathf.Pow((rw - 0.58f) / 0.055f, 2f)) * 0.55f;
                float cut = 1f - HlslSmoothStep(0.90f, 0.99f, r);
                float alpha = Mathf.Clamp01((outerRing + innerRing) * cut);
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }
                tex.SetPixel(x, y, new Color(0.96f, 0.99f, 1.0f, alpha));
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 銳利折線動漫閃電弧貼圖 (十字＋斜折分岔電弧)
    private static Texture2D GenerateLightningBoltTexture(string path, int size)
    {
        Texture2D tex = GetOrCreateTex(path, size, size, out bool isNew);
        // 兩條銳利鋸齒閃電折線段
        Vector2[] boltA = { new Vector2(-0.85f, -0.25f), new Vector2(-0.38f, 0.22f), new Vector2(-0.05f, -0.14f), new Vector2(0.36f, 0.30f), new Vector2(0.84f, -0.05f) };
        Vector2[] boltB = { new Vector2(-0.32f, 0.18f), new Vector2(0.08f, 0.58f), new Vector2(0.45f, 0.72f) };
        Vector2[] boltC = { new Vector2(-0.05f, -0.14f), new Vector2(0.18f, -0.58f), new Vector2(0.55f, -0.74f) };

        float inv = 1f / (size - 1);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x * inv * 2f - 1f, y * inv * 2f - 1f);
                float d = MinPolyDist(p, boltA);
                d = Mathf.Min(d, MinPolyDist(p, boltB) * 1.25f);
                d = Mathf.Min(d, MinPolyDist(p, boltC) * 1.25f);

                float edgeCut = 1f - HlslSmoothStep(0.78f, 0.98f, p.magnitude);
                float core = (1f - HlslSmoothStep(0.015f, 0.055f, d)) * edgeCut;
                float glow = (1f - HlslSmoothStep(0.04f, 0.22f, d)) * edgeCut * 0.85f;
                float alpha = Mathf.Clamp01(Mathf.Max(core, glow));
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }

                Color c = Color.Lerp(new Color(1.0f, 0.14f, 0.22f, alpha), new Color(1.0f, 0.96f, 0.98f, alpha), core);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    private static float MinPolyDist(Vector2 p, Vector2[] pts)
    {
        float minD = 99f;
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector2 a = pts[i], b = pts[i + 1];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            float d = Vector2.Distance(p, a + ab * t);
            if (d < minD) minD = d;
        }
        return minD;
    }

    // 電漿核心星芒柔光貼圖
    private static Texture2D GeneratePlasmaFlareTexture(string path, int size)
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
                float core = Mathf.Pow(Mathf.Clamp01(1f - r * 1.15f), 2.2f);
                float halo = Mathf.Pow(Mathf.Clamp01(1f - r), 1.4f) * 0.65f;
                float ray = (Mathf.Exp(-Mathf.Abs(v) * 14f) + Mathf.Exp(-Mathf.Abs(u) * 14f)) * Mathf.Clamp01(1f - r * 1.1f) * 0.45f;
                float alpha = Mathf.Clamp01((core + halo + ray) * (1f - HlslSmoothStep(0.82f, 0.99f, r)));
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }
                Color c = Color.Lerp(new Color(1.0f, 0.16f, 0.24f, alpha), new Color(1.0f, 0.94f, 0.96f, alpha), core);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 船上 Wakamo 深紅彈幕光暈貼圖 (飽和深紅核心＋銳利收邊)
    private static Texture2D GenerateRedBulletTrailTexture(string path, int size)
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
                float alpha = 1f - HlslSmoothStep(0.22f, 0.96f, r);
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }
                float core = 1f - HlslSmoothStep(0.0f, 0.45f, r);
                Color c = Color.Lerp(new Color(0.68f, 0.04f, 0.06f, alpha), new Color(1.0f, 0.55f, 0.55f, alpha), core);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // =========================================================================
    // 工具函式
    // =========================================================================

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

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

    private static ParticleSystemRenderer SetupRenderer(ParticleSystem ps, Material mat, ParticleSystemRenderMode mode)
    {
        ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = mode;
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }

    private static Material CreateShaderMat(string path, string shaderName)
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
            if (!isNew) tex.Reinitialize(w, h, TextureFormat.RGBA32, true);
            else tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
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
