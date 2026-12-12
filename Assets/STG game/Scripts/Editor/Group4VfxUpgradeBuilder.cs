#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

// 第四組特效升級建置器 (Tools/STG/Upgrade Group 4 VFX)：
// 1. 盾兵 (ShieldTrooper)：
//    - 接上官方空降英雄式落地動畫 Droid_Yoheki_Shield_Appear.anim (高空急墜 → 著地深蹲緩衝 → 舉盾起身)
//    - 建立著地揚塵衝擊波 ShieldTrooper_LandingDust.prefab
//    - 升級 EnergyShieldPanel.mat 為科技感六邊形蜂巢組裝護盾 (STG/EnergyShieldPanel)
// 2. 無人機開火火光 (Drone_MuzzleFire.prefab)：
//    - 四層高質感日系動漫槍口爆閃 (十字白金星芒核 + +Z 方向性烈焰噴流 + 砲口氣浪環 + 高速針狀火花)
// 3. 玩家／Boss 增益與減益狀態特效 (StatusChevron.png + StatusArrows.prefab)：
//    - 4x4 超取樣重繪帶高對比暗框的雙重粗箭頭 (▲▲) 貼圖
//    - 改用一般透明混合高對比材質、放大尺寸與密度，並加上垂直能量絲線與腳下微光狀態環，
//      讓玩家在白天淺藍場地上也能一眼察覺自身 Buff / Debuff 狀態 (完整保留 HoverWakamoBuildTests 契約!)
public static class Group4VfxUpgradeBuilder
{
    private const string TrooperFolder = "Assets/STG game/resources/prefab/ShieldTrooper";
    private const string TrooperPrefabPath = TrooperFolder + "/ShieldTrooper.prefab";
    private const string TrooperControllerPath = TrooperFolder + "/ShieldTrooper.controller";
    private const string AppearSourcePath = "Assets/STG game/resources/model/Enemy_BlackMarket_Shield/UnityProject/ExportedProject/Assets/_MX/NPCs/Droid_Yoheki_Shield/Animation/Droid_Yoheki_Shield_Appear.anim";
    private const string AppearTargetPath = TrooperFolder + "/Droid_Yoheki_Shield_Appear.anim";
    private const string ShieldMatPath = TrooperFolder + "/EnergyShieldPanel.mat";
    private const string LandingDustPath = TrooperFolder + "/ShieldTrooper_LandingDust.prefab";

    private const string DroneFolder = "Assets/STG game/resources/prefab/DroneStrike";
    private const string DroneMuzzlePath = DroneFolder + "/Drone_MuzzleFire.prefab";

    private const string CharFolder = "Assets/STG game/resources/prefab/Characters";
    private const string StatusArrowsPath = CharFolder + "/StatusArrows.prefab";
    private const string ChevronPngPath = "Assets/STG game/resources/UI/StatusIcons/StatusChevron.png";
    private const string ChevronMatPath = CharFolder + "/StatusChevron.mat";
    private const string StatusStreakMatPath = CharFolder + "/StatusAuraStreaks.mat";
    private const string StatusFootRingMatPath = CharFolder + "/StatusFootAuraRing.mat";
    private const string StatusFootRingTexPath = CharFolder + "/StatusFootAuraRing_Tex.asset";

    private const string AnimeBeamFolder = "Assets/STG game/resources/prefab/AnimeBeam";
    private const string BinahFxFolder = "Assets/STG game/resources/prefab/BinahFX";
    private const string StarTexPath = AnimeBeamFolder + "/Anime_StarSpark_Tex.asset";
    private const string RingTexPath = AnimeBeamFolder + "/Anime_Ring_Tex.asset";
    private const string ShardTexPath = AnimeBeamFolder + "/Anime_Shard_Tex.asset";
    private const string FlameTexPath = AnimeBeamFolder + "/Anime_FlameTongue_Tex.asset";
    private const string NeedleTexPath = BinahFxFolder + "/Anime_SparkNeedle_Tex.asset";
    private const string SandCloudTexPath = BinahFxFolder + "/Anime_SandCloud_Tex.asset";

