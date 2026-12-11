#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

// Boss Wakamo HoverCraft 第二階段：氣墊船 Prefab (由 Tools/STG/Build Boss HoverCraft 一起產生，第一階段的轉場會生成它)。
// 模型放大到約 70 m 長 (Wakamo 站在船上)，船頭朝 +Z (朝玩家與相機)；普通攻擊迫擊砲、ex01 電磁球、ex02 同心圓飛彈。
// 使用者 2026-12-10：船停在場地上方，至少一半的船身在場地上 (和 Binah 只露出一部分不同)
public static class HoverShipPrefabBuilder
{
    // 使用者 2026-12-11 指定的音效 (從 BA 素材 Audio_SFX 複製到 resources/Audio/HoverCraft)
    private const string SfxFolder = HoverWakamoPrefabBuilder.HoverAudioFolder;
    private const string TurretPoofSound = SfxFolder + "SFX_Explosion_Poof_S_01.ogg";
    private const string ShellLandSound = SfxFolder + "SFX_Obstacles_Explosion_S_01.ogg";
    private const string ChargeSound = SfxFolder + "SFX_Electric_JSD_Shock_01.ogg";
    private const string NetHumSound = SfxFolder + "SFX_Electric_JSD_Shock_03.ogg";
    private const string NodeBreakSound = SfxFolder + "SFX_Obstacles_prop_Electronic_Explosion_02.ogg";
    private const string BayOpenSound = SfxFolder + "SFX_NitroBomb_Explosion_01.ogg";
    private const string RingBlastSound = SfxFolder + "SFX_NitroBomb_Explosion_02.ogg";
    private const string AlarmSound = SfxFolder + "SE_Alarm_02.ogg";
    private const string DeviceBreakSound = SfxFolder + "SFX_Obstacles_prop_Electronic_Explosion_01.ogg";
    private const string ShipDeathSound = SfxFolder + "SFX_Obstacles_Explosion_L_04b.ogg";
    // 一直響的聲音：電網要小聲；警報使用者 2026-12-11 定為 0.5
    private const float AlarmVolume = 0.5f;
    private const float NetHumVolume = 0.3f;

    private const string OutputFolder = "Assets/STG game/resources/prefab";
    private const string FxFolder = OutputFolder + "/HoverCraft";
    private const string MaterialFolder = FxFolder + "/ShipMaterials";
    public const string ShipPath = OutputFolder + "/Boss_HoverShip.prefab";
    private const string ControllerPath = OutputFolder + "/Boss_HoverShip.controller";
    private const string DeathClipCopyPath = OutputFolder + "/Boss_HoverShip_Death_Once.anim";
    private const string ShellPath = FxFolder + "/HoverShip_MortarShell.prefab";
    private const string EmpOrbPath = FxFolder + "/HoverShip_EmpOrb.prefab";
    private const string RingWarningPath = FxFolder + "/HoverShip_RingWarning.prefab";
    private const string RingOutlineMaterialPath = FxFolder + "/HoverShip_RingWarning_Outline.mat";
    private const string RingFillMaterialPath = FxFolder + "/HoverShip_RingWarning_Fill.mat";

    private const string ModelPath = "Assets/STG game/resources/model/Boss_HoverCraft/bundles/Assets/_MX/AddressableAsset/Character/Wakamo_HoverCraft_Original/Wakamo_HoverCraft_Original.glb";
    private const string ClipPrefix = "Wakamo_HoverCraft_Original_";
    private const string MissilePrefabPath = FxFolder + "/HoverWakamo_OpeningMissile.prefab";
    private const string WarningPrefabPath = OutputFolder + "/Boss_LaserWarning.prefab";
    private const string WarningFillMaterialPath = OutputFolder + "/AreaStrike/AreaStrike_Fill.mat";
    private const string ExplosionPrefabPath = OutputFolder + "/EnemyExplosion.prefab";
    private const string VanishSmokePrefabPath = OutputFolder + "/Boss_VanishSmoke.prefab";

    // 使用者 2026-12-10 第二輪：船上的 Wakamo 要和玩家 (約 10.5 m) 差不多大 (0.8~0.9 倍)。
    // 原始模型上她約 0.79 m 高 → 8.2 倍約 8.8 m；船身約 95 m 長、49 m 寬
    private const float ShipScale = 8.2f;
    private const int ShipMaxHealth = 1000;
    // 使用者 2026-12-10 第二輪：電場改成紅色雷光 (電磁球、集氣一起改紅，落地才不會突然換色)
    private static readonly Color LightningRed = new Color(1f, 0.04f, 0.03f, 1f);
    private const string CharacterModelPath = "Assets/STG game/resources/model/CH0175_狐坂ワカモ/bundles/Assets/_MX/AddressableAsset/Character/CH0175/CH0175.glb";
    private const string CharacterMaterialFolder = OutputFolder + "/Characters/CH0175_Materials";
    private const string LightningMeshFolder = "Assets/STG game/resources/model/Boss_HoverCraft/bundles/Assets/_MX/NPCs/Wakamo_HoverCraft_Original/Effect/Mesh/";
    private const string LightningMaterialPath = FxFolder + "/HoverShip_RedLightning.mat";
    private const string RedSparkMaterialPath = FxFolder + "/HoverShip_RedSpark.mat";

    // ex03：導彈誘導裝置 + 5 種飛彈 (使用者 2026-12-10：船不倒退，往前開出畫面下方)
    private const string DevicePath = FxFolder + "/HoverShip_GuidedDevice.prefab";
    private const string DeviceControllerPath = FxFolder + "/HoverShip_GuidedDevice.controller";
    private const string DeviceModelPath = "Assets/STG game/resources/model/Boss_HoverCraft/bundles/Assets/_MX/AddressableAsset/Character/HoverCraft_Missile_GuidedDevice/HoverCraft_Missile_GuidedDevice.glb";
    private const string DeviceClipPrefix = "HoverCraft_Missile_GuidedDevice_";
    // 第九輪 (使用者 2026-12-11)：四面八方的拋物線轟炸用 5 種飛彈 + 正上方一顆 missile02 放大 5 倍的巨大飛彈
    private const string BarrageMissilePathFormat = FxFolder + "/HoverShip_BarrageMissile_0{0}.prefab";
    private const string BigMissilePath = FxFolder + "/HoverShip_BigMissile_02.prefab";
    private const string GuidedMissileModelFormat = "Assets/STG game/resources/model/Boss_HoverCraft/bundles/Assets/_MX/NPCs/Wakamo_HoverCraft_Original/Model/Wakamo_HoverCraft_Missile_0{0}_Outline.glb";
    private const string GuidedMissileTexturePath = "Assets/STG game/resources/model/Boss_HoverCraft/bundles/Assets/_MX/NPCs/Wakamo_HoverCraft_Original/Model/Texture/Wakamo_HoverCraft_Missile.png";
    private const string ShieldMaterialFormat = "Assets/STG game/resources/prefab/Perorozilla/ChickenShield_{0}.mat";
    // 裝置約 13.5 m 高 (玩家約 10.5 m)，盾包住它
    // 使用者 2026-12-10：裝置再放大 1.5 倍
    private const float DeviceHeight = 13.5f;
    private const float DeviceShieldDiameter = 22.5f;
    // 2026-12-11 使用者要更有壓迫感：放大一倍 (原本 7 m)，尾煙和命中範圍跟著放大
    private const float GuidedMissileLength = 14f;
    private const float GuidedMissileSmokeScale = 2f;
    private const float BigMissileScale = 5f;
    private const int BigMissileDamage = 15;
    private const float BigMissileHitRadius = 15f;
    // 場地約 116 × 97 m：60 m 的爆炸範圍幾乎蓋住整個場地 = 基本躲不掉
    private const float BigMissileBlastRadius = 60f;
    private const float BigMissileExplosionScale = 8f;
    private const string LaneWarningPath = FxFolder + "/HoverShip_LaneWarning.prefab";
    private const string BayMissilePath = FxFolder + "/HoverShip_BayMissile.prefab";
    private const string LaneWarningMaterialPath = FxFolder + "/HoverShip_LaneWarning.mat";
    private const string ShieldBurstMaterialPath = FxFolder + "/HoverShip_ShieldBurst.mat";
    private const string WaterSprayMaterialPath = FxFolder + "/HoverShip_WaterSpray.mat";
    private const string WaterSprayTexturePath = FxFolder + "/HoverShip_WaterSpray.png";
    private const string SignalWaveTexturePath = FxFolder + "/HoverShip_SignalWave.png";
    private const string SignalWaveMaterialPath = FxFolder + "/HoverShip_SignalWave.mat";
    private const string DarkTrailPath = FxFolder + "/HoverShip_DarkRedTrail.prefab";
    private const string FireZonePath = OutputFolder + "/BinahFX/Binah_FireZone.prefab";
    private const string FireCirclePath = FxFolder + "/HoverShip_FireCircle.prefab";
    private const string FireCircleTexturePath = FxFolder + "/HoverShip_FireCircle.png";
    // 船上 Wakamo 的子彈：深紅 (亮紅加亮混合在淺藍地板上幾乎變白)
    private static readonly Color DarkShotRed = new Color(0.55f, 0.02f, 0.03f, 1f);
    // 使用者 2026-12-10 第二輪：ex03 用原本的 Exs_03 (Wakamo 有額外動作)，倒船改成往前開。
    // 原動作 0~10 秒是開場 + 倒船 (船身骨骼往後移約 220 m)、110~120 秒是從上方往前開回原位；
    // 兩段各複製一份並拿掉船身骨骼的位移 (原地版)，船的移動改由程式控制 (加速衝出、減速回來)
    private const string HullBonePath = "Wakamo_HoverCraft_Original/bone_root/bone_HoverCraft_00";
    private const string Exs03OutClipPath = OutputFolder + "/Boss_HoverShip_Exs03_Out.anim";
    private const string Exs03BackClipPath = OutputFolder + "/Boss_HoverShip_Exs03_Back.anim";
    // 迫擊砲時 Wakamo 自己開槍：第一階段 Exs (六連射) 丟傘之後那段，重定向到船上 Wakamo 的骨架
    private const string WakamoRootPath = HullBonePath + "/character_root";
    private const string StandaloneBonePrefix = "CH0175/bone_root/";
    private const string UmbrellaBone = "/Point020";
    private const string WakamoSixShotClipPath = OutputFolder + "/Boss_HoverShip_WakamoSixShot.anim";
    private const string WakamoMaskPath = OutputFolder + "/Boss_HoverShip_Wakamo.mask";
    private const string WakamoGunLayer = "WakamoGun";
    private const string WakamoGunState = "Wakamo_SixShot";
    private const string WakamoGunSpeed = "WakamoGunSpeed";
    private const string TurretLayer = "TurretFire";
    private const string TurretState = "Turret_Firing";
    private const string TurretMaskPath = OutputFolder + "/Boss_HoverShip_Turrets.mask";
    private const string NetNodePath = FxFolder + "/HoverShip_NetNode.prefab";
    private const string NetPath = FxFolder + "/HoverShip_ElectricNet.prefab";
    private const string NetLineMaterialPath = FxFolder + "/HoverShip_NetLine.mat";
    private const float SixShotTrimStart = 1.3f;
    private const float Exs03OutEnd = 10f;
    private const float Exs03BackStart = 110f;

