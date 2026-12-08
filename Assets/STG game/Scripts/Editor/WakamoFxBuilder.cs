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
