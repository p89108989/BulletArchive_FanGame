#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 建立第三隻 Boss「Wakamo HoverCraft」第一階段 (Wakamo 本體，使用者 2026-12-10) 的 Prefab (Tools/STG/Build Boss HoverCraft)：
// CH0175 模型、動畫、500 血、受擊閃白、倒地演出；紅色線條子彈 (玩家版第 4 發的紅光 ×1.75)、普通攻擊、Exs 六連射、
// 溢傷機制 (炸彈 + 6 符文 + buff 道具)、開場飛彈煙塵、機制提示文字。
// 另外：BossProfile (Boss_HoverCraft.asset)、戰鬥場景的玩家掛上 PlayerStatModifiers、選角畫面的 HoverCraft 選項接上 Profile。
// 第二階段 (氣墊船) 之後再做：現在 Wakamo 倒地就算打倒
public static class HoverWakamoPrefabBuilder
{
    internal const string ModelPath = "Assets/STG game/resources/model/CH0175_狐坂ワカモ/bundles/Assets/_MX/AddressableAsset/Character/CH0175/CH0175.glb";
    private const string OutputFolder = "Assets/STG game/resources/prefab";
    private const string FxFolder = OutputFolder + "/HoverCraft";
    public const string PrefabPath = OutputFolder + "/Boss_HoverCraft.prefab";
    private const string ControllerPath = OutputFolder + "/Boss_HoverWakamo.controller";
    private const string DeathClipCopyPath = OutputFolder + "/Boss_HoverWakamo_Death_Once.anim";
    private const string BuffRunePath = FxFolder + "/HoverRune_Buff.prefab";
    private const string DebuffRunePath = FxFolder + "/HoverRune_Debuff.prefab";
    private const string MissilePath = FxFolder + "/HoverWakamo_OpeningMissile.prefab";
    private const string GameScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string SelectScenePath = "Assets/STG game/Scenes/CharacterSelect.unity";

    private const string ItemFolder = "Assets/STG game/resources/model/Items/";
    private const string BuffRuneModelPath = ItemFolder + "PoolFlake/FBX/MoveObject_OneWay_Event_01.glb";
    private const string DebuffRuneModelPath = ItemFolder + "PoolFlake/FBX/DisposableTileObject_Event_01.glb";
    private const string RuneTexturePath = ItemFolder + "PoolFlake/Textures/PoolFlake.png";
    // 依 PlayerStatKind 順序：射速 = HealObject、移速 = TileObject、傷害 = BuffAttackObject (使用者指定)
    private static readonly string[] PickupModelPaths =
    {
        ItemFolder + "HealObject/HealObject_01_Outline.glb",
        ItemFolder + "TileObject/TileObject_01.glb",
        ItemFolder + "BuffAttackObject/BuffAttackObject_01_Outline.glb",
    };
    // TileObject 沒有貼圖 (只有網格)，先用純色
    private static readonly string[] PickupTexturePaths =
    {
        ItemFolder + "HealObject/HealObject_01.png",
        null,
        ItemFolder + "BuffAttackObject/BuffAttackObject_01.png",
    };
    private static readonly string[] PickupNames = { "HoverBuff_FireRate", "HoverBuff_MoveSpeed", "HoverBuff_Damage" };
    // HealObject (拉麵碗) 的 glb 是 +Z 朝上 (和能量箱一樣)，不轉會倒過來；其他兩個本來就是 +Y 朝上
    private static readonly Vector3[] PickupModelEulers = { new Vector3(-90f, 0f, 0f), Vector3.zero, Vector3.zero };
    // 和玩家版 Wakamo 共用材質複本 (PlayerLoadoutBuilder 也寫到這裡)
    private const string CharacterMaterialFolder = OutputFolder + "/Characters/CH0175_Materials";
    private static readonly Color TilePickupColor = new Color(0.35f, 0.85f, 1f, 1f);

