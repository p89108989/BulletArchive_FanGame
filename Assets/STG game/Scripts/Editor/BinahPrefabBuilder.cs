#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// 建立第二隻 Boss「Binah」的 Prefab (Tools/STG/Build Boss Binah)：模型、動畫、血量、受擊閃白、死亡演出，
// 以及例行換位 (BinahSplashAttack：每次長條光炮後，潛入 → 地底龍車 BinahDragonCharge → 竄出)、光炮特殊機制 (BinahCannonMechanic，血量每 25% 一次)、
// 共用的換位 (BinahReposition：Move_Start 潛入 / Move_End 竄出) 與沙堆 (BinahDuneField，最多 3 個)、程式頭部轉向 (BinahHeadAim)、
// 普通攻擊 (能量球，散落的落地散開子彈)、三條長條光炮、獨立排程的尾巴攻擊 (BinahTailSpawner)。
// Binah 的模型只有頭與一段身體 (從地面竄出的造型)，根物件放在地面高度，身體從原點往上長
public static class BinahPrefabBuilder
{
    private const string ModelPath = "Assets/STG game/resources/model/Boss_Binah/bundles/Assets/_MX/AddressableAsset/Character/Binah_Original/Binah_Original.glb";
    private const string OutputFolder = "Assets/STG game/resources/prefab";
    public const string PrefabPath = OutputFolder + "/Boss_Binah.prefab";
    private const string ControllerPath = OutputFolder + "/Boss_Binah.controller";
    private const string DeathClipCopyPath = OutputFolder + "/Boss_Binah_Death_Once.anim";

    private const string DeathClipName = "Binah_Original_Vital_Death";

    // 原始模型約 22 m 高；5 倍約 110 m，竄出時在場地外圍看得出巨大
    public const float ModelScale = 5f;
    private const int BossMaxHealth = 1000;

    // 受擊判定 (未縮放的模型座標)：頭與竄出地面的身體
    private static readonly Vector3 BodyColliderCenter = new Vector3(0f, 11f, 0f);
    private static readonly Vector3 BodyColliderSize = new Vector3(7f, 22f, 10f);

    // 退場：根物件在水面高度，整隻沉下去；用細緻水霧 (不用 Perorozilla 的卡通煙塵)，水霧本身已是 Binah 的大小
    private const float SinkDistance = 150f;
    private static readonly Vector3 SmokeCenterOffset = new Vector3(0f, 5f, 0f);
    private static readonly Vector3 SmokeAreaExtents = new Vector3(15f, 3f, 15f);
    private const float SmokeScale = 1f;

    // 光炮特殊機制：回到的中間位置 (= BossProfile 的生成位置) 與用到的骨骼
    private static readonly Vector3 CenterPosition = new Vector3(-50f, -5f, -15f);
    private const string NeckBone = "Bone_Neck";
    private const string HeadBone = "Bone_Head";
    private const string MuzzleBone = "Fire_01";
    // 張嘴：上顎 (帶眼睛與角的 Head_cap_01) 往上掀；下顎那兩根 JAW 骨骼轉了沒有明顯效果
    private static readonly string[] JawBones = { "Head_cap_01" };
    private static readonly float[] JawOpenAngles = { -35f };
    private static readonly Vector3 JawLocalAxis = new Vector3(0f, 0f, 1f);

    // 換位動畫的播放速度與對應的等待時間：
    // Move_Start 5.33 秒 ×1.5 倍速 → 約 3.6 秒整隻潛入；Move_End 4.67 秒 ×1.2 倍速 → 約 0.5 秒探出地面、再 3.2 秒回到 Idle
    private const float MoveStartSpeed = 1.5f;
    private const float MoveEndSpeed = 1.2f;
    private const float DiveDuration = 3.6f;
    private const float EmergeDelay = 0.5f;
    private const float SettleDuration = 3.2f;

    // 例行換位潑沙：可以換到的三個位置 (場地遠側中間、左側、右側，地板範圍 X -109 ~ 7.3、Z -9 ~ 88.5)，都面向場地
    private static readonly Vector3[] SpotPositions =
    {
        new Vector3(-50f, -5f, -15f),
        new Vector3(-128f, -5f, 40f),
        new Vector3(25f, -5f, 40f),
    };
    private static readonly float[] SpotYaws = { 0f, 90f, -90f };
    // 使用者 2026-12-09：換位要更頻繁 → 每打完一次長條光炮就換位 (長條光炮的計時在換位期間暫停，中間留時間給普通攻擊)
    private const int BeamsPerRelocation = 1;
    private const float LaneBeamInterval = 8f;
    private const int LaneBeamCount = 3;
    private const float LaneBeamSpread = 30f;

