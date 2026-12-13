#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Perorozilla 重新設計 (使用者 2026-12-08，Tools/STG/Apply Perorozilla Redesign)：
// 1. 能量道具箱 EnergyBox.prefab (Kotori 的箱子模型，石塊落地機率掉落，藍黃能量各回一格)
// 2. 水球 Boss_WaterBall.prefab (青色半透明水泡) + 落地水波 Boss_WaterRipple.prefab (粉紅水圈 + 水花)
// 3. 小雞的四色屬性盾材質 (沿用角色原本球體盾的 Hologram 材質換色) + 球體盾
// 4. 玩家變成雞的模型 Player_Chicken.prefab；戰鬥場景的玩家掛上 PlayerChickenForm；HUD 加上連打進度條
// 5. Boss：石塊 3 個、召喚 4 隻 (兩藍兩黃 + 四色盾)、雷射只追蹤 (落地光圈紅色)、水球、吸收 / 暈眩、永久強化。
// 直接修補既有的 Prefab (保留其他已調整的數值)；完整重建 (Build Boss Perorozilla) 時也會呼叫同一組設定。
// 戰鬥場景有未存的修改時不動場景
public static class PerorozillaRedesignBuilder
{
    private const string PrefabFolder = "Assets/STG game/resources/prefab";
    private const string Folder = PrefabFolder + "/Perorozilla";
    private const string BossPath = PrefabFolder + "/Boss_Perorozilla.prefab";
    private const string MinionPath = PrefabFolder + "/Peroro_Minion.prefab";
    private const string MinionControllerPath = PrefabFolder + "/Peroro_Minion.controller";
    private const string MinionModelPath = "Assets/STG game/resources/model/Boss_Perorozilla/bundles/Assets/_MX/AddressableAsset/Character/Perorozilla_Peroro_MiddleSize/Perorozilla_Peroro_MiddleSize.glb";
    private const string LaserWarningPath = PrefabFolder + "/Boss_LaserWarning.prefab";
    private const string BurstBulletPrefabPath = PrefabFolder + "/EnemyBullet_SM05.prefab";
    private const string HudPath = PrefabFolder + "/UI/BattleHUD.prefab";
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    internal const string EnergyBoxPath = Folder + "/EnergyBox.prefab";
    private const string TurretPath = "Assets/STG game/resources/prefab/EnemyTurret.prefab";
    // 砲台被打掉時掉能量道具箱的機率 (使用者 2026-12-09)；和醫療箱 (50%) 分開擲，偶爾兩個一起掉
    private const string WaterBallPath = Folder + "/Boss_WaterBall.prefab";
    private const string RipplePath = Folder + "/Boss_WaterRipple.prefab";
    private const string ChickenPath = Folder + "/Player_Chicken.prefab";

    // 道具箱素材 (從 BA 輸出複製進專案，原始檔不動)
    private const string BoxModelPath = "Assets/STG game/resources/model/Items/Kotori_Original_Box/Kotori_Original_Box.glb";
    private const string BoxTexturePath = "Assets/STG game/resources/model/Items/Kotori_Original_Box/Kotori_Original_Box.png";
    // 角色原本的球體盾 (Hologram shader)，複製換色
    private const string SphereShieldMaterialPath = PrefabFolder + "/BulletPolarity/Shield_Blue.mat";
    private const string RingMaterialPath = PrefabFolder + "/BossBeam/BossBeam_Ring.mat";
    private const string DotMaterialPath = PrefabFolder + "/BossBeam/BossBeam_Dot.mat";
    private const string ShieldBreakSoundPath = "Assets/STG game/resources/Audio/SFX_Obstacles_prop_Electronic_Explosion_03.ogg";
    private const string MouthBoneName = "fire_01";