    private const string MissileModelPath = "Assets/STG game/resources/model/Boss_HoverCraft/bundles/Assets/_MX/NPCs/Wakamo_HoverCraft_Original/Model/Wakamo_HoverCraft_Missile_01_Outline.glb";
    private const string MissileTexturePath = "Assets/STG game/resources/model/Boss_HoverCraft/bundles/Assets/_MX/NPCs/Wakamo_HoverCraft_Original/Model/Texture/Wakamo_HoverCraft_Missile.png";

    private const string ShotPrefabPath = OutputFolder + "/PlayerShot.prefab";
    private const string ExplosionPrefabPath = OutputFolder + "/EnemyExplosion.prefab";
    private const string DustPrefabPath = OutputFolder + "/AreaStrike_Dust.prefab";
    private const string VanishSmokePrefabPath = OutputFolder + "/Boss_VanishSmoke.prefab";
    private const string ApachePath = OutputFolder + "/Apache.prefab";
    private const string RopePath = ItemFolder + "Lope/Rope.glb";
    private const string ShipIntroSoundPath = "Assets/STG game/resources/model/Boss_HoverCraft/bundles/Assets/_MX/NPCs/Wakamo_HoverCraft_Original/Audio_Wakamo_Hovercraft/SFX_HoverCraft_Intro.ogg";
    private const string PortraitPath = "Assets/STG game/resources/model/BattleUI/02_Tactics/06_Raid/Portrait_Raidboss_RaidHoverCraft.png";
    private const string AudioFolder = "Assets/STG game/resources/model/CH0175_狐坂ワカモ/bundles/Assets/_MX/Characters/";
    private const string ShotSoundPath = AudioFolder + "CH0175/Audio_CH0175/SFX_Ch0175_Hit_Start_01.ogg";
    private const string DetonationSoundPath = AudioFolder + "CH0176/Audio_CH0176/SFX_CH0175_Public_Hit_01.ogg";
    // 使用者 2026-12-11 指定的語音 (從 BA 素材 Audio_SFX/Boss_HoverCraft 複製進來)
    internal const string HoverAudioFolder = "Assets/STG game/resources/Audio/HoverCraft/";
    private const string EntranceVoicePath = HoverAudioFolder + "wakamo_battle_entrance_3.ogg";
    private const string RetireVoicePath = HoverAudioFolder + "wakamo_battle_retire.ogg";
    private const string SixShotVoicePath = HoverAudioFolder + "wakamo_exskill_level_1.ogg";
    private const string MechanicVoicePath = HoverAudioFolder + "wakamo_exskill_level_3.ogg";

    // 玩家角色是 10 倍；Boss 版大一點，遠遠就認得出是王
    private const float ModelScale = 12f;
    private const int BossMaxHealth = 500;
    private const int RuneHealth = 20;
    // 子彈：玩家版 Wakamo 粗 1.3 倍，Boss 版再 ×1.75 (使用者：1.5~2 倍)
    private const float ShotWidthScale = 1.3f * 1.75f;
    private const float TrailScale = 1.75f;
    private static readonly Color ShotRed = new Color(1f, 0.12f, 0.08f, 1f);
    // 生成位置 = 場地中間 (一般戰鬥鏡頭的畫面中心附近)；第一階段用一般戰鬥的鏡頭
    private static readonly Vector3 SpawnPosition = new Vector3(-50f, 0f, 40f);
    private static readonly Vector3 CameraPosition = new Vector3(-50f, 65.8f, 90f);
    private static readonly Vector3 CameraRotation = new Vector3(60f, 180f, 0f);

    private const float RuneHeight = 9f;
    private const float RuneHitRadius = 4.5f;
    private const float RuneFloatMeters = 1f;
    private const float PickupSize = 6f;
    private const float PickupHeight = 3f;
    private const float MissileLength = 10f;