    // 建好氣墊船與它用到的特效，回傳 Prefab 上的大腦 (第一階段的轉場要指到它)
    public static HoverShipBrain Build()
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            Debug.LogError("[HoverShipPrefabBuilder] 找不到模型 " + ModelPath);
            return null;
        }

        EnsureFolder(FxFolder);
        EnsureFolder(MaterialFolder);
        ArcProjectile shell = BuildShell();
        ArcProjectile orb = BuildEmpOrb();
        EnemyHealth netNode = BuildNetNode();
        HoverShipElectricNet net = BuildNet();
        GroundRingWarning ringWarning = BuildRingWarning();
        AnimatorController controller = BuildController();
        EnemyHealth device = BuildGuidedDevice();
        ArcProjectile[] barrageMissiles = BuildBarrageMissiles();
        GuidedMissile bigMissile = BuildBigMissile();

        GameObject root = new GameObject("Boss_HoverShip");
        try
        {
            BuildShip(root, modelAsset, controller, shell, orb, netNode, net, ringWarning);
            AddGuidedAttack(root, device, bigMissile, barrageMissiles);
            AddMissileBay(root);
            AddWakamoGunner(root, controller);
            AddTurretLayer(root, controller);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, ShipPath);
            Debug.Log("[HoverShipPrefabBuilder] 已建立 " + ShipPath);
            return saved.GetComponent<HoverShipBrain>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildShip(GameObject root, GameObject modelAsset, AnimatorController controller,
        ArcProjectile shell, ArcProjectile orb, EnemyHealth netNode, HoverShipElectricNet net, GroundRingWarning ringWarning)
    {
        GameObject holder = new GameObject("Model");
        holder.transform.SetParent(root.transform, false);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        model.name = "HoverCraft";
        model.transform.SetParent(holder.transform, false);
        model.transform.localScale = Vector3.one * ShipScale;
        FxMeshHider.ApplyTo(model);
        // glb 材質預設全金屬會發暗 (船身)；船上的 Wakamo 在這個 glb 裡只有一個空白材質，換成第一階段的網格切法 + 材質
        NonMetalMaterials.ApplyTo(model, MaterialFolder);
        RestoreWakamoMaterials(model);

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // 待機動作裡船身骨骼比綁定姿勢往後約 14 m：先擺成待機姿勢再量，受擊判定、浪花才會對齊遊戲中看到的船身
        AnimationClip idle = FindClip("Normal_Idle");
        if (idle != null) idle.SampleAnimation(model, 0f);
        // 船身中心對齊根物件、船底貼地：根物件的位置就是船的位置
        Bounds bounds = BakedBounds(model, root.transform);
        model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        bounds.center += model.transform.localPosition;
        AddHitbox(root, bounds);
        AddWaterSpray(model.transform, root.transform, bounds);

        EnemyHealth health = root.AddComponent<EnemyHealth>();
        SetProperties(health, s =>
        {
            s.FindProperty("maxHealth").intValue = ShipMaxHealth;
            Sound(s, "deathSound", ShipDeathSound, 1f, 0f);
        });
        root.AddComponent<EnemyHitFlash>();

        AnimationClip deathClip = FindClip("Vital_Death");
        BossDeathPerformance death = root.AddComponent<BossDeathPerformance>();
        SetProperties(death, s =>
        {
            s.FindProperty("animator").objectReferenceValue = animator;
            s.FindProperty("deathAnimationDuration").floatValue = deathClip != null ? Mathf.Min(deathClip.length, 6f) : 3f;
            s.FindProperty("sinkDuration").floatValue = 2.5f;
            s.FindProperty("sinkDistance").floatValue = 45f;
            s.FindProperty("vanishSmokePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(VanishSmokePrefabPath);
            s.FindProperty("smokeCount").intValue = 8;
            s.FindProperty("smokeCenterOffset").vector3Value = new Vector3(0f, 6f, 0f);
            s.FindProperty("smokeAreaExtents").vector3Value = new Vector3(bounds.extents.x, 4f, bounds.extents.z);
            s.FindProperty("smokeScale").floatValue = 4f;
        });

        Transform rightGun = FindChild(model.transform, "fire_01");
        Transform leftGun = FindChild(model.transform, "fire_003");
        if (rightGun == null || leftGun == null) Debug.LogWarning("[HoverShipPrefabBuilder] 找不到砲口骨骼 fire_01 / fire_003");

        HoverShipMortar mortar = root.AddComponent<HoverShipMortar>();
        SetProperties(mortar, s =>
        {
            s.FindProperty("muzzle").objectReferenceValue = rightGun;
            s.FindProperty("animator").objectReferenceValue = animator;
            s.FindProperty("turretLayer").stringValue = TurretLayer;
            s.FindProperty("turretState").stringValue = TurretState;
            s.FindProperty("shellPrefab").objectReferenceValue = shell;
            s.FindProperty("warningPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GroundWarningCircle>(WarningPrefabPath);
            s.FindProperty("explosionPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
            s.FindProperty("itemBoxPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PerorozillaRedesignBuilder.EnergyBoxPath);
            s.FindProperty("areaMin").vector2Value = new Vector2(-109f, 49f);
            s.FindProperty("areaMax").vector2Value = new Vector2(7.3f, 88.5f);
            // 加壓 A：落點留下和警示圈一樣大的圓形火焰 (外觀用 Binah 光炮的地面火焰改成圓形)
            s.FindProperty("fireZonePrefab").objectReferenceValue = BuildFireCircle();
            Sound(s, "launchSound", TurretPoofSound, 0.6f, 0.05f);
            Sound(s, "landSound", ShellLandSound, 0.5f, 0.05f);
        });

        HoverShipEmpOrbs empOrbs = root.AddComponent<HoverShipEmpOrbs>();
        ParticleSystem rightCharge = rightGun != null ? BuildCharge(rightGun) : null;
        ParticleSystem leftCharge = leftGun != null ? BuildCharge(leftGun) : null;
        SetProperties(empOrbs, s =>
        {
            SetArray(s.FindProperty("muzzles"), rightGun, leftGun);
            SetArray(s.FindProperty("chargeEffects"), rightCharge, leftCharge);
            s.FindProperty("orbPrefab").objectReferenceValue = orb;
            s.FindProperty("nodePrefab").objectReferenceValue = netNode;
            s.FindProperty("netPrefab").objectReferenceValue = net;
            Sound(s, "chargeSound", ChargeSound, 0.7f, 0f);
            Sound(s, "launchSound", TurretPoofSound, 0.6f, 0.05f);
            s.FindProperty("areaMin").vector2Value = new Vector2(-104f, 53f);
            s.FindProperty("areaMax").vector2Value = new Vector2(2f, 85f);
        });

        HoverShipRingMissiles missiles = root.AddComponent<HoverShipRingMissiles>();
        SetProperties(missiles, s =>
        {
            // 玩家範圍 (Z 49~88.5) 的中央；外圈蓋到大部分場地，四個角落是安全區
            s.FindProperty("centre").vector3Value = new Vector3(-50f, 0.31f, 69f);
            s.FindProperty("innerRadius").floatValue = 18f;
            s.FindProperty("outerRadius").floatValue = 50f;
            s.FindProperty("discWarningPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GroundWarningCircle>(WarningPrefabPath);
            s.FindProperty("ringWarningPrefab").objectReferenceValue = ringWarning;
            s.FindProperty("missilePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Transform>(MissilePrefabPath);
            s.FindProperty("explosionPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
            Sound(s, "explosionSound", RingBlastSound, 0.9f, 0f);
        });

        HoverShipBrain brain = root.AddComponent<HoverShipBrain>();
        SetProperties(brain, s =>
        {
            s.FindProperty("mortar").objectReferenceValue = mortar;
            s.FindProperty("empOrbs").objectReferenceValue = empOrbs;
            s.FindProperty("ringMissiles").objectReferenceValue = missiles;
            s.FindProperty("animator").objectReferenceValue = animator;
            s.FindProperty("statusArrowsPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StatusArrows>(WakamoFxBuilder.StatusArrowsPath);
            SetClipLength(s, "normalStartTime", "Normal_Attack_Start");
            SetClipLength(s, "normalEndTime", "Normal_Attack_End");
            SetClipLength(s, "ex01Duration", "Exs_01");
            SetClipLength(s, "ex02Duration", "Exs_02");
        });
    }

    // 船裙和水面接觸的地方：參考使用者 2026-12-10 給的影片 (D:\video\2026-12-10 21-44-13.mkv)，
    // 船裙外圍一圈貼著水面、往外散開的白色浪花 (WaterSpray)，開動時後面再拖出一大片白色水花 (Wake)。
    // 掛在船身骨骼上跟著船動，粒子留在世界座標
    private static void AddWaterSpray(Transform model, Transform root, Bounds hull)
    {
        Transform hullBone = FindChild(model, "bone_HoverCraft_00");
        if (hullBone == null)
        {
            Debug.LogWarning("[HoverShipPrefabBuilder] 找不到船身骨骼 bone_HoverCraft_00，浪花沒加");
            return;
        }

        Material material = WaterSprayMaterial();
        ParticleSystem foam = NewChild(hullBone, "WaterSpray");
        Transform t = foam.transform;
        // 抵銷骨骼的縮放與旋轉：大小以公尺設定、方向對齊船的根物件
        t.position = root.TransformPoint(new Vector3(hull.center.x, 0.8f, hull.center.z));
        t.rotation = root.rotation;
        t.localScale = Vector3.one / Mathf.Max(0.0001f, hullBone.lossyScale.x);

        // 一圈很密、扁扁貼著水面的白浪，慢慢往外推開；地板是淺藍色，柔邊粒子要夠大夠密才連成一條白帶
        ParticleSystem.MainModule main = foam.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(12f, 20f);
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 3000;
        ParticleSystem.EmissionModule emission = foam.emission;
        emission.rateOverTime = 1100f;
        ParticleSystem.ShapeModule shape = foam.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(hull.size.x, 0.2f, hull.size.z);
        // 只從外圍 (船裙) 冒出來
        shape.boxThickness = new Vector3(0.05f, 1f, 0.05f);
        // 三軸要同一種模式，不然整個速度不作用；radial 把浪花往船外推
        ParticleSystem.VelocityOverLifetimeModule velocity = foam.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 1.5f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.radial = new ParticleSystem.MinMaxCurve(3f, 8f);
        ParticleSystem.SizeOverLifetimeModule size = foam.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.4f));
        FadeOut(foam);
        SetMaterial(foam, material);

        // 開動時：每移動 1 m 冒幾團大水花，往上噴、留在原地慢慢散開 (像影片裡衝出去時的白色水霧)
        ParticleSystem wake = NewChild(t, "Wake");
        ParticleSystem.MainModule wakeMain = wake.main;
        wakeMain.loop = true;
        wakeMain.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);
        wakeMain.startSpeed = 0f;
        wakeMain.startSize = new ParticleSystem.MinMaxCurve(14f, 26f);
        wakeMain.startColor = new Color(1f, 1f, 1f, 0.85f);
        wakeMain.gravityModifier = 0.4f;
        wakeMain.simulationSpace = ParticleSystemSimulationSpace.World;
        wakeMain.scalingMode = ParticleSystemScalingMode.Hierarchy;
        wakeMain.maxParticles = 1500;
        ParticleSystem.EmissionModule wakeEmission = wake.emission;
        wakeEmission.rateOverTime = 0f;
        wakeEmission.rateOverDistance = 2.5f;
        ParticleSystem.ShapeModule wakeShape = wake.shape;
        wakeShape.shapeType = ParticleSystemShapeType.Box;
        wakeShape.scale = new Vector3(hull.size.x * 1.05f, 0.5f, hull.size.z * 0.9f);
        wakeShape.boxThickness = new Vector3(0.15f, 1f, 0.15f);
        ParticleSystem.VelocityOverLifetimeModule wakeVelocity = wake.velocityOverLifetime;
        wakeVelocity.enabled = true;
        wakeVelocity.space = ParticleSystemSimulationSpace.Local;
        wakeVelocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        wakeVelocity.y = new ParticleSystem.MinMaxCurve(6f, 14f);
        wakeVelocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        wakeVelocity.radial = new ParticleSystem.MinMaxCurve(6f, 14f);
        ParticleSystem.SizeOverLifetimeModule wakeSize = wake.sizeOverLifetime;
        wakeSize.enabled = true;
        wakeSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        FadeOut(wake);
        SetMaterial(wake, material);
    }

    // 純白柔邊圓點：內建 Default-Particle 邊緣顏色偏灰，疊成浪花會變灰色污漬，所以自己產一張只有 alpha 漸層的
    private static Texture2D SoftDotTexture()
    {
        return WhiteAlphaTexture(WaterSprayTexturePath, 64, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - d));
        });
    }

    // 電波的一道弧：圓心在貼圖中央、只畫朝上 ±45° 的一段環，粒子由小放大就像 wifi 訊號一圈圈往外傳
    private static Texture2D SignalWaveTexture()
    {
        return WhiteAlphaTexture(SignalWaveTexturePath, 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ring = Mathf.Clamp01(1.6f - Mathf.Abs(r - 0.8f) / 0.1f);
            float angle = Mathf.Abs(Mathf.Atan2(x, y) * Mathf.Rad2Deg);
            float arc = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(38f, 50f, angle));
            return Mathf.SmoothStep(0f, 1f, ring) * arc;
        });
    }

    // 純白、只有 alpha 有變化的貼圖 (alpha 由座標 -1~1 算，y 朝上)
    private static Texture2D WhiteAlphaTexture(string path, int size, System.Func<float, float, float> alpha)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float a = Mathf.Clamp01(alpha((x - half) / half, (y - half) / half));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        texture.SetPixels32(pixels);
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // 柔邊圓點 + 一般透明混合：白浪不會有卡通煙的描邊，疊在淺藍水面上也不會爆白
    private static Material WaterSprayMaterial()
    {
        return AlphaBlendedParticleMaterial(WaterSprayMaterialPath, SoftDotTexture());
    }

    private static Material AlphaBlendedParticleMaterial(string path, Texture2D texture)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        }

        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    // ex03 出發前的路線警示：寬 1、長 1 的紅色平面 (程式依船寬、路線長縮放)
    private static Transform BuildLaneWarning()
    {
        Material material = CopyMaterial(WarningFillMaterialPath, LaneWarningMaterialPath, new Color(1f, 0.08f, 0.04f, 0.6f), false);
        GameObject root = new GameObject("HoverShip_LaneWarning");
        try
        {
            root.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return PrefabUtility.SaveAsPrefabAsset(root, LaneWarningPath).transform;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ex02 飛彈艙：Exs_02 裡 Wakamo 右側 (bone_HoverCraft_10，約 1.8 秒) 和左側 (bone_HoverCraft_09，約 3.4 秒) 的艙門依序打開。
    // 艙口中心是比較艙門關 / 開時船身網格量出來的 (待機姿勢、相對根物件)
    private static readonly Vector3[] BayPositions = { new Vector3(7.8f, 16.3f, 34f), new Vector3(-7.8f, 16.3f, 34f) };
    private static readonly float[] BayOpenTimes = { 1.8f, 3.4f };

    private static void AddMissileBay(GameObject root)
    {
        Transform[] bays = new Transform[BayPositions.Length];
        for (int i = 0; i < bays.Length; i++)
        {
            bays[i] = new GameObject(i == 0 ? "MissileBay_R" : "MissileBay_L").transform;
            bays[i].SetParent(root.transform, false);
            bays[i].localPosition = BayPositions[i];
        }

        HoverShipMissileBay bay = root.AddComponent<HoverShipMissileBay>();
        SetProperties(bay, s =>
        {
            SetArray(s.FindProperty("bays"), bays);
            SerializedProperty times = s.FindProperty("openTimes");
            times.arraySize = BayOpenTimes.Length;
            for (int i = 0; i < BayOpenTimes.Length; i++) times.GetArrayElementAtIndex(i).floatValue = BayOpenTimes[i];
            s.FindProperty("missilePrefab").objectReferenceValue = BuildBayMissile();
            s.FindProperty("launchSmokePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(VanishSmokePrefabPath);
            Sound(s, "openSound", BayOpenSound, 0.8f, 0f);
        });
        SetProperties(root.GetComponent<HoverShipBrain>(), s => s.FindProperty("missileBay").objectReferenceValue = bay);
    }

    // 艙裡的飛彈：開場那顆飛彈縮到約 8 m，尾巴拖白煙
    private static Transform BuildBayMissile()
    {
        GameObject root = new GameObject("HoverShip_BayMissile");
        try
        {
            GameObject missile = AssetDatabase.LoadAssetAtPath<GameObject>(MissilePrefabPath);
            if (missile != null)
            {
                GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(missile);
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = Vector3.one * 0.8f;
            }
            AddShellSmoke(root.transform);
            return PrefabUtility.SaveAsPrefabAsset(root, BayMissilePath).transform;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ex03：開出場地 + 誘導裝置；船身佔地用受擊判定的大小
    private static void AddGuidedAttack(GameObject root, EnemyHealth device, GuidedMissile bigMissile, ArcProjectile[] barrageMissiles)
    {
        BoxCollider hitbox = root.GetComponentInChildren<BoxCollider>(true);
        Animator animator = root.GetComponentInChildren<Animator>(true);
        Transform laneWarning = BuildLaneWarning();
        AnimationClip back = AssetDatabase.LoadAssetAtPath<AnimationClip>(Exs03BackClipPath);
        HoverShipGuidedAttack attack = root.AddComponent<HoverShipGuidedAttack>();
        LoopingSound alarm = AddLoopingSound(root, AlarmSound, AlarmVolume);
        HoverShipMissileBarrage barrage = root.AddComponent<HoverShipMissileBarrage>();
        SetProperties(barrage, s =>
        {
            SetArray(s.FindProperty("missilePrefabs"), barrageMissiles);
            s.FindProperty("warningPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GroundWarningCircle>(WarningPrefabPath);
            s.FindProperty("explosionPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
            Sound(s, "landSound", ShellLandSound, 0.5f, 0.05f);
        });
        SetProperties(attack, s =>
        {
            s.FindProperty("animator").objectReferenceValue = animator;
            s.FindProperty("laneWarningPrefab").objectReferenceValue = laneWarning;
            if (back != null) s.FindProperty("returnAnimationTime").floatValue = back.length;
            SetArray(s.FindProperty("hitboxes"), hitbox);
            if (hitbox != null) s.FindProperty("footprint").vector2Value = new Vector2(hitbox.size.x, hitbox.size.z);
            s.FindProperty("devicePrefab").objectReferenceValue = device;
            s.FindProperty("deviceDeathEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
            Sound(s, "deviceBreakSound", DeviceBreakSound, 0.9f, 0f);
            s.FindProperty("alarm").objectReferenceValue = alarm;
            s.FindProperty("bigMissilePrefab").objectReferenceValue = bigMissile;
            s.FindProperty("barrage").objectReferenceValue = barrage;
            s.FindProperty("ammoBoxPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PerorozillaRedesignBuilder.EnergyBoxPath);
            foreach (ParticleSystem effect in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (effect.name == "WaterSpray") SetArray(s.FindProperty("waterEffects"), effect);
            }
        });
        SetProperties(root.GetComponent<HoverShipBrain>(), s => s.FindProperty("guidedAttack").objectReferenceValue = attack);
    }

    // 導彈誘導裝置：BA 模型 (出場 → 待機動作) + 會換色的護盾 (50) + 本體 50 血
    private static EnemyHealth BuildGuidedDevice()
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(DeviceModelPath);
        GameObject root = new GameObject("HoverShip_GuidedDevice");
        try
        {
            if (asset != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                NonMetalMaterials.ApplyTo(model, MaterialFolder);
                Bounds raw = RendererBounds(model);
                float scale = raw.size.y > 0.0001f ? DeviceHeight / raw.size.y : 1f;
                model.transform.localScale = Vector3.one * scale;
                model.transform.localPosition = new Vector3(-raw.center.x * scale, -raw.min.y * scale, -raw.center.z * scale);
                Animator animator = model.GetComponent<Animator>();
                if (animator == null) animator = model.AddComponent<Animator>();
                animator.runtimeAnimatorController = BuildDeviceController();
                animator.applyRootMotion = false;
            }
            else
            {
                Debug.LogWarning("[HoverShipPrefabBuilder] 找不到誘導裝置模型 " + DeviceModelPath);
            }

            GameObject hitbox = new GameObject("Hitbox");
            hitbox.transform.SetParent(root.transform, false);
            hitbox.layer = LayerMask.NameToLayer("Enemy");
            SphereCollider sphereCollider = hitbox.AddComponent<SphereCollider>();
            sphereCollider.isTrigger = true;
            sphereCollider.radius = DeviceShieldDiameter * 0.5f;
            sphereCollider.center = Vector3.up * (DeviceHeight * 0.5f);

            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "ShieldSphere";
            Object.DestroyImmediate(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(root.transform, false);
            sphere.transform.localPosition = Vector3.up * (DeviceHeight * 0.5f);
            sphere.transform.localScale = Vector3.one * DeviceShieldDiameter;
            Renderer sphereRenderer = sphere.GetComponent<Renderer>();
            sphereRenderer.shadowCastingMode = ShadowCastingMode.Off;
            sphereRenderer.receiveShadows = false;

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            SetProperties(health, s =>
            {
                s.FindProperty("maxHealth").intValue = 50;
                // 不是敵方單位本身 (不算擊殺、不掉落)
                s.FindProperty("countsAsKill").boolValue = false;
            });
            ColorShield shield = root.AddComponent<ColorShield>();
            Material[] shieldMaterials = new Material[4];
            for (int i = 0; i < shieldMaterials.Length; i++)
            {
                shieldMaterials[i] = AssetDatabase.LoadAssetAtPath<Material>(string.Format(ShieldMaterialFormat, (AttackColor)i));
            }
            if (shieldMaterials[0] == null) Debug.LogWarning("[HoverShipPrefabBuilder] 找不到小雞護盾材質 (先建 Perorozilla)");
            sphereRenderer.sharedMaterial = shieldMaterials[0];
            SetProperties(shield, s =>
            {
                s.FindProperty("shieldHealth").intValue = 50;
                s.FindProperty("sphere").objectReferenceValue = sphereRenderer;
                s.FindProperty("appearDelay").floatValue = 1f;
                SetArray(s.FindProperty("colorMaterials"), shieldMaterials);
            });
            ParticleSystem burst = BuildShieldBurst(root.transform);
            ShieldColorCycler cycler = root.AddComponent<ShieldColorCycler>();
            SetProperties(cycler, s => s.FindProperty("changeBurst").objectReferenceValue = burst);
            root.AddComponent<EnemyHitFlash>();
            BuildSignalWaves(root.transform);
            // 血條在盾的上方：先顯示白色盾條，削完盾才顯示紅色血條
            WorldHealthBar bar = WorldHealthBarBuilder.Create(root.transform, new Vector3(0f, DeviceHeight * 0.5f + DeviceShieldDiameter * 0.5f + 2f, 0f), 10f, 0.9f);
            WorldHealthBarBuilder.AddShieldFill(bar, shield);
            return PrefabUtility.SaveAsPrefabAsset(root, DevicePath).GetComponent<EnemyHealth>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 裝置頂端一直發出電波：每一輪連發三道弧，由小放大往外擴散後淡掉
    private static void BuildSignalWaves(Transform root)
    {
        ParticleSystem waves = NewChild(root, "SignalWaves");
        waves.transform.localPosition = Vector3.up * DeviceHeight;
        ParticleSystem.MainModule main = waves.main;
        main.loop = true;
        main.duration = 1.4f;
        main.startLifetime = 1.1f;
        main.startSpeed = 0f;
        main.startSize = 18f;
        // 地板和護盾都是淺藍，電波用飽和的藍才看得出來
        main.startColor = new Color(0.1f, 0.55f, 1f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 20;
        ParticleSystem.EmissionModule emission = waves.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1, 3, 0.22f) });
        ParticleSystem.ShapeModule shape = waves.shape;
        shape.enabled = false;
        ParticleSystem.SizeOverLifetimeModule size = waves.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));
        FadeOut(waves);
        SetMaterial(waves, AlphaBlendedParticleMaterial(SignalWaveMaterialPath, SignalWaveTexture()));
    }

    // 換色時從盾面往外噴的光點 (顏色由 ShieldColorCycler 每次指定)
    private static ParticleSystem BuildShieldBurst(Transform root)
    {
        ParticleSystem burst = NewChild(root, "ChangeBurst");
        burst.transform.localPosition = Vector3.up * (DeviceHeight * 0.5f);
        ParticleSystem.MainModule main = burst.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(12f, 24f);
        main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        ParticleSystem.EmissionModule emission = burst.emission;
        emission.rateOverTime = 0f;
        ParticleSystem.ShapeModule shape = burst.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = DeviceShieldDiameter * 0.5f;
        FadeOut(burst);
        SetMaterial(burst, AlphaBlendedSparks(ShieldBurstMaterialPath, true));
        return burst;
    }

    // 出場動作播一次接待機循環
    private static AnimatorController BuildDeviceController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(DeviceControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(DeviceControllerPath);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);

        AnimatorState appear = machine.AddState("Appear");
        appear.motion = PerorozillaSummonBuilder.FindClip(DeviceModelPath, DeviceClipPrefix + "Appear");
        AnimatorState idle = machine.AddState("Idle");
        idle.motion = PerorozillaSummonBuilder.FindClip(DeviceModelPath, DeviceClipPrefix + "Normal_Idle");
        machine.defaultState = appear;
        AnimatorStateTransition toIdle = appear.AddTransition(idle);
        toIdle.hasExitTime = true;
        toIdle.exitTime = 0.95f;
        toIdle.duration = 0.1f;
        if (appear.motion == null || idle.motion == null) Debug.LogWarning("[HoverShipPrefabBuilder] 誘導裝置的動作不齊");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    // 轟炸用 5 種氣墊船飛彈 (機頭 +Z、白煙尾巴、沿拋物線機頭朝前飛、落地就消失)
    private static ArcProjectile[] BuildBarrageMissiles()
    {
        ArcProjectile[] missiles = new ArcProjectile[5];
        for (int i = 0; i < missiles.Length; i++)
        {
            GameObject root = BuildMissileModel("HoverShip_BarrageMissile_0" + (i + 1), i + 1, 1f);
            try
            {
                ArcProjectile projectile = root.AddComponent<ArcProjectile>();
                SetProperties(projectile, s =>
                {
                    s.FindProperty("alignToPath").boolValue = true;
                    s.FindProperty("vanishOnLanding").boolValue = true;
                    s.FindProperty("spinSpeed").floatValue = 0f;
                });
                missiles[i] = PrefabUtility.SaveAsPrefabAsset(root, string.Format(BarrageMissilePathFormat, i + 1)).GetComponent<ArcProjectile>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
        return missiles;
    }

    // 正上方的巨大飛彈：missile02 放大 5 倍；追到或追蹤時間到都引爆，爆炸幾乎蓋住整個場地
    private static GuidedMissile BuildBigMissile()
    {
        GameObject root = BuildMissileModel("HoverShip_BigMissile_02", 2, BigMissileScale);
        try
        {
            GuidedMissile missile = root.AddComponent<GuidedMissile>();
            SetProperties(missile, s =>
            {
                s.FindProperty("explosionPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
                s.FindProperty("explosionScale").floatValue = BigMissileExplosionScale;
                s.FindProperty("hitRadius").floatValue = BigMissileHitRadius;
                s.FindProperty("blastRadius").floatValue = BigMissileBlastRadius;
                s.FindProperty("damage").intValue = BigMissileDamage;
                Sound(s, "explosionSound", ShipDeathSound, 1f, 0f);
            });
            return PrefabUtility.SaveAsPrefabAsset(root, BigMissilePath).GetComponent<GuidedMissile>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 氣墊船飛彈模型 (長 14 m × scale，沒有碰撞體 = 打不掉) + 跟著放大的白煙尾巴
    private static GameObject BuildMissileModel(string name, int model, float scale)
    {
        Material material = HoverWakamoPrefabBuilder.TexturedMaterial(FxFolder + "/HoverWakamo_Missile.mat", GuidedMissileTexturePath, Color.white);
        GameObject root = new GameObject(name);
        string modelPath = string.Format(GuidedMissileModelFormat, model);
        Renderer[] renderers = HoverWakamoPrefabBuilder.AddFittedModel(root.transform, modelPath, GuidedMissileLength * scale, 0f, material, true);
        if (renderers.Length == 0) Debug.LogWarning("[HoverShipPrefabBuilder] 飛彈模型沒有網格 " + modelPath);
        foreach (Collider collider in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        AddShellSmoke(root.transform);
        ParticleSystem smoke = root.transform.Find("Smoke").GetComponent<ParticleSystem>();
        ParticleSystem.MainModule smokeMain = smoke.main;
        float smokeScale = GuidedMissileSmokeScale * scale;
        smokeMain.startSizeMultiplier *= smokeScale;
        // 尾煙要從放大後的機尾冒出
        smoke.transform.localPosition *= smokeScale;
        return root;
    }

    private static Bounds RendererBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        bounds.center -= target.transform.position;
        return bounds;
    }

    // 受擊判定：包住船身的方塊 (Trigger，只給玩家攻擊判定用)
    private static void AddHitbox(GameObject root, Bounds bounds)
    {
        GameObject hitbox = new GameObject("Hitbox");
        hitbox.transform.SetParent(root.transform, false);
        hitbox.layer = LayerMask.NameToLayer("Enemy");
        BoxCollider box = hitbox.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = bounds.center;
        box.size = bounds.size;
    }

    // 迫擊砲時 Wakamo 用六連射朝玩家開槍：動作放在只動她骨頭的遮罩層，子彈沿用第一階段的紅色子彈 (從甲板往下打)
    private static void AddWakamoGunner(GameObject root, AnimatorController controller)
    {
        Animator animator = root.GetComponentInChildren<Animator>(true);
        Transform bip = animator != null ? animator.transform.Find(WakamoRootPath + "/Bip001") : null;
        if (bip == null)
        {
            Debug.LogWarning("[HoverShipPrefabBuilder] 找不到船上 Wakamo 的 Bip001，Wakamo 不會開槍");
            return;
        }

        AnimationClip clip = BuildWakamoSixShotClip(animator.transform, bip);
        if (clip == null) return;
        AddWakamoGunLayer(controller, animator.transform, clip);

        BossLineShooter shooter = root.AddComponent<BossLineShooter>();
        SetProperties(shooter, s =>
        {
            HoverWakamoPrefabBuilder.ConfigureShooter(s);
            s.FindProperty("keepVertical").boolValue = true;
            s.FindProperty("color").colorValue = DarkShotRed;
            s.FindProperty("trailPrefab").objectReferenceValue = BuildDarkTrail();
        });
        HoverShipWakamoGunner gunner = root.AddComponent<HoverShipWakamoGunner>();
        Transform muzzle = AddMuzzle(bip);
        SetProperties(gunner, s =>
        {
            s.FindProperty("animator").objectReferenceValue = animator;
            s.FindProperty("muzzle").objectReferenceValue = muzzle;
            s.FindProperty("aimBone").objectReferenceValue = bip;
            // 取樣這段動作：每一發射出時槍管都朝船正前方左轉約 100° (中間轉槍那段除外)
            s.FindProperty("yawOffset").floatValue = -100f;
            s.FindProperty("clipLength").floatValue = clip.length;
            s.FindProperty("layerName").stringValue = WakamoGunLayer;
            s.FindProperty("stateName").stringValue = WakamoGunState;
            s.FindProperty("speedParameter").stringValue = WakamoGunSpeed;
        });
        SetProperties(root.GetComponent<HoverShipBrain>(), s => s.FindProperty("gunner").objectReferenceValue = gunner);
    }

    // Binah 的地面火焰是長條 (方形貼片 + 方盒噴火舌)：複製一份，貼片蓋上圓形遮罩、火舌改從圓盤冒出。
    // 大小 1 = 直徑 1，GroundFireZone.BeginCircle 會把 Visual 縮放成 (直徑, 1, 直徑)
    private static GroundFireZone BuildFireCircle()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(FireZonePath);
        if (source == null)
        {
            Debug.LogWarning("[HoverShipPrefabBuilder] 找不到地面火焰 " + FireZonePath + "，迫擊砲不會留火");
            return null;
        }

        GameObject root = (GameObject)Object.Instantiate(source);
        root.name = "HoverShip_FireCircle";
        try
        {
            Texture2D disc = WhiteAlphaTexture(FireCircleTexturePath, 128, (x, y) =>
                Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) / 0.04f));
            foreach (MeshRenderer quad in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                string path = FxFolder + "/HoverShip_FireCircle_" + quad.name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(quad.sharedMaterial);
                    AssetDatabase.CreateAsset(material, path);
                }
                else
                {
                    material.CopyPropertiesFromMaterial(quad.sharedMaterial);
                }
                material.SetTexture("_BaseMap", disc);
                EditorUtility.SetDirty(material);
                quad.sharedMaterial = material;
            }

            ParticleSystem flames = null;
            foreach (ParticleSystem system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (system.name == "Flames") flames = system;
                // 原本的方盒繞 X 轉 -90 度朝上噴；圓形同樣轉 -90 度就平躺在地上
                ParticleSystem.ShapeModule shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.5f;
                shape.radiusThickness = 1f;
                shape.arc = 360f;
                shape.scale = Vector3.one;
            }

            if (flames != null)
            {
                // 2026-12-11：Binah 長條的密度 (200/s) 放在小圓裡整片都是火舌，看起來像一團火球不像在燒：
                // 改成零星幾簇大小不一、忽高忽低的火舌，中間看得到焦黑地面，再加往上飄的火星
                ParticleSystem.EmissionModule emission = flames.emission;
                emission.rateOverTime = 45f;
                ParticleSystem.MainModule main = flames.main;
                main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 6.5f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1f);
                AddEmbers(flames.transform.parent);
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FireCirclePath);
            return prefab.GetComponent<GroundFireZone>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 地面火焰往上飄的火星：小橘點從圓內冒出、慢慢上升 (負重力) 再淡掉
    private static void AddEmbers(Transform visual)
    {
        ParticleSystem embers = NewChild(visual, "Embers");
        ParticleSystem.MainModule main = embers.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f, 1f), new Color(1f, 0.25f, 0.05f, 1f));
        main.gravityModifier = -0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 80;
        ParticleSystem.EmissionModule emission = embers.emission;
        emission.rateOverTime = 18f;
        ParticleSystem.ShapeModule shape = embers.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        ParticleSystem.NoiseModule noise = embers.noise;
        noise.enabled = true;
        noise.strength = 1.2f;
        noise.frequency = 0.8f;
        FadeOut(embers);
        SetMaterial(embers, RedSparkMaterial());
    }

    // 第一階段的紅光尾跡是加亮混合，疊在淺藍地板上會變白：複製一份改成一般透明混合 + 深紅色
    private static GameObject BuildDarkTrail()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(WakamoFxBuilder.EmpoweredTrailPath);
        if (source == null) source = WakamoFxBuilder.BuildEmpoweredTrail();
        GameObject root = (GameObject)Object.Instantiate(source);
        root.name = "HoverShip_DarkRedTrail";
        try
        {
            Material material = RedSparkMaterial();
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                Color color = DarkShotRed;
                color.a = main.startColor.color.a;
                main.startColor = color;
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            }
            return PrefabUtility.SaveAsPrefabAsset(root, DarkTrailPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 船上的骨架沒有第一階段的槍口 fire_01：照它在槍骨頭底下的位置補一個
    private static Transform AddMuzzle(Transform bip)
    {
        Transform weapon = bip.Find("Bip001_Weapon");
        if (weapon == null) return bip;

        GameObject standalone = AssetDatabase.LoadAssetAtPath<GameObject>(HoverWakamoPrefabBuilder.ModelPath);
        Transform fire = standalone != null ? FindChild(standalone.transform, "fire_01") : null;
        Transform muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(weapon, false);
        if (fire != null)
        {
            muzzle.localPosition = fire.localPosition;
            muzzle.localRotation = fire.localRotation;
        }
        return muzzle;
    }

    // 第一階段 CH0175_Exs 從丟傘之後開始，路徑換成船上的 Wakamo；傘的骨頭不動 (傘留在原本的位置)。
    // 船上 Bip001 的擺放和第一階段差很多 (位置約 4 m、角度約 100°)：用兩邊待機姿勢的差把 Bip001 轉回船上的站姿
    private static AnimationClip BuildWakamoSixShotClip(Transform shipModel, Transform bip)
    {
        string sourcePath = HoverWakamoPrefabBuilder.ModelPath;
        AnimationClip exs = PerorozillaSummonBuilder.FindClip(sourcePath, "CH0175_Exs");
        AnimationClip idle = PerorozillaSummonBuilder.FindClip(sourcePath, "CH0175_Normal_Idle");
        GameObject standaloneAsset = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
        if (exs == null || idle == null || standaloneAsset == null)
        {
            Debug.LogWarning("[HoverShipPrefabBuilder] 找不到第一階段 Wakamo 的 Exs / 待機動作，Wakamo 不會開槍");
            return null;
        }

        Quaternion standaloneRotation;
        Vector3 standalonePosition;
        GameObject temp = Object.Instantiate(standaloneAsset);
        try
        {
            idle.SampleAnimation(temp, 0f);
            Transform standaloneBip = temp.transform.Find(StandaloneBonePrefix + "Bip001");
            standaloneRotation = standaloneBip.localRotation;
            standalonePosition = standaloneBip.localPosition;
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }
        // bip 已經在 BuildShip 擺成船的待機姿勢
        Quaternion offset = bip.localRotation * Quaternion.Inverse(standaloneRotation);
        Vector3 shipPosition = bip.localPosition;

        float start = SixShotTrimStart;
        float end = exs.length;
        string bipSource = StandaloneBonePrefix + "Bip001";
        var bindings = new System.Collections.Generic.List<EditorCurveBinding>();
        var curves = new System.Collections.Generic.List<AnimationCurve>();
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(exs))
        {
            if (binding.path != bipSource && !binding.path.StartsWith(bipSource + "/")) continue;
            if (binding.path.Contains(UmbrellaBone)) continue;
            if (binding.path == bipSource) continue;

            EditorCurveBinding target = binding;
            target.path = WakamoRootPath + "/" + binding.path.Substring(StandaloneBonePrefix.Length);
            if (shipModel.Find(target.path) == null) continue;

            bindings.Add(target);
            curves.Add(Segment(AnimationUtility.GetEditorCurve(exs, binding), start, end));
        }
        AddCorrectedRootCurves(exs, bipSource, start, end, offset, standalonePosition, standaloneRotation, shipPosition, bindings, curves);

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(WakamoSixShotClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, WakamoSixShotClipPath);
        }
        clip.ClearCurves();
        clip.frameRate = exs.frameRate;
        AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        clip.EnsureQuaternionContinuity();
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Bip001 本身：每 1/30 秒取樣，旋轉 = offset × 原本，位置 = 船上待機位置 + 原本相對待機的位移 (轉到船上的方向)
    private static void AddCorrectedRootCurves(AnimationClip source, string bipSource, float start, float end,
        Quaternion offset, Vector3 standalonePosition, Quaternion standaloneRotation, Vector3 shipPosition,
        System.Collections.Generic.List<EditorCurveBinding> bindings, System.Collections.Generic.List<AnimationCurve> curves)
    {
        string[] rotationNames = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
        string[] positionNames = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" };
        AnimationCurve[] rotationSource = new AnimationCurve[4];
        AnimationCurve[] positionSource = new AnimationCurve[3];
        for (int i = 0; i < 4; i++) rotationSource[i] = AnimationUtility.GetEditorCurve(source, EditorCurveBinding.FloatCurve(bipSource, typeof(Transform), rotationNames[i]));
        for (int i = 0; i < 3; i++) positionSource[i] = AnimationUtility.GetEditorCurve(source, EditorCurveBinding.FloatCurve(bipSource, typeof(Transform), positionNames[i]));

        int frames = Mathf.Max(1, Mathf.CeilToInt((end - start) * 30f));
        var rotationKeys = new System.Collections.Generic.List<Keyframe>[4];
        var positionKeys = new System.Collections.Generic.List<Keyframe>[3];
        for (int i = 0; i < 4; i++) rotationKeys[i] = new System.Collections.Generic.List<Keyframe>();
        for (int i = 0; i < 3; i++) positionKeys[i] = new System.Collections.Generic.List<Keyframe>();
        for (int f = 0; f <= frames; f++)
        {
            float time = Mathf.Min(end - start, f / 30f);
            float sourceTime = start + time;
            Quaternion q = new Quaternion(
                Sample(rotationSource[0], sourceTime, standaloneRotation.x),
                Sample(rotationSource[1], sourceTime, standaloneRotation.y),
                Sample(rotationSource[2], sourceTime, standaloneRotation.z),
                Sample(rotationSource[3], sourceTime, standaloneRotation.w));
            q = offset * Quaternion.Normalize(q);
            Vector3 p = new Vector3(
                Sample(positionSource[0], sourceTime, standalonePosition.x),
                Sample(positionSource[1], sourceTime, standalonePosition.y),
                Sample(positionSource[2], sourceTime, standalonePosition.z));
            p = shipPosition + offset * (p - standalonePosition);
            for (int i = 0; i < 4; i++) rotationKeys[i].Add(new Keyframe(time, q[i]));
            for (int i = 0; i < 3; i++) positionKeys[i].Add(new Keyframe(time, p[i]));
        }

        string targetPath = WakamoRootPath + "/Bip001";
        for (int i = 0; i < 4; i++) AddSmoothCurve(targetPath, rotationNames[i], rotationKeys[i], bindings, curves);
        for (int i = 0; i < 3; i++) AddSmoothCurve(targetPath, positionNames[i], positionKeys[i], bindings, curves);
    }

    private static float Sample(AnimationCurve curve, float time, float fallback)
    {
        return curve != null ? curve.Evaluate(time) : fallback;
    }

    private static void AddSmoothCurve(string path, string property, System.Collections.Generic.List<Keyframe> keys,
        System.Collections.Generic.List<EditorCurveBinding> bindings, System.Collections.Generic.List<AnimationCurve> curves)
    {
        AnimationCurve curve = new AnimationCurve(keys.ToArray());
        for (int k = 0; k < curve.length; k++) curve.SmoothTangents(k, 0f);
        bindings.Add(EditorCurveBinding.FloatCurve(path, typeof(Transform), property));
        curves.Add(curve);
    }

    // 只動 Wakamo (Bip001 以下，不含傘) 的覆蓋層：平常權重 0，開槍時由 HoverShipWakamoGunner 淡入
    private static void AddWakamoGunLayer(AnimatorController controller, Transform shipModel, AnimationClip clip)
    {
        for (int i = controller.layers.Length - 1; i >= 1; i--)
        {
            if (controller.layers[i].name == WakamoGunLayer) controller.RemoveLayer(i);
        }
        if (!controller.parameters.Any(p => p.name == WakamoGunSpeed))
        {
            controller.AddParameter(new AnimatorControllerParameter { name = WakamoGunSpeed, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        }

        controller.AddLayer(WakamoGunLayer);
        AnimatorControllerLayer[] layers = controller.layers;
        int index = layers.Length - 1;
        layers[index].avatarMask = BuildWakamoMask(shipModel);
        layers[index].defaultWeight = 0f;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;

        AnimatorStateMachine machine = layers[index].stateMachine;
        AnimatorState empty = machine.AddState("Empty");
        empty.writeDefaultValues = false;
        machine.defaultState = empty;
        AnimatorState gun = machine.AddState(WakamoGunState);
        gun.motion = clip;
        gun.writeDefaultValues = false;
        gun.speedParameterActive = true;
        gun.speedParameter = WakamoGunSpeed;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    // 兩座砲台獨立的遮罩層：播普攻射擊中的動作 (Normal_Attack_Ing)，只動 bone_gun_L_00 / bone_gun_R_00 以下；
    // 迫擊砲射擊時自己打開 (HoverShipMortar)，所以和 ex02 一起放時砲台也會動
    private static void AddTurretLayer(GameObject root, AnimatorController controller)
    {
        Animator animator = root.GetComponentInChildren<Animator>(true);
        AnimationClip firing = null;
        foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
        {
            if (child.state.name == "Normal_Attack_Ing") firing = child.state.motion as AnimationClip;
        }
        if (animator == null || firing == null)
        {
            Debug.LogWarning("[HoverShipPrefabBuilder] 找不到 Normal_Attack_Ing，砲台不會有獨立的射擊動作");
            return;
        }

        for (int i = controller.layers.Length - 1; i >= 1; i--)
        {
            if (controller.layers[i].name == TurretLayer) controller.RemoveLayer(i);
        }
        controller.AddLayer(TurretLayer);
        AnimatorControllerLayer[] layers = controller.layers;
        int index = layers.Length - 1;
        layers[index].avatarMask = BuildMask(animator.transform, TurretMaskPath, path => path.Contains("/bone_gun_L_00") || path.Contains("/bone_gun_R_00"));
        layers[index].defaultWeight = 0f;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;

        AnimatorStateMachine machine = layers[index].stateMachine;
        AnimatorState empty = machine.AddState("Empty");
        empty.writeDefaultValues = false;
        machine.defaultState = empty;
        AnimatorState state = machine.AddState(TurretState);
        state.motion = firing;
        state.writeDefaultValues = false;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    // 遮罩：模型底下所有骨頭，只有 active(path) 為真的會被這層動到
    private static AvatarMask BuildMask(Transform model, string assetPath, System.Func<string, bool> active)
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(assetPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, assetPath);
        }

        Transform[] all = model.GetComponentsInChildren<Transform>(true);
        mask.transformCount = all.Length;
        for (int i = 0; i < all.Length; i++)
        {
            string path = AnimationUtility.CalculateTransformPath(all[i], model);
            mask.SetTransformPath(i, path);
            mask.SetTransformActive(i, active(path));
        }
        EditorUtility.SetDirty(mask);
        return mask;
    }

    private static AvatarMask BuildWakamoMask(Transform shipModel)
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(WakamoMaskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, WakamoMaskPath);
        }

        string bipPath = WakamoRootPath + "/Bip001";
        Transform[] all = shipModel.GetComponentsInChildren<Transform>(true);
        mask.transformCount = all.Length;
        for (int i = 0; i < all.Length; i++)
        {
            string path = AnimationUtility.CalculateTransformPath(all[i], shipModel);
            mask.SetTransformPath(i, path);
            bool wakamo = path == bipPath || path.StartsWith(bipPath + "/");
            mask.SetTransformActive(i, wakamo && !path.Contains(UmbrellaBone));
        }
        EditorUtility.SetDirty(mask);
        return mask;
    }

    // 動作由大腦 CrossFade 切換；倒地用 Death 觸發 (BossDeathPerformance)
    private static AnimatorController BuildController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);
        foreach (AnimatorStateTransition anyTransition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(anyTransition);
        while (controller.parameters.Length > 0) controller.RemoveParameter(0);
        controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

        machine.defaultState = AddState(machine, "Normal_Idle");
        AddState(machine, "Normal_Attack_Start");
        AddState(machine, "Normal_Attack_Ing");
        AddState(machine, "Normal_Attack_End");
        AddState(machine, "Exs_01");
        AddState(machine, "Exs_02");
        AnimationClip exs03 = FindClip("Exs_03");
        if (exs03 != null)
        {
            machine.AddState("Exs_03_Out").motion = InPlaceSegment(exs03, 0f, Exs03OutEnd, Exs03OutClipPath);
            machine.AddState("Exs_03_Back").motion = InPlaceSegment(exs03, Exs03BackStart, exs03.length, Exs03BackClipPath);
        }
        else
        {
            Debug.LogWarning("[HoverShipPrefabBuilder] 找不到動作 " + ClipPrefix + "Exs_03");
        }

        AnimationClip deathSource = FindClip("Vital_Death");
        if (deathSource != null)
        {
            AnimatorState death = machine.AddState("Death");
            death.motion = AnimationClipCopies.CreateNonLoopingCopy(deathSource, DeathClipCopyPath);
            AnimatorStateTransition toDeath = machine.AddAnyStateTransition(death);
            toDeath.hasExitTime = false;
            toDeath.hasFixedDuration = true;
            toDeath.duration = 0.2f;
            toDeath.canTransitionToSelf = false;
            toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    // 複製動作的 start~end 一段 (時間歸零、不循環)；船身骨骼的位置固定在動作開頭的值 (原地版)
    private static AnimationClip InPlaceSegment(AnimationClip source, float start, float end, string path)
    {
        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(source);
        AnimationCurve[] curves = new AnimationCurve[bindings.Length];
        for (int i = 0; i < bindings.Length; i++)
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(source, bindings[i]);
            bool hullPosition = bindings[i].path == HullBonePath && bindings[i].propertyName.StartsWith("m_LocalPosition");
            curves[i] = hullPosition ? AnimationCurve.Constant(0f, end - start, curve.Evaluate(0f)) : Segment(curve, start, end);
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.ClearCurves();
        clip.frameRate = source.frameRate;
        AnimationUtility.SetEditorCurves(clip, bindings, curves);

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
        {
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(source, binding);
            System.Collections.Generic.List<ObjectReferenceKeyframe> kept = new System.Collections.Generic.List<ObjectReferenceKeyframe>();
            Object current = null;
            foreach (ObjectReferenceKeyframe key in keys)
            {
                if (key.time <= start) current = key.value;
                else if (key.time < end) kept.Add(new ObjectReferenceKeyframe { time = key.time - start, value = key.value });
            }
            kept.Insert(0, new ObjectReferenceKeyframe { time = 0f, value = current });
            AnimationUtility.SetObjectReferenceCurve(clip, binding, kept.ToArray());
        }

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        clip.EnsureQuaternionContinuity();
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // 曲線的 start~end 一段，兩端補上當下的值與斜率
    private static AnimationCurve Segment(AnimationCurve curve, float start, float end)
    {
        const float Epsilon = 0.001f;
        System.Collections.Generic.List<Keyframe> keys = new System.Collections.Generic.List<Keyframe>();
        keys.Add(BoundaryKey(curve, start, 0f, Epsilon));
        foreach (Keyframe key in curve.keys)
        {
            if (key.time <= start + Epsilon || key.time >= end - Epsilon) continue;

            Keyframe shifted = key;
            shifted.time = key.time - start;
            keys.Add(shifted);
        }
        keys.Add(BoundaryKey(curve, end, end - start, Epsilon));
        return new AnimationCurve(keys.ToArray());
    }

    private static Keyframe BoundaryKey(AnimationCurve curve, float sourceTime, float time, float epsilon)
    {
        float slope = (curve.Evaluate(sourceTime + epsilon) - curve.Evaluate(sourceTime - epsilon)) / (2f * epsilon);
        return new Keyframe(time, curve.Evaluate(sourceTime), slope, slope);
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = FindClip(name);
        if (state.motion == null) Debug.LogWarning("[HoverShipPrefabBuilder] 找不到動作 " + ClipPrefix + name);
        return state;
    }

    private static AnimationClip FindClip(string name)
    {
        return PerorozillaSummonBuilder.FindClip(ModelPath, ClipPrefix + name);
    }

    private static void SetClipLength(SerializedObject settings, string field, string clipName)
    {
        AnimationClip clip = FindClip(clipName);
        if (clip != null) settings.FindProperty(field).floatValue = clip.length;
    }

    // ---- 特效 ----

    // 迫擊砲彈：縮小的飛彈模型 (機頭 +Z) 像飛彈一樣沿拋物線飛、拖著煙，落地爆炸就消失
    // (使用者 2026-12-10 第二輪：原本翻滾著飛，看起來像甩出來)
    private static ArcProjectile BuildShell()
    {
        GameObject root = new GameObject("HoverShip_MortarShell");
        try
        {
            GameObject missile = AssetDatabase.LoadAssetAtPath<GameObject>(MissilePrefabPath);
            if (missile != null)
            {
                GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(missile);
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = Vector3.one * 0.6f;
            }
            else
            {
                Debug.LogWarning("[HoverShipPrefabBuilder] 找不到飛彈 Prefab (先建第一階段) " + MissilePrefabPath);
            }
            AddShellSmoke(root.transform);
            ArcProjectile projectile = root.AddComponent<ArcProjectile>();
            SetProperties(projectile, s =>
            {
                s.FindProperty("alignToPath").boolValue = true;
                s.FindProperty("vanishOnLanding").boolValue = true;
                s.FindProperty("spinSpeed").floatValue = 0f;
            });
            return PrefabUtility.SaveAsPrefabAsset(root, ShellPath).GetComponent<ArcProjectile>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 電磁能量球：紅色發光核心 + 拖尾 (和落地的紅色雷光一致)
    private static ArcProjectile BuildEmpOrb()
    {
        Material sparks = RedSparkMaterial();
        GameObject root = new GameObject("HoverShip_EmpOrb");
        try
        {
            ParticleSystem core = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = core.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = 0.15f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(5f, 7f);
            main.startColor = LightningRed;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 8;
            ParticleSystem.EmissionModule emission = core.emission;
            emission.rateOverTime = 40f;
            ParticleSystem.ShapeModule shape = core.shape;
            shape.enabled = false;
            SetMaterial(core, sparks);

            ParticleSystem trail = NewChild(root.transform, "Trail");
            ParticleSystem.MainModule trailMain = trail.main;
            trailMain.loop = true;
            trailMain.startLifetime = 0.4f;
            trailMain.startSpeed = 0f;
            trailMain.startSize = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            trailMain.startColor = new Color(1f, 0.45f, 0.35f, 0.9f);
            trailMain.simulationSpace = ParticleSystemSimulationSpace.World;
            trailMain.maxParticles = 80;
            ParticleSystem.EmissionModule trailEmission = trail.emission;
            trailEmission.rateOverTime = 70f;
            ParticleSystem.ShapeModule trailShape = trail.shape;
            trailShape.shapeType = ParticleSystemShapeType.Sphere;
            trailShape.radius = 1.2f;
            FadeOut(trail);
            SetMaterial(trail, sparks);

            ArcProjectile projectile = root.AddComponent<ArcProjectile>();
            // 能量球不用翻滾
            SetProperties(projectile, s => s.FindProperty("spinSpeed").floatValue = 0f);
            return PrefabUtility.SaveAsPrefabAsset(root, EmpOrbPath).GetComponent<ArcProjectile>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ex01 電網的節點：電磁球落地後浮在地面上的紅色電球，玩家可以打 (15 血，不算擊殺)，頭上有小血條
    private static EnemyHealth BuildNetNode()
    {
        const float orbRadius = 2.5f;
        Material sparks = RedSparkMaterial();
        GameObject root = new GameObject("HoverShip_NetNode");
        try
        {
            ParticleSystem core = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = core.main;
            main.loop = true;
            main.startLifetime = 0.15f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(4.5f, 6f);
            main.startColor = LightningRed;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 8;
            ParticleSystem.EmissionModule emission = core.emission;
            emission.rateOverTime = 40f;
            ParticleSystem.ShapeModule shape = core.shape;
            shape.enabled = false;
            SetMaterial(core, sparks);
            AddLightningBolts(root.transform, orbRadius);
            // 電場用的雷光放在小電球上太大太亂：縮小、少一點，貼在球的周圍
            ParticleSystem bolts = root.transform.Find("Lightning").GetComponent<ParticleSystem>();
            ParticleSystem.MainModule boltMain = bolts.main;
            boltMain.startSize = new ParticleSystem.MinMaxCurve(1.5f, 2.8f);
            ParticleSystem.EmissionModule boltEmission = bolts.emission;
            boltEmission.rateOverTime = 20f;
            bolts.transform.localPosition = new Vector3(0f, -1f, 0f);

            GameObject hitbox = new GameObject("Hitbox");
            hitbox.transform.SetParent(root.transform, false);
            hitbox.layer = LayerMask.NameToLayer("Enemy");
            SphereCollider sphere = hitbox.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = orbRadius + 0.5f;

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            SetProperties(health, s =>
            {
                s.FindProperty("maxHealth").intValue = 15;
                s.FindProperty("countsAsKill").boolValue = false;
            });
            WorldHealthBarBuilder.Create(root.transform, new Vector3(0f, orbRadius + 2f, 0f), 5f, 0.6f);
            root.SetActive(false);
            return PrefabUtility.SaveAsPrefabAsset(root, NetNodePath).GetComponent<EnemyHealth>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 電網本體：紅色鋸齒電線 (一般透明混合，加亮在淺藍地板上會變白)，節點被打掉時炸一下
    private static HoverShipElectricNet BuildNet()
    {
        Material line = AlphaBlendedSparks(NetLineMaterialPath, false);
        GameObject root = new GameObject("HoverShip_ElectricNet");
        try
        {
            HoverShipElectricNet net = root.AddComponent<HoverShipElectricNet>();
            LoopingSound hum = AddLoopingSound(root, NetHumSound, NetHumVolume);
            SetProperties(net, s =>
            {
                s.FindProperty("hum").objectReferenceValue = hum;
                Sound(s, "breakSound", NodeBreakSound, 0.8f, 0f);
                s.FindProperty("lineMaterial").objectReferenceValue = line;
                s.FindProperty("lineColor").colorValue = LightningRed;
                s.FindProperty("lineWidth").floatValue = 1.8f;
                s.FindProperty("breakEffectPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
            });
            return PrefabUtility.SaveAsPrefabAsset(root, NetPath).GetComponent<HoverShipElectricNet>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ex02 外圈的環形警示：淡紅色範圍 + 由內往外擴張的倒數
    private static GroundRingWarning BuildRingWarning()
    {
        // 地板是淺藍色，紅色太淡會混成灰色
        Material outline = CopyMaterial(WarningFillMaterialPath, RingOutlineMaterialPath, new Color(1f, 0.08f, 0.04f, 0.3f), false);
        Material fill = CopyMaterial(WarningFillMaterialPath, RingFillMaterialPath, new Color(1f, 0.08f, 0.04f, 0.6f), false);
        GameObject root = new GameObject("HoverShip_RingWarning");
        try
        {
            root.AddComponent<MeshFilter>();
            MeshRenderer outlineRenderer = root.AddComponent<MeshRenderer>();
            outlineRenderer.sharedMaterial = outline;
            outlineRenderer.shadowCastingMode = ShadowCastingMode.Off;
            outlineRenderer.receiveShadows = false;

            GameObject fillObject = new GameObject("Fill");
            fillObject.transform.SetParent(root.transform, false);
            fillObject.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            MeshFilter fillFilter = fillObject.AddComponent<MeshFilter>();
            MeshRenderer fillRenderer = fillObject.AddComponent<MeshRenderer>();
            fillRenderer.sharedMaterial = fill;
            fillRenderer.shadowCastingMode = ShadowCastingMode.Off;
            fillRenderer.receiveShadows = false;

            GroundRingWarning warning = root.AddComponent<GroundRingWarning>();
            SetProperties(warning, s => s.FindProperty("fill").objectReferenceValue = fillFilter);
            return PrefabUtility.SaveAsPrefabAsset(root, RingWarningPath).GetComponent<GroundRingWarning>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ex01 集氣：砲口聚集的紅光 (大腦放招時播放)
    private static ParticleSystem BuildCharge(Transform muzzle)
    {
        ParticleSystem charge = NewChild(muzzle, "EmpCharge");
        ParticleSystem.MainModule main = charge.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(-14f, -9f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        main.startColor = LightningRed;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        // 只看自己的縮放，不被船的放大影響 (大小以公尺設定)
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 80;
        ParticleSystem.EmissionModule emission = charge.emission;
        emission.rateOverTime = 50f;
        ParticleSystem.ShapeModule shape = charge.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 5f;
        SetMaterial(charge, RedSparkMaterial());
        return charge;
    }

    // 紅色雷光：BA 的雷光網格 (鋸齒狀的扁平條) 當網格粒子，在電場範圍裡一閃一閃
    private static void AddLightningBolts(Transform parent, float radius)
    {
        ParticleSystem bolts = NewChild(parent, "Lightning");
        ParticleSystem.MainModule main = bolts.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startSpeed = 0f;
        main.startSize3D = false;
        main.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startRotation3D = true;
        // 大致直立 (X 傾斜一點)，水平方向隨機
        main.startRotationX = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
        // 雷光網格本身帶偏橘的頂點色 (會和粒子顏色相乘)：粒子用純紅才會是紅色
        main.startColor = new Color(1f, 0f, 0f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 60;
        ParticleSystem.EmissionModule emission = bolts.emission;
        emission.rateOverTime = 45f;
        ParticleSystem.ShapeModule shape = bolts.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius * 0.9f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        // 從地面往上竄
        bolts.transform.localPosition = new Vector3(0f, 1.5f, 0f);

        ParticleSystemRenderer renderer = bolts.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        System.Collections.Generic.List<Mesh> meshes = new System.Collections.Generic.List<Mesh>();
        foreach (string name in new[] { "FX_lightning_01", "FX_lightning_02", "FX_lightning_03" })
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(LightningMeshFolder + name + ".glb");
            if (mesh != null) meshes.Add(mesh);
        }
        if (meshes.Count == 0) Debug.LogWarning("[HoverShipPrefabBuilder] 找不到雷光網格 " + LightningMeshFolder);
        renderer.SetMeshes(meshes.ToArray());
        renderer.alignment = ParticleSystemRenderSpace.Local;
        SetMaterial(bolts, LightningMaterial());
    }

    // 雷光網格沒有對應的貼圖：純色，顏色由粒子決定
    private static Material LightningMaterial()
    {
        return AlphaBlendedSparks(LightningMaterialPath, false);
    }

    // 紅色電花 / 電磁球：火花貼圖保留
    private static Material RedSparkMaterial()
    {
        return AlphaBlendedSparks(RedSparkMaterialPath, true);
    }

    // 火花材質是加亮混合，紅色疊在淺藍地板上會爆成白色；另存一份一般透明混合 (SrcAlpha / OneMinusSrcAlpha) 的複本
    private static Material AlphaBlendedSparks(string path, bool keepTexture)
    {
        Material sparks = SparksMaterial();
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = sparks != null ? new Material(sparks) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        else if (sparks != null)
        {
            material.CopyPropertiesFromMaterial(sparks);
        }

        if (!keepTexture && material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", null);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.DisableKeyword("_ALPHAMODULATE_ON");
        material.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    // 砲彈尾巴的白煙 (世界座標，留在軌跡上)
    private static void AddShellSmoke(Transform parent)
    {
        ParticleSystem smoke = NewChild(parent, "Smoke");
        smoke.transform.localPosition = new Vector3(0f, 0f, -3f);
        ParticleSystem.MainModule main = smoke.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.5f);
        main.startColor = new Color(0.95f, 0.95f, 0.95f, 0.8f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        ParticleSystem.EmissionModule emission = smoke.emission;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 1.2f;
        ParticleSystem.ShapeModule shape = smoke.shape;
        shape.enabled = false;
        ParticleSystem.SizeOverLifetimeModule size = smoke.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        FadeOut(smoke);
        SetMaterial(smoke, SmokeMaterial());
    }

    private static Material SmokeMaterial()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
        Transform child = explosion != null ? FindChild(explosion.transform, "Smoke") : null;
        Renderer renderer = child != null ? child.GetComponent<Renderer>() : null;
        return renderer != null ? renderer.sharedMaterial : SparksMaterial();
    }

    // 船的 glb 裡 Wakamo (CH0175_*) 的網格被合成一個子網格、只有空白材質。
    // 三角形和第一階段的 CH0175.glb 一模一樣 (已驗證)，所以複製一份網格、照第一階段切成多個子網格 (UV 也用第一階段的)，
    // 再換上第一階段處理過的材質 (非金屬 + 烘好的嘴型)
    private static void RestoreWakamoMaterials(GameObject model)
    {
        GameObject characterAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterModelPath);
        if (characterAsset == null)
        {
            Debug.LogWarning("[HoverShipPrefabBuilder] 找不到 Wakamo 模型 " + CharacterModelPath);
            return;
        }

        GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(characterAsset);
        try
        {
            CharacterMouthBaker.ApplyTo(character, "CH0175", CharacterMaterialFolder);
            NonMetalMaterials.ApplyTo(character, CharacterMaterialFolder);
            foreach (SkinnedMeshRenderer target in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!target.name.StartsWith("CH0175_")) continue;

                SkinnedMeshRenderer source = FindRenderer(character, target.name);
                if (source == null || source.sharedMesh.vertexCount != target.sharedMesh.vertexCount)
                {
                    Debug.LogWarning("[HoverShipPrefabBuilder] Wakamo 的 " + target.name + " 對不上第一階段的網格，材質沒換");
                    continue;
                }
                target.sharedMesh = SplitLike(target.sharedMesh, source.sharedMesh, target.name);
                target.sharedMaterials = source.sharedMaterials;
            }
        }
        finally
        {
            Object.DestroyImmediate(character);
        }
    }

    private static Mesh SplitLike(Mesh shipMesh, Mesh characterMesh, string name)
    {
        Mesh split = Object.Instantiate(shipMesh);
        split.name = name + "_Split";
        split.uv = characterMesh.uv;
        split.subMeshCount = characterMesh.subMeshCount;
        for (int i = 0; i < characterMesh.subMeshCount; i++) split.SetTriangles(characterMesh.GetTriangles(i), i);

        string path = MaterialFolder + "/" + split.name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(split, path);
            return split;
        }

        EditorUtility.CopySerialized(split, existing);
        Object.DestroyImmediate(split);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static SkinnedMeshRenderer FindRenderer(GameObject root, string name)
    {
        foreach (SkinnedMeshRenderer renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.name == name) return renderer;
        }
        return null;
    }

    private static Material SparksMaterial()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
        if (explosion == null) return null;

        Transform child = FindChild(explosion.transform, "Sparks");
        Renderer renderer = child != null ? child.GetComponent<Renderer>() : null;
        return renderer != null ? renderer.sharedMaterial : null;
    }

    // 以 AreaStrike 的半透明填充材質為底另存一份換顏色 (雙面，環形網格兩面都看得到)
    // keepTexture = false：環形網格不是方形 Quad，圓形貼圖對不上，改用純色
    private static Material CopyMaterial(string sourcePath, string path, Color color, bool keepTexture = true)
    {
        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        else if (source != null)
        {
            material.CopyPropertiesFromMaterial(source);
        }

        material.SetColor("_BaseColor", color);
        if (!keepTexture && material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", null);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
        material.doubleSidedGI = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static ParticleSystem NewChild(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<ParticleSystem>();
    }

    private static void SetMaterial(ParticleSystem system, Material material)
    {
        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        if (material != null) renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void FadeOut(ParticleSystem system)
    {
        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
    }

    // ---- 小工具 ----

    // 蒙皮網格的 Renderer.bounds 比實際大：用烘出來的頂點算 (space 的座標)
    private static Bounds BakedBounds(GameObject model, Transform space)
    {
        bool found = false;
        Bounds bounds = new Bounds();
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is SkinnedMeshRenderer skinned)) continue;

            Mesh mesh = new Mesh();
            // 烘出來的頂點已經帶著骨骼的縮放 (模型放大 6 倍)，只能再套位置與旋轉，不然會放大兩次
            skinned.BakeMesh(mesh, false);
            Matrix4x4 rendererPose = Matrix4x4.TRS(skinned.transform.position, skinned.transform.rotation, Vector3.one);
            Matrix4x4 toSpace = space.worldToLocalMatrix * rendererPose;
            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 point = toSpace.MultiplyPoint3x4(vertex);
                if (!found)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
            Object.DestroyImmediate(mesh);
        }
        return bounds;
    }

    private static void SetArray(SerializedProperty array, params Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void Sound(SerializedObject settings, string field, string clipPath, float volume, float minInterval)
    {
        HoverWakamoPrefabBuilder.SetSound(settings, field, clipPath, volume, minInterval);
    }

    // 一直響的音效 (警報、電網)：由擁有者 SetPlaying 開關
    private static LoopingSound AddLoopingSound(GameObject root, string clipPath, float volume)
    {
        LoopingSound loop = root.AddComponent<LoopingSound>();
        SetProperties(loop, s =>
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip == null) Debug.LogWarning("[HoverShipPrefabBuilder] 找不到音效 " + clipPath);
            s.FindProperty("clip").objectReferenceValue = clip;
            s.FindProperty("volume").floatValue = volume;
        });
        return loop;
    }

    private static void SetProperties(Object target, System.Action<SerializedObject> edit)
    {
        SerializedObject serialized = new SerializedObject(target);
        edit(serialized);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform FindChild(Transform root, string name)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name) return child;
        }
        return null;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder).Replace('\\', '/'), System.IO.Path.GetFileName(folder));
    }
}
#endif
