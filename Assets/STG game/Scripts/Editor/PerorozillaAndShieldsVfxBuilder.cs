#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// 佩洛洛吉拉全套特效升級 + 敵方四色球體護盾日間可視化 + 變雞提示面板 BA 美術重製建置器：
// 1. 敵方四色屬性球體護盾 (ChickenShield_Blue / Yellow / Green / Red)：強化日間亮場地辨識度 (保留內部小雞清晰可見)
// 2. 石頭落地煙塵 (AreaStrike_Dust.prefab)：升級為 4 層日系動漫碎石衝擊塵雲＋碎石片＋地面塵環
// 3. 水球 (Boss_WaterBall.prefab)：升級 STG/WaterDrop 有機液體晃動＋內焦散＋雙層水珠高光＋動漫水滴拖尾
// 4. 水球落地變雞粉色水波 (Boss_WaterRipple.prefab)：STG/AnimeWaterWave 雙層粉色波浪環＋3D 粉色水花牆＋噴濺粉水滴
// 5. 召喚小雞吐口水特效 (Peroro_MouthSpitFx.prefab)：純特效無傷害，自動接上 Boss_Perorozilla.prefab
// 6. 變成雞提示面板 (BattleHUD.prefab -> ChickenEscapeBar)：全面重製為蔚藍檔案戰術警告卡＋Peroro 徽章＋交替閃爍 [A]/[D] 鍵帽＋光澤進度條
public static class PerorozillaAndShieldsVfxBuilder
{
    private const string PeroroFolder = "Assets/STG game/resources/prefab/Perorozilla";
    private const string FxFolder = "Assets/STG game/resources/prefab/SkillFX";
    private const string BossPath = "Assets/STG game/resources/prefab/Boss_Perorozilla.prefab";
    private const string StrikeDustPath = "Assets/STG game/resources/prefab/AreaStrike_Dust.prefab";
    private const string WaterBallPath = PeroroFolder + "/Boss_WaterBall.prefab";
    private const string WaterRipplePath = PeroroFolder + "/Boss_WaterRipple.prefab";
    private const string MouthSpitPath = PeroroFolder + "/Peroro_MouthSpitFx.prefab";
    private const string HudPath = "Assets/STG game/resources/prefab/UI/BattleHUD.prefab";

    private const string WaterDropTexPath = PeroroFolder + "/Peroro_WaterDrop_Tex.asset";
    private const string WaterBubbleTexPath = PeroroFolder + "/Peroro_WaterBubble_Tex.asset";
    private const string RockShardTexPath = PeroroFolder + "/Peroro_RockShard_Tex.asset";