    [MenuItem("Tools/STG/Build Boss HoverCraft")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[HoverWakamoPrefabBuilder] 請先離開 Play Mode 再執行。");
            return;
        }

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            Debug.LogError("[HoverWakamoPrefabBuilder] 找不到模型 " + ModelPath);
            return;
        }

        EnsureFolder(FxFolder);
        BuffPickup[] pickups = new BuffPickup[3];
        for (int i = 0; i < pickups.Length; i++) pickups[i] = BuildPickup(i);
        OverflowRune buffRune = BuildRune(BuffRunePath, BuffRuneModelPath, OverflowRune.RuneKind.Buff, pickups);
        OverflowRune debuffRune = BuildRune(DebuffRunePath, DebuffRuneModelPath, OverflowRune.RuneKind.Debuff, pickups);
        GameObject missile = BuildMissile();
        // 第二階段的氣墊船 (迫擊砲彈用到上面的飛彈)
        HoverShipBrain ship = HoverShipPrefabBuilder.Build();
        AnimatorController controller = BuildController();

        GameObject root = new GameObject("Boss_HoverCraft");
        try
        {
            BuildBoss(root, modelAsset, controller, buffRune, debuffRune, missile, ship);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("[HoverWakamoPrefabBuilder] 已建立 " + PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        BossProfileBuilder.BuildHoverCraftProfile(PrefabPath, PortraitPath, SpawnPosition, CameraPosition, CameraRotation);
        AssetDatabase.SaveAssets();
        WireGameScene();
        WireSelectScene();
    }

    private static void BuildBoss(GameObject root, GameObject modelAsset, AnimatorController controller, OverflowRune buffRune, OverflowRune debuffRune, GameObject missile, HoverShipBrain ship)
    {
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        model.transform.localScale = Vector3.one * ModelScale;
        FxMeshHider.ApplyTo(model);
        // glb 材質預設全金屬，整隻會發暗：換成和玩家版一樣的非金屬複本 + 烘嘴型
        CharacterMouthBaker.ApplyTo(model, "CH0175", CharacterMaterialFolder);
        NonMetalMaterials.ApplyTo(model, CharacterMaterialFolder);

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        Transform umbrella = FindChild(model.transform, "CH0175_Umbrella");
        if (umbrella != null) umbrella.gameObject.SetActive(false);
        Transform muzzle = FindChild(model.transform, "fire_01");
        if (muzzle == null) Debug.LogWarning("[HoverWakamoPrefabBuilder] 找不到槍口骨骼 fire_01，子彈改從固定高度射出");

        AddHitbox(root, model);

        EnemyHealth health = root.AddComponent<EnemyHealth>();
        SetProperties(health, s => s.FindProperty("maxHealth").intValue = BossMaxHealth);
        root.AddComponent<EnemyHitFlash>();

        // 打倒後不退場：Apache 吊走 Wakamo，氣墊船開進來接手 (第二階段)
        root.AddComponent<BossHandOver>();
        AnimationClip deathClip = FindClip("CH0175_Vital_Death");
        HoverCraftTransition transition = root.AddComponent<HoverCraftTransition>();
        SetProperties(transition, s =>
        {
            if (deathClip != null) s.FindProperty("deathDelay").floatValue = Mathf.Min(deathClip.length, 3f);
            s.FindProperty("apachePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ApachePath);
            s.FindProperty("ropePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(RopePath);
            s.FindProperty("shipPrefab").objectReferenceValue = ship;
            s.FindProperty("introSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ShipIntroSoundPath);
            s.FindProperty("animator").objectReferenceValue = animator;
            s.FindProperty("retreatState").stringValue = "Retreat";
            SetSound(s, "retireVoice", RetireVoicePath, 1f, 0f);
            // 船身約 95 m 長、中心停在 Z -4：地面上約 55% 船身在場地上，船頭到 Z 44 左右
            s.FindProperty("shipStopPosition").vector3Value = new Vector3(-50f, 0f, -4f);
            s.FindProperty("playerAreaMin").vector2Value = new Vector2(-109f, 49f);
            s.FindProperty("playerAreaMax").vector2Value = new Vector2(7.3f, 88.5f);
        });

        BossLineShooter shooter = root.AddComponent<BossLineShooter>();
        SetProperties(shooter, ConfigureShooter);

        HoverWakamoNormalAttack normal = root.AddComponent<HoverWakamoNormalAttack>();
        SetProperties(normal, s =>
        {
            s.FindProperty("muzzle").objectReferenceValue = muzzle;
            s.FindProperty("animator").objectReferenceValue = animator;
        });

        HoverWakamoSixShot sixShot = root.AddComponent<HoverWakamoSixShot>();
        AnimationClip exs = FindClip("CH0175_Exs");
        SetProperties(sixShot, s =>
        {
            s.FindProperty("muzzle").objectReferenceValue = muzzle;
            s.FindProperty("animator").objectReferenceValue = animator;
            s.FindProperty("umbrella").objectReferenceValue = umbrella != null ? umbrella.gameObject : null;
            if (exs != null) s.FindProperty("clipLength").floatValue = exs.length;
            SetSound(s, "voice", SixShotVoicePath, 1f, 0f);
        });

        HoverOverflowMechanic mechanic = root.AddComponent<HoverOverflowMechanic>();
        SetProperties(mechanic, s =>
        {
            s.FindProperty("buffRunePrefab").objectReferenceValue = buffRune;
            s.FindProperty("debuffRunePrefab").objectReferenceValue = debuffRune;
            s.FindProperty("bombMarkPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(WakamoFxBuilder.SmokePath);
            s.FindProperty("detonationPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(WakamoFxBuilder.DetonationPath);
            s.FindProperty("animator").objectReferenceValue = animator;
            AnimationClip callsign = FindClip("CH0175_Normal_Callsign");
            if (callsign != null) s.FindProperty("castDuration").floatValue = callsign.length;
            s.FindProperty("auraPrefab").objectReferenceValue = WakamoFxBuilder.BuildAuraBurst();
            s.FindProperty("runeSmokePrefab").objectReferenceValue = WakamoFxBuilder.BuildRuneSmoke();
            GameObject footLightning = AssetDatabase.LoadAssetAtPath<GameObject>(WakamoFxBuilder.FootLightningPath);
            if (footLightning == null) Debug.LogWarning("[HoverWakamoPrefabBuilder] 找不到 " + WakamoFxBuilder.FootLightningPath);
            s.FindProperty("footFieldPrefab").objectReferenceValue = footLightning;
            s.FindProperty("debuffOrbPrefab").objectReferenceValue = WakamoFxBuilder.BuildDebuffOrb().GetComponent<HomingOrb>();
            s.FindProperty("statusArrowsPrefab").objectReferenceValue = WakamoFxBuilder.BuildStatusArrows().GetComponent<StatusArrows>();
            SetSound(s, "detonationSound", DetonationSoundPath, 0.8f, 0f);
            SetSound(s, "castVoice", MechanicVoicePath, 1f, 0f);
        });

        HoverWakamoBrain brain = root.AddComponent<HoverWakamoBrain>();
        SetProperties(brain, s =>
        {
            s.FindProperty("animator").objectReferenceValue = animator;
            // 第一階段沒有 BossDeathPerformance (交棒給氣墊船)，倒地動作由大腦自己播
            s.FindProperty("deathState").stringValue = "Death";
        });

        HoverWakamoOpening opening = root.AddComponent<HoverWakamoOpening>();
        SetProperties(opening, s =>
        {
            s.FindProperty("model").objectReferenceValue = model;
            s.FindProperty("missilePrefab").objectReferenceValue = missile;
            s.FindProperty("explosionPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
            s.FindProperty("smokePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(DustPrefabPath);
            SetSound(s, "explosionSound", DetonationSoundPath, 1f, 0f);
            SetSound(s, "entranceVoice", EntranceVoicePath, 1f, 0f);
        });

        root.AddComponent<HoverWakamoPhase>();
        AddHud(root);
    }

    // 受擊判定：包住模型的直立膠囊 (Trigger，只給玩家攻擊判定用，不推擠玩家)
    private static void AddHitbox(GameObject root, GameObject model)
    {
        Bounds bounds = RendererBounds(model);
        GameObject hitbox = new GameObject("Hitbox");
        hitbox.transform.SetParent(root.transform, false);
        hitbox.layer = LayerMask.NameToLayer("Enemy");
        CapsuleCollider capsule = hitbox.AddComponent<CapsuleCollider>();
        capsule.isTrigger = true;
        capsule.center = new Vector3(0f, bounds.center.y, 0f);
        capsule.height = bounds.size.y;
        capsule.radius = Mathf.Max(bounds.size.x, bounds.size.z) * 0.35f;
    }

    // 畫面上方 Boss 血條正下方的炸彈倒數 (自己的 Canvas，跟著 Boss 生成 / 消失；執行時對齊血條)。
    // 使用者 2026-12-10 第三輪：字型跟戰鬥計時器一樣
    private const float CountdownFontSize = 39f;

    private static void AddHud(GameObject root)
    {
        GameObject canvasObject = new GameObject("MechanicHud", typeof(RectTransform));
        canvasObject.transform.SetParent(root.transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rect = (RectTransform)labelObject.transform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -150f);
        rect.sizeDelta = new Vector2(300f, 50f);
        Text text = labelObject.AddComponent<Text>();
        Font timerFont = AssetDatabase.LoadAssetAtPath<Font>(BattleHudBuilder.FontPath);
        text.font = timerFont != null ? timerFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = Mathf.RoundToInt(CountdownFontSize);
        text.alignment = TextAnchor.UpperCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = Color.white;
        text.text = "30.00";
        text.raycastTarget = false;
        Outline outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.25f, 0f, 0.05f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
        labelObject.SetActive(false);

        HoverMechanicHud hud = root.AddComponent<HoverMechanicHud>();
        SetProperties(hud, s => s.FindProperty("label").objectReferenceValue = text);
    }

    private static OverflowRune BuildRune(string path, string modelPath, OverflowRune.RuneKind kind, BuffPickup[] pickups)
    {
        GameObject root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
        try
        {
            root.layer = LayerMask.NameToLayer("Enemy");
            Material runeMaterial = TexturedMaterial(FxFolder + "/HoverRune.mat", RuneTexturePath, Color.white);
            // OverflowRune 用 _EmissionColor 讓符文帶一點同色自發光
            runeMaterial.EnableKeyword("_EMISSION");
            runeMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            runeMaterial.SetColor("_EmissionColor", Color.black);
            Renderer[] renderers = AddFittedModel(root.transform, modelPath, RuneHeight, 0f, runeMaterial);
            // 不自轉：生成時由 HoverOverflowMechanic 轉成正面朝王 (使用者 2026-12-10)

            SphereCollider collider = root.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.center = new Vector3(0f, RuneHeight * 0.5f, 0f);
            collider.radius = RuneHitRadius;

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            SetProperties(health, s =>
            {
                s.FindProperty("maxHealth").intValue = RuneHealth;
                s.FindProperty("countsAsKill").boolValue = false;
                // 紅色符文玩家打不動，技能也不要選它當目標
                s.FindProperty("skillTargetable").boolValue = kind == OverflowRune.RuneKind.Buff;
            });
            if (kind == OverflowRune.RuneKind.Buff) root.AddComponent<EnemyHitFlash>();

            OverflowRune rune = root.AddComponent<OverflowRune>();
            SetProperties(rune, s =>
            {
                s.FindProperty("kind").enumValueIndex = (int)kind;
                s.FindProperty("color").enumValueIndex = (int)(kind == OverflowRune.RuneKind.Buff ? AttackColor.Blue : AttackColor.Red);
                s.FindProperty("hitRadius").floatValue = RuneHitRadius;
                // 上下浮動 (不旋轉)：Model 直接掛在符文根物件 (1 倍) 下，local 位移就是公尺
                Transform floating = root.transform.Find("Model");
                s.FindProperty("floatingModel").objectReferenceValue = floating;
                s.FindProperty("floatHeight").floatValue = RuneFloatMeters;
                SerializedProperty tinted = s.FindProperty("tinted");
                tinted.arraySize = renderers.Length;
                for (int i = 0; i < renderers.Length; i++) tinted.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
                SerializedProperty drops = s.FindProperty("pickupPrefabs");
                drops.arraySize = pickups.Length;
                for (int i = 0; i < pickups.Length; i++) drops.GetArrayElementAtIndex(i).objectReferenceValue = pickups[i];
                s.FindProperty("breakEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
            });

            return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<OverflowRune>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static BuffPickup BuildPickup(int kind)
    {
        string path = FxFolder + "/" + PickupNames[kind] + ".prefab";
        GameObject root = new GameObject(PickupNames[kind]);
        try
        {
            Material material = PickupTexturePaths[kind] != null
                ? TexturedMaterial(FxFolder + "/" + PickupNames[kind] + ".mat", PickupTexturePaths[kind], Color.white)
                : TexturedMaterial(FxFolder + "/" + PickupNames[kind] + ".mat", null, TilePickupColor);
            Renderer[] renderers = AddFittedModel(root.transform, PickupModelPaths[kind], PickupSize, PickupHeight, material, false, PickupModelEulers[kind]);

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, PickupHeight, 0f);
            trigger.radius = 4f;

            BuffPickup pickup = root.AddComponent<BuffPickup>();
            SetProperties(pickup, s => s.FindProperty("model").objectReferenceValue = renderers.Length > 0 ? root.transform.Find("Model") : null);
            return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<BuffPickup>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static GameObject BuildMissile()
    {
        GameObject root = new GameObject("HoverWakamo_OpeningMissile");
        try
        {
            Renderer[] renderers = AddFittedModel(root.transform, MissileModelPath, MissileLength, 0f,
                TexturedMaterial(FxFolder + "/HoverWakamo_Missile.mat", MissileTexturePath, Color.white), true);
            if (renderers.Length == 0) Debug.LogWarning("[HoverWakamoPrefabBuilder] 飛彈模型沒有網格 " + MissileModelPath);
            return PrefabUtility.SaveAsPrefabAsset(root, MissilePath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 模型放進一個 "Model" 子物件：最大邊縮放到 size，底部貼齊 height (alongZ = 最長邊轉到 +Z，中心對齊原點)
    internal static Renderer[] AddFittedModel(Transform parent, string modelPath, float size, float height, Material material, bool alongZ = false, Vector3 modelEuler = default)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        GameObject holder = new GameObject("Model");
        holder.transform.SetParent(parent, false);
        if (asset == null)
        {
            Debug.LogWarning("[HoverWakamoPrefabBuilder] 找不到模型 " + modelPath);
            return new Renderer[0];
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        instance.transform.SetParent(holder.transform, false);
        instance.transform.localRotation = Quaternion.Euler(modelEuler);
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
        }

        Bounds bounds = RendererBounds(instance);
        if (alongZ)
        {
            Vector3 extents = bounds.size;
            if (extents.x >= extents.y && extents.x >= extents.z) instance.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            else if (extents.y >= extents.x && extents.y >= extents.z) instance.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            bounds = RendererBounds(instance);
        }

        float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        float scale = largest > 0.0001f ? size / largest : 1f;
        holder.transform.localScale = Vector3.one * scale;
        Vector3 offset = alongZ ? -bounds.center : new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        instance.transform.localPosition += offset;
        holder.transform.localPosition = new Vector3(0f, height, 0f);
        return renderers;
    }

    private static Bounds RendererBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(target.transform.position, Vector3.one);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        bounds.center -= target.transform.position;
        return bounds;
    }

    internal static Material TexturedMaterial(string path, string texturePath, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetTexture("_BaseMap", texturePath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath) : null);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // 動作都由程式 CrossFade 切換 (倒地也是大腦直接切到 Death)；保留 Death 觸發給其他用途
    private static AnimatorController BuildController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);
        foreach (AnimatorStateTransition anyTransition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(anyTransition);
        while (controller.parameters.Length > 0) controller.RemoveParameter(0);
        controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

        machine.defaultState = AddState(machine, "Idle", "CH0175_Normal_Idle");
        AddState(machine, "Attack", "CH0175_Normal_Attack_Ing");
        AddState(machine, "Exs", "CH0175_Exs");
        AddState(machine, "Panic", "CH0175_Vital_Panic");
        // 溢傷機制開場的爆氣演出
        AddState(machine, "Callsign", "CH0175_Normal_Callsign");
        // 倒地後抓住 Apache 的繩梯被吊走
        AddState(machine, "Retreat", "CH0175_Vital_Retreat");

        AnimationClip deathSource = FindClip("CH0175_Vital_Death");
        if (deathSource != null)
        {
            AnimatorState death = machine.AddState("Death");
            death.motion = AnimationClipCopies.CreateNonLoopingCopy(deathSource, DeathClipCopyPath);
            AnimatorStateTransition toDeath = machine.AddAnyStateTransition(death);
            toDeath.hasExitTime = false;
            toDeath.hasFixedDuration = true;
            toDeath.duration = 0.15f;
            toDeath.canTransitionToSelf = false;
            toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, string clipName)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = FindClip(clipName);
        return state;
    }

    private static AnimationClip FindClip(string name)
    {
        return PerorozillaSummonBuilder.FindClip(ModelPath, name);
    }

    // 戰鬥場景的玩家掛上 buff / debuff 倍率 (射擊、彈匣、移動都會讀)
    private static void WireGameScene()
    {
        Scene scene = SceneManager.GetSceneByPath(GameScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[HoverWakamoPrefabBuilder] 戰鬥場景有未儲存的修改，沒有幫玩家掛上 PlayerStatModifiers；請存檔後再執行一次");
            return;
        }

        if (!wasOpen) scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Additive);
        PlayerHealth player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (player == null) player = root.GetComponentInChildren<PlayerHealth>(true);
        }

        if (player == null) Debug.LogWarning("[HoverWakamoPrefabBuilder] 戰鬥場景找不到玩家 (PlayerHealth)");
        else if (player.GetComponent<PlayerStatModifiers>() == null)
        {
            player.gameObject.AddComponent<PlayerStatModifiers>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    // 選角畫面的 Boss 選項重新抓 Profile (原本 HoverCraft 還沒有 Profile，是空的)
    private static void WireSelectScene()
    {
        Scene scene = SceneManager.GetSceneByPath(SelectScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[HoverWakamoPrefabBuilder] 選角場景有未儲存的修改，沒有接上 HoverCraft；請存檔後再執行一次");
            return;
        }

        if (!System.IO.File.Exists(SelectScenePath)) return;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(SelectScenePath, OpenSceneMode.Additive);
        CharacterSelectScreen screen = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (screen == null) screen = root.GetComponentInChildren<CharacterSelectScreen>(true);
        }

        if (screen != null)
        {
            FieldInfo field = typeof(CharacterSelectScreen).GetField("bossOptions", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(screen, CharacterSelectBuilder.CreateBossOptions());
            EditorUtility.SetDirty(screen);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    // Wakamo 的紅色子彈 (第一階段、氣墊船上的 Wakamo 共用)
    internal static void ConfigureShooter(SerializedObject s)
    {
        s.FindProperty("damage").intValue = 3;
        s.FindProperty("shotPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ShotPrefabPath);
        s.FindProperty("widthScale").floatValue = ShotWidthScale;
        s.FindProperty("color").colorValue = ShotRed;
        s.FindProperty("trailPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(WakamoFxBuilder.EmpoweredTrailPath);
        s.FindProperty("trailScale").floatValue = TrailScale;
        SetSound(s, "fireSound", ShotSoundPath, 0.5f, 0.04f);
    }

    internal static void SetSound(SerializedObject settings, string field, string clipPath, float volume, float minInterval)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        if (clip == null) Debug.LogWarning("[HoverWakamoPrefabBuilder] 找不到音效 " + clipPath);
        SerializedProperty sound = settings.FindProperty(field);
        sound.FindPropertyRelative("clip").objectReferenceValue = clip;
        sound.FindPropertyRelative("volume").floatValue = volume;
        sound.FindPropertyRelative("minInterval").floatValue = minInterval;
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
