#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 建立醫療箱 (Tools/STG/Build Heal Pack)：
// 1. 特效材質 (STG/FxSprite 光柱 / 火花 / 星星 / 光環 / 柔光 / 十字，STG/ToonDust 米色煙團)
// 2. HealPack.prefab：鷲見セリナ的醫療箱模型 + 觸發範圍 + 生成演出 (粉紅光柱落下 → 火花、星星、地面光環、米色煙團) + 地面光暈
// 3. HealPack_Pickup.prefab：撿起時的綠光、往上飄的十字
//    醫療箱的光柱是綠色、整段放慢一倍
// 4. 砲台 Prefab 掛上 HealPackDrop (擊毀時 50% 在玩家附近掉落)，重生時播 Turret_RespawnFx (粉紅光柱、原速度)
// 5. HUD 血條加上額外血量 (半透明淡紫色) 那一層。可重複執行
public static class HealPackBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/HealPack";
    private const string PackPrefabPath = Folder + "/HealPack.prefab";
    private const string PickupPrefabPath = Folder + "/HealPack_Pickup.prefab";
    private const string BuffBoxPrefabPath = Folder + "/BuffBox.prefab";
    private const string BuffModelPath = "Assets/STG game/resources/model/Items/BuffAttackObject/BuffAttackObject_01_Outline.glb";
    private const string BuffTexturePath = "Assets/STG game/resources/model/Items/BuffAttackObject/BuffAttackObject_01.png";
    private const string TurretRespawnFxPath = Folder + "/Turret_RespawnFx.prefab";
    private const string TurretPrefabPath = "Assets/STG game/resources/prefab/EnemyTurret.prefab";
    private const string HudPrefabPath = "Assets/STG game/resources/prefab/UI/BattleHUD.prefab";
    private const string ModelRoot = "Assets/STG game/resources/model/NP0075_鷲見セリナ/bundles/Assets/_MX/";
    public const string ModelPath = ModelRoot + "3DObject/Serina_Original_Healpack/Serina_Original_Healpack.glb";
    public const string ModelTexturePath = ModelRoot + "3DObject/Serina_Original_Healpack/Materials/Serina_Original_Healpack.png";
    private const string SpawnSoundPath = ModelRoot + "Characters/Serina_Original/Audio_Serina/SFX_Serina_Support_Ex.ogg";

    // 箱子高度 (m)；角色約 11m 高，影片裡箱子約角色的 1/3
    private const float ModelHeight = 3.6f;
    // 增益道具 (BA 的攻擊增益場地物件，扁平的)：以最長邊量大小，跟醫療箱差不多大
    private const float BuffModelSize = 4.5f;
    private const float BuffDuration = 10f;

    // 砲台掉落表 (使用者 2026-12-11)：一次擲骰，其餘 30% 不掉
    internal const float TurretHealPackChance = 0.4f;
    internal const float TurretEnergyBoxChance = 0.2f;
    internal const float TurretBuffBoxChance = 0.1f;
    private const float PickupRadius = 3f;
    private const float LandDelay = 0.4f;
    // 光柱觸地的瞬間，落地的火花、煙團從這時開始 (原速度下)
    private const float Impact = 0.15f;
    // 醫療箱的生成演出放慢一倍；砲台重生維持原速度
    private const float PackFxSpeed = 0.5f;

    private static readonly Color Pink = new Color(1f, 0.3f, 0.72f, 1f);
    // 光柱：飽和的顏色，只有中心一條細線變白。醫療箱用綠色、砲台重生用桃紅
    private static readonly Color BeamPink = new Color(1f, 0.2f, 0.62f, 1f);
    private static readonly Color BeamGreen = new Color(0.2f, 0.95f, 0.35f, 1f);
    private static readonly Color Yellow = new Color(1f, 0.86f, 0.3f, 1f);
    private static readonly Color PaleGreen = new Color(0.75f, 1f, 0.8f, 1f);
    private static readonly Color Green = new Color(0.35f, 1f, 0.45f, 1f);

    private enum Shape { Glow = 0, Star = 1, Spark = 2, Ring = 3, Cross = 4, Beam = 5 }
    private enum Facing { Object = 0, Billboard = 1, Axial = 2 }

    [MenuItem("Tools/STG/Build Heal Pack")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "HealPack");

        GameObject pickup = BuildPickupEffect();
        GameObject pack = BuildPack(pickup);
        AddSpawnBeamToEnergyBox();
        AddDropToTurret(pack, BuildBuffBox(pickup), BuildTurretRespawnFx());
        AddOverhealToHud();
        AssetDatabase.SaveAssets();
        Debug.Log("[HealPackBuilder] 已建立醫療箱、撿取特效，並接上砲台掉落與血條的額外血量");
    }

    // ---- 醫療箱 ----

    private static GameObject BuildPack(GameObject pickupEffect)
    {
        GameObject root = new GameObject("HealPack");
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = PickupRadius;
        trigger.center = Vector3.up * (ModelHeight * 0.5f);

        Transform model = CreateModel(root.transform);

        // 地面光暈：箱子落點的粉紅柔光 (落地前就出現，標出位置)
        GameObject glow = new GameObject("GroundGlow");
        glow.transform.SetParent(root.transform, false);
        glow.transform.localPosition = Vector3.up * 0.15f;
        glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        glow.transform.localScale = Vector3.one * 7f;
        glow.AddComponent<MeshFilter>().sharedMesh = FxSpriteBurst.QuadMesh();
        MeshRenderer glowRenderer = glow.AddComponent<MeshRenderer>();
        glowRenderer.sharedMaterial = FxMaterial("Fx_GroundGlow", Shape.Glow, Facing.Object, new Color(1f, 0.4f, 0.75f, 0.55f), 0.3f);
        glowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        GameObject spawn = CreateSpawnFx("SpawnFx", FxMaterial("Fx_Beam_Green", Shape.Beam, Facing.Axial, BeamGreen, 0.7f), PackFxSpeed);
        spawn.transform.SetParent(root.transform, false);

        HealPack pack = root.AddComponent<HealPack>();
        SetFields(pack, ("healAmount", 3), ("landDelay", LandDelay / PackFxSpeed), ("model", model), ("pickupEffect", pickupEffect));
        SerializedObject packSettings = new SerializedObject(pack);
        packSettings.FindProperty("spawnSound.clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SpawnSoundPath);
        packSettings.FindProperty("spawnSound.volume").floatValue = 0.8f;
        packSettings.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PackPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // 彈藥箱 (EnergyBox) 掉落也用醫療箱的綠色光柱與落地時間 (使用者 2026-12-11)；
    // PerorozillaRedesignBuilder 重建彈藥箱時也會呼叫 AddSpawnBeam，光柱不會被洗掉
    private static void AddSpawnBeamToEnergyBox()
    {
        string path = PerorozillaRedesignBuilder.EnergyBoxPath;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            AddSpawnBeam(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    internal static void AddSpawnBeam(GameObject boxRoot)
    {
        Transform old = boxRoot.transform.Find("SpawnFx");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject spawn = CreateSpawnFx("SpawnFx", FxMaterial("Fx_Beam_Green", Shape.Beam, Facing.Axial, BeamGreen, 0.7f), PackFxSpeed);
        spawn.transform.SetParent(boxRoot.transform, false);
        EnergyBox box = boxRoot.GetComponent<EnergyBox>();
        if (box != null) SetFields(box, ("landDelay", LandDelay / PackFxSpeed));
    }

    // 增益道具：BA 的攻擊增益物件 + 跟醫療箱一樣的綠色光柱、落地時間與撿取特效
    private static GameObject BuildBuffBox(GameObject pickupEffect)
    {
        GameObject root = new GameObject("BuffBox");
        try
        {
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = PickupRadius;
            trigger.center = Vector3.up * (ModelHeight * 0.5f);

            Transform pivot = new GameObject("Model").transform;
            pivot.SetParent(root.transform, false);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BuffModelPath));
            model.transform.SetParent(pivot, false);
            Material material = GetOrCreate(Folder + "/BuffBox_Body.mat", Shader.Find("Universal Render Pipeline/Simple Lit"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BuffTexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(material);
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;

            Bounds bounds = WorldBounds(model);
            float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            model.transform.localScale *= BuffModelSize / Mathf.Max(0.001f, longest);
            bounds = WorldBounds(model);
            model.transform.localPosition += new Vector3(-bounds.center.x, -bounds.min.y + 0.6f, -bounds.center.z);

            BuffBox box = root.AddComponent<BuffBox>();
            SetFields(box, ("model", pivot), ("buffDuration", BuffDuration), ("pickupEffect", pickupEffect));
            AddSpawnBeam(root);
            SetFields(box, ("landDelay", LandDelay / PackFxSpeed));
            return PrefabUtility.SaveAsPrefabAsset(root, BuffBoxPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 砲台重生用：原本的粉紅光柱、原速度，單獨存成 Prefab (DisableOnDeath 播完一段時間後刪除)
    private static GameObject BuildTurretRespawnFx()
    {
        GameObject root = CreateSpawnFx("Turret_RespawnFx", FxMaterial("Fx_Beam", Shape.Beam, Facing.Axial, BeamPink, 0.7f), 1f);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TurretRespawnFxPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // 生成演出：光柱落下 (FxBeamDrop) + 落地的火花、地面光環、星星、米色煙團；speed = 播放速度 (0.5 = 慢一倍)
    private static GameObject CreateSpawnFx(string name, Material beamMaterial, float speed)
    {
        GameObject spawn = new GameObject(name);
        FxBeamDrop beam = spawn.AddComponent<FxBeamDrop>();
        SetFields(beam, ("material", beamMaterial), ("height", 80f), ("width", 3f), ("dropTime", Impact), ("holdTime", 0.2f), ("fadeTime", 0.25f), ("playbackSpeed", speed));

        GameObject burstObject = new GameObject("Burst");
        burstObject.transform.SetParent(spawn.transform, false);
        FxSpriteBurst burst = burstObject.AddComponent<FxSpriteBurst>();
        SerializedObject burstSettings = new SerializedObject(burst);
        SerializedProperty emitters = burstSettings.FindProperty("emitters");
        emitters.arraySize = 4;
        // 落地火花：白綠色、往四周飛得很快很快就停
        Emitter(emitters.GetArrayElementAtIndex(0), FxMaterial("Fx_Spark", Shape.Spark, Facing.Billboard, Color.white, 0.8f), Color.white, PaleGreen,
            count: 10, delay: Impact, lifetime: 0.35f, radius: new Vector2(0.5f, 1f), height: 2f, outward: new Vector2(25f, 40f), upward: new Vector2(5f, 15f),
            gravity: 0f, drag: 6f, size: new Vector2(3f, 5f), endScale: 0.3f, popTime: 0.04f, spin: 0f, fadeStart: 0.4f, erodeStart: 1f, flat: false);
        // 地面粉紅光環：快速擴散淡出
        Emitter(emitters.GetArrayElementAtIndex(1), FxMaterial("Fx_Ring", Shape.Ring, Facing.Object, Pink, 0.3f), Pink, Pink,
            count: 1, delay: Impact, lifetime: 0.5f, radius: Vector2.zero, height: 0.2f, outward: Vector2.zero, upward: Vector2.zero,
            gravity: 0f, drag: 0f, size: new Vector2(4f, 4f), endScale: 3f, popTime: 0f, spin: 0f, fadeStart: 0.3f, erodeStart: 1f, flat: true);
        // 粉紅、黃色星星：往上彈出再落下、旋轉
        Emitter(emitters.GetArrayElementAtIndex(2), FxMaterial("Fx_Star", Shape.Star, Facing.Billboard, Color.white, 0.25f), Pink, Yellow,
            count: 7, delay: Impact + 0.05f, lifetime: 1.1f, radius: new Vector2(1f, 2f), height: 2f, outward: new Vector2(6f, 12f), upward: new Vector2(10f, 18f),
            gravity: 18f, drag: 2f, size: new Vector2(1.4f, 2.2f), endScale: 0.7f, popTime: 0.08f, spin: 180f, fadeStart: 0.6f, erodeStart: 1f, flat: false);
        // 米色煙團：圍成一圈慢慢往外擴、變大，之後從裡面被吃掉
        Emitter(emitters.GetArrayElementAtIndex(3), DustMaterial(), Color.white, Color.white,
            count: 8, delay: Impact + 0.03f, lifetime: 1.4f, radius: new Vector2(2.5f, 4f), height: 1.5f, outward: new Vector2(4f, 7f), upward: new Vector2(1f, 3f),
            gravity: 0f, drag: 3f, size: new Vector2(3.2f, 4.4f), endScale: 1.35f, popTime: 0.12f, spin: 20f, fadeStart: 0.85f, erodeStart: 0.35f, flat: false);
        burstSettings.FindProperty("finish").enumValueIndex = (int)FxSpriteBurst.Finish.Disable;
        burstSettings.FindProperty("playbackSpeed").floatValue = speed;
        burstSettings.ApplyModifiedPropertiesWithoutUndo();
        return spawn;
    }

    // Toki 的 Q 變身 / 變回時罩住角色的藍色光柱 (同醫療箱的光柱落下，較粗、停留較久) + 地面藍色光環與白藍火花，存成 Prefab
    public static GameObject BuildArmorTransformFx(string path)
    {
        Color blue = new Color(0.3f, 0.7f, 1f, 1f);
        GameObject root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
        FxBeamDrop beam = root.AddComponent<FxBeamDrop>();
        SetFields(beam, ("material", FxMaterial("Fx_Beam_Blue", Shape.Beam, Facing.Axial, blue, 0.7f)), ("height", 80f), ("width", 12f),
            ("dropTime", Impact), ("holdTime", 0.35f), ("fadeTime", 0.3f), ("playbackSpeed", 1f));

        GameObject burstObject = new GameObject("Burst");
        burstObject.transform.SetParent(root.transform, false);
        FxSpriteBurst burst = burstObject.AddComponent<FxSpriteBurst>();
        SerializedObject burstSettings = new SerializedObject(burst);
        SerializedProperty emitters = burstSettings.FindProperty("emitters");
        emitters.arraySize = 2;
        Emitter(emitters.GetArrayElementAtIndex(0), FxMaterial("Fx_Spark", Shape.Spark, Facing.Billboard, Color.white, 0.8f), Color.white, blue,
            count: 14, delay: Impact, lifetime: 0.4f, radius: new Vector2(1f, 2f), height: 3f, outward: new Vector2(25f, 45f), upward: new Vector2(5f, 20f),
            gravity: 0f, drag: 6f, size: new Vector2(3f, 5f), endScale: 0.3f, popTime: 0.04f, spin: 0f, fadeStart: 0.4f, erodeStart: 1f, flat: false);
        Emitter(emitters.GetArrayElementAtIndex(1), FxMaterial("Fx_Ring_Blue", Shape.Ring, Facing.Object, blue, 0.3f), blue, blue,
            count: 1, delay: Impact, lifetime: 0.6f, radius: Vector2.zero, height: 0.2f, outward: Vector2.zero, upward: Vector2.zero,
            gravity: 0f, drag: 0f, size: new Vector2(8f, 8f), endScale: 3f, popTime: 0f, spin: 0f, fadeStart: 0.3f, erodeStart: 1f, flat: true);
        burstSettings.FindProperty("finish").enumValueIndex = (int)FxSpriteBurst.Finish.Disable;
        burstSettings.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // 模型縮放到 ModelHeight 高、底部貼地，換上有貼圖的材質
    private static Transform CreateModel(Transform parent)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        model.name = "Model";
        model.transform.SetParent(parent, false);

        Material material = GetOrCreate(Folder + "/HealPack_Body.mat", Shader.Find("Universal Render Pipeline/Simple Lit"));
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ModelTexturePath));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(material);
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;

        Bounds bounds = WorldBounds(model);
        float scale = ModelHeight / Mathf.Max(0.001f, bounds.size.y);
        model.transform.localScale = Vector3.one * scale;
        bounds = WorldBounds(model);
        model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y + 0.2f, -bounds.center.z);
        return model.transform;
    }

    private static Bounds WorldBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    // ---- 撿取特效 ----

    private static GameObject BuildPickupEffect()
    {
        GameObject root = new GameObject("HealPack_Pickup");
        FxSpriteBurst burst = root.AddComponent<FxSpriteBurst>();
        SerializedObject settings = new SerializedObject(burst);
        SerializedProperty emitters = settings.FindProperty("emitters");
        emitters.arraySize = 3;
        Emitter(emitters.GetArrayElementAtIndex(0), FxMaterial("Fx_Glow", Shape.Glow, Facing.Billboard, Green, 0.6f), Green, Green,
            count: 1, delay: 0f, lifetime: 0.5f, radius: Vector2.zero, height: 3f, outward: Vector2.zero, upward: Vector2.zero,
            gravity: 0f, drag: 0f, size: new Vector2(7f, 7f), endScale: 1.6f, popTime: 0.05f, spin: 0f, fadeStart: 0.2f, erodeStart: 1f, flat: false);
        Emitter(emitters.GetArrayElementAtIndex(1), FxMaterial("Fx_Cross", Shape.Cross, Facing.Billboard, Green, 0.5f), Green, PaleGreen,
            count: 5, delay: 0.05f, lifetime: 0.9f, radius: new Vector2(1f, 2.5f), height: 2f, outward: new Vector2(1f, 3f), upward: new Vector2(8f, 14f),
            gravity: 0f, drag: 1f, size: new Vector2(1.4f, 2f), endScale: 0.6f, popTime: 0.08f, spin: 0f, fadeStart: 0.5f, erodeStart: 1f, flat: false);
        Emitter(emitters.GetArrayElementAtIndex(2), FxMaterial("Fx_Spark", Shape.Spark, Facing.Billboard, Color.white, 0.8f), PaleGreen, Color.white,
            count: 6, delay: 0f, lifetime: 0.4f, radius: new Vector2(0.5f, 1f), height: 3f, outward: new Vector2(15f, 25f), upward: new Vector2(2f, 8f),
            gravity: 0f, drag: 6f, size: new Vector2(2f, 3f), endScale: 0.3f, popTime: 0.04f, spin: 0f, fadeStart: 0.4f, erodeStart: 1f, flat: false);
        settings.FindProperty("finish").enumValueIndex = (int)FxSpriteBurst.Finish.Destroy;
        settings.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PickupPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ---- 砲台與血條 ----

    // 砲台：擊毀時掉醫療箱；重生時先播粉紅光柱，光柱打到地面 (0.4 秒) 砲台才出現
    private static void AddDropToTurret(GameObject packPrefab, GameObject buffPrefab, GameObject respawnFx)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(TurretPrefabPath);
        try
        {
            SetTurretDrop(root, packPrefab, TurretHealPackChance);
            SetTurretDrop(root, AssetDatabase.LoadAssetAtPath<GameObject>(PerorozillaRedesignBuilder.EnergyBoxPath), TurretEnergyBoxChance);
            SetTurretDrop(root, buffPrefab, TurretBuffBoxChance);
            DisableOnDeath death = root.GetComponent<DisableOnDeath>();
            if (death != null) SetFields(death, ("respawnEffectPrefab", respawnFx), ("respawnRevealDelay", LandDelay));
            PrefabUtility.SaveAsPrefabAsset(root, TurretPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // 砲台只留一個掉落 (一次擲骰)，在它的掉落表裡新增或更新 item 這一格；舊版一種道具一個元件的多出來的會拿掉。
    // 沒有指定道具的空格順便清掉
    internal static void SetTurretDrop(GameObject root, GameObject item, float chance)
    {
        if (item == null) return;

        HealPackDrop[] existing = root.GetComponents<HealPackDrop>();
        HealPackDrop drop = existing.Length > 0 ? existing[0] : root.AddComponent<HealPackDrop>();
        for (int i = 1; i < existing.Length; i++) Object.DestroyImmediate(existing[i], true);

        SerializedObject serialized = new SerializedObject(drop);
        SerializedProperty table = serialized.FindProperty("drops");
        for (int i = table.arraySize - 1; i >= 0; i--)
        {
            if (table.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == null) table.DeleteArrayElementAtIndex(i);
        }

        int index = -1;
        for (int i = 0; i < table.arraySize; i++)
        {
            if (table.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == item) index = i;
        }
        if (index < 0)
        {
            index = table.arraySize;
            table.arraySize++;
        }

        SerializedProperty entry = table.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("prefab").objectReferenceValue = item;
        entry.FindPropertyRelative("chance").floatValue = chance;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // HUD 血條的 Gauge 底下 (畫在綠色血量之上、分隔線之下) 加一層淡紫色的額外血量
    private static void AddOverhealToHud()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HudPrefabPath);
        try
        {
            PlayerHealthBarUI bar = root.GetComponentInChildren<PlayerHealthBarUI>(true);
            Transform gauge = bar != null ? bar.transform.Find("Gauge") : null;
            Transform fill = gauge != null ? gauge.Find("Fill") : null;
            if (fill == null)
            {
                Debug.LogWarning("[HealPackBuilder] 找不到 HUD 血條的 Gauge/Fill");
                return;
            }

            Transform old = gauge.Find("Overheal");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject overheal = Object.Instantiate(fill.gameObject, gauge);
            overheal.name = "Overheal";
            overheal.transform.SetSiblingIndex(fill.GetSiblingIndex() + 1);
            Image image = overheal.GetComponent<Image>();
            image.color = BattleHudBuilder.HealthOverheal;
            image.fillAmount = 0f;
            SetFields(bar, ("overhealFill", image));
            PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---- 材質與欄位小工具 ----

    private static Material FxMaterial(string name, Shape shape, Facing facing, Color color, float whiteCore)
    {
        Material material = GetOrCreate(Folder + "/" + name + ".mat", Shader.Find("STG/FxSprite"));
        material.SetFloat("_Shape", (float)shape);
        material.SetFloat("_Billboard", (float)facing);
        material.SetColor("_Color", color);
        material.SetFloat("_WhiteCore", whiteCore);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material DustMaterial()
    {
        Material material = GetOrCreate(Folder + "/Fx_Dust.mat", Shader.Find("STG/ToonDust"));
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material GetOrCreate(string path, Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
        {
            if (material.shader != shader) material.shader = shader;
            return material;
        }

        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Emitter(SerializedProperty emitter, Material material, Color colorA, Color colorB,
        int count, float delay, float lifetime, Vector2 radius, float height, Vector2 outward, Vector2 upward,
        float gravity, float drag, Vector2 size, float endScale, float popTime, float spin, float fadeStart, float erodeStart, bool flat)
    {
        emitter.FindPropertyRelative("material").objectReferenceValue = material;
        emitter.FindPropertyRelative("colorA").colorValue = colorA;
        emitter.FindPropertyRelative("colorB").colorValue = colorB;
        emitter.FindPropertyRelative("count").intValue = count;
        emitter.FindPropertyRelative("delay").floatValue = delay;
        emitter.FindPropertyRelative("lifetime").floatValue = lifetime;
        emitter.FindPropertyRelative("startRadius").vector2Value = radius;
        emitter.FindPropertyRelative("startHeight").floatValue = height;
        emitter.FindPropertyRelative("outwardSpeed").vector2Value = outward;
        emitter.FindPropertyRelative("upwardSpeed").vector2Value = upward;
        emitter.FindPropertyRelative("gravity").floatValue = gravity;
        emitter.FindPropertyRelative("drag").floatValue = drag;
        emitter.FindPropertyRelative("startSize").vector2Value = size;
        emitter.FindPropertyRelative("endScale").floatValue = endScale;
        emitter.FindPropertyRelative("popTime").floatValue = popTime;
        emitter.FindPropertyRelative("spinSpeed").floatValue = spin;
        emitter.FindPropertyRelative("fadeStart").floatValue = fadeStart;
        emitter.FindPropertyRelative("erodeStart").floatValue = erodeStart;
        emitter.FindPropertyRelative("flatOnGround").boolValue = flat;
    }


    private static void SetFields(Object target, params (string field, object value)[] values)
    {
        SerializedObject serialized = new SerializedObject(target);
        foreach ((string field, object value) in values)
        {
            SerializedProperty property = serialized.FindProperty(field);
            switch (value)
            {
                case Object reference: property.objectReferenceValue = reference; break;
                case float number: property.floatValue = number; break;
                case int whole: property.intValue = whole; break;
            }
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