    // 整個場地 (地板) 的範圍 X -109 ~ 7.3、Z -9 ~ 88.5
    private static readonly Vector2 FieldMin = new Vector2(-109f, -9f);
    private static readonly Vector2 FieldMax = new Vector2(7.3f, 88.5f);

    // 龍車：3~4 次合計覆蓋八成場地 (使用者 2026-12-09)；路線寬 = 身體粗細 (模型約 5.7 m 寬 × 5 倍)
    private const int DragonMinCharges = 3;
    private const int DragonMaxCharges = 4;
    private const float DragonCoverage = 0.8f;
    private const float DragonLaneWidth = 28f;
    private const int DragonDamage = 4;
    private const string MoveIngClipName = "Binah_Original_Move_Ing";
    private const string HeadEndBone = "Bone_Head_End";
    private const string BodyEndBone = "Bone_Body_End";
    // 衝刺像鯊魚 (使用者 2026-12-09)：頭頂端 (Bone_Head_End) 離地這麼高，身體從頭往後以這個俯角斜斜潛進地底，
    // 只露出頭部，Move_Ing 末端破圖的部分埋在地下
    private const float DragonHeadHeight = 11f;
    private const float DragonDivePitch = 26f;

    // 光炮清場：破壞煙塵從場地一側推到另一側的時間 (秒)
    private const float CannonClearDuration = 1.4f;
    // 身體翻轉 (繞衝刺方向)，讓頭頂朝上
    private const float DragonRoll = 0f;

    // 尾巴：每 10 秒檢查一次，場上沒有才生成
    private const float TailCheckInterval = 20f;
    // 尾巴死亡煙塵 (噴 0.6 秒、粒子飄 1.4~2.2 秒) 變淡時才堆沙堆
    private const float TailDuneDelay = 1.8f;
    private const string TailWarningPrefabPath = OutputFolder + "/Boss_LaserWarning.prefab";

    // 普通攻擊 (吐能量球，沿用 Perorozilla 的 BossDebrisAttack)：Normal_Attack 4.67 秒 ×1.6 倍速 ≈ 2.9 秒，每 3 秒一次
    private const float NormalAttackSpeed = 1.6f;
    private const float NormalAttackInterval = 3f;
    private const float NormalAttackSpitDelay = 1f;
    private const float NormalAttackDuration = 2.9f;
    private const float NormalAttackFirstDelay = 4f;
    private const string EnergyBallStrikePrefabPath = "Assets/STG game/resources/prefab/AreaStrike.prefab";
    // 三顆能量球：一顆瞄準玩家 (不散開)、另外兩顆落在離玩家遠一點的地方並散開 6~8 發子彈；落地機率掉能量道具箱 (與 Perorozilla 的石塊同機率)
    private static readonly Vector2 EnergyBallSpread = new Vector2(25f, 40f);
    private static readonly Vector2 EnergyBallAreaMin = new Vector2(-100f, -2f);
    private static readonly Vector2 EnergyBallAreaMax = new Vector2(0f, 82f);
    private const string BurstBulletPrefabPath = OutputFolder + "/EnemyBullet_SM05.prefab";