    [MenuItem("Tools/STG/Upgrade Perorozilla VFX, Enemy Shields & Chicken UI")]
    public static void UpgradeAll()
    {
        EnsureFolder(PeroroFolder);

        UpgradeEnemySphereShields();
        UpgradeDebrisLandingDust();
        UpgradeWaterBallAndPinkRipple();
        BuildAndWireSummonMouthSpit();
        RedesignChickenEscapeUI();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PerorozillaAndShieldsVfxBuilder] 已完成敵方球體護盾日間強化、佩洛洛吉拉石頭煙塵／水球／粉色水波／吐口水特效與變雞 UI 重製！");
    }

    // =========================================================================
    // 1. 敵方四色球體屬性盾 (日間亮青地板清晰可辨，同時保持內部小雞清楚！)
    // =========================================================================
    public static void UpgradeEnemySphereShields()
    {
        TuneShield(PeroroFolder + "/ChickenShield_Blue.mat",
            new Color(0.06f, 0.30f, 0.96f, 1f),
            new Color(0.28f, 0.72f, 1.85f, 1f),
            new Color(0.14f, 0.52f, 1.50f, 1f));

        TuneShield(PeroroFolder + "/ChickenShield_Yellow.mat",
            new Color(0.96f, 0.66f, 0.04f, 1f),
            new Color(1.85f, 1.38f, 0.22f, 1f),
            new Color(1.50f, 1.02f, 0.12f, 1f));

        TuneShield(PeroroFolder + "/ChickenShield_Green.mat",
            new Color(0.04f, 0.72f, 0.24f, 1f),
            new Color(0.26f, 1.72f, 0.58f, 1f),
            new Color(0.12f, 1.35f, 0.42f, 1f));

        TuneShield(PeroroFolder + "/ChickenShield_Red.mat",
            new Color(0.92f, 0.10f, 0.16f, 1f),
            new Color(1.85f, 0.36f, 0.32f, 1f),
            new Color(1.48f, 0.20f, 0.22f, 1f));
    }

    private static void TuneShield(string path, Color baseCol, Color rimCol, Color gridCol)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) return;
        mat.SetColor("_BaseColor", baseCol);
        mat.SetColor("_RimColor", rimCol);
        mat.SetColor("_GridColor", gridCol);
        mat.SetFloat("_FillAlpha", 0.095f);
        mat.SetFloat("_RimPower", 2.35f);
        mat.SetFloat("_RimAlpha", 0.78f);
        mat.SetFloat("_GridWidth", 0.034f);
        mat.SetFloat("_GridStrength", 0.78f);
        mat.SetFloat("_ScanSpeed", 1.8f);
        mat.SetFloat("_PulseSpeed", 3.0f);
        EditorUtility.SetDirty(mat);
    }

    // =========================================================================
    // 2. 佩洛洛吉拉石頭落地煙塵 (AreaStrike_Dust.prefab)：4 層日系動漫衝擊塵雲＋碎石＋塵環
    // =========================================================================
    public static void UpgradeDebrisLandingDust()
    {
        Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FxFolder + "/Anime_CloudPuff_Tex.asset");
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FxFolder + "/Anime_EnergyRing_Tex.asset");
        Texture2D shardTex = GetOrCreateRockShardTex();

        // 材質底色維持明亮純白/微暖白，避免在 Linear 空間下與 startColor × colorOverLifetime 三重相乘變成泥黑！
        Material dustRingMat = MakeParticleMat(PeroroFolder + "/Peroro_DebrisDustCloud.mat", cloudTex, new Color(1.12f, 1.08f, 1.02f, 0.95f), false, 18);
        Material dustPlumeMat = MakeParticleMat(PeroroFolder + "/Peroro_DebrisDustPlume.mat", cloudTex, new Color(1.06f, 1.02f, 0.98f, 0.92f), false, 19);
        Material rockShardMat = MakeParticleMat(PeroroFolder + "/Peroro_DebrisRockShard.mat", shardTex, new Color(1.0f, 0.98f, 0.96f, 1f), false, 21);
        Material shockRingMat = MakeParticleMat(PeroroFolder + "/Peroro_DebrisShockRing.mat", ringTex, new Color(1.15f, 1.08f, 0.96f, 0.88f), false, 17);

        GameObject root = PrefabUtility.LoadPrefabContents(StrikeDustPath);
        try
        {
            Transform oldExp = root.transform.Find("Explosion");
            if (oldExp != null) Object.DestroyImmediate(oldExp.gameObject);
            Transform oldPlume = root.transform.Find("Plume");
            if (oldPlume != null) Object.DestroyImmediate(oldPlume.gameObject);

            // 1) 主粒子 Explosion (AreaStrike.explosionParticles 播放並依半徑縮放)：
            //    貼地向外翻滾的多尺寸賽璐珞動漫塵雲環 (大小交錯、捲曲擴散，徹底擺脫單調灰霧!)
            GameObject expGo = new GameObject("Explosion");
            expGo.transform.SetParent(root.transform, false);
            expGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            ParticleSystem eps = expGo.AddComponent<ParticleSystem>();
            eps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var em = eps.main;
            em.loop = false;
            em.playOnAwake = false;
            em.duration = 1.15f;
            em.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            em.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 12.5f);
            em.startSize = new ParticleSystem.MinMaxCurve(2.4f, 5.6f);
            em.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            em.startColor = new ParticleSystem.MinMaxGradient(new Color(0.98f, 0.95f, 0.90f, 0.95f), new Color(0.86f, 0.82f, 0.76f, 0.92f));
            em.gravityModifier = -0.10f;
            em.maxParticles = 48;
            var ee = eps.emission;
            ee.rateOverTime = 0f;
            ee.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
            var esh = eps.shape;
            esh.enabled = true;
            esh.shapeType = ParticleSystemShapeType.Circle;
            esh.radius = 2.6f;
            esh.radiusThickness = 0.45f;
            esh.rotation = new Vector3(-90f, 0f, 0f);
            var elim = eps.limitVelocityOverLifetime;
            elim.enabled = true;
            elim.limit = 2.2f;
            elim.dampen = 0.24f;
            var esz = eps.sizeOverLifetime;
            esz.enabled = true;
            esz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f), new Keyframe(0.22f, 1.18f), new Keyframe(1f, 0.72f)));
            var ecol = eps.colorOverLifetime;
            ecol.enabled = true;
            ecol.color = DustFadeGradient(Color.white, new Color(0.90f, 0.87f, 0.83f, 1f));
            var erot = eps.rotationOverLifetime;
            erot.enabled = true;
            erot.z = new ParticleSystem.MinMaxCurve(-2.8f, 2.8f);
            var epsr = expGo.GetComponent<ParticleSystemRenderer>();
            epsr.sharedMaterial = dustRingMat;
            epsr.renderMode = ParticleSystemRenderMode.Billboard;
            epsr.shadowCastingMode = ShadowCastingMode.Off;

            // 2) Plume：落點中央向上翻騰的多層次動漫煙柱 (由小到大澎湃上衝!)
            GameObject plumeGo = new GameObject("Plume");
            plumeGo.transform.SetParent(expGo.transform, false);
            ParticleSystem pps = plumeGo.AddComponent<ParticleSystem>();
            pps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pm = pps.main;
            pm.loop = false;
            pm.playOnAwake = false;
            pm.duration = 1.15f;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 11.0f);
            pm.startSize = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            pm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            pm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.96f, 0.93f, 0.88f, 0.92f), new Color(0.82f, 0.78f, 0.74f, 0.88f));
            pm.gravityModifier = 0.25f;
            pm.maxParticles = 32;
            var pe = pps.emission;
            pe.rateOverTime = 0f;
            pe.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
            var psh = pps.shape;
            psh.enabled = true;
            psh.shapeType = ParticleSystemShapeType.Cone;
            psh.angle = 32f;
            psh.radius = 1.6f;
            psh.rotation = new Vector3(-90f, 0f, 0f);
            var psz = pps.sizeOverLifetime;
            psz.enabled = true;
            psz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.4f), new Keyframe(0.35f, 1.25f), new Keyframe(1f, 0.85f)));
            var pcol = pps.colorOverLifetime;
            pcol.enabled = true;
            pcol.color = DustFadeGradient(Color.white, new Color(0.88f, 0.85f, 0.82f, 1f));
            var ppsr = plumeGo.GetComponent<ParticleSystemRenderer>();
            ppsr.sharedMaterial = dustPlumeMat;
            ppsr.renderMode = ParticleSystemRenderMode.Billboard;
            ppsr.shadowCastingMode = ShadowCastingMode.Off;

            // 3) RockShards：落地飛濺的銳利動漫碎石塊 (帶重力拋物線與高速翻滾!)
            GameObject shardGo = new GameObject("RockShards");
            shardGo.transform.SetParent(expGo.transform, false);
            ParticleSystem sps = shardGo.AddComponent<ParticleSystem>();
            sps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = sps.main;
            sm.loop = false;
            sm.playOnAwake = false;
            sm.duration = 0.9f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(8.0f, 17.0f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.25f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.76f, 0.72f, 0.68f, 1f), new Color(0.56f, 0.52f, 0.48f, 1f));
            sm.gravityModifier = 2.4f;
            sm.maxParticles = 32;
            var se = sps.emission;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var ssh = sps.shape;
            ssh.enabled = true;
            ssh.shapeType = ParticleSystemShapeType.Cone;
            ssh.angle = 52f;
            ssh.radius = 1.4f;
            ssh.rotation = new Vector3(-90f, 0f, 0f);
            var srot = sps.rotationOverLifetime;
            srot.enabled = true;
            srot.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            var ssz = sps.sizeOverLifetime;
            ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.75f, 0.9f), new Keyframe(1f, 0f)));
            var spsr = shardGo.GetComponent<ParticleSystemRenderer>();
            spsr.sharedMaterial = rockShardMat;
            spsr.renderMode = ParticleSystemRenderMode.Billboard;
            spsr.shadowCastingMode = ShadowCastingMode.Off;

            // 4) DustShockRing：落點瞬間貼地炸開的衝擊塵波環
            GameObject ringGo = new GameObject("DustShockRing");
            ringGo.transform.SetParent(expGo.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            ParticleSystem rps = ringGo.AddComponent<ParticleSystem>();
            rps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rm = rps.main;
            rm.loop = false;
            rm.playOnAwake = false;
            rm.duration = 0.55f;
            rm.startLifetime = 0.42f;
            rm.startSpeed = 0f;
            rm.startSize = 14.5f;
            rm.startColor = new Color(0.96f, 0.90f, 0.80f, 0.92f);
            rm.maxParticles = 4;
            var re = rps.emission;
            re.rateOverTime = 0f;
            re.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
            var rsh = rps.shape; rsh.enabled = false;
            var rsz = rps.sizeOverLifetime;
            rsz.enabled = true;
            rsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.25f), new Keyframe(0.55f, 1.10f), new Keyframe(1f, 1.40f)));
            var rcol = rps.colorOverLifetime;
            rcol.enabled = true;
            rcol.color = FadeOutGradient(Color.white);
            var rpsr = ringGo.GetComponent<ParticleSystemRenderer>();
            rpsr.sharedMaterial = shockRingMat;
            rpsr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            rpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 接回 AreaStrike.explosionParticles
            AreaStrike strike = root.GetComponent<AreaStrike>();
            if (strike != null)
            {
                SerializedObject so = new SerializedObject(strike);
                so.FindProperty("explosionParticles").objectReferenceValue = eps;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, StrikeDustPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =========================================================================
    // 3. 佩洛洛吉拉水球 (Boss_WaterBall) + 落地粉色水波 (Boss_WaterRipple)
    // =========================================================================
    public static void UpgradeWaterBallAndPinkRipple()
    {
        Texture2D dropTex = GetOrCreateWaterDropTex();
        Texture2D bubbleTex = GetOrCreateWaterBubbleTex();
        Mesh polarDisc = AssetDatabase.LoadAssetAtPath<Mesh>(FxFolder + "/Anime_PolarDiscMesh.asset");
        Mesh plasmaWall = AssetDatabase.LoadAssetAtPath<Mesh>(FxFolder + "/Anime_PlasmaWallMesh.asset");

        // --- A) 升級 Boss_WaterBall.prefab (相容 WaterBall_HasAWaterRing_AndDropletTrail 測試!) ---
        Material ballMat = AssetDatabase.LoadAssetAtPath<Material>(PeroroFolder + "/WaterBall_Body.mat");
        if (ballMat == null) ballMat = GetOrCreateMat(PeroroFolder + "/WaterBall_Body.mat", "STG/WaterDrop");
        else ballMat.shader = Shader.Find("STG/WaterDrop");
        // 晶瑩剔透的粉櫻水球 (A=0.50 符合 0.3~0.75、RimColor.a=0.95 > Color.a，直接預告炸開後的粉色水波!)
        ballMat.SetColor("_Color", new Color(0.95f, 0.44f, 0.74f, 0.50f));
        ballMat.SetColor("_RimColor", new Color(1.00f, 0.85f, 0.96f, 0.95f));
        ballMat.SetFloat("_RimPower", 2.15f);
        ballMat.SetColor("_HighlightColor", new Color(1.0f, 0.98f, 1.0f, 1.0f));
        ballMat.SetVector("_HighlightDir", new Vector4(-0.42f, 0.56f, 0.72f, 0f));
        ballMat.SetFloat("_HighlightSize", 0.90f);
        ballMat.SetColor("_DeepTint", new Color(0.62f, 0.10f, 0.40f, 1f));
        ballMat.SetFloat("_WobbleAmp", 0.058f);
        ballMat.SetFloat("_WobbleSpeed", 6.8f);
        ballMat.SetFloat("_CausticStrength", 0.48f);
        ballMat.renderQueue = 3018;
        EditorUtility.SetDirty(ballMat);

        Material ringMat = AssetDatabase.LoadAssetAtPath<Material>(PeroroFolder + "/WaterRing_Body.mat");
        if (ringMat == null) ringMat = GetOrCreateMat(PeroroFolder + "/WaterRing_Body.mat", "STG/WaterDrop");
        else ringMat.shader = Shader.Find("STG/WaterDrop");
        ringMat.SetColor("_Color", new Color(0.98f, 0.58f, 0.82f, 0.44f));
        ringMat.SetColor("_RimColor", new Color(1.00f, 0.90f, 0.98f, 0.94f));
        ringMat.SetFloat("_RimPower", 1.85f);
        ringMat.SetColor("_HighlightColor", new Color(1.0f, 1.0f, 1.0f, 1.0f));
        ringMat.SetVector("_HighlightDir", new Vector4(-0.40f, 0.55f, 0.72f, 0f));
        ringMat.SetFloat("_HighlightSize", 0.88f);
        ringMat.SetColor("_DeepTint", new Color(0.72f, 0.16f, 0.48f, 1f));
        ringMat.SetFloat("_WobbleAmp", 0.045f);
        ringMat.SetFloat("_WobbleSpeed", 8.5f);
        ringMat.SetFloat("_CausticStrength", 0.35f);
        ringMat.renderQueue = 3019;
        EditorUtility.SetDirty(ringMat);

        Material pinkDropMat = MakeParticleMat(PeroroFolder + "/WaterBall_Drop.mat", dropTex, new Color(1.12f, 0.74f, 0.94f, 0.95f), false, 22);
        Material pinkBubbleMat = MakeParticleMat(PeroroFolder + "/Peroro_PinkBubble.mat", bubbleTex, new Color(1.10f, 0.76f, 0.94f, 0.92f), false, 23);

        GameObject ballRoot = PrefabUtility.LoadPrefabContents(WaterBallPath);
        try
        {
            Transform bubbleTr = ballRoot.transform.Find("Bubble");
            if (bubbleTr != null && bubbleTr.TryGetComponent(out Renderer br))
            {
                br.sharedMaterial = ballMat;
                bubbleTr.localScale = new Vector3(5.8f, 5.4f, 6.4f); // 微微水滴拉長感
            }

            Transform wrTr = ballRoot.transform.Find("WaterRing");
            if (wrTr != null && wrTr.TryGetComponent(out Renderer wr))
            {
                wr.sharedMaterial = ringMat;
                wrTr.localRotation = Quaternion.Euler(22f, 0f, -16f);
                wrTr.localScale = Vector3.one * 1.15f;
            }

            Transform trailTr = ballRoot.transform.Find("DropletTrail");
            if (trailTr != null && trailTr.TryGetComponent(out ParticleSystem tps))
            {
                tps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var tm = tps.main;
                tm.loop = true;
                tm.playOnAwake = true;
                tm.simulationSpace = ParticleSystemSimulationSpace.World;
                tm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
                tm.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.8f);
                tm.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
                tm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.86f, 0.95f, 0.95f), new Color(0.98f, 0.58f, 0.82f, 0.92f));
                tm.gravityModifier = 0.85f;
                tm.maxParticles = 96;
                var te = tps.emission;
                te.rateOverTime = 24f;
                te.rateOverDistance = 1.4f;
                var tsh = tps.shape;
                tsh.enabled = true;
                tsh.shapeType = ParticleSystemShapeType.Sphere;
                tsh.radius = 2.6f;
                var tsz = tps.sizeOverLifetime;
                tsz.enabled = true;
                tsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));
                var tpsr = trailTr.GetComponent<ParticleSystemRenderer>();
                tpsr.sharedMaterial = pinkDropMat;
                tpsr.renderMode = ParticleSystemRenderMode.Stretch;
                tpsr.velocityScale = 0.06f;
                tpsr.lengthScale = 1.85f;
                tpsr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // 額外加上飄散的粉色透明小水泡 (增添液體水感!)
            Transform oldBub = ballRoot.transform.Find("SplashBubbles");
            if (oldBub != null) Object.DestroyImmediate(oldBub.gameObject);
            GameObject bubGo = new GameObject("SplashBubbles");
            bubGo.transform.SetParent(ballRoot.transform, false);
            ParticleSystem bps = bubGo.AddComponent<ParticleSystem>();
            bps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var bm = bps.main;
            bm.loop = true;
            bm.playOnAwake = true;
            bm.simulationSpace = ParticleSystemSimulationSpace.World;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            bm.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.20f);
            bm.startColor = new Color(1.0f, 0.84f, 0.95f, 0.90f);
            bm.gravityModifier = -0.15f;
            bm.maxParticles = 48;
            var be = bps.emission;
            be.rateOverTime = 14f;
            be.rateOverDistance = 0.7f;
            var bsh = bps.shape;
            bsh.enabled = true;
            bsh.shapeType = ParticleSystemShapeType.Sphere;
            bsh.radius = 3.0f;
            var bsz = bps.sizeOverLifetime;
            bsz.enabled = true;
            bsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.5f, 1.0f), new Keyframe(1f, 0f)));
            var bpsr = bubGo.GetComponent<ParticleSystemRenderer>();
            bpsr.sharedMaterial = pinkBubbleMat;
            bpsr.renderMode = ParticleSystemRenderMode.Billboard;
            bpsr.shadowCastingMode = ShadowCastingMode.Off;

            PrefabUtility.SaveAsPrefabAsset(ballRoot, WaterBallPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(ballRoot);
        }

        // --- B) 升級 Boss_WaterRipple.prefab 為「粉色動漫水波 (STG/AnimeWaterWave)」！ ---
        Material waveDiscMat = GetOrCreateMat(PeroroFolder + "/Peroro_PinkWaterDisc.mat", "STG/AnimeWaterWave");
        waveDiscMat.SetColor("_BaseColor", new Color(1.00f, 0.34f, 0.68f, 0.94f));
        waveDiscMat.SetColor("_FoamColor", new Color(1.55f, 1.32f, 1.48f, 1f));
        waveDiscMat.SetColor("_DeepColor", new Color(0.60f, 0.08f, 0.36f, 1f));
        waveDiscMat.SetFloat("_Mode", 0f);
        waveDiscMat.SetFloat("_WaveFreq", 14f);
        waveDiscMat.SetFloat("_AnimFps", 18f);
        EditorUtility.SetDirty(waveDiscMat);

        Material waveWallMat = GetOrCreateMat(PeroroFolder + "/Peroro_PinkWaterWall.mat", "STG/AnimeWaterWave");
        waveWallMat.SetColor("_BaseColor", new Color(1.00f, 0.42f, 0.74f, 0.90f));
        waveWallMat.SetColor("_FoamColor", new Color(1.60f, 1.38f, 1.52f, 1f));
        waveWallMat.SetColor("_DeepColor", new Color(0.64f, 0.10f, 0.40f, 1f));
        waveWallMat.SetFloat("_Mode", 1f);
        waveWallMat.SetFloat("_WaveFreq", 12f);
        waveWallMat.SetFloat("_AnimFps", 18f);
        EditorUtility.SetDirty(waveWallMat);

        Material splashDropMat = MakeParticleMat(PeroroFolder + "/WaterRipple_Drop.mat", dropTex, new Color(1.15f, 0.70f, 0.92f, 0.96f), false, 24);

        GameObject rippleRoot = PrefabUtility.LoadPrefabContents(WaterRipplePath);
        try
        {
            // 清理舊子物件 (保留根上的 WaterRipple 腳本!)
            for (int i = rippleRoot.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(rippleRoot.transform.GetChild(i).gameObject);

            Transform ring = new GameObject("Ring").transform;
            ring.SetParent(rippleRoot.transform, false);
            ring.localPosition = new Vector3(0f, 0.28f, 0f);

            // 1) 地面粉色水波擴散圓盤 (雙重漣漪＋浪頭白沫＋深玫瑰外輪廓)
            Renderer discRen = AddMeshChild(ring, "PinkWaterDisc", polarDisc, waveDiscMat, Vector3.zero, Quaternion.identity, Vector3.one);
            // 2) 立體向上翻騰的 3D 粉色水花冠牆
            Renderer wallRen = AddMeshChild(ring, "PinkSplashWall", plasmaWall, waveWallMat, Vector3.zero, Quaternion.identity, new Vector3(1f, 3.2f, 1f));

            // 3) 落點炸開的粉色水花噴泉 + 水泡 (每次 Begin 自動重播!)
            GameObject splashGo = new GameObject("Splash");
            splashGo.transform.SetParent(rippleRoot.transform, false);
            splashGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            ParticleSystem sps = splashGo.AddComponent<ParticleSystem>();
            sps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = sps.main;
            sm.loop = false;
            sm.playOnAwake = true;
            sm.duration = 0.85f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(10f, 22f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.82f, 0.94f, 0.98f), new Color(1.0f, 0.52f, 0.80f, 0.96f));
            sm.gravityModifier = 2.6f;
            sm.maxParticles = 64;
            var se = sps.emission;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, 38) });
            var ssh = sps.shape;
            ssh.enabled = true;
            ssh.shapeType = ParticleSystemShapeType.Cone;
            ssh.angle = 54f;
            ssh.radius = 2.5f;
            ssh.rotation = new Vector3(-90f, 0f, 0f);
            var ssz = sps.sizeOverLifetime;
            ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.85f), new Keyframe(0.55f, 1.0f), new Keyframe(1f, 0.1f)));
            var spsr = splashGo.GetComponent<ParticleSystemRenderer>();
            spsr.sharedMaterial = splashDropMat;
            spsr.renderMode = ParticleSystemRenderMode.Stretch;
            spsr.velocityScale = 0.08f;
            spsr.lengthScale = 2.1f;
            spsr.shadowCastingMode = ShadowCastingMode.Off;

            // 子粒子：落點浮起的粉色水泡群
            GameObject sbGo = new GameObject("SplashBubbles");
            sbGo.transform.SetParent(splashGo.transform, false);
            ParticleSystem sbps = sbGo.AddComponent<ParticleSystem>();
            sbps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sbm = sbps.main;
            sbm.loop = false;
            sbm.playOnAwake = true;
            sbm.duration = 0.9f;
            sbm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.0f);
            sbm.startSpeed = new ParticleSystem.MinMaxCurve(5f, 13f);
            sbm.startSize = new ParticleSystem.MinMaxCurve(0.9f, 2.2f);
            sbm.startColor = new Color(1.0f, 0.80f, 0.94f, 0.92f);
            sbm.gravityModifier = 0.35f;
            sbm.maxParticles = 32;
            var sbe = sbps.emission;
            sbe.rateOverTime = 0f;
            sbe.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var sbsh = sbps.shape;
            sbsh.enabled = true;
            sbsh.shapeType = ParticleSystemShapeType.Hemisphere;
            sbsh.radius = 3.2f;
            var sbsz = sbps.sizeOverLifetime;
            sbsz.enabled = true;
            sbsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f), new Keyframe(0.45f, 1.05f), new Keyframe(1f, 0f)));
            var sbpsr = sbGo.GetComponent<ParticleSystemRenderer>();
            sbpsr.sharedMaterial = pinkBubbleMat;
            sbpsr.renderMode = ParticleSystemRenderMode.Billboard;
            sbpsr.shadowCastingMode = ShadowCastingMode.Off;

            // 接回 WaterRipple 欄位
            WaterRipple wrComp = rippleRoot.GetComponent<WaterRipple>();
            if (wrComp != null)
            {
                SerializedObject so = new SerializedObject(wrComp);
                so.FindProperty("ring").objectReferenceValue = ring;
                SerializedProperty rArr = so.FindProperty("renderers");
                rArr.arraySize = 2;
                rArr.GetArrayElementAtIndex(0).objectReferenceValue = discRen;
                rArr.GetArrayElementAtIndex(1).objectReferenceValue = wallRen;
                so.FindProperty("colorProperty").stringValue = "_BaseColor";
                so.FindProperty("fadeStart").floatValue = 0.62f;
                so.FindProperty("splashParticles").objectReferenceValue = sps;
                so.FindProperty("keepUniformHeight").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(rippleRoot, WaterRipplePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(rippleRoot);
        }
    }

    // =========================================================================
    // 4. 召喚小雞吐口水特效 (Peroro_MouthSpitFx.prefab，純特效無傷害！)
    // =========================================================================
    public static void BuildAndWireSummonMouthSpit()
    {
        Texture2D dropTex = GetOrCreateWaterDropTex();
        Texture2D bubbleTex = GetOrCreateWaterBubbleTex();

        // 晶瑩清透帶微青白的動漫口水水珠材質 (在白天與 Boss 深藍嘴邊都超可愛清晰!)
        Material spitDropMat = MakeParticleMat(PeroroFolder + "/Peroro_SpitDrop.mat", dropTex, new Color(1.00f, 1.08f, 1.12f, 0.95f), false, 24);
        Material spitBubbleMat = MakeParticleMat(PeroroFolder + "/Peroro_SpitBubble.mat", bubbleTex, new Color(1.00f, 1.06f, 1.10f, 0.90f), false, 25);

        GameObject root = new GameObject("Peroro_MouthSpitFx");
        GameObject savedPrefab;
        try
        {
            // 1) 主噴濺口水水滴群 (纖細圓潤晶瑩水珠，沿 +Z 朝前下方弧線噴出並隨重力墜落!)
            ParticleSystem ps = root.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = false;
            m.playOnAwake = true;
            m.duration = 0.55f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.88f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(14f, 28f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.96f, 1.0f, 1.0f, 0.95f), new Color(0.78f, 0.95f, 1.0f, 0.90f));
            m.gravityModifier = 2.8f;
            m.maxParticles = 40;
            var e = ps.emission;
            e.rateOverTime = 0f;
            e.SetBursts(new[] { new ParticleSystem.Burst(0f, 24), new ParticleSystem.Burst(0.08f, 10) });
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 26f;
            sh.radius = 2.4f;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.85f), new Keyframe(0.55f, 1.0f), new Keyframe(1f, 0.15f)));
            var psr = root.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = spitDropMat;
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.velocityScale = 0.065f;
            psr.lengthScale = 1.95f;
            psr.shadowCastingMode = ShadowCastingMode.Off;

            // 2) 幾顆稍微大一點、滑稽可愛的亮晶晶口水泡泡
            GameObject bubGo = new GameObject("SpitBubbles");
            bubGo.transform.SetParent(root.transform, false);
            ParticleSystem bps = bubGo.AddComponent<ParticleSystem>();
            bps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var bm = bps.main;
            bm.loop = false;
            bm.playOnAwake = true;
            bm.duration = 0.45f;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(0.40f, 0.78f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(8f, 19f);
            bm.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.3f);
            bm.startColor = new Color(0.90f, 0.98f, 1.0f, 0.88f);
            bm.gravityModifier = 1.6f;
            bm.maxParticles = 16;
            var be = bps.emission;
            be.rateOverTime = 0f;
            be.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
            var bsh = bps.shape;
            bsh.enabled = true;
            bsh.shapeType = ParticleSystemShapeType.Cone;
            bsh.angle = 32f;
            bsh.radius = 2.8f;
            var bsz = bps.sizeOverLifetime;
            bsz.enabled = true;
            bsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f), new Keyframe(0.45f, 1.05f), new Keyframe(1f, 0f)));
            var bpsr = bubGo.GetComponent<ParticleSystemRenderer>();
            bpsr.sharedMaterial = spitBubbleMat;
            bpsr.renderMode = ParticleSystemRenderMode.Billboard;
            bpsr.shadowCastingMode = ShadowCastingMode.Off;

            savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, MouthSpitPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        // 自動接上 Boss_Perorozilla.prefab 的 BossSummonAttack.spitEffectPrefab！
        GameObject bossRoot = PrefabUtility.LoadPrefabContents(BossPath);
        try
        {
            BossSummonAttack summon = bossRoot.GetComponent<BossSummonAttack>();
            if (summon != null)
            {
                SerializedObject so = new SerializedObject(summon);
                so.FindProperty("spitEffectPrefab").objectReferenceValue = savedPrefab;
                so.FindProperty("spitEffectLifetime").floatValue = 1.6f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(bossRoot, BossPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(bossRoot);
        }
    }

    // =========================================================================
    // 5. 變成雞後提示 UI 重製 (BattleHUD.prefab -> ChickenEscapeBar，與暫停/設定面板 SettingsPanel 完全一致的 BA 藍白風格！)
    // =========================================================================
    public static void RedesignChickenEscapeUI()
    {
        GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/resources/prefab/UI/SettingsPanel.prefab");
        GameObject hudRoot = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            ChickenEscapeBarUI uiComp = hudRoot.GetComponentInChildren<ChickenEscapeBarUI>(true);
            if (uiComp == null)
            {
                Debug.LogWarning("[PerorozillaAndShieldsVfxBuilder] BattleHUD 找不到 ChickenEscapeBarUI");
                return;
            }

            // 直接從 SettingsPanel.prefab 與 BattleHUD 取出原汁原味的 BA 藍白面板資產！
            Sprite spPopupBg = settingsPrefab != null ? FindSpriteInHierarchy(settingsPrefab, "Common_Popup_Bg") : null;
            Sprite spDeco = settingsPrefab != null ? FindSpriteInHierarchy(settingsPrefab, "Popup_System_Deco") : null;
            Material matPattern = settingsPrefab != null ? FindMaterialInHierarchy(settingsPrefab, "Pause_PanelPattern") : null;

            Sprite spRoundedBg = FindSpriteInHierarchy(hudRoot, "Common_Bg_Raius5px");
            Sprite spOutlineFrame = FindSpriteInHierarchy(hudRoot, "Common_Line_Raius20px");
            Sprite spKeyBtn = FindSpriteInHierarchy(hudRoot, "Common_Btn_BG");
            Sprite spPeroroPortrait = FindSpriteInHierarchy(hudRoot, "Portrait_Raidboss_Perorozilla");
            Sprite spWhite = FindSpriteInHierarchy(hudRoot, "SolidWhite");
            Font baFont = FindFontInHierarchy(hudRoot, "CCG_LINESeedKR_Bd");
            if (baFont == null && settingsPrefab != null) baFont = FindFontInHierarchy(settingsPrefab, "CCG_LINESeedKR_Bd");
            if (baFont == null) baFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 與 SettingsPanel.prefab 100% 像素級一致的 BA 藍白配色
            Color baNavyInk = new Color(0.137f, 0.243f, 0.396f, 1.00f);      // #233E65 標題與內文字色
            Color baSkyBlue = new Color(0.290f, 0.616f, 0.961f, 1.00f);      // #4A9DF5 按鈕與進度條亮天藍
            Color baDeepBlue = new Color(0.173f, 0.373f, 0.659f, 1.00f);     // #2C5FA8 按鈕深藍陰影
            Color baIceTrack = new Color(0.839f, 0.902f, 0.973f, 1.00f);     // #D6E6F8 冰淺藍進度條底槽
            Color baDecoBlue = new Color(0.612f, 0.784f, 0.973f, 0.42f);     // 角落柔和裝飾藍
            Color baYellowAccent = new Color(1.000f, 0.925f, 0.349f, 1.00f); // #FFEC59 BA 標誌性標題亮黃底線

            SerializedObject uiSo = new SerializedObject(uiComp);
            GameObject oldRoot = (GameObject)uiSo.FindProperty("root").objectReferenceValue;
            Transform parent = oldRoot != null ? oldRoot.transform.parent : hudRoot.transform;
            Vector2 origAnchorMin = new Vector2(0.5f, 0f);
            Vector2 origAnchorMax = new Vector2(0.5f, 0f);
            Vector2 origPivot = new Vector2(0.5f, 0f);
            Vector2 origPos = new Vector2(0f, 185f);
            if (oldRoot != null && oldRoot.TryGetComponent(out RectTransform oldRt))
            {
                origAnchorMin = oldRt.anchorMin;
                origAnchorMax = oldRt.anchorMax;
                origPivot = oldRt.pivot;
                origPos = new Vector2(oldRt.anchoredPosition.x, Mathf.Max(175f, oldRt.anchoredPosition.y));
                Object.DestroyImmediate(oldRoot);
            }

            // --- 外層 BA 純白彈窗卡片 (720 x 154，加大字體與留白讓實戰中一眼清楚！) ---
            GameObject cardGo = new GameObject("ChickenEscapeBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardGo.transform.SetParent(parent, false);
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = origAnchorMin;
            cardRt.anchorMax = origAnchorMax;
            cardRt.pivot = origPivot;
            cardRt.anchoredPosition = origPos;
            cardRt.sizeDelta = new Vector2(720f, 154f);

            Image cardBg = cardGo.GetComponent<Image>();
            cardBg.sprite = spPopupBg != null ? spPopupBg : (spRoundedBg != null ? spRoundedBg : spWhite);
            cardBg.type = (spPopupBg != null || spRoundedBg != null) ? Image.Type.Sliced : Image.Type.Simple;
            cardBg.color = Color.white;

            // 內嵌 BA 三角幾何底紋 (同 SettingsPanel/Card/Pattern!)
            if (matPattern != null)
            {
                GameObject patGo = CreateUiImage(cardGo.transform, "Pattern", null, Image.Type.Simple,
                    Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(-28f, -28f));
                patGo.GetComponent<Image>().material = matPattern;
            }

            // 右上角 BA 淡藍裝飾幾何紋 (同 SettingsPanel/Card/Deco!)
            if (spDeco != null)
            {
                Image decoImg = CreateUiImage(cardGo.transform, "Deco", spDeco, Image.Type.Simple,
                    baDecoBlue, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-18f, -14f), new Vector2(102f, 102f)).GetComponent<Image>();
                decoImg.preserveAspect = true;
            }

            // 左側 Peroro 徽章框 (清爽白底＋淺冰藍內襯＋深藍細邊框)
            GameObject badgeBg = CreateUiImage(cardGo.transform, "PeroroBadge",
                spRoundedBg != null ? spRoundedBg : spWhite,
                spRoundedBg != null ? Image.Type.Sliced : Image.Type.Simple,
                baIceTrack, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28f, 0f), new Vector2(96f, 96f));
            if (spPeroroPortrait != null)
            {
                Image pImg = CreateUiImage(badgeBg.transform, "Portrait", spPeroroPortrait, Image.Type.Simple,
                    Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(84f, 84f)).GetComponent<Image>();
                pImg.preserveAspect = true;
            }
            CreateUiImage(badgeBg.transform, "Outline",
                spOutlineFrame != null ? spOutlineFrame : spWhite,
                spOutlineFrame != null ? Image.Type.Sliced : Image.Type.Simple,
                new Color(0.290f, 0.616f, 0.961f, 0.65f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            // --- 右側資訊區 (放大清晰字體：ESCAPE 18 / 主標題 30 / 百分比 32 / 鍵帽 29！) ---
            // 1) BA 藍底白字小標牌 [ESCAPE]
            GameObject tagGo = CreateUiImage(cardGo.transform, "StatusTag", spRoundedBg != null ? spRoundedBg : spWhite,
                spRoundedBg != null ? Image.Type.Sliced : Image.Type.Simple,
                baSkyBlue, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(140f, -24f), new Vector2(102f, 30f));
            CreateUiText(tagGo.transform, "TagText", "ESCAPE", baFont, 18, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 2) 深海軍藍主提示標題 (30pt 粗體，實戰高速閃避中也能一秒看清!)
            Text promptTxt = CreateUiText(cardGo.transform, "Label", "快速交替按 A / D 解除變身！", baFont, 28, FontStyle.Bold,
                baNavyInk, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(252f, -39f), new Vector2(360f, 40f));
            promptTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
            promptTxt.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 3) BA 標誌性亮黃下底線 (同 SettingsPanel/Card/Underline!)
            CreateUiImage(cardGo.transform, "Underline", spWhite, Image.Type.Simple,
                baYellowAccent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(140f, -61f), new Vector2(168f, 5f));

            // 4) 右上角百分比數字 (32pt 深海軍藍粗體 CCG_LINESeedKR_Bd)
            Text pctTxt = CreateUiText(cardGo.transform, "PercentLabel", "0%", baFont, 32, FontStyle.Bold,
                baNavyInk, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -39f), new Vector2(98f, 40f));
            pctTxt.rectTransform.pivot = new Vector2(1f, 0.5f);

            // 5) 下方：[A] 鍵帽  +  BA 藍白進度條 (冰淺藍底槽 + 天藍填條!)  +  [D] 鍵帽
            GameObject keyAGo = CreateKeycap(cardGo.transform, "Key_A", "A", spKeyBtn != null ? spKeyBtn : spWhite, baFont, new Vector2(166f, 48f), baDeepBlue, out Text keyATxt);
            GameObject keyDGo = CreateKeycap(cardGo.transform, "Key_D", "D", spKeyBtn != null ? spKeyBtn : spWhite, baFont, new Vector2(662f, 48f), baDeepBlue, out Text keyDTxt);

            // 冰淺藍圓角底槽 (同 SettingsPanel Slider Track!)
            GameObject trackBg = CreateUiImage(cardGo.transform, "GaugeTrack", spRoundedBg != null ? spRoundedBg : spWhite,
                spRoundedBg != null ? Image.Type.Sliced : Image.Type.Simple,
                baIceTrack, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.5f),
                new Vector2(202f, 48f), new Vector2(424f, 28f));

            // 亮天藍填色條 (同 SettingsPanel Slider Fill!)
            GameObject fillGo = CreateUiImage(trackBg.transform, "Fill", spWhite,
                Image.Type.Filled, baSkyBlue, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-4f, -4f));
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;

            // 細緻白色分段線增加節奏感
            for (int d = 1; d <= 3; d++)
            {
                float frac = d * 0.25f;
                CreateUiImage(trackBg.transform, "Divider_" + d, spWhite, Image.Type.Simple,
                    new Color(1f, 1f, 1f, 0.65f), new Vector2(frac, 0f), new Vector2(frac, 1f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(2f, -4f));
            }

            // 接回 ChickenEscapeBarUI 全部欄位 (保留 root 與 fill 相容既有測試!)
            uiSo.FindProperty("root").objectReferenceValue = cardGo;
            uiSo.FindProperty("fill").objectReferenceValue = fillImg;
            uiSo.FindProperty("percentLabel").objectReferenceValue = pctTxt;
            uiSo.FindProperty("keyA").objectReferenceValue = keyAGo.GetComponent<RectTransform>();
            uiSo.FindProperty("keyD").objectReferenceValue = keyDGo.GetComponent<RectTransform>();
            uiSo.FindProperty("keyABg").objectReferenceValue = keyAGo.GetComponent<Image>();
            uiSo.FindProperty("keyDBg").objectReferenceValue = keyDGo.GetComponent<Image>();
            uiSo.FindProperty("keyAText").objectReferenceValue = keyATxt;
            uiSo.FindProperty("keyDText").objectReferenceValue = keyDTxt;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            cardGo.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(hudRoot, HudPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hudRoot);
        }
    }

    private static GameObject CreateKeycap(Transform parent, string name, string letter, Sprite bgSprite, Font font, Vector2 pos, Color shadowCol, out Text letterText)
    {
        GameObject go = CreateUiImage(parent, name, bgSprite, bgSprite != null && bgSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple,
            new Color(0.880f, 0.935f, 0.992f, 1.00f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
            pos, new Vector2(52f, 48f));
        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(shadowCol.r, shadowCol.g, shadowCol.b, 0.45f);
        sh.effectDistance = new Vector2(0f, -3f);
        letterText = CreateUiText(go.transform, "Letter", letter, font, 29, FontStyle.Bold,
            new Color(0.137f, 0.243f, 0.396f, 1f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 1f), Vector2.zero);
        return go;
    }

    private static Material FindMaterialInHierarchy(GameObject root, string matName)
    {
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
        {
            if (g.material != null && g.material.name == matName) return g.material;
        }
        return null;
    }

    private static GameObject CreateUiImage(Transform parent, string name, Sprite sprite, Image.Type type, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = type;
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    private static Text CreateUiText(Transform parent, string name, string content, Font font, int size, FontStyle style,
        Color color, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        Text txt = go.GetComponent<Text>();
        txt.text = content;
        txt.font = font;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = align;
        txt.raycastTarget = false;
        return txt;
    }

    private static Sprite FindSpriteInHierarchy(GameObject root, string spriteName)
    {
        foreach (Image img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite != null && img.sprite.name == spriteName) return img.sprite;
        }
        return null;
    }

    private static Font FindFontInHierarchy(GameObject root, string fontName)
    {
        foreach (Text t in root.GetComponentsInChildren<Text>(true))
        {
            if (t.font != null && t.font.name == fontName) return t.font;
        }
        return null;
    }

    // =========================================================================
    // PROCEDURAL ANIME TEXTURES (嚴格使用 HlslSmoothStep，背景 100% 透明零方框!)
    // =========================================================================

    // 1. 圓潤流線動漫水滴貼圖 (專為 Stretch 粒子設計：橫向 X 為長度方向、Y 為寬度，圓頭修長水滴＋彎月高光，絕非風箏三角!)
    private static Texture2D GetOrCreateWaterDropTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            float v = ((y + 0.5f) / sz) * 2f - 1f; // -1..1 (水滴寬度軸)
            for (int x = 0; x < sz; x++)
            {
                float u = (x + 0.5f) / sz; // 0 = 細尾, 1 = 圓頭 (Unity Stretched Billboard 沿 X 軸拉伸!)
                float halfW;
                if (u > 0.65f)
                {
                    float t = (u - 0.65f) / 0.31f;
                    halfW = 0.44f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
                }
                else
                {
                    float t = Mathf.Clamp01((u - 0.04f) / 0.61f);
                    halfW = 0.44f * Mathf.Pow(t, 0.85f);
                }
                float dist = Mathf.Abs(v) - halfW;
                float alpha = HlslSmoothStep(0.06f, -0.05f, dist);
                // 晶瑩水珠邊緣＋左上方弧形亮白反光條
                float rim = HlslSmoothStep(-0.18f, -0.02f, dist);
                float glint = HlslSmoothStep(0.14f, 0.04f, Vector2.Distance(new Vector2((u - 0.66f) * 1.1f, v - 0.14f), Vector2.zero));
                float lum = Mathf.Lerp(0.86f, 1.0f, Mathf.Clamp01(rim * 0.45f + glint));
                float finalA = alpha * Mathf.Lerp(0.72f, 1.0f, Mathf.Clamp01(rim * 0.6f + glint));
                px[y * sz + x] = finalA > 0.005f ? new Color(lum, lum, lum, finalA) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(WaterDropTexPath, "Peroro_WaterDrop_Tex", sz, sz, px);
    }

    // 2. 透明動漫水泡貼圖 (清晰圓環水膜＋左上彎月反光＋右下微弱透射光，背景 100% 透明!)
    private static Texture2D GetOrCreateWaterBubbleTex()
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
                float body = HlslSmoothStep(0.92f, 0.84f, r);
                float rim = HlslSmoothStep(0.56f, 0.84f, r) * body;
                float glint = HlslSmoothStep(0.24f, 0.08f, Vector2.Distance(new Vector2(pxCoord, py), new Vector2(-0.34f, 0.36f)));
                float glint2 = HlslSmoothStep(0.11f, 0.03f, Vector2.Distance(new Vector2(pxCoord, py), new Vector2(0.32f, -0.34f))) * 0.65f;
                float a = body * (0.20f + 0.72f * rim + 0.90f * Mathf.Max(glint, glint2));
                a = Mathf.Clamp01(a);
                float lum = Mathf.Lerp(0.85f, 1.0f, Mathf.Clamp01(rim * 0.5f + glint + glint2));
                px[y * sz + x] = a > 0.005f ? new Color(lum, lum, lum, a) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(WaterBubbleTexPath, "Peroro_WaterBubble_Tex", sz, sz, px);
    }

    // 3. 不規則稜角動漫碎石塊貼圖 (非對稱六邊切面岩石＋雙階賽璐珞明暗面，絕不像星星！)
    private static Texture2D GetOrCreateRockShardTex()
    {
        const int sz = 128;
        Color[] px = new Color[sz * sz];
        // 以 6 條不對稱平面切出自然不規則碎石多邊形 (Convex Polygon SDF)
        Vector3[] planes =
        {
            new Vector3( 0.85f,  0.52f, 0.58f),
            new Vector3(-0.35f,  0.94f, 0.64f),
            new Vector3(-0.96f,  0.28f, 0.60f),
            new Vector3(-0.62f, -0.78f, 0.56f),
            new Vector3( 0.42f, -0.91f, 0.62f),
            new Vector3( 0.94f, -0.34f, 0.54f),
        };
        for (int y = 0; y < sz; y++)
        {
            float py = ((y + 0.5f) / sz) * 2f - 1f;
            for (int x = 0; x < sz; x++)
            {
                float pxCoord = ((x + 0.5f) / sz) * 2f - 1f;
                float maxD = -99f;
                for (int i = 0; i < planes.Length; i++)
                {
                    float d = pxCoord * planes[i].x + py * planes[i].y - planes[i].z;
                    if (d > maxD) maxD = d;
                }
                float alpha = HlslSmoothStep(0.04f, -0.04f, maxD);
                // 雙階賽璐珞亮暗切面 (右上受光淺灰石、左下背光深石)
                float cel = HlslSmoothStep(-0.06f, 0.08f, pxCoord * 0.45f + py * 0.85f);
                float lum = Mathf.Lerp(0.58f, 1.0f, cel);
                px[y * sz + x] = alpha > 0.005f ? new Color(lum, lum, lum, alpha) : new Color(0f, 0f, 0f, 0f);
            }
        }
        return SaveTexture(RockShardTexPath, "Peroro_RockShard_Tex", sz, sz, px);
    }

    // =========================================================================
    // HELPERS
    // =========================================================================
    private static float HlslSmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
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
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }

    private static Gradient FadeOutGradient(Color c)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    private static Gradient DustFadeGradient(Color start, Color end)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.88f, 0.45f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    private static Texture2D SaveTexture(string path, string name, int w, int h, Color[] pixels)
    {
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null)
        {
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(pixels);
            tex.Apply();
            AssetDatabase.CreateAsset(tex, path);
        }
        else
        {
            tex.Reinitialize(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(pixels);
            tex.Apply();
            EditorUtility.SetDirty(tex);
        }
        return tex;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
        string leaf = System.IO.Path.GetFileName(folder);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
#endif
