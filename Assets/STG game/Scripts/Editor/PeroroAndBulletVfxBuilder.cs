#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 第一組特效升級建置器 (Tools/STG/Upgrade Peroro Suction, WaterSplash And Enemy Bullets)：
// 1. Perorozilla 吸收吸風氣流 (Boss_Perorozilla -> SuctionWind)：四層動漫漩渦氣流＋收縮氣壓環＋口部渦流核＋吸捲光塵 (不改 StunStars!)
// 2. 落水噴濺水花 (WaterFX/FX_WaterSplash.prefab)：液態水柱＋弧形水冠＋2x2多變體白沫水霧＋水面波紋環
// 3. 敵方與小雞共用極性子彈 (EnemyBullet_SM05 / Peroro_LaserBolt / ShieldTrooper_ReflectedBullet / EnemyBullet_Round)：
//    全面換裝 STG/AnimePolarityBullet 高對比動漫彈幕材質 (白熾核＋高飽和藍/黃/紅＋深色賽璐璐外輪廓) 與非加亮尾跡光暈
public static class PeroroAndBulletVfxBuilder
{
    private const string VfxFolder = "Assets/STG game/resources/prefab/BulletAndSplashVFX";
    private const string BulletPolarityFolder = "Assets/STG game/resources/prefab/BulletPolarity";

    private const string BossPeroroPath = "Assets/STG game/resources/prefab/Boss_Perorozilla.prefab";
    private const string WaterSplashPath = "Assets/STG game/resources/prefab/WaterFX/FX_WaterSplash.prefab";

    private const string BulletSM05Path = "Assets/STG game/resources/prefab/EnemyBullet_SM05.prefab";
    private const string PeroroBoltPath = "Assets/STG game/resources/prefab/Peroro_LaserBolt.prefab";
    private const string ReflectedBulletPath = "Assets/STG game/resources/prefab/ShieldTrooper/ShieldTrooper_ReflectedBullet.prefab";
    private const string BulletRoundPath = "Assets/STG game/resources/prefab/EnemyBullet_Round.prefab";

    private const string BulletBodyBluePath = BulletPolarityFolder + "/Bullet_Body_Blue.mat";
    private const string BulletBodyYellowPath = BulletPolarityFolder + "/Bullet_Body_Yellow.mat";
    private const string BulletBodyRedPath = BulletPolarityFolder + "/Bullet_Body_Red.mat";
    private const string BulletGlowMatPath = BulletPolarityFolder + "/Bullet_Glow.mat";
    private const string BulletAlbedoPath = "Assets/STG game/resources/model/shooting item/Bullets Pack/Texture/Bullets_BaseColor.png";

    private const string HoverWaveFoamTexPath = "Assets/STG game/resources/prefab/HoverCraft/VFXUpgrade/Hover_WaveFoam_Tex.asset";
    private const string HoverWakeRippleTexPath = "Assets/STG game/resources/prefab/HoverCraft/VFXUpgrade/Hover_WakeRipple_Tex.asset";
    private const string EnergyRingTexPath = "Assets/STG game/resources/prefab/SkillFX/Anime_EnergyRing_Tex.asset";