    [MenuItem("Tools/STG/Build Boss Binah")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[BinahPrefabBuilder] 請先離開 Play Mode 再執行。");
            return;
        }

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            Debug.LogError("[BinahPrefabBuilder] 找不到模型 " + ModelPath);
            return;
        }

        WaterFxBuilder.BuildAll();
        GameObject dunePrefab = BinahCannonFxBuilder.BuildDunePrefab();
        AnimatorController controller = BuildController();
        GameObject root = new GameObject("Boss_Binah");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * ModelScale;
            model.layer = LayerMask.NameToLayer("Enemy");
            PerorozillaSummonBuilder.ApplyMatteMaterials(model, "Boss_Binah");

            Animator animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            // 模型很大，部分骨骼離開畫面時也要繼續動畫，避免被裁切後姿勢凍結
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Trigger：只給玩家攻擊判定用，不推擠玩家
            BoxCollider collider = model.AddComponent<BoxCollider>();
            collider.center = BodyColliderCenter;
            collider.size = BodyColliderSize;
            collider.isTrigger = true;

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            root.AddComponent<EnemyHitFlash>();
            SerializedObject serialized = new SerializedObject(health);
            serialized.FindProperty("maxHealth").intValue = BossMaxHealth;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            BossDeathPerformance death = root.AddComponent<BossDeathPerformance>();
            SerializedObject deathSerialized = new SerializedObject(death);
            deathSerialized.FindProperty("animator").objectReferenceValue = animator;
            AnimationClip deathClip = FindClip(DeathClipName);
            if (deathClip != null) deathSerialized.FindProperty("deathAnimationDuration").floatValue = deathClip.length;
            deathSerialized.FindProperty("sinkDistance").floatValue = SinkDistance;
            deathSerialized.FindProperty("vanishSmokePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(WaterFxBuilder.FineSmokePrefabPath);
            deathSerialized.FindProperty("smokeCenterOffset").vector3Value = SmokeCenterOffset;
            deathSerialized.FindProperty("smokeAreaExtents").vector3Value = SmokeAreaExtents;
            deathSerialized.FindProperty("smokeScale").floatValue = SmokeScale;
            deathSerialized.ApplyModifiedPropertiesWithoutUndo();

            AddCannonMechanic(root, model.transform, animator, dunePrefab);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("[BinahPrefabBuilder] 已建立 " + PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void AddCannonMechanic(GameObject root, Transform model, Animator animator, GameObject dunePrefab)
    {
        Transform muzzle = FindChild(model, MuzzleBone);

        BinahHeadAim headAim = root.AddComponent<BinahHeadAim>();
        SerializedObject aimSerialized = new SerializedObject(headAim);
        aimSerialized.FindProperty("neck").objectReferenceValue = FindChild(model, NeckBone);
        aimSerialized.FindProperty("head").objectReferenceValue = FindChild(model, HeadBone);
        aimSerialized.FindProperty("muzzle").objectReferenceValue = muzzle;
        SerializedProperty jaws = aimSerialized.FindProperty("jaws");
        jaws.arraySize = JawBones.Length;
        for (int i = 0; i < JawBones.Length; i++) jaws.GetArrayElementAtIndex(i).objectReferenceValue = FindChild(model, JawBones[i]);
        SerializedProperty jawAngles = aimSerialized.FindProperty("jawOpenAngles");
        jawAngles.arraySize = JawOpenAngles.Length;
        for (int i = 0; i < JawOpenAngles.Length; i++) jawAngles.GetArrayElementAtIndex(i).floatValue = JawOpenAngles[i];
        aimSerialized.FindProperty("jawLocalAxis").vector3Value = JawLocalAxis;
        aimSerialized.ApplyModifiedPropertiesWithoutUndo();

        BinahReposition reposition = root.AddComponent<BinahReposition>();
        SerializedObject repositionSerialized = new SerializedObject(reposition);
        repositionSerialized.FindProperty("animator").objectReferenceValue = animator;
        repositionSerialized.FindProperty("diveDuration").floatValue = DiveDuration;
        repositionSerialized.FindProperty("emergeDelay").floatValue = EmergeDelay;
        repositionSerialized.FindProperty("settleDuration").floatValue = SettleDuration;
        repositionSerialized.FindProperty("splashPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(WaterFxBuilder.SandSplashPrefabPath);
        repositionSerialized.ApplyModifiedPropertiesWithoutUndo();

        BinahDuneField duneField = root.AddComponent<BinahDuneField>();
        SerializedObject duneSerialized = new SerializedObject(duneField);
        duneSerialized.FindProperty("dunePrefab").objectReferenceValue = dunePrefab;
        duneSerialized.ApplyModifiedPropertiesWithoutUndo();

        BinahCannonMechanic mechanic = root.AddComponent<BinahCannonMechanic>();
        SerializedObject serialized = new SerializedObject(mechanic);
        serialized.FindProperty("animator").objectReferenceValue = animator;
        serialized.FindProperty("muzzle").objectReferenceValue = muzzle;
        serialized.FindProperty("headAim").objectReferenceValue = headAim;
        serialized.FindProperty("centerPosition").vector3Value = CenterPosition;
        serialized.FindProperty("reposition").objectReferenceValue = reposition;
        serialized.FindProperty("duneField").objectReferenceValue = duneField;
        serialized.FindProperty("quicksand").objectReferenceValue = BinahCannonFxBuilder.CreateQuicksand(root.transform, CenterPosition);
        serialized.FindProperty("chargeWarning").objectReferenceValue = BinahCannonFxBuilder.CreateWarning(root.transform, CenterPosition);
        serialized.FindProperty("beamEffect").objectReferenceValue = BinahCannonFxBuilder.CreateBeam(root.transform);
        serialized.FindProperty("chargeFill").objectReferenceValue = BinahCannonFxBuilder.CreateChargeFill(root.transform, CenterPosition);
        if (muzzle != null) serialized.FindProperty("chargeEffect").objectReferenceValue = BinahCannonFxBuilder.CreateChargeOrb(muzzle);
        serialized.FindProperty("chargeGlowScale").vector2Value = new Vector2(0.4f, 3f);
        // 光炮不只白光：發射時整個場地冒煙，打完後破壞煙塵從 Binah 那側依序推過場地、打碎沙丘 (清場)
        serialized.FindProperty("beamSmoke").objectReferenceValue = BinahCannonFxBuilder.CreateBeamSmoke(root.transform, FieldMin, FieldMax);
        serialized.FindProperty("clearingDust").objectReferenceValue = BinahCannonFxBuilder.CreateClearingDust(root.transform, FieldMin, FieldMax);
        serialized.FindProperty("clearDuration").floatValue = CannonClearDuration;
        serialized.FindProperty("fieldMin").vector2Value = FieldMin;
        serialized.FindProperty("fieldMax").vector2Value = FieldMax;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        BinahLaneBeamAttack lane = AddNormalAttacks(root, muzzle, animator, headAim, reposition);
        BinahDragonCharge charge = AddDragonCharge(root, model);

        BinahSplashAttack splashAttack = root.AddComponent<BinahSplashAttack>();
        SerializedObject attackSerialized = new SerializedObject(splashAttack);
        attackSerialized.FindProperty("reposition").objectReferenceValue = reposition;
        attackSerialized.FindProperty("dragonCharge").objectReferenceValue = charge;
        attackSerialized.FindProperty("mechanic").objectReferenceValue = mechanic;
        attackSerialized.FindProperty("laneBeam").objectReferenceValue = lane;
        attackSerialized.FindProperty("beamsPerRelocation").intValue = BeamsPerRelocation;
        SerializedProperty spots = attackSerialized.FindProperty("spots");
        spots.arraySize = SpotPositions.Length;
        for (int i = 0; i < SpotPositions.Length; i++)
        {
            SerializedProperty spot = spots.GetArrayElementAtIndex(i);
            spot.FindPropertyRelative("position").vector3Value = SpotPositions[i];
            spot.FindPropertyRelative("yaw").floatValue = SpotYaws[i];
        }

        attackSerialized.ApplyModifiedPropertiesWithoutUndo();

        AddTailSpawner(root, duneField);
    }

    // 地底龍車：警示框 (最多 4 條，顯示時脫離 Binah 固定在地上)、頭部噴沙、Move_Ing 潛入姿勢轉成水平的模型擺法
    private static BinahDragonCharge AddDragonCharge(GameObject root, Transform model)
    {
        BinahDragonCharge charge = root.AddComponent<BinahDragonCharge>();
        SerializedObject serialized = new SerializedObject(charge);
        serialized.FindProperty("model").objectReferenceValue = model;
        // Move_Ing 很短，衝刺時定格 + 程式游動，不再重播 (重播像抽筋)
        serialized.FindProperty("animator").objectReferenceValue = model.GetComponent<Animator>();
        serialized.FindProperty("chargeStateName").stringValue = "MoveIng";
        SerializedProperty warnings = serialized.FindProperty("warnings");
        SerializedProperty fills = serialized.FindProperty("warningFills");
        warnings.arraySize = DragonMaxCharges;
        fills.arraySize = DragonMaxCharges;
        for (int i = 0; i < DragonMaxCharges; i++)
        {
            fills.GetArrayElementAtIndex(i).objectReferenceValue = BinahAttackFxBuilder.CreateLaneWarning(root.transform, out Transform warning, "DragonWarning_" + i);
            warnings.GetArrayElementAtIndex(i).objectReferenceValue = warning;
        }

        GameObject trail = BinahCannonFxBuilder.CreateSandTrail(root.transform);
        serialized.FindProperty("trailEffect").objectReferenceValue = trail;
        serialized.FindProperty("fieldMin").vector2Value = FieldMin;
        serialized.FindProperty("fieldMax").vector2Value = FieldMax;
        serialized.FindProperty("laneWidth").floatValue = DragonLaneWidth;
        serialized.FindProperty("minCharges").intValue = DragonMinCharges;
        serialized.FindProperty("maxCharges").intValue = DragonMaxCharges;
        serialized.FindProperty("targetCoverage").floatValue = DragonCoverage;
        serialized.FindProperty("damage").intValue = DragonDamage;
        if (ComputeChargePose(model, out Vector3 euler, out Vector3 offset, out float bodyLength, out float contactDistance))
        {
            serialized.FindProperty("chargeModelEuler").vector3Value = euler;
            serialized.FindProperty("chargeModelOffset").vector3Value = offset;
            serialized.FindProperty("bodyLength").floatValue = bodyLength;
            // 噴沙放在身體沒入沙面的地方 (頭部後方)，衝刺時沿路留下一道沙塵
            trail.transform.localPosition = new Vector3(0f, 0f, -contactDistance);
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        return charge;
    }

    // 取樣 Move_Ing (整隻頭朝下潛在地底) 的姿勢，算出衝刺時的模型旋轉與位置：先把身體轉成水平、頭朝 +Z，
    // 再往下俯 DragonDivePitch 度 (頭高、身體往後沒入地底)，頭頂端在根物件正上方 DragonHeadHeight 處；
    // contactDistance = 身體露出地面的部分最遠到頭部後方幾公尺 (= 入土處)
    private static bool ComputeChargePose(Transform model, out Vector3 euler, out Vector3 offset, out float bodyLength, out float contactDistance)
    {
        euler = Vector3.zero;
        offset = Vector3.zero;
        bodyLength = 0f;
        contactDistance = 0f;
        AnimationClip clip = FindClip(MoveIngClipName);
        Transform head = FindChild(model, HeadEndBone);
        Transform body = FindChild(model, BodyEndBone);
        if (clip == null || head == null || body == null) return false;

        Vector3 savedPosition = model.localPosition;
        Quaternion savedRotation = model.localRotation;
        model.localPosition = Vector3.zero;
        model.localRotation = Quaternion.identity;
        Transform root = model.parent;
        AnimationMode.StartAnimationMode();
        try
        {
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(model.gameObject, clip, 0f);
            AnimationMode.EndSampling();
            Vector3 headPoint = root.InverseTransformPoint(head.position);
            Vector3 bodyPoint = root.InverseTransformPoint(body.position);
            Vector3 axis = headPoint - bodyPoint;
            bodyLength = axis.magnitude;
            Quaternion level = Quaternion.AngleAxis(DragonRoll, Vector3.forward) * Quaternion.FromToRotation(axis.normalized, Vector3.forward);
            Quaternion rotation = Quaternion.Euler(-DragonDivePitch, 0f, 0f) * level;
            euler = rotation.eulerAngles;
            Vector3 headRotated = rotation * headPoint;
            offset = new Vector3(-headRotated.x, DragonHeadHeight - headRotated.y, -headRotated.z);
            contactDistance = ExposedLength(model, root, rotation, offset);
        }
        finally
        {
            AnimationMode.StopAnimationMode();
            model.localPosition = savedPosition;
            model.localRotation = savedRotation;
        }

        return true;
    }

    // 套上衝刺姿勢後烘焙身體網格，找出還在地面 (根物件高度) 以上、離頭部最遠的頂點在頭部後方多遠
    private static float ExposedLength(Transform model, Transform root, Quaternion rotation, Vector3 offset)
    {
        model.localRotation = rotation;
        model.localPosition = offset;
        float farthest = 0f;
        foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh baked = new Mesh();
            skin.BakeMesh(baked, false);
            Vector3[] vertices = baked.vertices;
            // BakeMesh 的頂點已含縮放：只套旋轉與位置
            Matrix4x4 toWorld = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 local = root.InverseTransformPoint(toWorld.MultiplyPoint3x4(vertices[i]));
                if (local.y > 0f) farthest = Mathf.Max(farthest, -local.z);
            }

            Object.DestroyImmediate(baked);
        }

        return farthest;
    }

    // 尾巴：與其他攻擊獨立排程，每 10 秒檢查一次；死掉時在原地堆沙堆
    private static void AddTailSpawner(GameObject root, BinahDuneField duneField)
    {
        BinahTail tail = BinahTailBuilder.Build();
        BinahTailSpawner spawner = root.AddComponent<BinahTailSpawner>();
        SerializedObject serialized = new SerializedObject(spawner);
        serialized.FindProperty("tailPrefab").objectReferenceValue = tail;
        serialized.FindProperty("warningPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GroundWarningCircle>(TailWarningPrefabPath);
        serialized.FindProperty("duneField").objectReferenceValue = duneField;
        serialized.FindProperty("checkInterval").floatValue = TailCheckInterval;
        serialized.FindProperty("duneDelay").floatValue = TailDuneDelay;
        // 尾巴放大到 3 倍 (根部粗約 9 m)，冒出前的紅圈也跟著放大
        serialized.FindProperty("warningRadius").floatValue = 14f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 普通攻擊 (能量球) 與長條光炮；兩者與換位、光炮機制共用攻擊使用權 (BossAttackGate)，同一時間只有一個
    private static BinahLaneBeamAttack AddNormalAttacks(GameObject root, Transform muzzle, Animator animator, BinahHeadAim headAim, BinahReposition reposition)
    {
        LandingBurst burst = root.AddComponent<LandingBurst>();
        SerializedObject burstSerialized = new SerializedObject(burst);
        burstSerialized.FindProperty("bulletPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BurstBulletPrefabPath);
        burstSerialized.FindProperty("bulletCount").vector2IntValue = new Vector2Int(10, 10);
        burstSerialized.ApplyModifiedPropertiesWithoutUndo();

        BossDebrisAttack energyBall = root.AddComponent<BossDebrisAttack>();
        SerializedObject ballSerialized = new SerializedObject(energyBall);
        ballSerialized.FindProperty("animator").objectReferenceValue = animator;
        ballSerialized.FindProperty("mouth").objectReferenceValue = muzzle;
        SerializedProperty projectiles = ballSerialized.FindProperty("debrisPrefabs");
        projectiles.arraySize = 1;
        projectiles.GetArrayElementAtIndex(0).objectReferenceValue = BinahAttackFxBuilder.BuildEnergyBall();
        ballSerialized.FindProperty("strikePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(EnergyBallStrikePrefabPath);
        ballSerialized.FindProperty("firstAttackDelay").floatValue = NormalAttackFirstDelay;
        ballSerialized.FindProperty("attackInterval").floatValue = NormalAttackInterval;
        ballSerialized.FindProperty("spitDelay").floatValue = NormalAttackSpitDelay;
        ballSerialized.FindProperty("attackDuration").floatValue = NormalAttackDuration;
        ballSerialized.FindProperty("debrisPerAttack").intValue = 3;
        ballSerialized.FindProperty("spreadDistance").vector2Value = EnergyBallSpread;
        ballSerialized.FindProperty("areaMin").vector2Value = EnergyBallAreaMin;
        ballSerialized.FindProperty("areaMax").vector2Value = EnergyBallAreaMax;
        ballSerialized.FindProperty("landingBurst").objectReferenceValue = burst;
        ballSerialized.FindProperty("itemBoxPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PerorozillaRedesignBuilder.EnergyBoxPath);
        ballSerialized.FindProperty("itemBoxChance").floatValue = PerorozillaRedesignBuilder.ItemBoxChance;
        ballSerialized.ApplyModifiedPropertiesWithoutUndo();

        BinahLaneBeamAttack lane = root.AddComponent<BinahLaneBeamAttack>();
        SerializedObject laneSerialized = new SerializedObject(lane);
        laneSerialized.FindProperty("headAim").objectReferenceValue = headAim;
        laneSerialized.FindProperty("muzzle").objectReferenceValue = muzzle;
        SerializedProperty warnings = laneSerialized.FindProperty("laneWarnings");
        SerializedProperty fills = laneSerialized.FindProperty("laneWarningFills");
        SerializedProperty beams = laneSerialized.FindProperty("beamEffects");
        warnings.arraySize = LaneBeamCount;
        fills.arraySize = LaneBeamCount;
        beams.arraySize = LaneBeamCount;
        for (int i = 0; i < LaneBeamCount; i++)
        {
            fills.GetArrayElementAtIndex(i).objectReferenceValue = BinahAttackFxBuilder.CreateLaneWarning(root.transform, out Transform laneWarning, "LaneWarning_" + i);
            warnings.GetArrayElementAtIndex(i).objectReferenceValue = laneWarning;
            beams.GetArrayElementAtIndex(i).objectReferenceValue = BinahAttackFxBuilder.CreateLaneBeam(root.transform, "LaneBeam_" + i);
        }

        laneSerialized.FindProperty("beamCount").intValue = LaneBeamCount;
        laneSerialized.FindProperty("beamSpread").floatValue = LaneBeamSpread;
        laneSerialized.FindProperty("interval").floatValue = LaneBeamInterval;
        laneSerialized.FindProperty("fieldMin").vector2Value = FieldMin;
        laneSerialized.FindProperty("fieldMax").vector2Value = FieldMax;
        laneSerialized.FindProperty("reposition").objectReferenceValue = reposition;
        laneSerialized.FindProperty("fireZonePrefab").objectReferenceValue = BinahAttackFxBuilder.BuildFireZone();
        laneSerialized.ApplyModifiedPropertiesWithoutUndo();
        return lane;
    }

    private static Transform FindChild(Transform root, string name)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name) return child;
        }

        Debug.LogError("[BinahPrefabBuilder] 找不到骨骼 " + name);
        return null;
    }

    // 動畫狀態；其他動畫先放成狀態 (由觸發器切入、播完回 Idle)，之後設計攻擊時直接使用：
    // MoveStart / MoveIng / MoveEnd = 竄出 → 移動 → 鑽回 (推測)，Attack = 普通攻擊，Groggy = 暈眩
    private static AnimatorController BuildController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);
        while (controller.parameters.Length > 0) controller.RemoveParameter(0);
        foreach (AnimatorStateTransition anyTransition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(anyTransition);
        foreach (string trigger in new[] { "Attack", "MoveStart", "MoveEnd", "Groggy", "Death" })
        {
            controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
        }

        AnimatorState idle = AddState(machine, "Idle", "Binah_Original_Idle");
        machine.defaultState = idle;

        AnimatorState attack = AddState(machine, "Attack", "Binah_Original_Normal_Attack");
        attack.speed = NormalAttackSpeed;
        AddTriggerTransition(idle, attack, "Attack");
        AddExitTransition(attack, idle, 0.25f);

        AnimatorState moveStart = AddState(machine, "MoveStart", "Binah_Original_Move_Start");
        AnimatorState moveIng = AddState(machine, "MoveIng", "Binah_Original_Move_Ing");
        AnimatorState moveEnd = AddState(machine, "MoveEnd", "Binah_Original_Move_End");
        // 換位：原速太慢 (潛入 5.3 秒 + 竄出 4.7 秒)，加快播放；BinahReposition 的等待時間依這兩個速度設定
        moveStart.speed = MoveStartSpeed;
        moveEnd.speed = MoveEndSpeed;
        AddTriggerTransition(idle, moveStart, "MoveStart");
        AddExitTransition(moveStart, moveIng, 0.1f);
        AddTriggerTransition(moveIng, moveEnd, "MoveEnd");
        // 潛入動作還沒播完就要竄出時 (等待時間比動畫短) 也能直接接上
        AddTriggerTransition(moveStart, moveEnd, "MoveEnd");
        AddExitTransition(moveEnd, idle, 0.2f);

        AnimatorState groggy = AddState(machine, "Groggy", "Binah_Original_Vital_Groggy");
        AddTriggerTransition(idle, groggy, "Groggy");
        AddExitTransition(groggy, idle, 0.25f);

        AnimationClip deathSource = FindClip(DeathClipName);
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

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, string clipName)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = FindClip(clipName);
        return state;
    }

    private static void AddTriggerTransition(AnimatorState from, AnimatorState to, string trigger)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0.2f;
        transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
    }

    // glb 內的動畫都是循環的，用離開時間在播完一次時接下一段
    private static void AddExitTransition(AnimatorState from, AnimatorState to, float duration)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = 0.97f;
        transition.hasFixedDuration = true;
        transition.duration = duration;
    }

    private static AnimationClip FindClip(string name)
    {
        return PerorozillaSummonBuilder.FindClip(ModelPath, name);
    }
}
#endif
