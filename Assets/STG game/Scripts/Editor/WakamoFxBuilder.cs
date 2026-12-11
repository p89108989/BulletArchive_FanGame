#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Wakamo 的 Q 特效 (第一版，使用者先看效果再調)：
// 印記 = 纏繞在敵人身上的紅色煙霧 (循環粒子，繞著中心轉、慢慢往上飄)；引爆 = 敵人爆炸 (EnemyExplosion) 染成紅色的複本。
// 材質沿用 EnemyExplosion 的煙霧 / 火花材質，不另做貼圖。可重複執行，會覆寫同一個 Prefab
public static class WakamoFxBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/Characters";
    private const string ExplosionPath = "Assets/STG game/resources/prefab/EnemyExplosion.prefab";
    public const string SmokePath = Folder + "/Wakamo_MarkSmoke.prefab";
    public const string DetonationPath = Folder + "/Wakamo_Detonation.prefab";
    public const string EmpoweredTrailPath = Folder + "/Wakamo_EmpoweredTrail.prefab";
    public const string AuraBurstPath = Folder + "/Wakamo_AuraBurst.prefab";
    public const string RuneSmokePath = Folder + "/Wakamo_RuneSmoke.prefab";
    public const string StatusArrowsPath = Folder + "/StatusArrows.prefab";
    public const string DebuffOrbPath = Folder + "/Wakamo_DebuffOrb.prefab";
    // 原本氣墊船電場 (HoverShip_ElectricField) 的視覺搬過來的 (2026-12-11)，沒有建置程式，直接用這個 Prefab
    public const string FootLightningPath = Folder + "/Wakamo_FootLightning.prefab";
    private const string FlameMaterialPath = Folder + "/Wakamo_AuraFlame.mat";
    private const string FlameTexturePath = Folder + "/Textures/Wakamo_FlameTongue.png";
    private const string ChevronMaterialPath = Folder + "/StatusChevron.mat";
    private const string ChevronTexturePath = "Assets/STG game/resources/UI/StatusIcons/StatusChevron.png";
    private static readonly Color BuffGold = new Color(1f, 0.8f, 0.25f, 1f);
    private static readonly Color DebuffRed = new Color(1f, 0.2f, 0.2f, 1f);
    private static readonly Color AuraFlash = new Color(1f, 0.35f, 0.4f, 1f);
    private static readonly Color RuneSmokeRed = new Color(0.8f, 0.08f, 0.1f, 0.7f);
    private static readonly Color TrailCore = new Color(1f, 0.12f, 0.08f, 0.85f);
    private static readonly Color TrailSwirl = new Color(1f, 0.2f, 0.15f, 0.9f);

    private static readonly Color SmokeColor = new Color(0.85f, 0.06f, 0.08f, 0.55f);
    private static readonly Color BlastCore = new Color(1f, 0.2f, 0.15f, 1f);
    private static readonly Color BlastEdge = new Color(0.6f, 0.02f, 0.05f, 1f);
    // 使用者 2026-12-07：縮小一半後又要再縮一半
    private const float ExplosionShrink = 0.25f;

    public static GameObject BuildMarkSmoke()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPath);
        Transform smokeSource = explosion != null ? explosion.transform.Find("Smoke") : null;
        Material material = smokeSource != null ? smokeSource.GetComponent<ParticleSystemRenderer>().sharedMaterial : null;

        GameObject root = new GameObject("Wakamo_MarkSmoke");
        ParticleSystem ps = root.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = SmokeColor;
        // 跟著敵人一起移動 (local)：煙要一直纏在身上，不留在原地
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 60;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 18f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.2f;
        shape.rotation = new Vector3(90f, 0f, 0f);

        // 繞著中心轉 + 慢慢往上飄 = 纏繞
        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.orbitalY = new ParticleSystem.MinMaxCurve(2.5f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.6f);
        velocity.x = new ParticleSystem.MinMaxCurve(0f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f);

        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.3f));

        ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
        if (material != null) renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        return Save(root, SmokePath);
    }

    public static GameObject BuildDetonation()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPath);
        if (explosion == null)
        {
            Debug.LogError("[WakamoFxBuilder] 找不到 " + ExplosionPath);
            return null;
        }

        GameObject root = (GameObject)Object.Instantiate(explosion);
        root.name = "Wakamo_Detonation";
        foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(BlastCore, BlastEdge);
            // 整體炸開的煙霧一起縮：粒子大小、噴出的範圍、飛散速度、上飄 (重力)
            main.startSizeMultiplier *= ExplosionShrink;
            main.startSpeedMultiplier *= ExplosionShrink;
            main.gravityModifierMultiplier *= ExplosionShrink;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.radius *= ExplosionShrink;
        }

        return Save(root, DetonationPath);
    }

    // 強化子彈 (第 4 發) 的紅光：中心一道紅色光跡 + 外圈一層帶擾動的紅色粒子纏在子彈周圍。
    // World 空間、依飛行距離噴發，所以會沿著彈道留下一段尾跡；子彈消失時 PlayerShotVolley 停止噴發，讓它自然淡掉
    public static GameObject BuildEmpoweredTrail()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPath);
        Transform sparks = explosion != null ? explosion.transform.Find("Sparks") : null;
        Material material = sparks != null ? sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial : null;

        GameObject root = new GameObject("Wakamo_EmpoweredTrail");
        ParticleSystem core = root.AddComponent<ParticleSystem>();
        SetupTrailSystem(core, material, TrailCore, new ParticleSystem.MinMaxCurve(0.3f), new ParticleSystem.MinMaxCurve(1.2f, 1.6f), 1.5f, 150);
        ParticleSystem.ShapeModule coreShape = core.shape;
        coreShape.enabled = false;

        GameObject swirlObject = new GameObject("Swirl");
        swirlObject.transform.SetParent(root.transform, false);
        ParticleSystem swirl = swirlObject.AddComponent<ParticleSystem>();
        SetupTrailSystem(swirl, material, TrailSwirl, new ParticleSystem.MinMaxCurve(0.35f, 0.5f), new ParticleSystem.MinMaxCurve(0.3f, 0.6f), 3f, 300);
        // 子彈周圍一圈 (圈面垂直於飛行方向)，粒子往外飄一點 + 擾動 = 纏繞的感覺
        ParticleSystem.ShapeModule ring = swirl.shape;
        ring.enabled = true;
        ring.shapeType = ParticleSystemShapeType.Circle;
        ring.radius = 0.7f;
        ring.radiusThickness = 0f;
        ParticleSystem.MainModule swirlMain = swirl.main;
        swirlMain.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
        ParticleSystem.NoiseModule noise = swirl.noise;
        noise.enabled = true;
        noise.strength = 1.5f;
        noise.frequency = 2f;
        noise.scrollSpeed = 1f;

        return Save(root, EmpoweredTrailPath);
    }

    // HoverCraft 溢傷機制開場的爆氣 (參考使用者影片 2026-12-10 16-26-33 約 7 秒)：
    // 使用者 2026-12-10 第三輪：不是緞帶，是火焰的焰尾 (截圖 1：一條條紅色實心火舌在身邊竄動、尖端勾起來甩開)。
    // 用畫好的火舌貼圖 (紅色外焰 + 淺色內焰，尖端往一邊勾)，粒子由下往上竄、左右擾動、邊竄邊變細淡掉：
    // 炸開時一圈大火舌往外往上噴 + 中心一閃；之後火舌一直從腳邊往上竄 (機制結束時收掉)，再飄一些火星。
    // 尺寸以 Boss 版 Wakamo (12 倍) 為準；全部 Local + Hierarchy 縮放，掛在玩家身上時整組一起縮
    public static GameObject BuildAuraBurst()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPath);
        Material sparks = ChildMaterial(explosion, "Sparks");
        Material flame = BuildFlameMaterial(ChildMaterial(explosion, "Smoke"));

        GameObject root = new GameObject("Wakamo_AuraBurst");
        // 爆開：一圈大火舌往外往上噴
        ParticleSystem burst = root.AddComponent<ParticleSystem>();
        SetupFlameTongues(burst, flame, false, new ParticleSystem.MinMaxCurve(0.45f, 0.7f), new Vector2(4f, 6f), new Vector2(9f, 13f), 28);
        AddBurst(burst, 22);
        // 火舌 Billboard 以中心定位：放在半個火舌高的地方，下半截才不會被地板 (y ≈ 0.3) 蓋住
        SetRing(burst, 2.5f, 5f);
        ParticleSystem.VelocityOverLifetimeModule blast = burst.velocityOverLifetime;
        blast.enabled = true;
        blast.space = ParticleSystemSimulationSpace.Local;
        // 三軸要同一種模式 (都是兩值隨機)，混用時 Unity 整個速度不作用
        blast.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        blast.y = new ParticleSystem.MinMaxCurve(14f, 22f);
        blast.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        blast.radial = new ParticleSystem.MinMaxCurve(10f, 16f);

        // 中心一閃
        ParticleSystem flash = NewChild(root, "Flash");
        SetupAuraSystem(flash, sparks, AuraFlash, false, new ParticleSystem.MinMaxCurve(0.2f), new ParticleSystem.MinMaxCurve(14f), new ParticleSystem.MinMaxCurve(0f), 1);
        AddBurst(flash, 1);
        ParticleSystem.ShapeModule flashShape = flash.shape;
        flashShape.enabled = false;
        flash.transform.localPosition = new Vector3(0f, 8f, 0f);

        // 之後一直從腳邊竄上來的火舌 (焰尾)
        ParticleSystem tongues = NewChild(root, "Tongues");
        SetupFlameTongues(tongues, flame, true, new ParticleSystem.MinMaxCurve(0.5f, 0.85f), new Vector2(3f, 4.5f), new Vector2(7f, 10f), 40);
        ParticleSystem.EmissionModule rate = tongues.emission;
        rate.rateOverTime = 26f;
        SetRing(tongues, 2.8f, 4f);
        ParticleSystem.VelocityOverLifetimeModule rise = tongues.velocityOverLifetime;
        rise.enabled = true;
        rise.space = ParticleSystemSimulationSpace.Local;
        rise.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        rise.y = new ParticleSystem.MinMaxCurve(9f, 15f);
        rise.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        rise.orbitalY = new ParticleSystem.MinMaxCurve(1.5f);

        // 火星：小亮點往上飄
        ParticleSystem embers = NewChild(root, "Embers");
        SetupAuraSystem(embers, sparks, AuraFlash, true, new ParticleSystem.MinMaxCurve(0.6f, 1f), new ParticleSystem.MinMaxCurve(0.3f, 0.6f),
            new ParticleSystem.MinMaxCurve(0f), 30);
        ParticleSystem.EmissionModule emberRate = embers.emission;
        emberRate.rateOverTime = 12f;
        SetRing(embers, 3f, 1f);
        ParticleSystem.VelocityOverLifetimeModule float_ = embers.velocityOverLifetime;
        float_.enabled = true;
        float_.space = ParticleSystemSimulationSpace.Local;
        float_.x = new ParticleSystem.MinMaxCurve(-2f, 2f);
        float_.y = new ParticleSystem.MinMaxCurve(10f, 16f);
        float_.z = new ParticleSystem.MinMaxCurve(-2f, 2f);

        return Save(root, AuraBurstPath);
    }

    // 火舌材質：沿用煙霧的半透明粒子材質 (alpha blend)，貼圖換成火舌 (顏色畫在貼圖裡，粒子顏色只管淡出)
    private static Material BuildFlameMaterial(Material source)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(FlameMaterialPath);
        if (material == null)
        {
            material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, FlameMaterialPath);
        }
        else if (source != null)
        {
            material.shader = source.shader;
            material.CopyPropertiesFromMaterial(source);
        }

        material.SetTexture("_BaseMap", LoadClampedTexture(FlameTexturePath));
        material.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(material);
        return material;
    }

    // 一條條直立的火舌 (Billboard，貼圖尖端朝上)：寬 widthRange、高 heightRange；竄的時候左右擾動、慢慢變細、最後淡掉
    private static void SetupFlameTongues(ParticleSystem ps, Material material, bool loop, ParticleSystem.MinMaxCurve lifetime,
        Vector2 widthRange, Vector2 heightRange, int maxParticles)
    {
        SetupAuraSystem(ps, material, Color.white, loop, lifetime, new ParticleSystem.MinMaxCurve(1f), new ParticleSystem.MinMaxCurve(0f), maxParticles);
        ParticleSystem.MainModule main = ps.main;
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(widthRange.x, widthRange.y);
        main.startSizeY = new ParticleSystem.MinMaxCurve(heightRange.x, heightRange.y);
        main.startSizeZ = new ParticleSystem.MinMaxCurve(1f);
        // 微微歪一點就好，轉太多火舌會倒過來
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        Gradient solid = new Gradient();
        solid.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.75f, 0.6f, 0.6f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
        fade.color = solid;

        // 竄起來的時候變細 (X 縮) 而高度變化不大 → 像火舌甩出去的尾巴
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.separateAxes = true;
        size.x = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.35f));
        size.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.8f, 1f, 1.15f));
        size.z = new ParticleSystem.MinMaxCurve(1f);

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.separateAxes = true;
        noise.strengthX = 3f;
        noise.strengthY = 1f;
        noise.strengthZ = 3f;
        noise.frequency = 0.6f;
        noise.scrollSpeed = 2f;
        noise.damping = true;

        ParticleSystem.RotationOverLifetimeModule sway = ps.rotationOverLifetime;
        sway.enabled = true;
        sway.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
    }

    // 狀態箭頭 (使用者 2026-12-10 第三輪，參考撿 buff 的影片：金色 ^^ 箭頭在角色周圍往上飄)：
    // Rising = 金色箭頭從腳邊往上飄 (buff)；Falling = 紅色箭頭倒過來從頭上往下掉 (debuff)。兩組都循環，由 StatusArrows 開關。
    // 尺寸以實際公尺為準 (角色約 1.6 m 高)，生成時換算掉角色本身的縮放
    public static GameObject BuildStatusArrows()
    {
        Material chevron = BuildChevronMaterial();
        GameObject root = new GameObject("StatusArrows");
        GameObject rising = NewChild(root, "Rising").gameObject;
        SetupArrows(rising.GetComponent<ParticleSystem>(), chevron, BuffGold, 0f, 1f, 0f);
        GameObject falling = NewChild(root, "Falling").gameObject;
        SetupArrows(falling.GetComponent<ParticleSystem>(), chevron, DebuffRed, Mathf.PI, -1f, 1.8f);
        rising.SetActive(false);
        falling.SetActive(false);

        StatusArrows arrows = root.AddComponent<StatusArrows>();
        SerializedObject settings = new SerializedObject(arrows);
        settings.FindProperty("rising").objectReferenceValue = rising;
        settings.FindProperty("falling").objectReferenceValue = falling;
        settings.ApplyModifiedPropertiesWithoutUndo();
        return Save(root, StatusArrowsPath);
    }

    // direction = 1 往上 / -1 往下；startHeight 是箭頭出現的高度 (m)
    private static void SetupArrows(ParticleSystem ps, Material material, Color color, float rotation, float direction, float startHeight)
    {
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.2f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.32f);
        main.startRotation = rotation;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 12;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 5f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.55f;
        shape.radiusThickness = 0f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        shape.position = new Vector3(0f, 0f, startHeight);

        ParticleSystem.VelocityOverLifetimeModule move = ps.velocityOverLifetime;
        move.enabled = true;
        move.space = ParticleSystemSimulationSpace.Local;
        move.x = new ParticleSystem.MinMaxCurve(0f);
        move.y = new ParticleSystem.MinMaxCurve(1.3f * direction);
        move.z = new ParticleSystem.MinMaxCurve(0f);

        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    // 箭頭材質：疊加 (additive) 的粒子材質 + 白色 ^^ 貼圖，顏色由粒子給
    private static Material BuildChevronMaterial()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPath);
        Material source = ChildMaterial(explosion, "Sparks");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ChevronMaterialPath);
        if (material == null)
        {
            material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, ChevronMaterialPath);
        }
        else if (source != null)
        {
            material.shader = source.shader;
            material.CopyPropertiesFromMaterial(source);
        }

        material.SetTexture("_BaseMap", LoadClampedTexture(ChevronTexturePath));
        material.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(material);
        return material;
    }

    // 打破紅符文飛向 Wakamo 的紅色能量球：一顆發光的球 + 拖尾 (HomingOrb 負責飛)
    public static GameObject BuildDebuffOrb()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPath);
        Material sparks = ChildMaterial(explosion, "Sparks");
        GameObject root = new GameObject("Wakamo_DebuffOrb");
        ParticleSystem core = root.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = core.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = 0.15f;
        main.startSpeed = 0f;
        main.startSize = 3.5f;
        main.startColor = new Color(1f, 0.15f, 0.2f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 6;
        ParticleSystem.EmissionModule emission = core.emission;
        emission.rateOverTime = 30f;
        ParticleSystem.ShapeModule shape = core.shape;
        shape.enabled = false;
        ParticleSystemRenderer coreRenderer = core.GetComponent<ParticleSystemRenderer>();
        if (sparks != null) coreRenderer.sharedMaterial = sparks;

        ParticleSystem trail = NewChild(root, "Trail");
        SetupTrailSystem(trail, sparks, new Color(1f, 0.1f, 0.15f, 0.9f), new ParticleSystem.MinMaxCurve(0.35f), new ParticleSystem.MinMaxCurve(1.5f, 2.2f), 3f, 60);
        ParticleSystem.MainModule trailMain = trail.main;
        trailMain.playOnAwake = true;

        root.AddComponent<HomingOrb>();
        return Save(root, DebuffOrbPath);
    }

    private static Texture2D LoadClampedTexture(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && (importer.wrapMode != TextureWrapMode.Clamp || !importer.alphaIsTransparency))
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // 符文冒出來時腳下的一團紅色煙塵 (放完自己消失)
    public static GameObject BuildRuneSmoke()
    {
        GameObject explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPath);
        Material smoke = ChildMaterial(explosion, "Smoke");

        GameObject root = new GameObject("Wakamo_RuneSmoke");
        ParticleSystem puff = root.AddComponent<ParticleSystem>();
        SetupAuraSystem(puff, smoke, RuneSmokeRed, false, new ParticleSystem.MinMaxCurve(1.2f, 1.8f), new ParticleSystem.MinMaxCurve(7f, 11f),
            new ParticleSystem.MinMaxCurve(4f, 8f), 18);
        AddBurst(puff, 18);
        ParticleSystem.ShapeModule shape = puff.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 3f;
        ParticleSystem.MainModule main = puff.main;
        main.gravityModifier = -0.15f;
        main.stopAction = ParticleSystemStopAction.Destroy;
        return Save(root, RuneSmokePath);
    }

    private static Material ChildMaterial(GameObject source, string child)
    {
        if (source == null) return null;

        Transform target = child == null ? source.transform : source.transform.Find(child);
        return target != null && target.TryGetComponent(out ParticleSystemRenderer renderer) ? renderer.sharedMaterial : null;
    }

    private static ParticleSystem NewChild(GameObject root, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(root.transform, false);
        return child.AddComponent<ParticleSystem>();
    }

    private static void AddBurst(ParticleSystem ps, int count)
    {
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
    }

    // 地面上的一圈 (水平)，粒子從圈上往外噴
    private static void SetRing(ParticleSystem ps, float radius, float height)
    {
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        shape.radiusThickness = 1f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        shape.position = new Vector3(0f, 0f, height);
    }

    private static void SetupAuraSystem(ParticleSystem ps, Material material, Color color, bool loop, ParticleSystem.MinMaxCurve lifetime,
        ParticleSystem.MinMaxCurve size, ParticleSystem.MinMaxCurve speed, int maxParticles)
    {
        ParticleSystem.MainModule main = ps.main;
        main.loop = loop;
        main.duration = 1f;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = size;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = maxParticles;

        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystem.SizeOverLifetimeModule grow = ps.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.8f, 1f, 1.3f));

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        if (material != null) renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    private static void SetupTrailSystem(ParticleSystem ps, Material material, Color color, ParticleSystem.MinMaxCurve lifetime,
        ParticleSystem.MinMaxCurve size, float perMeter, int maxParticles)
    {
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 1f;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = size;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = perMeter;

        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystem.SizeOverLifetimeModule shrink = ps.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        if (material != null) renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    private static GameObject Save(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
#endif