    // ---- 數值 (使用者說「先做一版看節奏」，之後在 Inspector 調) ----
    private const int DebrisPerAttack = 3;
    internal const float ItemBoxChance = 0.2f;
    // 道具箱藍黃能量各回一格半 (使用者 2026-12-09，原本一格)
    private const float BoxEnergyPerColor = 15f;
    private const int SummonCount = 4;
    private static readonly float[] SpitTimes = { 2.4f, 2.8f, 3.2f, 3.6f };
    private static readonly BulletPolarity[] MinionPolarities = { BulletPolarity.Blue, BulletPolarity.Blue, BulletPolarity.Yellow, BulletPolarity.Yellow };
    private static readonly AttackColor[] ShieldColors = { AttackColor.Blue, AttackColor.Yellow, AttackColor.Green, AttackColor.Red };
    // 4 隻要塞進 95×42 m 的落點範圍，間距從 25 降到 20
    private const float MinLandingSeparation = 20f;

    // 道具箱高度與撿取範圍：原本 3 m，使用者 2026-12-09 要放大 1.2 倍
    private const float BoxHeight = 3f * 1.2f;
    private const float BoxPickupRadius = 3f * 1.2f;
    // 波次事件 (使用者 2026-12-08)：時間從召喚開始算，小雞約 4.5 秒落地。
    // 雷射 16 秒觸發 → 光束約在小雞落地後 15~26 秒；吸收 36 秒觸發 → 39 秒吞下 = 小雞在場約 34 秒；吸收完休息 15 秒再召喚
    private const float FirstWaveDelay = 4f;
    private const float WaveLaserTime = 16f;
    private const float WaveAbsorbTime = 36f;
    private const float RestAfterAbsorb = 15f;
    // 不短於水球的動作 (4 秒)：事件前不會再開新的普通攻擊，機制優先
    private const float ReserveLead = 4f;
    // 水球 9 秒一顆 ≈ 每兩次石塊一次水球 (使用者 2026-12-08)
    private const float WaterBallInterval = 9f;
    private const float WaterBallDiameter = 6f;
    // 影片裡的水泡外面繞著一圈水環
    private const float WaterRingRadius = 4.2f;
    private const float WaterRingThickness = 0.45f;
    private const string WaterRingMeshPath = Folder + "/WaterRing_Torus.asset";
    private const float ShieldSphereDiameter = 19f;
    private const float ShieldSphereHeight = 8f;
    private const float ChickenWorldScale = 3.2f;
    // 吸氣的風線從多遠的球面往嘴裡收、速度 (m/s)
    private const float SuctionRadius = 90f;
    private const float SuctionSpeed = 110f;
    // 頭頂 (約 y 215) 在遊戲鏡頭外，星星放在眼睛高度往前一點，玩家才看得到；星星繞一圈的半徑
    private static readonly Vector3 StunStarsLocalPosition = new Vector3(0f, 155f, 45f);
    private const float StunStarsRadius = 35f;

    // 盾的顏色 (Hologram shader 的 _Color_A = 邊緣、_Texture_1_Color = 紋路，HDR)
    private static readonly Color[] ShieldEdgeColors =
    {
        new Color(0.1f, 0.2f, 6f, 0f),
        new Color(6f, 4.2f, 0.1f, 0f),
        new Color(0.2f, 6f, 0.4f, 0f),
        new Color(6f, 0.15f, 0.1f, 0f),
    };
    private static readonly Color[] ShieldPatternColors =
    {
        new Color(0.15f, 0.35f, 16f, 0f),
        new Color(16f, 11f, 0.3f, 0f),
        new Color(0.4f, 16f, 1f, 0f),
        new Color(16f, 0.4f, 0.3f, 0f),
    };
    // 水滴材質 (STG/WaterDrop)：中間微微透光、輪廓較亮較實 (使用者 2026-12-09：護盾的 Hologram 有網格紋路，像沒貼材質)
    private static readonly Color WaterCentre = new Color(0.3f, 0.78f, 1f, 0.5f);
    private static readonly Color WaterRim = new Color(0.8f, 0.97f, 1f, 0.95f);
    private static readonly Color WaterRingCentre = new Color(0.45f, 0.88f, 1f, 0.7f);
    private static readonly Color WaterDrop = new Color(0.55f, 0.95f, 1f, 0.8f);
    // 影片裡水球落地炸成粉紅色的水花與光圈
    private static readonly Color RipplePink = new Color(1.6f, 0.35f, 0.9f, 1f);
    private static readonly Color SplashPink = new Color(1.4f, 0.45f, 1f, 1f);
    private static readonly Color BarBack = new Color(0.0235f, 0.1765f, 0.3176f, 0.9f);
    private static readonly Color BarFill = new Color(1f, 0.82f, 0.2f, 1f);