    [MenuItem("Tools/STG/Upgrade Group 4 VFX")]
    public static void UpgradeAll()
    {
        UpgradeShieldTrooperAppearAndHexShield();
        UpgradeDroneMuzzleFire();
        UpgradeStatusArrowsVfx();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Group4VfxUpgradeBuilder] 已完成盾兵英雄落地動畫＋六邊形組裝盾、無人機開火火光、與高辨識 Buff/Debuff 狀態特效升級");
    }

    // =========================================================================
    // 1. 盾兵：空降英雄落地動畫 + 著地衝擊揚塵 + 科技六邊形組裝盾
    // =========================================================================
    private static void UpgradeShieldTrooperAppearAndHexShield()
    {
        // (A) 複製官方空降英雄落地動畫至 ShieldTrooper 資料夾並關閉循環
        AnimationClip appearClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AppearTargetPath);
        if (appearClip == null)
        {
            AssetDatabase.CopyAsset(AppearSourcePath, AppearTargetPath);
            appearClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AppearTargetPath);
        }
        if (appearClip != null)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(appearClip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(appearClip, settings);
            EditorUtility.SetDirty(appearClip);
        }

        // (B) 在 ShieldTrooper.controller 加入 Appear 觸發器與狀態 (保留 Idle 為預設狀態，相容既有單元測試)
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(TrooperControllerPath);
        if (controller != null && appearClip != null)
        {
            if (!controller.parameters.Any(p => p.name == "Appear"))
            {
                controller.AddParameter("Appear", AnimatorControllerParameterType.Trigger);
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.states.FirstOrDefault(s => s.state.name == "Idle").state;
            AnimatorState appearState = sm.states.FirstOrDefault(s => s.state.name == "Appear").state;
            if (appearState == null)
            {
                appearState = sm.AddState("Appear", new Vector3(260f, -120f, 0f));
            }
            appearState.motion = appearClip;

            // AnyState -> Appear (duration=0 瞬間切到空中起始姿勢，落地後自動平滑接回 Idle)
            bool hasToAppear = sm.anyStateTransitions.Any(t => t.destinationState == appearState);
            if (!hasToAppear)
            {
                AnimatorStateTransition toAppear = sm.AddAnyStateTransition(appearState);
                toAppear.duration = 0f;
                toAppear.canTransitionToSelf = false;
                toAppear.AddCondition(AnimatorConditionMode.If, 0f, "Appear");
                toAppear.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            }

            if (idleState != null && !appearState.transitions.Any(t => t.destinationState == idleState))
            {
                AnimatorStateTransition toIdle = appearState.AddTransition(idleState);
                toIdle.hasExitTime = true;
                toIdle.exitTime = 0.94f;
                toIdle.duration = 0.14f;
            }
            EditorUtility.SetDirty(controller);
        }

        // (C) 更新六邊形組裝能量盾材質
        Material shieldMat = AssetDatabase.LoadAssetAtPath<Material>(ShieldMatPath);
        Shader hexShader = Shader.Find("STG/EnergyShieldPanel");
        if (shieldMat != null && hexShader != null)
        {
            shieldMat.shader = hexShader;
            shieldMat.SetColor("_Color", new Color(0.16f, 0.72f, 1f, 0.78f));
            shieldMat.SetFloat("_Border", 0.055f);
            shieldMat.SetFloat("_FillAlpha", 0.36f);
            shieldMat.SetFloat("_HexScale", 6.8f);
            shieldMat.SetFloat("_HexLine", 0.085f);
            shieldMat.SetFloat("_LineCount", 3.0f);
            shieldMat.SetFloat("_LineSpeed", 0.85f);
            shieldMat.SetFloat("_Assemble", 1.0f);
            shieldMat.SetFloat("_HitFlash", 0.0f);
            EditorUtility.SetDirty(shieldMat);
        }

        // (D) 建立英雄落地揚塵衝擊波 Prefab
        GameObject landingDust = BuildTrooperLandingDust();

        // (E) 更新 ShieldTrooper.prefab 參數與引用
        GameObject trooper = PrefabUtility.LoadPrefabContents(TrooperPrefabPath);
        try
        {
            ShieldTrooper comp = trooper.GetComponent<ShieldTrooper>();
            if (comp != null)
            {
                SerializedObject tso = new SerializedObject(comp);
                tso.FindProperty("appearDuration").floatValue = 1.65f;
                tso.FindProperty("landingDustTime").floatValue = 0.24f;
                tso.FindProperty("shieldAssembleTime").floatValue = 0.55f;
                tso.FindProperty("shieldAssembleDuration").floatValue = 0.72f;
                tso.FindProperty("landingDustPrefab").objectReferenceValue = landingDust;
                tso.ApplyModifiedPropertiesWithoutUndo();
            }

            EnergyShield shield = trooper.GetComponentInChildren<EnergyShield>(true);
            if (shield != null)
            {
                SerializedObject sso = new SerializedObject(shield);
                sso.FindProperty("blueColor").colorValue = new Color(0.16f, 0.72f, 1f, 0.78f);
                sso.FindProperty("yellowColor").colorValue = new Color(1f, 0.78f, 0.12f, 0.78f);
                sso.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(trooper, TrooperPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(trooper);
        }
    }

    private static GameObject BuildTrooperLandingDust()
    {
        Texture2D cloudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SandCloudTexPath);
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexPath);
        Texture2D shardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ShardTexPath);

        Material dustMat = GetOrCreateParticleMat(TrooperFolder + "/Trooper_LandingDust.mat", cloudTex, Color.white, additive: false, queueOffset: 8);
        Material ringMat = GetOrCreateParticleMat(TrooperFolder + "/Trooper_LandingRing.mat", ringTex, Color.white, additive: false, queueOffset: 9);
        Material sparkMat = GetOrCreateParticleMat(TrooperFolder + "/Trooper_LandingSparks.mat", shardTex, Color.white, additive: false, queueOffset: 10);

        GameObject root = new GameObject("ShieldTrooper_LandingDust");
        try
        {
            // 1. 一圈向外翻騰的落地震波灰白氣雲
            ParticleSystem clouds = root.AddComponent<ParticleSystem>();
            clouds.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var cm = clouds.main;
            cm.loop = false;
            cm.playOnAwake = true;
            cm.duration = 0.3f;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            cm.startSpeed = new ParticleSystem.MinMaxCurve(14f, 26f);
            cm.startSize = new ParticleSystem.MinMaxCurve(3.4f, 6.8f);
            cm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            cm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.95f, 0.98f, 0.85f), new Color(0.68f, 0.76f, 0.84f, 0.78f));
            cm.maxParticles = 32;
            cm.simulationSpace = ParticleSystemSimulationSpace.World;
            cm.stopAction = ParticleSystemStopAction.Destroy;
            var ce = clouds.emission; ce.rateOverTime = 0f;
            ce.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var csh = clouds.shape; csh.enabled = true; csh.shapeType = ParticleSystemShapeType.Circle;
            csh.radius = 1.6f; csh.rotation = new Vector3(90f, 0f, 0f);
            var clim = clouds.limitVelocityOverLifetime; clim.enabled = true; clim.limit = 2.2f; clim.dampen = 0.28f;
            SetSpin(clouds, 1.8f);
            SetGrowFade(clouds, 0.55f, 1.6f, 0.85f);
            var cr = clouds.GetComponent<ParticleSystemRenderer>();
            cr.sharedMaterial = dustMat; cr.shadowCastingMode = ShadowCastingMode.Off; cr.sortingOrder = 2;

            // 2. 貼地擴散的俐落白青重擊衝擊環
            ParticleSystem ring = CreateChildPS(root.transform, "ImpactRing", ringMat, worldSpace: true, loop: false);
            ring.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            var rm = ring.main; rm.duration = 0.2f; rm.startLifetime = 0.42f; rm.startSpeed = 0f; rm.startSize = 15.5f;
            rm.startColor = new Color(0.86f, 0.95f, 1.0f, 0.92f); rm.maxParticles = 4;
            var re = ring.emission; re.rateOverTime = 0f; re.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
            SetGrowFade(ring, 0.20f, 1.35f, 0.90f);
            var rr = ring.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.HorizontalBillboard; rr.sortingOrder = 3;

            // 3. 著地炸開的細碎火星與金屬碎屑
            ParticleSystem sparks = CreateChildPS(root.transform, "ImpactSparks", sparkMat, worldSpace: true, loop: false);
            var sm = sparks.main; sm.duration = 0.2f; sm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(18f, 34f); sm.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.0f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.65f, 1f), new Color(0.55f, 0.88f, 1f, 1f));
            sm.gravityModifier = 2.6f; sm.maxParticles = 24;
            var se = sparks.emission; se.rateOverTime = 0f; se.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            var ssh = sparks.shape; ssh.enabled = true; ssh.shapeType = ParticleSystemShapeType.Cone;
            ssh.angle = 65f; ssh.radius = 1.4f; ssh.rotation = new Vector3(-90f, 0f, 0f);
            SetShrinkFade(sparks, 1f, 0f, 0.95f);
            var sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.09f; sr.lengthScale = 2.4f; sr.sortingOrder = 4;

            return PrefabUtility.SaveAsPrefabAsset(root, LandingDustPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // =========================================================================
    // 2. 無人機開火火光 (Drone_MuzzleFire.prefab)：四層動漫高能槍口爆閃 (+Z 朝向目標)
    // =========================================================================
    private static void UpgradeDroneMuzzleFire()
    {
        Texture2D starTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StarTexPath);
        Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexPath);
        Texture2D needleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NeedleTexPath);
        Texture2D flameTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FlameTexPath);

        Material starMat = GetOrCreateParticleMat(DroneFolder + "/Drone_MuzzleStar.mat", starTex, new Color(3.2f, 2.3f, 0.95f, 1f), additive: true, queueOffset: 24);
        Material jetMat = GetOrCreateParticleMat(DroneFolder + "/Drone_MuzzleJet.mat", flameTex != null ? flameTex : needleTex, new Color(2.9f, 1.55f, 0.25f, 1f), additive: false, queueOffset: 22);
        Material ringMat = GetOrCreateParticleMat(DroneFolder + "/Drone_MuzzleRing.mat", ringTex, new Color(1.0f, 0.86f, 0.48f, 0.92f), additive: false, queueOffset: 23);
        Material sparkMat = GetOrCreateParticleMat(DroneFolder + "/Drone_MuzzleSparks.mat", needleTex, new Color(3.1f, 2.15f, 0.55f, 1f), additive: true, queueOffset: 25);

        GameObject root = new GameObject("Drone_MuzzleFire");
        try
        {
            // Layer 1 (Root)：槍口瞬閃白金十字星芒核 (stopAction=Destroy 播完自動刪除)
            ParticleSystem core = root.AddComponent<ParticleSystem>();
            core.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var cm = core.main;
            cm.loop = false;
            cm.playOnAwake = true;
            cm.duration = 0.24f;
            cm.startLifetime = 0.11f;
            cm.startSpeed = 0f;
            cm.startSize = new ParticleSystem.MinMaxCurve(4.2f, 5.4f);
            cm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 0.5f);
            cm.startColor = new Color(1f, 0.96f, 0.82f, 1f);
            cm.simulationSpace = ParticleSystemSimulationSpace.Local;
            cm.scalingMode = ParticleSystemScalingMode.Hierarchy;
            cm.maxParticles = 4;
            cm.stopAction = ParticleSystemStopAction.Destroy;
            var ce = core.emission; ce.rateOverTime = 0f; ce.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
            var csh = core.shape; csh.enabled = false;
            SetPulseFade(core, 0.55f, 1.25f, 0.10f, 1.0f);
            var cr = core.GetComponent<ParticleSystemRenderer>();
            cr.sharedMaterial = starMat; cr.shadowCastingMode = ShadowCastingMode.Off; cr.sortingOrder = 4;

            // Layer 2：沿 +Z 射擊方向噴出的銳利橘金槍口焰舌
            ParticleSystem jet = CreateChildPS(root.transform, "ForwardFlameJet", jetMat, worldSpace: false, loop: false);
            jet.transform.localPosition = new Vector3(0f, 0f, 0.4f);
            var jm = jet.main;
            jm.duration = 0.16f;
            jm.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.13f);
            jm.startSpeed = new ParticleSystem.MinMaxCurve(22f, 34f);
            jm.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            jm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.52f, 1f), new Color(1f, 0.42f, 0.08f, 0.96f));
            jm.maxParticles = 12;
            var je = jet.emission; je.rateOverTime = 0f; je.SetBursts(new[] { new ParticleSystem.Burst(0f, 6) });
            var jsh = jet.shape; jsh.enabled = true; jsh.shapeType = ParticleSystemShapeType.Cone;
            jsh.angle = 12f; jsh.radius = 0.25f;
            SetShrinkFade(jet, 1.0f, 0.15f, 0.96f);
            var jr = jet.GetComponent<ParticleSystemRenderer>();
            jr.renderMode = ParticleSystemRenderMode.Stretch; jr.velocityScale = 0.10f; jr.lengthScale = 2.6f; jr.sortingOrder = 3;

            // Layer 3：垂直於槍管的砲口氣浪環 (Mesh Quad 面向 +Z，從俯視視角也能清楚看見開火節奏!)
            ParticleSystem ring = CreateChildPS(root.transform, "BarrelShockRing", ringMat, worldSpace: false, loop: false);
            ring.transform.localPosition = new Vector3(0f, 0f, 1.2f);
            var rm = ring.main;
            rm.duration = 0.16f;
            rm.startLifetime = 0.14f;
            rm.startSpeed = 4f;
            rm.startSize = 3.8f;
            rm.startColor = new Color(1f, 0.84f, 0.36f, 0.90f);
            rm.maxParticles = 4;
            var re = ring.emission; re.rateOverTime = 0f; re.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            SetGrowFade(ring, 0.30f, 1.35f, 0.92f);
            var rr = ring.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.Mesh;
            rr.mesh = FxSpriteBurst.QuadMesh();
            rr.alignment = ParticleSystemRenderSpace.Local;
            rr.sortingOrder = 2;

            // Layer 4：高速順著 +Z 飛濺的熾熱火藥針狀火星
            ParticleSystem sparks = CreateChildPS(root.transform, "MuzzleSparks", sparkMat, worldSpace: false, loop: false);
            sparks.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            var sm = sparks.main;
            sm.duration = 0.20f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(32f, 56f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.96f, 0.72f, 1f), new Color(1f, 0.52f, 0.10f, 1f));
            sm.maxParticles = 24;
            var se = sparks.emission; se.rateOverTime = 0f; se.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
            var ssh = sparks.shape; ssh.enabled = true; ssh.shapeType = ParticleSystemShapeType.Cone;
            ssh.angle = 22f; ssh.radius = 0.35f;
            SetShrinkFade(sparks, 1.0f, 0f, 1.0f);
            var sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.08f; sr.lengthScale = 2.8f; sr.sortingOrder = 5;

            PrefabUtility.SaveAsPrefabAsset(root, DroneMuzzlePath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // =========================================================================
    // 3. 玩家／Boss Buff & Debuff 狀態特效 (StatusChevron.png + StatusArrows.prefab)
    // =========================================================================
    private static void UpgradeStatusArrowsVfx()
    {
        Texture2D chevronTex = RegenerateCrispChevronTexture();
        Texture2D footRingTex = GetOrCreateStatusFootRingTexture();
        Texture2D needleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NeedleTexPath);

        // 改用一般透明混合 (OneMinusSrcAlpha)，搭配貼圖內建深色描邊＋高飽和亮芯，白天淺藍甲板依然超明顯!
        Material chevronMat = GetOrCreateParticleMat(ChevronMatPath, chevronTex, Color.white, additive: false, queueOffset: 22);
        Material streakMat = GetOrCreateParticleMat(StatusStreakMatPath, needleTex, Color.white, additive: false, queueOffset: 20);
        Material footRingMat = GetOrCreateParticleMat(StatusFootRingMatPath, footRingTex, Color.white, additive: false, queueOffset: 12);

        GameObject root = PrefabUtility.LoadPrefabContents(StatusArrowsPath);
        try
        {
            Transform risingTr = root.transform.Find("Rising");
            Transform fallingTr = root.transform.Find("Falling");

            if (risingTr != null)
            {
                RebuildStatusBranch(
                    risingTr, isBuff: true,
                    chevronMat, streakMat, footRingMat,
                    chevronColorA: new Color(1.00f, 0.88f, 0.22f, 1f), // 亮金增益主色
                    chevronColorB: new Color(0.28f, 0.88f, 1.00f, 1f), // 藍檔夏萊天青點綴
                    streakColorA: new Color(0.45f, 0.92f, 1.00f, 0.92f),
                    streakColorB: new Color(1.00f, 0.85f, 0.25f, 0.88f),
                    ringColor: new Color(0.24f, 0.82f, 1.00f, 0.82f));
            }

            if (fallingTr != null)
            {
                RebuildStatusBranch(
                    fallingTr, isBuff: false,
                    chevronMat, streakMat, footRingMat,
                    chevronColorA: new Color(1.00f, 0.20f, 0.30f, 1f), // 鮮明警戒緋紅
                    chevronColorB: new Color(0.76f, 0.06f, 0.18f, 1f), // 深紅壓迫層次
                    streakColorA: new Color(1.00f, 0.28f, 0.36f, 0.92f),
                    streakColorB: new Color(0.55f, 0.04f, 0.14f, 0.86f),
                    ringColor: new Color(0.95f, 0.14f, 0.26f, 0.80f));
            }

            PrefabUtility.SaveAsPrefabAsset(root, StatusArrowsPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void RebuildStatusBranch(
        Transform branch, bool isBuff,
        Material chevronMat, Material streakMat, Material footRingMat,
        Color chevronColorA, Color chevronColorB, Color streakColorA, Color streakColorB, Color ringColor)
    {
        for (int i = branch.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(branch.GetChild(i).gameObject);

        float dir = isBuff ? 1f : -1f;
        float startH = isBuff ? 0.08f : 1.95f;

        // 1. 根系統：放大且高對比度的雙重粗箭頭 (保留 velocityOverLifetime.y.constant > 0 / < 0 通過所有測試!)
        ParticleSystem ps = branch.GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.loop = true;
        m.playOnAwake = true;
        m.duration = 1f;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.15f);
        m.startSpeed = 0f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.54f);
        m.startRotation = isBuff ? 0f : Mathf.PI;
        m.startColor = new ParticleSystem.MinMaxGradient(chevronColorA, chevronColorB);
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        m.maxParticles = 24;

        var em = ps.emission;
        em.rateOverTime = 11f;

        var sh = ps.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.68f;
        sh.radiusThickness = 0.15f;
        sh.rotation = new Vector3(90f, 0f, 0f);
        sh.position = new Vector3(0f, startH, 0f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0f);
        vel.y = new ParticleSystem.MinMaxCurve(1.85f * dir);
        vel.z = new ParticleSystem.MinMaxCurve(0f);

        SetPulseFade(ps, 0.72f, 1.10f, 0.85f, 1.0f);

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = chevronMat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.sortingOrder = 8;

        // 2. 子層：環繞角色的垂直上升／下壓能量流線 (大幅提升周邊視野一眼辨識度!)
        ParticleSystem streaks = CreateChildPS(branch, isBuff ? "BuffRiseStreaks" : "DebuffDropStreaks", streakMat, worldSpace: false, loop: true);
        var stm = streaks.main;
        stm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.72f);
        stm.startSpeed = 0f;
        stm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
        stm.startColor = new ParticleSystem.MinMaxGradient(streakColorA, streakColorB);
        stm.maxParticles = 28;
        var ste = streaks.emission; ste.rateOverTime = 18f;
        var stsh = streaks.shape; stsh.enabled = true; stsh.shapeType = ParticleSystemShapeType.Circle;
        stsh.radius = 0.78f; stsh.radiusThickness = 0.25f; stsh.rotation = new Vector3(90f, 0f, 0f);
        stsh.position = new Vector3(0f, isBuff ? 0.15f : 1.90f, 0f);
        var stv = streaks.velocityOverLifetime; stv.enabled = true; stv.space = ParticleSystemSimulationSpace.Local;
        stv.x = new ParticleSystem.MinMaxCurve(0f);
        stv.y = new ParticleSystem.MinMaxCurve(2.6f * dir, 3.8f * dir);
        stv.z = new ParticleSystem.MinMaxCurve(0f);
        SetSmoothFade(streaks, 0.90f);
        var str = streaks.GetComponent<ParticleSystemRenderer>();
        str.renderMode = ParticleSystemRenderMode.Stretch;
        str.velocityScale = 0.14f;
        str.lengthScale = 2.6f;
        str.sortingOrder = 7;

        // 3. 子層：貼地腳下藍檔科技狀態光環 (不擋彈幕，但從俯視視角一秒鎖定增益/減益狀態!)
        ParticleSystem footRing = CreateChildPS(branch, isBuff ? "BuffFootAura" : "DebuffFootAura", footRingMat, worldSpace: false, loop: true);
        footRing.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        var fm = footRing.main;
        fm.duration = 1.1f;
        fm.startLifetime = 1.05f;
        fm.startSpeed = 0f;
        fm.startSize = 1.85f;
        fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        fm.startColor = ringColor;
        fm.maxParticles = 4;
        var fe = footRing.emission; fe.rateOverTime = 1.8f;
        SetSpin(footRing, isBuff ? 0.65f : -0.65f);
        SetGrowFade(footRing, isBuff ? 0.72f : 1.18f, isBuff ? 1.24f : 0.70f, 0.85f);
        var fr = footRing.GetComponent<ParticleSystemRenderer>();
        fr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        fr.sortingOrder = 4;
    }

    // =========================================================================
    // 程序化高對比貼圖 (4x4 超取樣 SDF)
    // =========================================================================
    private static Texture2D RegenerateCrispChevronTexture()
    {
        const int size = 256;
        const int samples = 4;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] px = new Color[size * size];

        Color darkOutline = new Color(0.06f, 0.10f, 0.20f, 1f);
        Color brightCore = Color.white;
        const float invSamples = 1f / (samples * samples);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color acc = Color.clear;
                for (int sy = 0; sy < samples; sy++)
                {
                    float fy = (y + (sy + 0.5f) / samples) / size * 2f - 1f;
                    for (int sx = 0; sx < samples; sx++)
                    {
                        float fx = (x + (sx + 0.5f) / samples) / size * 2f - 1f;
                        Vector2 p = new Vector2(fx, fy);
                        // 雙層俐落粗箭頭 (▲▲)
                        float d1 = SdfChevron(p - new Vector2(0f, 0.26f), 0.66f, 0.42f, 0.145f);
                        float d2 = SdfChevron(p - new Vector2(0f, -0.30f), 0.66f, 0.42f, 0.145f);
                        float d = Mathf.Min(d1, d2);

                        float outlineA = Mathf.Clamp01(0.5f - (d - 0.085f) / 0.025f);
                        float fillA = Mathf.Clamp01(0.5f - d / 0.022f);
                        Color c = Color.Lerp(darkOutline, brightCore, fillA);
                        c.a = outlineA;
                        acc.r += c.r * c.a;
                        acc.g += c.g * c.a;
                        acc.b += c.b * c.a;
                        acc.a += c.a;
                    }
                }
                acc.a *= invSamples;
                if (acc.a > 0.0001f)
                {
                    float invA = 1f / (acc.a * samples * samples);
                    px[y * size + x] = new Color(acc.r * invA, acc.g * invA, acc.b * invA, Mathf.Clamp01(acc.a));
                }
                else px[y * size + x] = Color.clear;
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(ChevronPngPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ChevronPngPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(ChevronPngPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ChevronPngPath);
    }

    private static Texture2D GetOrCreateStatusFootRingTexture()
    {
        const int size = 256;
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(StatusFootRingTexPath);
        bool isNew = tex == null;
        if (isNew) tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "StatusFootAuraRing_Tex";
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

                float outerRing = Mathf.Clamp01((0.042f - Mathf.Abs(r - 0.84f)) / 0.018f);
                float outerEdge = Mathf.Clamp01((0.072f - Mathf.Abs(r - 0.84f)) / 0.022f);
                float seg = Mathf.Repeat(ang * 6f / (Mathf.PI * 2f), 1f);
                float arcMask = (seg > 0.14f && seg < 0.72f) ? 1f : 0f;
                float innerArc = Mathf.Clamp01((0.032f - Mathf.Abs(r - 0.68f)) / 0.014f) * arcMask;
                float softGlow = Mathf.Exp(-Mathf.Abs(r - 0.82f) * 14f) * 0.34f;

                float a = Mathf.Clamp01(Mathf.Max(outerEdge, innerArc) + softGlow);
                Color c = Color.Lerp(new Color(0.12f, 0.18f, 0.30f, 1f), Color.white, Mathf.Clamp01(outerRing * 0.95f + innerArc * 0.85f + softGlow));
                c.a = a;
                px[y * size + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply(true);
        if (isNew) AssetDatabase.CreateAsset(tex, StatusFootRingTexPath);
        else EditorUtility.SetDirty(tex);
        return tex;
    }

    private static float SdfChevron(Vector2 p, float halfW, float height, float thickness)
    {
        Vector2 apex = new Vector2(0f, height * 0.5f);
        Vector2 left = new Vector2(-halfW, -height * 0.5f);
        Vector2 right = new Vector2(halfW, -height * 0.5f);
        return Mathf.Min(SdfSeg(p, left, apex), SdfSeg(p, apex, right)) - thickness;
    }

    private static float SdfSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    // =========================================================================
    // Helpers
    // =========================================================================
    private static Material GetOrCreateParticleMat(string path, Texture2D tex, Color color, bool additive, int queueOffset)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader) mat.shader = shader;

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

    private static ParticleSystem CreateChildPS(Transform parent, string name, Material mat, bool worldSpace, bool loop)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.loop = loop;
        m.playOnAwake = true;
        m.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var sh = ps.shape; sh.enabled = false;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static void SetSpin(ParticleSystem ps, float maxRadPerSec)
    {
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-maxRadPerSec, maxRadPerSec);
    }

    private static void SetGrowFade(ParticleSystem ps, float startScale, float endScale, float peakAlpha)
    {
        var sol = ps.sizeOverLifetime; sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, startScale, 1f, endScale));
        SetSmoothFade(ps, peakAlpha);
    }

    private static void SetShrinkFade(ParticleSystem ps, float startScale, float endScale, float peakAlpha)
    {
        var sol = ps.sizeOverLifetime; sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, startScale, 1f, endScale));
        SetSmoothFade(ps, peakAlpha);
    }

    private static void SetPulseFade(ParticleSystem ps, float start, float peak, float end, float peakAlpha)
    {
        var sol = ps.sizeOverLifetime; sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, start), new Keyframe(0.25f, peak), new Keyframe(1f, end)));
        SetSmoothFade(ps, peakAlpha);
    }

    private static void SetSmoothFade(ParticleSystem ps, float peakAlpha)
    {
        var col = ps.colorOverLifetime; col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.16f), new GradientAlphaKey(peakAlpha * 0.78f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }
}
#endif