    [MenuItem("Tools/STG/Upgrade Peroro Suction, WaterSplash And Enemy Bullets")]
    public static void UpgradeAll()
    {
        EnsureFolder(VfxFolder);

        // 1. 升級 Perorozilla 吸收吸風氣流 (不碰 StunStars!)
        UpgradePeroroSuctionWind();

        // 2. 升級 WaterFX/FX_WaterSplash.prefab
        UpgradeWaterSplash();

        // 3. 升級敵方／小雞共用極性子彈
        UpgradeAllEnemyBullets();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PeroroAndBulletVfxBuilder] 已完成 Perorozilla 吸收氣流、落水噴濺水花與全敵方／小雞極性子彈特效升級！");
    }

    // =========================================================================
    // 1. Perorozilla 吸收吸風氣流 (Boss_Perorozilla -> SuctionWind)
    // =========================================================================

    private static void UpgradePeroroSuctionWind()
    {
        Texture2D windRibbonTex = GenerateHorizontalWindRibbonTexture(VfxFolder + "/Peroro_WindRibbon_Tex.asset", 256, 64);
        Texture2D airRingTex = GenerateAirIntakeRingTexture(VfxFolder + "/Peroro_AirIntakeRing_Tex.asset", 256);
        Texture2D vortexSwirlTex = GenerateVortexSwirlTexture(VfxFolder + "/Peroro_VortexSwirl_Tex.asset", 256);
        Texture2D sparkleTex = GenerateCrispMoteTexture(VfxFolder + "/Peroro_AirMote_Tex.asset", 128);

        Material windMat = CreateParticleMat(VfxFolder + "/Peroro_SuctionRibbon.mat", windRibbonTex, new Color(1.18f, 1.25f, 1.32f, 1f), additive: false, queueOffset: 12, softFade: 0f);
        Material ringMat = CreateParticleMat(VfxFolder + "/Peroro_SuctionRing.mat", airRingTex, new Color(1.15f, 1.25f, 1.35f, 0.92f), additive: false, queueOffset: 10, softFade: 0f);
        Material swirlMat = CreateParticleMat(VfxFolder + "/Peroro_SuctionSwirl.mat", vortexSwirlTex, new Color(1.12f, 1.24f, 1.35f, 0.90f), additive: false, queueOffset: 11, softFade: 0f);
        Material moteMat = CreateParticleMat(VfxFolder + "/Peroro_SuctionMote.mat", sparkleTex, new Color(1.35f, 1.45f, 1.55f, 1f), additive: false, queueOffset: 13, softFade: 0f);

        GameObject root = PrefabUtility.LoadPrefabContents(BossPeroroPath);
        try
        {
            Transform suctionTf = root.transform.Find("SuctionWind");
            if (suctionTf == null)
            {
                Debug.LogWarning("[PeroroAndBulletVfxBuilder] 找不到 Boss_Perorozilla/SuctionWind");
                return;
            }

            // (A) 主吸風絲帶 (SuctionWind — 維持在原節點上以相容所有引用與測試)
            ParticleSystem wind = suctionTf.GetComponent<ParticleSystem>();
            if (wind != null)
            {
                var main = wind.main;
                main.duration = 5f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(-130f, -85f); // 高速內吸進嘴裡
                main.startSize = new ParticleSystem.MinMaxCurve(2.4f, 4.8f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.95f, 0.99f, 1.00f, 0.95f),
                    new Color(0.48f, 0.86f, 1.00f, 0.88f));
                main.maxParticles = 240;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;

                var em = wind.emission;
                em.enabled = true;
                em.rateOverTime = 135f;

                var sh = wind.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Sphere;
                sh.radius = 92f;
                sh.radiusThickness = 0.25f;

                // 加上輕微螺旋角速度與擾動，讓氣流呈動漫漩渦狀捲入口中
                var vel = wind.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);

                var sz = wind.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.35f),
                    new Keyframe(0.35f, 1.05f),
                    new Keyframe(0.85f, 0.72f),
                    new Keyframe(1f, 0.08f)));

                var col = wind.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(0.62f, 0.92f, 1.0f), 0f), new GradientColorKey(Color.white, 0.65f), new GradientColorKey(new Color(0.75f, 0.95f, 1.0f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.22f), new GradientAlphaKey(0.90f, 0.78f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(wind, windMat, ParticleSystemRenderMode.Stretch);
                r.velocityScale = 0.14f;
                r.lengthScale = 3.2f;
                r.sortingOrder = 2;
            }

            // (B) 內吸氣壓收縮環 (SuctionVortexRings — 從嘴巴前方快速往內縮進嘴中)
            ParticleSystem rings = GetOrCreateChildPs(suctionTf, "SuctionVortexRings");
            {
                rings.transform.localPosition = Vector3.zero;
                rings.transform.localRotation = Quaternion.identity;
                var main = rings.main;
                main.duration = 5f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = 0.65f;
                main.startSpeed = -115f;
                main.startSize = 58f;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.76f, 0.95f, 1.0f, 0.82f);
                main.maxParticles = 16;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;

                var em = rings.emission;
                em.enabled = true;
                em.rateOverTime = 5.5f;

                var sh = rings.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 2f;
                sh.position = new Vector3(0f, -8f, 72f); // 從場地方向朝 +Z 外側生成，沿 -Z 高速吸回嘴巴

                var sz = rings.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 1.45f, 0f, -1.2f),
                    new Keyframe(0.75f, 0.42f),
                    new Keyframe(1f, 0.08f)));

                var col = rings.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(0.55f, 0.88f, 1.0f), 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0.78f, 0.78f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var rot = rings.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(2.8f, 4.2f);

                var r = SetupRenderer(rings, ringMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 1;
            }

            // (C) 口部旋轉渦流核 (SuctionSwirlCore)
            ParticleSystem swirl = GetOrCreateChildPs(suctionTf, "SuctionSwirlCore");
            {
                swirl.transform.localPosition = new Vector3(0f, 0f, 6f);
                swirl.transform.localRotation = Quaternion.identity;
                var main = swirl.main;
                main.duration = 5f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = 0.55f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(28f, 42f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.86f, 0.97f, 1.0f, 0.85f);
                main.maxParticles = 12;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;

                var em = swirl.emission;
                em.enabled = true;
                em.rateOverTime = 8f;

                var sh = swirl.shape;
                sh.enabled = false;

                var sz = swirl.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 1.25f), new Keyframe(1f, 0.25f)));

                var col = swirl.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(0.55f, 0.88f, 1.0f), 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.82f, 0.3f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var rot = swirl.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(5.5f, 7.5f);

                var r = SetupRenderer(swirl, swirlMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 3;
            }

            // (D) 吸捲亮塵光點 (SuctionMotes)
            ParticleSystem motes = GetOrCreateChildPs(suctionTf, "SuctionMotes");
            {
                motes.transform.localPosition = Vector3.zero;
                motes.transform.localRotation = Quaternion.identity;
                var main = motes.main;
                main.duration = 5f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(-115f, -72f);
                main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4.6f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 1f), new Color(0.58f, 0.92f, 1f, 0.95f));
                main.maxParticles = 120;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;

                var em = motes.emission;
                em.enabled = true;
                em.rateOverTime = 55f;

                var sh = motes.shape;
                sh.enabled = true;
                sh.shapeType = ParticleSystemShapeType.Sphere;
                sh.radius = 96f;
                sh.radiusThickness = 0.35f;

                var vel = motes.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);

                var col = motes.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(0.7f, 0.94f, 1f), 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(motes, moteMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 4;
            }

            PrefabUtility.SaveAsPrefabAsset(root, BossPeroroPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 2. 落水噴濺水花 (WaterFX/FX_WaterSplash.prefab)
    // =========================================================================

    private static void UpgradeWaterSplash()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(WaterSplashPath) == null) return;

        Texture2D jetTex = GenerateHorizontalWaterJetTexture(VfxFolder + "/Water_SplashJet_Tex.asset", 256, 96);
        Texture2D foamAtlasTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HoverWaveFoamTexPath);
        if (foamAtlasTex == null) foamAtlasTex = GenerateCrispMoteTexture(VfxFolder + "/Water_FallbackFoam_Tex.asset", 128);
        Texture2D rippleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HoverWakeRippleTexPath);
        if (rippleTex == null) rippleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnergyRingTexPath);

        Material jetMat = CreateParticleMat(VfxFolder + "/Water_SplashJet.mat", jetTex, new Color(1.12f, 1.18f, 1.24f, 1f), additive: false, queueOffset: 10, softFade: 0.6f);
        Material foamMat = CreateParticleMat(VfxFolder + "/Water_SplashFoam.mat", foamAtlasTex, new Color(1.10f, 1.15f, 1.20f, 1f), additive: false, queueOffset: 8, softFade: 0.9f);
        Material rippleMat = CreateParticleMat(VfxFolder + "/Water_SplashRipple.mat", rippleTex, new Color(1.12f, 1.18f, 1.24f, 0.95f), additive: false, queueOffset: 5, softFade: 0f);

        GameObject root = PrefabUtility.LoadPrefabContents(WaterSplashPath);
        try
        {
            // (A) Column：主高聳動漫水柱
            Transform colTf = root.transform.Find("Column");
            if (colTf != null)
            {
                ParticleSystem ps = colTf.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.15f, 1.75f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(52f, 86f);
                main.startSize = new ParticleSystem.MinMaxCurve(4.2f, 8.2f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.00f, 1.00f, 1.00f, 0.96f),
                    new Color(0.76f, 0.95f, 1.00f, 0.92f));
                main.gravityModifier = 5.2f;
                var em = ps.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 44) });
                var col = ps.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.78f, 0.95f, 1f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.92f, 0.65f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(ps, jetMat, ParticleSystemRenderMode.Stretch);
                r.velocityScale = 0.09f;
                r.lengthScale = 2.6f;
                r.sortingOrder = 2;
            }

            // (B) Crown：四周炸開弧形水冠水珠
            Transform crownTf = root.transform.Find("Crown");
            if (crownTf != null)
            {
                ParticleSystem ps = crownTf.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.45f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(34f, 58f);
                main.startSize = new ParticleSystem.MinMaxCurve(2.8f, 5.4f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.00f, 1.00f, 1.00f, 0.96f),
                    new Color(0.72f, 0.94f, 1.00f, 0.90f));
                main.gravityModifier = 4.6f;
                var em = ps.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 56) });

                var r = SetupRenderer(ps, jetMat, ParticleSystemRenderMode.Stretch);
                r.velocityScale = 0.08f;
                r.lengthScale = 2.2f;
                r.sortingOrder = 3;
            }

            // (C) Mist：2x2 多變體動漫海沫雲團 (取代舊版單調模糊 FX_WaterMist!)
            Transform mistTf = root.transform.Find("Mist");
            if (mistTf != null)
            {
                ParticleSystem ps = mistTf.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(12f, 28f);
                main.startSize = new ParticleSystem.MinMaxCurve(18f, 32f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.flipRotation = 0.5f;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.00f, 1.00f, 1.00f, 0.92f),
                    new Color(0.80f, 0.96f, 1.00f, 0.86f));
                var em = ps.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0.02f, 24) });
                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.4f), new Keyframe(0.32f, 1.25f), new Keyframe(1f, 1.55f)));
                var col = ps.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.76f, 0.94f, 1f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.92f, 0.14f), new GradientAlphaKey(0.72f, 0.55f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                SetupRandomAtlas2x2(ps);
                var r = SetupRenderer(ps, foamMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 1;
            }

            // (D) Foam：貼水面擴散的蕾絲白沫環
            Transform foamTf = root.transform.Find("Foam");
            if (foamTf != null)
            {
                ParticleSystem ps = foamTf.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
                main.startSize = new ParticleSystem.MinMaxCurve(28f, 44f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.flipRotation = 0.5f;
                main.startColor = new Color(0.96f, 0.99f, 1.0f, 0.90f);
                var em = ps.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

                SetupRandomAtlas2x2(ps);
                var r = SetupRenderer(ps, foamMat, ParticleSystemRenderMode.HorizontalBillboard);
                r.sortingOrder = 0;
            }

            // (E) 新增 SplashRing：落水雙層同心白浪波紋環
            ParticleSystem ring = GetOrCreateChildPs(root.transform, "SplashRing");
            {
                ring.transform.localPosition = new Vector3(0f, 0.4f, 0f);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var main = ring.main;
                main.duration = 2.0f;
                main.loop = false;
                main.playOnAwake = true;
                main.startLifetime = 1.25f;
                main.startSpeed = 0f;
                main.startSize = 72f;
                main.startColor = new Color(0.96f, 0.99f, 1.0f, 0.95f);
                main.maxParticles = 4;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;

                var em = ring.emission;
                em.enabled = true;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1), new ParticleSystem.Burst(0.18f, 1) });

                var sh = ring.shape;
                sh.enabled = false;

                var sz = ring.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.25f, 0f, 2.6f), new Keyframe(1f, 1.45f, 0.2f, 0f)));

                var col = ring.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.75f, 0.95f, 1f), 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.65f, 0.45f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(ring, rippleMat, ParticleSystemRenderMode.Mesh);
                r.mesh = FxSpriteBurst.QuadMesh();
                r.alignment = ParticleSystemRenderSpace.Local;
                r.sortingOrder = 0;
            }

            PrefabUtility.SaveAsPrefabAsset(root, WaterSplashPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 3. 敵方與小雞共用極性子彈升級 (STG/AnimePolarityBullet + 非加亮清晰光暈尾跡)
    // =========================================================================

    private static void UpgradeAllEnemyBullets()
    {
        Texture2D bulletAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(BulletAlbedoPath);

        // (1) 恢復「3D 實體金屬彈頭」並升級高質感極性烤漆＋金屬高光＋邊緣能量鍍層 (與玩家純光線形成最自然的敵我區隔!)
        Material blueBody = ConfigurePhysicalPolarityBodyMat(
            BulletBodyBluePath, bulletAlbedo,
            tint: new Color(0.12f, 0.50f, 1.00f, 1f),
            shadow: new Color(0.03f, 0.12f, 0.36f, 1f),
            rim: new Color(0.42f, 1.25f, 2.55f, 1f),
            emission: new Color(0.08f, 0.38f, 1.05f, 1f));

        Material yellowBody = ConfigurePhysicalPolarityBodyMat(
            BulletBodyYellowPath, bulletAlbedo,
            tint: new Color(1.00f, 0.72f, 0.08f, 1f),
            shadow: new Color(0.38f, 0.18f, 0.02f, 1f),
            rim: new Color(2.50f, 1.85f, 0.30f, 1f),
            emission: new Color(1.00f, 0.65f, 0.05f, 1f));

        Material redBody = ConfigurePhysicalPolarityBodyMat(
            BulletBodyRedPath, bulletAlbedo,
            tint: new Color(0.95f, 0.14f, 0.16f, 1f),
            shadow: new Color(0.32f, 0.03f, 0.05f, 1f),
            rim: new Color(2.45f, 0.32f, 0.35f, 1f),
            emission: new Color(0.95f, 0.10f, 0.12f, 1f));

        // (2) 升級實體子彈的柔滑尾跡光暈 + 暗黑戰術煙絲核心 (外圈極性光尾＋內芯微黑氣流，與玩家純光線截然不同!)
        Texture2D auraTex = GenerateSilkyGlowTexture(VfxFolder + "/Bullet_SilkyGlow_Tex.asset", 128);
        Material glowMat = CreateParticleMat(BulletGlowMatPath, auraTex, new Color(1.28f, 1.28f, 1.28f, 0.88f), additive: false, queueOffset: 9, softFade: 0f);
        Material darkWispMat = CreateParticleMat(VfxFolder + "/Bullet_DarkWisp.mat", auraTex, new Color(0.06f, 0.07f, 0.10f, 0.72f), additive: false, queueOffset: 10, softFade: 0f);

        // (3) 逐一升級四個敵方／小雞共用實體子彈 Prefab
        UpgradeBulletPrefab(BulletSM05Path, glowMat, darkWispMat, defaultMat: blueBody, glowSize: 3.3f, trailLife: 0.16f, isLongBolt: false);
        UpgradeBulletPrefab(PeroroBoltPath, glowMat, darkWispMat, defaultMat: blueBody, glowSize: 3.8f, trailLife: 0.18f, isLongBolt: true);
        UpgradeBulletPrefab(ReflectedBulletPath, glowMat, darkWispMat, defaultMat: redBody, glowSize: 3.6f, trailLife: 0.17f, isLongBolt: false);
        UpgradeRoundBulletPrefab(BulletRoundPath, redBody, glowMat, darkWispMat);
    }

    private static Material ConfigurePhysicalPolarityBodyMat(string path, Texture2D albedo, Color tint, Color shadow, Color rim, Color emission)
    {
        Shader shader = Shader.Find("STG/AnimePolarityBullet");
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
        if (albedo != null) mat.SetTexture("_BaseMap", albedo);
        mat.SetColor("_TintColor", tint);
        mat.SetColor("_ShadowColor", shadow);
        mat.SetColor("_BlackMetalColor", new Color(0.13f, 0.15f, 0.19f, 1f));
        mat.SetColor("_BlackShadowColor", new Color(0.03f, 0.04f, 0.06f, 1f));
        mat.SetColor("_RimColor", rim);
        mat.SetColor("_EmissionColor", emission);
        mat.SetFloat("_GlossPower", 46f);
        mat.SetFloat("_GlossStrength", 1.35f);
        mat.SetFloat("_RimPower", 2.3f);
        mat.SetFloat("_AxisHalfLength", 0.055f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void UpgradeBulletPrefab(string prefabPath, Material glowMat, Material darkWispMat, Material defaultMat, float glowSize, float trailLife, bool isLongBolt)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            // 確保預設彈體就顯示新版動漫材質
            MeshRenderer mr = root.GetComponentInChildren<MeshRenderer>(true);
            if (mr != null && defaultMat != null)
            {
                mr.sharedMaterial = defaultMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            // 調整 BulletPolarityVisual 的粒子光暈色，讓藍／黃／紅三色拖尾光暈在亮色場地上鮮明飽滿
            BulletPolarityVisual bpv = root.GetComponent<BulletPolarityVisual>();
            if (bpv != null)
            {
                SerializedObject so = new SerializedObject(bpv);
                SerializedProperty styles = so.FindProperty("styles");
                for (int i = 0; i < styles.arraySize; i++)
                {
                    var el = styles.GetArrayElementAtIndex(i);
                    var pol = (BulletPolarity)el.FindPropertyRelative("polarity").enumValueIndex;
                    if (pol == BulletPolarity.Blue)
                        el.FindPropertyRelative("glowColor").colorValue = new Color(0.14f, 0.62f, 1.00f, 0.92f);
                    else if (pol == BulletPolarity.Yellow)
                        el.FindPropertyRelative("glowColor").colorValue = new Color(1.00f, 0.74f, 0.08f, 0.94f);
                    else
                        el.FindPropertyRelative("glowColor").colorValue = new Color(1.00f, 0.14f, 0.18f, 0.95f);
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 升級跟隨實體彈頭的 Glow 粒子為乾淨滑順的 World 空間漸隱能量尾流 (緊跟彈尾、絕不遮蓋 3D 實體金屬彈頭!)
            Transform glowTf = root.transform.Find("Glow");
            if (glowTf != null)
            {
                glowTf.localPosition = new Vector3(0f, 0f, -0.02f);
                ParticleSystem ps = glowTf.GetComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(trailLife * 0.85f, trailLife);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(glowSize * 0.90f, glowSize);
                main.startRotation = 0f;
                main.maxParticles = 48;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Local;

                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = 24f;
                em.rateOverDistance = isLongBolt ? 2.2f : 2.6f;

                var sh = ps.shape;
                sh.enabled = false;

                var rot = ps.rotationOverLifetime;
                rot.enabled = false;

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.95f),
                    new Keyframe(0.35f, 0.65f),
                    new Keyframe(1f, 0.12f)));

                var col = ps.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0.76f, 0f), new GradientAlphaKey(0.45f, 0.45f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var r = SetupRenderer(ps, glowMat, ParticleSystemRenderMode.Billboard);
                r.sortingOrder = 0;

                // 內芯微黑戰術氣流絲 (掛在 Glow 底下，隨 Glow 同步啟停，為藍/黃/紅尾光增添俐落黑色層次!)
                ConfigureDarkCoreWisp(glowTf, darkWispMat, glowSize * 0.44f, trailLife * 0.72f, isLongBolt ? 2.4f : 2.8f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureDarkCoreWisp(Transform parent, Material darkWispMat, float size, float life, float rateDist)
    {
        ParticleSystem wisp = GetOrCreateChildPs(parent, "DarkCoreWisp");
        wisp.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        var main = wisp.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.8f, life);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.85f, size);
        main.startColor = new Color(1f, 1f, 1f, 0.78f);
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;

        var em = wisp.emission;
        em.enabled = true;
        em.rateOverTime = 20f;
        em.rateOverDistance = rateDist;

        var sh = wisp.shape;
        sh.enabled = false;

        var sz = wisp.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.90f),
            new Keyframe(0.40f, 0.55f),
            new Keyframe(1f, 0.08f)));

        var col = wisp.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0.45f, 0.45f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = SetupRenderer(wisp, darkWispMat, ParticleSystemRenderMode.Billboard);
        r.sortingOrder = 1;
    }

    private static void UpgradeRoundBulletPrefab(string prefabPath, Material redBody, Material glowMat, Material darkWispMat)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            MeshRenderer mr = root.GetComponentInChildren<MeshRenderer>(true);
            if (mr != null)
            {
                mr.sharedMaterial = redBody;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            ParticleSystem glow = GetOrCreateChildPs(root.transform, "Glow");
            glow.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            var main = glow.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.16f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(2.4f, 2.9f);
            main.startRotation = 0f;
            main.startColor = new Color(0.95f, 0.14f, 0.18f, 0.88f);
            main.maxParticles = 36;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            var em = glow.emission;
            em.enabled = true;
            em.rateOverTime = 22f;
            em.rateOverDistance = 2.4f;
            var sh = glow.shape;
            sh.enabled = false;
            var rot = glow.rotationOverLifetime;
            rot.enabled = false;
            var sz = glow.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.95f, 1f, 0.12f));
            var col = glow.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = SetupRenderer(glow, glowMat, ParticleSystemRenderMode.Billboard);
            r.sortingOrder = 0;
            ConfigureDarkCoreWisp(glow.transform, darkWispMat, 1.25f, 0.11f, 2.6f);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 程序化高質感動漫貼圖產生器
    // =========================================================================

    // 水平 X 軸動漫吸風絲帶 (Stretch 專用：X=0 銳利尾端 → X=1 流線亮頭)
    private static Texture2D GenerateHorizontalWindRibbonTexture(string path, int w, int h)
    {
        Texture2D tex = GetOrCreateTex(path, w, h, out bool isNew);
        for (int y = 0; y < h; y++)
        {
            float v = (y / (float)(h - 1)) * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                // 動漫風線：中前段飽滿、兩端銳利收尖
                float env = Mathf.Sin(u * Mathf.PI);
                float profile = Mathf.Pow(Mathf.Clamp01(env), 0.65f) * 0.72f;
                // 微微彎弧風線感
                float bend = Mathf.Sin(u * Mathf.PI * 2f) * 0.12f;
                float dy = Mathf.Abs(v - bend) / Mathf.Max(0.001f, profile);

                float alpha = (1f - HlslSmoothStep(0.25f, 1.0f, dy)) * HlslSmoothStep(0.0f, 0.08f, u) * (1f - HlslSmoothStep(0.92f, 1.0f, u));
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }

                float core = 1f - HlslSmoothStep(0.0f, 0.45f, dy);
                Color c = Color.Lerp(new Color(0.55f, 0.88f, 1.0f, alpha), new Color(1.0f, 1.0f, 1.0f, alpha), core);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 吸收氣壓收縮風環貼圖 (帶斷續動漫氣流弧段)
    private static Texture2D GenerateAirIntakeRingTexture(string path, int size)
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

                float ringA = Mathf.Exp(-Mathf.Pow((r - 0.76f) / 0.065f, 2f)) * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(ang * 2f + 0.4f)));
                float ringB = Mathf.Exp(-Mathf.Pow((r - 0.54f) / 0.045f, 2f)) * (0.35f + 0.65f * Mathf.Abs(Mathf.Cos(ang * 3f - 0.8f))) * 0.75f;
                float cut = 1f - HlslSmoothStep(0.88f, 0.98f, r);
                float alpha = Mathf.Clamp01((ringA + ringB) * cut);
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }

                float core = HlslSmoothStep(0.55f, 0.92f, ringA + ringB);
                Color c = Color.Lerp(new Color(0.52f, 0.88f, 1.0f, alpha), new Color(1f, 1f, 1f, alpha), core);
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 口部漩渦氣流核貼圖 (三臂動漫螺旋風漩)
    private static Texture2D GenerateVortexSwirlTexture(string path, int size)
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
                if (r > 0.98f) { tex.SetPixel(x, y, Color.clear); continue; }
                float ang = Mathf.Atan2(v, u);

                float spiral = Mathf.Sin(ang * 3f + r * 9.5f);
                float arms = HlslSmoothStep(0.18f, 0.88f, spiral) * HlslSmoothStep(0.08f, 0.30f, r) * (1f - HlslSmoothStep(0.65f, 0.96f, r));
                float center = Mathf.Pow(Mathf.Clamp01(1f - r * 1.45f), 2.0f) * 0.75f;
                float alpha = Mathf.Clamp01(arms + center);
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }

                Color c = Color.Lerp(new Color(0.50f, 0.88f, 1.0f, alpha), new Color(1f, 1f, 1f, alpha), Mathf.Clamp01(center + arms * 0.6f));
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 水平 X 軸液態水柱水花貼圖 (FX_WaterSplash Stretch 專用)
    private static Texture2D GenerateHorizontalWaterJetTexture(string path, int w, int h)
    {
        Texture2D tex = GetOrCreateTex(path, w, h, out bool isNew);
        for (int y = 0; y < h; y++)
        {
            float v = (y / (float)(h - 1)) * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                // 水滴淚滴形＋中段波動浪花
                float wave = 0.08f * Mathf.Sin(u * 14f);
                float profile = u < 0.72f
                    ? Mathf.Pow(Mathf.Clamp01(u / 0.72f), 0.70f) * (0.76f + wave)
                    : Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((u - 0.72f) / 0.28f, 2f))) * 0.78f;
                float dy = Mathf.Abs(v) / Mathf.Max(0.001f, profile);

                float alpha = (1f - HlslSmoothStep(0.55f, 1.0f, dy)) * HlslSmoothStep(0.0f, 0.08f, u) * (1f - HlslSmoothStep(0.95f, 1.0f, u));
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }

                float whiteTip = HlslSmoothStep(0.45f, 0.85f, u) * (1f - HlslSmoothStep(0.15f, 0.75f, dy));
                Color c = Color.Lerp(new Color(0.68f, 0.93f, 1.0f, alpha), new Color(1.0f, 1.0f, 1.0f, alpha), Mathf.Clamp01(whiteTip + (1f - dy) * 0.45f));
                tex.SetPixel(x, y, c);
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // 實體子彈專用柔滑能量尾光貼圖 (純高斯平滑漸散，重疊成絲滑光尾、絕不搶掉 3D 實體彈頭焦點!)
    private static Texture2D GenerateSilkyGlowTexture(string path, int size)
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
                if (r > 0.98f) { tex.SetPixel(x, y, Color.clear); continue; }

                float core = Mathf.Pow(Mathf.Clamp01(1f - r * 1.12f), 2.0f);
                float halo = Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f) * 0.48f;
                float alpha = Mathf.Clamp01((core * 0.78f + halo) * (1f - HlslSmoothStep(0.72f, 0.98f, r)));
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return SaveTex(tex, path, isNew);
    }

    private static Texture2D GenerateCrispMoteTexture(string path, int size)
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
                float diamond = Mathf.Abs(u) + Mathf.Abs(v);
                float star = 1f - HlslSmoothStep(0.18f, 0.85f, diamond);
                float core = 1f - HlslSmoothStep(0.08f, 0.48f, r);
                float alpha = Mathf.Clamp01(Mathf.Max(star, core)) * (1f - HlslSmoothStep(0.82f, 0.98f, r));
                if (alpha <= 0.005f) { tex.SetPixel(x, y, Color.clear); continue; }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return SaveTex(tex, path, isNew);
    }

    // =========================================================================
    // 工具函式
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
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);
        tsa.cycleCount = 1;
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