    [MenuItem("Tools/STG/Apply Perorozilla Redesign")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[PerorozillaRedesignBuilder] 請先離開 Play Mode 再執行。");
            return;
        }

        PerorozillaPrefabBuilder.BuildController();
        PerorozillaBeamBuilder.BuildBeam();
        Patch(MinionPath, ConfigureMinion);
        Patch(BossPath, ConfigureBoss);
        Patch(HudPath, ConfigureHud);
        Patch(TurretPath, ConfigureTurret);
        ConfigureScenePlayer();
        AssetDatabase.SaveAssets();
        Debug.Log("[PerorozillaRedesignBuilder] 已套用 Perorozilla 重新設計");
    }

    private static void Patch(string path, System.Action<GameObject> configure)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            configure(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---- Boss ----

    public static void ConfigureBoss(GameObject root)
    {
        EnsureFolder();
        Animator animator = root.GetComponentInChildren<Animator>(true);
        Transform mouth = PerorozillaPrefabBuilder.FindChild(root.transform, MouthBoneName);
        GetOrAdd<BossPower>(root);

        LandingBurst burst = GetOrAdd<LandingBurst>(root);
        SerializedObject burstSo = new SerializedObject(burst);
        burstSo.FindProperty("bulletPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BurstBulletPrefabPath);
        burstSo.FindProperty("bulletCount").vector2IntValue = new Vector2Int(10, 10);
        burstSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject debris = new SerializedObject(root.GetComponent<BossDebrisAttack>());
        debris.FindProperty("debrisPerAttack").intValue = DebrisPerAttack;
        debris.FindProperty("itemBoxPrefab").objectReferenceValue = BuildEnergyBox();
        debris.FindProperty("itemBoxChance").floatValue = ItemBoxChance;
        debris.FindProperty("landingBurst").objectReferenceValue = burst;
        // 事件與水球佔用攻擊權時不跳過，輪到就丟：普通攻擊不斷 (使用者 2026-12-08)
        debris.FindProperty("waitForTurn").boolValue = true;
        debris.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject summon = new SerializedObject(root.GetComponent<BossSummonAttack>());
        summon.FindProperty("summonCount").intValue = SummonCount;
        summon.FindProperty("minLandingSeparation").floatValue = MinLandingSeparation;
        SetFloats(summon.FindProperty("spitTimes"), SpitTimes);
        SerializedProperty polarities = summon.FindProperty("minionPolarities");
        polarities.arraySize = MinionPolarities.Length;
        for (int i = 0; i < MinionPolarities.Length; i++) polarities.GetArrayElementAtIndex(i).enumValueIndex = (int)MinionPolarities[i];
        SerializedProperty shields = summon.FindProperty("shieldColors");
        shields.arraySize = ShieldColors.Length;
        for (int i = 0; i < ShieldColors.Length; i++) shields.GetArrayElementAtIndex(i).enumValueIndex = (int)ShieldColors[i];
        summon.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject laser = new SerializedObject(root.GetComponent<BossLaserAttack>());
        laser.FindProperty("trackingChance").floatValue = 1f;
        laser.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject water = new SerializedObject(GetOrAdd<BossWaterBallAttack>(root));
        water.FindProperty("animator").objectReferenceValue = animator;
        water.FindProperty("mouth").objectReferenceValue = mouth;
        water.FindProperty("waterBallPrefab").objectReferenceValue = BuildWaterBall();
        water.FindProperty("ripplePrefab").objectReferenceValue = BuildRipple();
        water.FindProperty("warningPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GroundWarningCircle>(LaserWarningPath);
        water.FindProperty("attackInterval").floatValue = WaterBallInterval;
        water.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject absorb = new SerializedObject(GetOrAdd<BossAbsorbAttack>(root));
        absorb.FindProperty("animator").objectReferenceValue = animator;
        absorb.FindProperty("mouth").objectReferenceValue = mouth;
        Vector3 mouthLocal = root.transform.InverseTransformPoint(mouth.position);
        absorb.FindProperty("suctionEffect").objectReferenceValue = CreateSuction(root.transform, mouthLocal);
        absorb.FindProperty("stunEffect").objectReferenceValue = CreateStunStars(root.transform);
        absorb.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject cycle = new SerializedObject(GetOrAdd<BossWaveCycle>(root));
        cycle.FindProperty("summonStep").objectReferenceValue = root.GetComponent<BossSummonAttack>();
        cycle.FindProperty("laserStep").objectReferenceValue = root.GetComponent<BossLaserAttack>();
        cycle.FindProperty("absorbStep").objectReferenceValue = root.GetComponent<BossAbsorbAttack>();
        cycle.FindProperty("firstWaveDelay").floatValue = FirstWaveDelay;
        cycle.FindProperty("laserTime").floatValue = WaveLaserTime;
        cycle.FindProperty("absorbTime").floatValue = WaveAbsorbTime;
        cycle.FindProperty("restAfterAbsorb").floatValue = RestAfterAbsorb;
        cycle.FindProperty("reserveLead").floatValue = ReserveLead;
        cycle.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---- 吸收的氣流、暈眩的星星 (掛在 Boss 根物件底下，Boss 不會移動) ----

    // 吸氣：嘴巴周圍一大圈的白色風線往嘴裡收 (球面上生成、速度朝中心)
    private static GameObject CreateSuction(Transform root, Vector3 mouthLocal)
    {
        Transform old = root.Find("SuctionWind");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject effect = new GameObject("SuctionWind");
        effect.transform.SetParent(root, false);
        effect.transform.localPosition = mouthLocal;
        ParticleSystem system = effect.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = true;
        main.loop = true;
        main.startLifetime = SuctionRadius / SuctionSpeed;
        main.startSpeed = -SuctionSpeed;
        main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        main.startColor = new Color(0.85f, 0.95f, 1f, 0.9f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 300;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 120f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = SuctionRadius;
        shape.radiusThickness = 0f;

        // 越靠近嘴巴越淡 (尾段淡出)，風線往嘴裡收
        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.12f;
        renderer.lengthScale = 2f;
        renderer.sharedMaterial = TintedCopy(DotMaterialPath, "Suction_Wind", Color.white);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        effect.SetActive(false);
        return effect;
    }

    // 暈眩：頭頂上方一圈繞著轉的黃色星星 (粒子在圓周上生成、繞 Y 軸公轉)
    private static GameObject CreateStunStars(Transform root)
    {
        Transform old = root.Find("StunStars");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject effect = new GameObject("StunStars");
        effect.transform.SetParent(root, false);
        effect.transform.localPosition = StunStarsLocalPosition;
        ParticleSystem system = effect.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = true;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = 1.6f;
        main.startSpeed = 0f;
        main.startSize = 14f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 20;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 5f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = StunStarsRadius;
        shape.radiusThickness = 0f;
        shape.rotation = new Vector3(90f, 0f, 0f);

        ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.orbitalY = 2.5f;

        ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
        spin.enabled = true;
        spin.z = 3f;

        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));

        ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = StarMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        effect.SetActive(false);
        return effect;
    }

    // 一般混合 (不是相加)：Boss 身體是白色，相加的黃色疊在白色上會看不見
    private static Material StarMaterial()
    {
        string path = Folder + "/StunStar.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetTexture("_BaseMap", StarTexture());
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    // 黃色五角星 + 深橘色描邊 (4×4 取樣反鋸齒)
    private static Texture2D StarTexture()
    {
        string path = Folder + "/StunStar.png";
        const int Size = 128;
        const int Samples = 4;
        Color32[] pixels = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int inner = 0;
                int outer = 0;
                for (int sy = 0; sy < Samples; sy++)
                {
                    for (int sx = 0; sx < Samples; sx++)
                    {
                        Vector2 p = new Vector2((x + (sx + 0.5f) / Samples) / Size * 2f - 1f, (y + (sy + 0.5f) / Samples) / Size * 2f - 1f);
                        if (InStar(p, 0.78f)) inner++;
                        if (InStar(p, 0.95f)) outer++;
                    }
                }

                float coverInner = inner / (float)(Samples * Samples);
                float coverOuter = outer / (float)(Samples * Samples);
                Color color = Color.Lerp(new Color(0.75f, 0.3f, 0f), new Color(1f, 0.9f, 0.2f), coverOuter > 0f ? coverInner / coverOuter : 0f);
                color.a = coverOuter;
                pixels[y * Size + x] = color;
            }
        }

        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // 五角星 (外角半徑 radius、內凹半徑 0.42 倍) 的 10 個頂點組成的多邊形，奇偶規則判斷點在不在裡面
    private static bool InStar(Vector2 p, float radius)
    {
        const int Points = 10;
        bool inside = false;
        Vector2 previous = StarVertex(Points - 1, radius);
        for (int i = 0; i < Points; i++)
        {
            Vector2 current = StarVertex(i, radius);
            if ((current.y > p.y) != (previous.y > p.y)
                && p.x < (previous.x - current.x) * (p.y - current.y) / (previous.y - current.y) + current.x)
            {
                inside = !inside;
            }
            previous = current;
        }

        return inside;
    }

    // 偶數 = 尖角、奇數 = 內凹；第 0 個尖角朝上
    private static Vector2 StarVertex(int index, float radius)
    {
        float angle = index * Mathf.PI / 5f;
        float r = index % 2 == 0 ? radius : radius * 0.42f;
        return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * r;
    }

    // ---- 小雞的屬性盾 ----

    public static void ConfigureMinion(GameObject root)
    {
        EnsureFolder();
        Transform sphere = root.transform.Find("ShieldSphere");
        if (sphere == null)
        {
            GameObject created = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            created.name = "ShieldSphere";
            Object.DestroyImmediate(created.GetComponent<Collider>());
            sphere = created.transform;
            sphere.SetParent(root.transform, false);
        }

        sphere.localPosition = Vector3.up * ShieldSphereHeight;
        sphere.localScale = Vector3.one * ShieldSphereDiameter;
        Renderer renderer = sphere.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        SerializedObject shield = new SerializedObject(GetOrAdd<ColorShield>(root));
        shield.FindProperty("sphere").objectReferenceValue = renderer;
        SerializedProperty materials = shield.FindProperty("colorMaterials");
        materials.arraySize = ShieldEdgeColors.Length;
        for (int i = 0; i < ShieldEdgeColors.Length; i++)
        {
            string name = "ChickenShield_" + (AttackColor)i;
            materials.GetArrayElementAtIndex(i).objectReferenceValue = HologramMaterial(name, ShieldEdgeColors[i], ShieldPatternColors[i]);
        }
        shield.FindProperty("breakSound.clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ShieldBreakSoundPath);
        shield.FindProperty("breakSound.volume").floatValue = 0.6f;
        // 盾等落地的出場動畫播完才長出來 (使用者 2026-12-08)
        PeroroMinion minion = root.GetComponent<PeroroMinion>();
        if (minion != null) shield.FindProperty("appearDelay").floatValue = new SerializedObject(minion).FindProperty("appearDuration").floatValue;
        shield.ApplyModifiedPropertiesWithoutUndo();
        renderer.sharedMaterial = (Material)materials.GetArrayElementAtIndex(0).objectReferenceValue;
    }

    // ---- 砲台 ----

    // 砲台被打掉也有機率在玩家附近掉能量道具箱 (醫療箱的掉落另外一個，不動它)
    public static void ConfigureTurret(GameObject root)
    {
        GameObject box = AssetDatabase.LoadAssetAtPath<GameObject>(EnergyBoxPath);
        if (box == null)
        {
            Debug.LogError("[PerorozillaRedesignBuilder] 找不到 " + EnergyBoxPath);
            return;
        }

        HealPackBuilder.SetTurretDrop(root, box, HealPackBuilder.TurretEnergyBoxChance);
    }

    // ---- 道具箱 ----

    private static GameObject BuildEnergyBox()
    {
        GameObject root = new GameObject("EnergyBox");
        try
        {
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = BoxPickupRadius;
            trigger.center = Vector3.up * (BoxHeight * 0.5f);

            Transform model = CreateBoxModel(root.transform);
            EnergyBox box = root.AddComponent<EnergyBox>();
            SerializedObject serialized = new SerializedObject(box);
            serialized.FindProperty("model").objectReferenceValue = model;
            serialized.FindProperty("energyPerColor").floatValue = BoxEnergyPerColor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            HealPackBuilder.AddSpawnBeam(root);
            return PrefabUtility.SaveAsPrefabAsset(root, EnergyBoxPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 模型包一層空物件：EnergyBox 浮動、自轉的是這層，模型本身的置中偏移不受影響
    private static Transform CreateBoxModel(Transform parent)
    {
        Transform pivot = new GameObject("Model").transform;
        pivot.SetParent(parent, false);

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BoxModelPath));
        model.transform.SetParent(pivot, false);
        // glb 是躺著的 (模型的 +Z 才是箱子上方)：繞 X 轉 -90 度立起來 = 蓋子直立在後、彈藥在前 (使用者 2026-12-09 附圖確認)
        model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        Material material = LoadOrCreate(Folder + "/EnergyBox_Body.mat", Shader.Find("Universal Render Pipeline/Simple Lit"));
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BoxTexturePath));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(material);
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;

        Bounds bounds = WorldBounds(model);
        model.transform.localScale = Vector3.one * (BoxHeight / Mathf.Max(0.001f, bounds.size.y));
        bounds = WorldBounds(model);
        model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y + 0.2f, -bounds.center.z);
        return pivot;
    }

    // ---- 水球與水波 ----

    private static GameObject BuildWaterBall()
    {
        GameObject root = new GameObject("Boss_WaterBall");
        try
        {
            ArcProjectile projectile = root.AddComponent<ArcProjectile>();
            SerializedObject serialized = new SerializedObject(projectile);
            serialized.FindProperty("spinSpeed").floatValue = 90f;
            serialized.FindProperty("fadeDuration").floatValue = 0.15f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.name = "Bubble";
            Object.DestroyImmediate(bubble.GetComponent<Collider>());
            bubble.transform.SetParent(root.transform, false);
            bubble.transform.localScale = Vector3.one * WaterBallDiameter;
            Renderer renderer = bubble.GetComponent<Renderer>();
            renderer.sharedMaterial = WaterDropMaterial("WaterBall_Body", WaterCentre);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 水環斜斜地套在水泡外面，跟著 ArcProjectile 的自轉一起轉
            GameObject ring = new GameObject("WaterRing");
            ring.transform.SetParent(root.transform, false);
            ring.transform.localRotation = Quaternion.Euler(65f, 0f, 20f);
            ring.AddComponent<MeshFilter>().sharedMesh = WaterRingMesh();
            MeshRenderer ringRenderer = ring.AddComponent<MeshRenderer>();
            ringRenderer.sharedMaterial = WaterDropMaterial("WaterRing_Body", WaterRingCentre);
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ringRenderer.receiveShadows = false;

            CreateDropletTrail(root.transform);
            return PrefabUtility.SaveAsPrefabAsset(root, WaterBallPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Material WaterDropMaterial(string name, Color centre)
    {
        Shader shader = Shader.Find("STG/WaterDrop");
        Material material = LoadOrCreate(Folder + "/" + name + ".mat", shader);
        material.shader = shader;
        material.SetColor("_Color", centre);
        material.SetColor("_RimColor", WaterRim);
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    // 圓環網格 (躺在 XZ 平面)：主半徑 WaterRingRadius、管半徑 WaterRingThickness
    private static Mesh WaterRingMesh()
    {
        const int around = 48;
        const int tube = 10;
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(WaterRingMeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "WaterRing_Torus" };

        var vertices = new Vector3[(around + 1) * (tube + 1)];
        var normals = new Vector3[vertices.Length];
        var uvs = new Vector2[vertices.Length];
        for (int i = 0; i <= around; i++)
        {
            float u = (float)i / around;
            float a = u * Mathf.PI * 2f;
            Vector3 radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            for (int j = 0; j <= tube; j++)
            {
                float v = (float)j / tube;
                float b = v * Mathf.PI * 2f;
                Vector3 normal = radial * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                int index = i * (tube + 1) + j;
                vertices[index] = radial * WaterRingRadius + normal * WaterRingThickness;
                normals[index] = normal;
                uvs[index] = new Vector2(u * 4f, v);
            }
        }

        var triangles = new int[around * tube * 6];
        int t = 0;
        for (int i = 0; i < around; i++)
        {
            for (int j = 0; j < tube; j++)
            {
                int a0 = i * (tube + 1) + j;
                int a1 = a0 + tube + 1;
                triangles[t++] = a0; triangles[t++] = a0 + 1; triangles[t++] = a1;
                triangles[t++] = a1; triangles[t++] = a0 + 1; triangles[t++] = a1 + 1;
            }
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, WaterRingMeshPath);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // 水泡飛行時沿路甩出的小水珠 (世界座標，留在原地慢慢掉落淡出)
    private static void CreateDropletTrail(Transform parent)
    {
        GameObject trail = new GameObject("DropletTrail");
        trail.transform.SetParent(parent, false);
        ParticleSystem system = trail.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = true;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1f);
        main.startColor = WaterDrop;
        main.gravityModifier = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 50f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = WaterBallDiameter * 0.5f;

        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystemRenderer renderer = trail.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = TintedCopy(DotMaterialPath, "WaterBall_Drop", Color.white);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static GameObject BuildRipple()
    {
        GameObject root = new GameObject("Boss_WaterRipple");
        try
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ring.name = "Ring";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = Vector3.up * 0.3f;
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Renderer ringRenderer = ring.GetComponent<Renderer>();
            ringRenderer.sharedMaterial = TintedCopy(RingMaterialPath, "WaterRipple_Ring", RipplePink);
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ringRenderer.receiveShadows = false;

            CreateSplash(root.transform);

            WaterRipple ripple = root.AddComponent<WaterRipple>();
            SerializedObject serialized = new SerializedObject(ripple);
            serialized.FindProperty("ring").objectReferenceValue = ring.transform;
            SerializedProperty renderers = serialized.FindProperty("renderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = ringRenderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, RipplePath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 落地瞬間往上噴的粉紅水花 (物件池取出啟用時自動播放)
    private static void CreateSplash(Transform parent)
    {
        GameObject splashObject = new GameObject("Splash");
        splashObject.transform.SetParent(parent, false);
        ParticleSystem system = splashObject.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = true;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(12f, 24f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        main.startColor = SplashPink;
        main.gravityModifier = 3f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 2.5f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystemRenderer renderer = splashObject.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = TintedCopy(DotMaterialPath, "WaterRipple_Drop", Color.white);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ---- 玩家變成雞 ----

    private static GameObject BuildChicken()
    {
        GameObject root = new GameObject("Player_Chicken");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MinionModelPath));
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            PerorozillaSummonBuilder.ApplyMatteMaterials(model, "Peroro_Minion");
            Animator animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MinionControllerPath);
            animator.applyRootMotion = false;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return PrefabUtility.SaveAsPrefabAsset(root, ChickenPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void ConfigureScenePlayer()
    {
        GameObject chickenPrefab = BuildChicken();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[PerorozillaRedesignBuilder] 戰鬥場景有未儲存的修改，沒有把變雞元件加到玩家身上");
            return;
        }

        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        PlayerLaser player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (player == null) player = root.GetComponentInChildren<PlayerLaser>(true);
        }

        if (player == null) Debug.LogWarning("[PerorozillaRedesignBuilder] 戰鬥場景找不到玩家 (PlayerLaser)");
        else
        {
            SerializedObject chicken = new SerializedObject(GetOrAdd<PlayerChickenForm>(player.gameObject));
            chicken.FindProperty("chickenPrefab").objectReferenceValue = chickenPrefab;
            chicken.FindProperty("chickenWorldScale").floatValue = ChickenWorldScale;
            chicken.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }

        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    // ---- HUD 連打進度條：畫面中下方，深藍底 + 黃色進度 + 提示字 ----

    public static void ConfigureHud(GameObject root)
    {
        Transform old = root.transform.Find("ChickenEscapeBar");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        RectTransform bar = NewRect("ChickenEscapeBar", root.transform);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0.3f);
        bar.pivot = new Vector2(0.5f, 0.5f);
        bar.sizeDelta = new Vector2(520f, 30f);
        bar.anchoredPosition = Vector2.zero;
        Sprite solid = BattleHudBuilder.SolidWhiteSprite();
        Image back = bar.gameObject.AddComponent<Image>();
        back.sprite = solid;
        back.color = BarBack;
        back.raycastTarget = false;
        bar.gameObject.AddComponent<Outline>().effectColor = Color.black;

        RectTransform fillRect = NewRect("Fill", bar);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);
        Image fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = solid;
        fill.color = BarFill;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        fill.raycastTarget = false;

        RectTransform labelRect = NewRect("Label", bar);
        labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 1f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.anchoredPosition = new Vector2(0f, 6f);
        labelRect.sizeDelta = new Vector2(520f, 40f);
        Text label = labelRect.gameObject.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = "快速交替按 A / D 解除變身！";
        label.fontSize = 30;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        labelRect.gameObject.AddComponent<Outline>().effectColor = Color.black;

        ChickenEscapeBarUI ui = GetOrAdd<ChickenEscapeBarUI>(root);
        SerializedObject serialized = new SerializedObject(ui);
        serialized.FindProperty("root").objectReferenceValue = bar.gameObject;
        serialized.FindProperty("fill").objectReferenceValue = fill;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---- 共用 ----

    private static Material HologramMaterial(string name, Color edge, Color pattern)
    {
        string path = Folder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>(SphereShieldMaterialPath));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_Color_A", edge);
        material.SetColor("_Texture_1_Color", pattern);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material TintedCopy(string sourcePath, string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>(sourcePath));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material LoadOrCreate(string path, Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void SetFloats(SerializedProperty array, float[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).floatValue = values[i];
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    // 骨架網格 (箱子的 glb) 的 Renderer.bounds 比模型本身大，算出來的縮放會偏小、還會浮在半空 (使用者 2026-12-10：箱子比醫療包小)：
    // 骨架網格用烘焙後的實際頂點算
    private static Bounds WorldBounds(GameObject go)
    {
        Vector3 min = Vector3.one * float.MaxValue;
        Vector3 max = Vector3.one * float.MinValue;
        foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is SkinnedMeshRenderer skinned)
            {
                Mesh mesh = new Mesh();
                skinned.BakeMesh(mesh, true);
                Encapsulate(mesh, skinned.transform, ref min, ref max);
                Object.DestroyImmediate(mesh);
            }
            else
            {
                min = Vector3.Min(min, renderer.bounds.min);
                max = Vector3.Max(max, renderer.bounds.max);
            }
        }

        Bounds bounds = new Bounds();
        bounds.SetMinMax(min, max);
        return bounds;
    }

    private static void Encapsulate(Mesh mesh, Transform owner, ref Vector3 min, ref Vector3 max)
    {
        Matrix4x4 toWorld = owner.localToWorldMatrix;
        foreach (Vector3 vertex in mesh.vertices)
        {
            Vector3 world = toWorld.MultiplyPoint3x4(vertex);
            min = Vector3.Min(min, world);
            max = Vector3.Max(max, world);
        }
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(PrefabFolder, "Perorozilla");
    }
}
#endif
