#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 建立盾兵 (Tools/STG/Build Shield Trooper)：
// 1. 動畫：同系列盾兵 (Droid_Yoheki_Shield) 的待機 / 移動 / 攻擊 / 死亡 .anim 複製到自己的資料夾 (設定循環，不改原始匯入檔)，建 Animator Controller
// 2. ShieldTrooper.prefab：黑市盾兵模型 (依待機姿勢量大小、縮放到 ModelHeight 高)、本體血量與碰撞、
//    能量盾 (寬 = 模型寬 × 2，左右各多 0.5 倍；自己的 40 血、不算擊殺)、地面扇形警示、開槍火光、音效
// 3. 戰鬥場景放 ShieldTrooperSpawner 並註冊到 CombatPhaseController。
// 戰鬥場景有未存的修改時只建 Prefab、不動場景；可重複執行
public static class ShieldTrooperBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/ShieldTrooper";
    private const string PrefabPath = Folder + "/ShieldTrooper.prefab";
    private const string FlashPath = Folder + "/ShieldTrooper_MuzzleFlash.prefab";
    private const string ControllerPath = Folder + "/ShieldTrooper.controller";
    private const string ModelRoot = "Assets/STG game/resources/model/Enemy_BlackMarket_Shield/";
    private const string ModelPath = ModelRoot + "bundles/Assets/_MX/AddressableAsset/Character/Droid_Blackmarket_Shield/Droid_Blackmarket_Shield.glb";
    private const string AnimFolder = ModelRoot + "UnityProject/ExportedProject/Assets/_MX/NPCs/Droid_Yoheki_Shield/Animation/";
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    // 反彈的子彈：複製砲台子彈 (彈體 + 光暈 + 光源) 另存一份，多一組紅色 (None) 外觀，不影響砲台的子彈
    private const string TurretBulletPrefabPath = "Assets/STG game/resources/prefab/EnemyBullet_SM05.prefab";
    private const string ReflectedBulletPath = Folder + "/ShieldTrooper_ReflectedBullet.prefab";
    private const string RedBodyMaterialPath = "Assets/STG game/resources/prefab/BulletPolarity/Bullet_Body_Red.mat";
    private static readonly Color ReflectedRed = new Color(1f, 0.12f, 0.08f);
    private const string ExplosionPrefabPath = "Assets/STG game/resources/prefab/EnemyExplosion.prefab";
    private const string LaneWarningMaterialPath = "Assets/STG game/resources/prefab/Tank/LaneWarning.mat";
    private const string FxFolder = "Assets/STG game/resources/prefab/HealPack/";
    private const string AudioFolder = "Assets/STG game/resources/Audio/";

    // 盾兵身高 (角色約 11m)：原本 9m 再放大 1.2 倍
    private const float ModelHeight = 10.8f;
    // 側併步 (螃蟹步)：頂盾站姿下雙腳本來就沿盾的方向前後站開，前腳往盾的方向跨出、後腳再跟上併攏
    private const string CrabStepPath = Folder + "/ShieldTrooper_CrabStep.anim";
    // 一個循環 (前腳跨一步 + 後腳跟一步) 的秒數，越大步伐越慢
    private const float CrabStepCycle = 1.4f;
    // 每步沿盾方向移動的距離 (m) 與抬腳高度 (m)
    // 每步沿盾方向移動的距離與抬腳高度，以腿長 (大腿根到腳踝) 的倍數表示，模型縮放不影響
    private const float CrabStepStride = 0.8f;
    private const float CrabStepLift = 0.35f;
    private const int CrabStepKeys = 24;
    private const float ShieldHealth = 40f;
    // 能量盾的厚度 (m)，碰撞框同厚
    private const float EnergyShieldThickness = 0.8f;
    private const int BodyHealth = 40;

    private static readonly (string state, string clip, bool loop)[] Clips =
    {
        ("Idle", "Droid_Yoheki_Shield_Normal_Idle", true),
        ("Move", "Droid_Yoheki_Shield_Move_Ing", true),
        ("Attack", "Droid_Yoheki_Shield_Normal_Attack_Ing", false),
        ("Death", "Droid_Yoheki_Shield_Vital_Death", false),
        // 技能的頂盾姿勢：盾在軀體正前方、正面朝前 (待機動作的盾在右前方且斜一邊)
        ("Guard", "Droid_Yoheki_Shield_Exs_Ing", true),
    };

    [MenuItem("Tools/STG/Build Shield Trooper")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "ShieldTrooper");

        AnimatorController controller = BuildController(out AnimationClip idle);
        GameObject flash = BuildMuzzleFlash();
        BuildPrefab(controller, idle, flash);
        AssetDatabase.SaveAssets();
        // 存檔時控制器會被重新載入，記憶體裡的 Prefab 還指著舊的控制器 (Animator 變成沒有控制器)；重新匯入 Prefab 取得正確參照
        AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        WireScene(prefab);
        Debug.Log("[ShieldTrooperBuilder] 已建立盾兵");
    }

    // ---- 動畫 ----

    private static AnimatorController BuildController(out AnimationClip idleClip)
    {
        AnimationClip[] clips = new AnimationClip[Clips.Length];
        for (int i = 0; i < Clips.Length; i++)
        {
            string target = Folder + "/" + Clips[i].clip + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(target) == null) AssetDatabase.CopyAsset(AnimFolder + Clips[i].clip + ".anim", target);
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(target);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = Clips[i].loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            clips[i] = clip;
        }

        // 動畫檔要在建控制器之前產生：控制器建好後再新增資產會讓 Prefab 上的控制器參照遺失
        AnimationClip crabStep = BuildCrabStepClip(clips[4]);
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        // 站著不動時也頂著盾 (idleClip 仍回傳待機動作，只拿來量模型大小)
        AnimatorState idle = machine.AddState("Idle");
        idle.motion = clips[4];
        AnimatorState move = machine.AddState("Move");
        move.motion = crabStep;
        AnimatorState attack = machine.AddState("Attack");
        attack.motion = clips[2];
        AnimatorState death = machine.AddState("Death");
        death.motion = clips[3];
        machine.defaultState = idle;

        Transition(idle, move, 0.1f).AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        Transition(move, idle, 0.1f).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
        AnimatorStateTransition toAttack = machine.AddAnyStateTransition(attack);
        toAttack.duration = 0.05f;
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        toAttack.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
        AnimatorStateTransition back = attack.AddTransition(idle);
        back.hasExitTime = true;
        back.exitTime = 0.95f;
        back.duration = 0.1f;
        AnimatorStateTransition toDeath = machine.AddAnyStateTransition(death);
        toDeath.duration = 0.1f;
        toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

        // 舉盾層：移動時 ShieldTrooper 把權重調到 1，腿以外 (身體、盾、槍) 改播頂盾姿勢，
        // 盾穩穩擋在軀體正前方，只有腳在走；權重 0 時完全不影響攻擊 / 死亡動畫
        AnimatorStateMachine upperMachine = new AnimatorStateMachine { name = "UpperBody", hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(upperMachine, controller);
        AnimatorState hold = upperMachine.AddState("HoldShield");
        hold.motion = clips[4];
        upperMachine.defaultState = hold;
        controller.AddLayer(new AnimatorControllerLayer
        {
            name = "UpperBody",
            stateMachine = upperMachine,
            avatarMask = BuildUpperBodyMask(),
            blendingMode = AnimatorLayerBlendingMode.Override,
            defaultWeight = 0f,
        });

        idleClip = clips[0];
        return controller;
    }

    // 側併步動畫：以頂盾姿勢 (guard 第 0 格) 為底，身體固定不動，雙腳用兩段 IK 沿著盾的方向 (模型 +Z) 跨步。
    // 前腳 (站姿中比較靠盾的那隻) 先跨出、後腳半個循環後跟上；腳著地時往後滑，配合身體往前推進。
    // 模型本身沒有側步動畫，所以在這裡產生
    private static AnimationClip BuildCrabStepClip(AnimationClip guard)
    {
        GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        try
        {
            Transform root = model.transform;
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Transform rig = FindDeep(root, "bone_root").parent;
            guard.SampleAnimation(rig.gameObject, 0f);

            Transform[] bones = rig.GetComponentsInChildren<Transform>(true);
            Vector3[] basePositions = new Vector3[bones.Length];
            Quaternion[] baseRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                basePositions[i] = bones[i].localPosition;
                baseRotations[i] = bones[i].localRotation;
            }

            Leg left = new Leg(FindDeep(rig, "Bip001 L Thigh"), FindDeep(rig, "Bip001 L Calf"), FindDeep(rig, "Bip001 L Foot"));
            Leg right = new Leg(FindDeep(rig, "Bip001 R Thigh"), FindDeep(rig, "Bip001 R Calf"), FindDeep(rig, "Bip001 R Foot"));
            Leg lead = right.BaseFoot.z >= left.BaseFoot.z ? right : left;
            Leg trail = lead == right ? left : right;
            float legLength = Mathf.Max(lead.Length, trail.Length);
            float stride = CrabStepStride * legLength;
            float lift = CrabStepLift * legLength;

            AnimationClip clip = new AnimationClip { name = "ShieldTrooper_CrabStep", frameRate = 30f };
            AnimationCurve[,] legCurves = new AnimationCurve[6, 4];
            Transform[] legBones = { lead.Thigh, lead.Calf, lead.Foot, trail.Thigh, trail.Calf, trail.Foot };
            for (int b = 0; b < 6; b++)
            {
                for (int c = 0; c < 4; c++) legCurves[b, c] = new AnimationCurve();
            }

            Quaternion[] previous = new Quaternion[6];
            for (int k = 0; k <= CrabStepKeys; k++)
            {
                float phase = (float)k / CrabStepKeys;
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i].localPosition = basePositions[i];
                    bones[i].localRotation = baseRotations[i];
                }

                lead.Solve(StepOffset(phase, stride, lift));
                trail.Solve(StepOffset(Mathf.Repeat(phase + 0.5f, 1f), stride, lift));
                float time = phase * CrabStepCycle;
                for (int b = 0; b < 6; b++)
                {
                    Quaternion q = legBones[b].localRotation;
                    if (k > 0 && Quaternion.Dot(q, previous[b]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    previous[b] = q;
                    legCurves[b, 0].AddKey(time, q.x);
                    legCurves[b, 1].AddKey(time, q.y);
                    legCurves[b, 2].AddKey(time, q.z);
                    legCurves[b, 3].AddKey(time, q.w);
                }
            }

            // 身體 (含腳趾等其他骨頭) 固定在頂盾姿勢
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == rig) continue;

                string path = AnimationUtility.CalculateTransformPath(bones[i], rig);
                int legIndex = System.Array.IndexOf(legBones, bones[i]);
                Quaternion r = baseRotations[i];
                Vector3 p = basePositions[i];
                SetCurve(clip, path, "m_LocalPosition.x", AnimationCurve.Constant(0f, CrabStepCycle, p.x));
                SetCurve(clip, path, "m_LocalPosition.y", AnimationCurve.Constant(0f, CrabStepCycle, p.y));
                SetCurve(clip, path, "m_LocalPosition.z", AnimationCurve.Constant(0f, CrabStepCycle, p.z));
                SetCurve(clip, path, "m_LocalRotation.x", legIndex >= 0 ? legCurves[legIndex, 0] : AnimationCurve.Constant(0f, CrabStepCycle, r.x));
                SetCurve(clip, path, "m_LocalRotation.y", legIndex >= 0 ? legCurves[legIndex, 1] : AnimationCurve.Constant(0f, CrabStepCycle, r.y));
                SetCurve(clip, path, "m_LocalRotation.z", legIndex >= 0 ? legCurves[legIndex, 2] : AnimationCurve.Constant(0f, CrabStepCycle, r.z));
                SetCurve(clip, path, "m_LocalRotation.w", legIndex >= 0 ? legCurves[legIndex, 3] : AnimationCurve.Constant(0f, CrabStepCycle, r.w));
            }

            clip.EnsureQuaternionContinuity();
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.DeleteAsset(CrabStepPath);
            AssetDatabase.CreateAsset(clip, CrabStepPath);
            return clip;
        }
        finally
        {
            Object.DestroyImmediate(model);
        }
    }

    // 一隻腳在循環 phase (0~1) 的位移 (模型座標)：前半段抬腳往前 (+Z) 跨，後半段著地往後滑回
    private static Vector3 StepOffset(float phase, float stride, float lift)
    {
        if (phase < 0.5f)
        {
            float s = phase / 0.5f;
            return new Vector3(0f, lift * Mathf.Sin(s * Mathf.PI), Mathf.Lerp(-0.5f, 0.5f, Mathf.SmoothStep(0f, 1f, s)) * stride);
        }

        return new Vector3(0f, 0f, Mathf.Lerp(0.5f, -0.5f, (phase - 0.5f) / 0.5f) * stride);
    }

    private static void SetCurve(AnimationClip clip, string path, string property, AnimationCurve curve)
    {
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
    }

    // 大腿-小腿-腳 的兩段 IK：腳踝移到目標點，膝蓋維持原本彎曲的方向，腳掌維持原本的角度 (平貼地面)
    private sealed class Leg
    {
        public readonly Transform Thigh;
        public readonly Transform Calf;
        public readonly Transform Foot;
        public readonly Vector3 BaseFoot;
        public readonly float Length;
        private readonly Vector3 baseKneeDirection;
        private readonly Quaternion baseFootRotation;
        private readonly float upperLength;
        private readonly float lowerLength;

        public Leg(Transform thigh, Transform calf, Transform foot)
        {
            Thigh = thigh;
            Calf = calf;
            Foot = foot;
            BaseFoot = foot.position;
            baseFootRotation = foot.rotation;
            upperLength = Vector3.Distance(thigh.position, calf.position);
            lowerLength = Vector3.Distance(calf.position, foot.position);
            Length = upperLength + lowerLength;
            Vector3 hipToFoot = (foot.position - thigh.position).normalized;
            baseKneeDirection = Vector3.ProjectOnPlane(calf.position - thigh.position, hipToFoot).normalized;
        }

        // 呼叫前骨頭需已回到基準姿勢
        public void Solve(Vector3 offset)
        {
            Vector3 hip = Thigh.position;
            Vector3 target = BaseFoot + offset;
            Vector3 toTarget = target - hip;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, Length - 0.001f);
            Vector3 direction = toTarget.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(baseKneeDirection, direction).normalized;
            float cosHip = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * upperLength * distance);
            float hipAngle = Mathf.Acos(Mathf.Clamp(cosHip, -1f, 1f));
            Vector3 knee = hip + direction * (upperLength * Mathf.Cos(hipAngle)) + bend * (upperLength * Mathf.Sin(hipAngle));

            Thigh.rotation = Quaternion.FromToRotation(Calf.position - hip, knee - hip) * Thigh.rotation;
            Calf.rotation = Quaternion.FromToRotation(Foot.position - Calf.position, hip + direction * distance - Calf.position) * Calf.rotation;
            Foot.rotation = baseFootRotation;
        }
    }

    // 雙腿 (Thigh 以下) 以外全部開啟的遮罩：移動動畫的身體會整個前傾、骨盆左右扭 (像在跑)，
    // 所以連根骨 (Bip001)、骨盆都改用待機姿勢，只留腿播移動動畫
    private static AvatarMask BuildUpperBodyMask()
    {
        string maskPath = Folder + "/ShieldTrooper_UpperBody.mask";
        AssetDatabase.DeleteAsset(maskPath);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Transform rig = FindDeep(model.transform, "bone_root").parent;
        Transform[] bones = rig.GetComponentsInChildren<Transform>(true);
        AvatarMask mask = new AvatarMask { transformCount = bones.Length - 1 };
        int index = 0;
        foreach (Transform bone in bones)
        {
            if (bone == rig) continue;

            mask.SetTransformPath(index, AnimationUtility.CalculateTransformPath(bone, rig));
            mask.SetTransformActive(index, IsUpperBody(bone));
            index++;
        }

        AssetDatabase.CreateAsset(mask, maskPath);
        return mask;
    }

    private static bool IsUpperBody(Transform bone)
    {
        for (Transform t = bone; t != null; t = t.parent)
        {
            if (t.name.Contains("Thigh")) return false;
        }

        return true;
    }

    private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, float duration)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = duration;
        return transition;
    }

    // ---- Prefab ----

    private static GameObject BuildPrefab(AnimatorController controller, AnimationClip idle, GameObject flash)
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        GameObject root = new GameObject("ShieldTrooper");
        root.layer = enemyLayer;

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        model.name = "Model";
        // 模型本身就面向 +Z (手上的實體盾在前)，和能量盾同一邊，不需要旋轉
        model.transform.SetParent(root.transform, false);
        // 動畫的路徑從 bone_root 開始：Animator 掛在 bone_root 的父物件上
        Transform rig = FindDeep(model.transform, "bone_root").parent;
        Animator animator = rig.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        // 依待機姿勢量大小 (綁定姿勢是 T-pose，寬度不準)
        idle.SampleAnimation(rig.gameObject, 0f);
        Bounds bounds = RendererBounds(model);
        float scale = ModelHeight / Mathf.Max(0.001f, bounds.size.y);
        model.transform.localScale = Vector3.one * scale;
        idle.SampleAnimation(rig.gameObject, 0f);
        bounds = RendererBounds(model);
        model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        bounds = RendererBounds(model);
        float width = bounds.size.x;
        float depth = bounds.size.z;

        CapsuleCollider body = root.AddComponent<CapsuleCollider>();
        body.isTrigger = true;
        body.radius = Mathf.Max(width, depth) * 0.35f;
        body.height = ModelHeight;
        body.center = Vector3.up * (ModelHeight * 0.5f);

        EnemyHealth health = root.AddComponent<EnemyHealth>();
        Set(health, ("maxHealth", BodyHealth));
        Sound(health, "hurtSound", "SFX_Common_Hit_Mech_Short_01", 0.35f, 0.08f);
        Sound(health, "deathSound", "SFX_Obstacles_prop_Electronic_Explosion_03", 0.8f, 0.1f);

        Bounds physicalShield = PhysicalShieldBounds(root.transform, rig);
        EnergyShield shield = BuildShield(root.transform, width, physicalShield, enemyLayer);
        ConeWarning cone = BuildConeWarning(root.transform);

        Transform muzzle = FindDeep(model.transform, "fire_01");
        ShieldTrooper trooper = root.AddComponent<ShieldTrooper>();
        Set(trooper, ("shield", shield), ("animator", animator), ("coneWarning", cone), ("muzzle", muzzle), ("muzzleFlashPrefab", flash),
            ("deathEffectPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath)));
        Sound(trooper, "fireSound", "SFX_Common_SG_01", 0.7f, 0f);

        // 特殊敵人：被打倒時掉無人機轟炸的次數道具 (道具由 DroneStrikeBuilder 建立)
        GameObject chargePickup = AssetDatabase.LoadAssetAtPath<GameObject>(DroneStrikeBuilder.PickupPath);
        if (chargePickup == null) Debug.LogWarning("[ShieldTrooperBuilder] 還沒有無人機次數道具，請執行 Tools/STG/Build Drone Strike");
        Set(root.AddComponent<DroneChargeDrop>(), ("pickupPrefab", chargePickup));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // 每次重新從砲台子彈複製，砲台子彈的調整會一起帶過來；紅色沿用藍 / 黃同一套光暈與光源設定，只換顏色
    private static GameObject BuildReflectedBullet()
    {
        AssetDatabase.DeleteAsset(ReflectedBulletPath);
        AssetDatabase.CopyAsset(TurretBulletPrefabPath, ReflectedBulletPath);
        GameObject root = PrefabUtility.LoadPrefabContents(ReflectedBulletPath);
        try
        {
            root.name = "ShieldTrooper_ReflectedBullet";
            SerializedObject visual = new SerializedObject(root.GetComponent<BulletPolarityVisual>());
            SerializedProperty styles = visual.FindProperty("styles");
            int index = styles.arraySize;
            styles.arraySize++;
            SerializedProperty red = styles.GetArrayElementAtIndex(index);
            red.FindPropertyRelative("polarity").enumValueIndex = (int)BulletPolarity.None;
            red.FindPropertyRelative("bodyMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(RedBodyMaterialPath);
            red.FindPropertyRelative("glowColor").colorValue = ReflectedRed;
            red.FindPropertyRelative("lightColor").colorValue = ReflectedRed;
            visual.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, ReflectedBulletPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // 頂盾姿勢 (移動 / 站立時的姿勢) 下，實體盾 (綁在 Bip001 Prop1 的頂點) 在 root 座標中的範圍
    private static Bounds PhysicalShieldBounds(Transform root, Transform rig)
    {
        AnimationClip guard = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "/" + Clips[4].clip + ".anim");
        guard.SampleAnimation(rig.gameObject, 0f);
        SkinnedMeshRenderer skin = rig.GetComponentInChildren<SkinnedMeshRenderer>();
        if (skin == null) skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
        Mesh baked = new Mesh();
        skin.BakeMesh(baked, true);
        Vector3[] vertices = baked.vertices;
        BoneWeight[] weights = skin.sharedMesh.boneWeights;
        Bounds bounds = new Bounds();
        bool any = false;
        for (int i = 0; i < vertices.Length; i++)
        {
            if (weights[i].weight0 < 0.5f || skin.bones[weights[i].boneIndex0].name != "Bip001 Prop1") continue;

            Vector3 point = root.InverseTransformPoint(skin.transform.TransformPoint(vertices[i]));
            if (any) bounds.Encapsulate(point);
            else bounds = new Bounds(point, Vector3.zero);
            any = true;
        }

        Object.DestroyImmediate(baked);
        return bounds;
    }

    // 能量盾：有厚度的盾板，背面貼在實體盾的正面、上下左右以實體盾為中心；寬 = 模型寬 × 2、高約身高的 85%
    private static EnergyShield BuildShield(Transform root, float modelWidth, Bounds physicalShield, int layer)
    {
        float width = modelWidth * 2f;
        float height = ModelHeight * 0.85f;
        GameObject shieldObject = new GameObject("EnergyShield");
        shieldObject.layer = layer;
        shieldObject.transform.SetParent(root, false);
        shieldObject.transform.localPosition = new Vector3(physicalShield.center.x, physicalShield.center.y, physicalShield.max.z + EnergyShieldThickness * 0.5f);
        BoxCollider collider = shieldObject.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        collider.size = new Vector3(width, height, EnergyShieldThickness);

        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "Panel";
        Object.DestroyImmediate(panel.GetComponent<Collider>());
        panel.layer = layer;
        panel.transform.SetParent(shieldObject.transform, false);
        panel.transform.localScale = new Vector3(width, height, EnergyShieldThickness);
        MeshRenderer renderer = panel.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = GetOrCreateMaterial(Folder + "/EnergyShieldPanel.mat", "STG/EnergyShieldPanel", null);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        EnemyHealth health = shieldObject.AddComponent<EnemyHealth>();
        Set(health, ("maxHealth", (int)ShieldHealth), ("countsAsKill", false));
        Sound(health, "hurtSound", "SFX_Common_Hit_Mech_Short_01", 0.3f, 0.08f);
        // 使用者 2026-12-08 指定 (BA 的 SFX_ScenarioEffect)
        Sound(health, "deathSound", "SE_Electric_04", 0.8f, 0f);

        EnergyShield shield = shieldObject.AddComponent<EnergyShield>();
        Set(shield, ("reflectedBulletPrefab", BuildReflectedBullet()));
        SerializedObject serialized = new SerializedObject(shield);
        SerializedProperty visuals = serialized.FindProperty("visuals");
        visuals.arraySize = 1;
        visuals.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Sound(shield, "reflectSound", "SFX_Common_Hit_Mech_Short_01", 0.5f, 0.08f);
        return shield;
    }

    // 地面扇形警示：沿用戰車警示的材質，紅色 (護盾擋不住)
    private static ConeWarning BuildConeWarning(Transform root)
    {
        GameObject go = new GameObject("ConeWarning");
        go.transform.SetParent(root, false);
        ConeWarning cone = go.AddComponent<ConeWarning>();
        Material source = AssetDatabase.LoadAssetAtPath<Material>(LaneWarningMaterialPath);
        Material area = GetOrCreateMaterial(Folder + "/ConeWarning_Area.mat", null, source);
        // 亮地板上要夠深才看得出來
        area.SetColor("_BaseColor", new Color(1f, 0.12f, 0.08f, 0.35f));
        Material fill = GetOrCreateMaterial(Folder + "/ConeWarning_Fill.mat", null, source);
        fill.SetColor("_BaseColor", new Color(1f, 0.05f, 0.03f, 0.65f));
        EditorUtility.SetDirty(area);
        EditorUtility.SetDirty(fill);
        Set(cone, ("areaMaterial", area), ("fillMaterial", fill));
        return cone;
    }

    // 開槍的火光：黃白色的閃光 + 往四周噴的火花 + 幾顆小星星，播完刪除
    private static GameObject BuildMuzzleFlash()
    {
        GameObject root = new GameObject("ShieldTrooper_MuzzleFlash");
        FxSpriteBurst burst = root.AddComponent<FxSpriteBurst>();
        SerializedObject settings = new SerializedObject(burst);
        SerializedProperty emitters = settings.FindProperty("emitters");
        emitters.arraySize = 2;
        Color flashYellow = new Color(1f, 0.85f, 0.3f, 1f);
        Emitter(emitters.GetArrayElementAtIndex(0), AssetDatabase.LoadAssetAtPath<Material>(FxFolder + "Fx_Glow.mat"), Color.white, flashYellow,
            1, 0f, 0.15f, Vector2.zero, 0f, Vector2.zero, Vector2.zero, 0f, new Vector2(7f, 7f), 1.4f, 0.03f, 0f, 0.2f);
        Emitter(emitters.GetArrayElementAtIndex(1), AssetDatabase.LoadAssetAtPath<Material>(FxFolder + "Fx_Spark.mat"), flashYellow, Color.white,
            8, 0f, 0.22f, new Vector2(0.3f, 0.8f), 0f, new Vector2(20f, 35f), new Vector2(-3f, 6f), 6f, new Vector2(2f, 3.5f), 0.3f, 0.03f, 0f, 0.4f);
        settings.FindProperty("finish").enumValueIndex = (int)FxSpriteBurst.Finish.Destroy;
        settings.ApplyModifiedPropertiesWithoutUndo();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FlashPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ---- 場景 ----

    private static void WireScene(GameObject prefab)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[ShieldTrooperBuilder] 戰鬥場景有未儲存的修改，只建立了 Prefab，沒有放生成器");
            return;
        }

        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        ShieldTrooperSpawner spawner = null;
        CombatPhaseController phase = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (spawner == null) spawner = root.GetComponentInChildren<ShieldTrooperSpawner>(true);
            if (phase == null) phase = root.GetComponentInChildren<CombatPhaseController>(true);
        }

        if (spawner == null)
        {
            GameObject go = new GameObject("ShieldTrooperSpawner");
            SceneManager.MoveGameObjectToScene(go, scene);
            spawner = go.AddComponent<ShieldTrooperSpawner>();
        }

        Set(spawner, ("trooperPrefab", prefab), ("spawnTimeRange", new Vector2(10f, 70f)));
        if (phase != null) AddListener(phase, spawner);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    private static void AddListener(CombatPhaseController phase, MonoBehaviour listener)
    {
        SerializedObject serialized = new SerializedObject(phase);
        SerializedProperty listeners = serialized.FindProperty("phaseListeners");
        for (int i = listeners.arraySize - 1; i >= 0; i--)
        {
            Object item = listeners.GetArrayElementAtIndex(i).objectReferenceValue;
            if (item == null || item == listener) listeners.DeleteArrayElementAtIndex(i);
        }

        listeners.arraySize++;
        listeners.GetArrayElementAtIndex(listeners.arraySize - 1).objectReferenceValue = listener;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---- 小工具 ----

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name) return t;
        }

        return null;
    }

    private static Bounds RendererBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static Material GetOrCreateMaterial(string path, string shaderName, Material copyFrom)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = copyFrom != null ? new Material(copyFrom) : new Material(Shader.Find(shaderName));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Sound(Object target, string field, string clipName, float volume, float minInterval)
    {
        AudioClip clip = null;
        foreach (string extension in new[] { ".wav", ".ogg", ".mp3" })
        {
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + clipName + extension);
            if (clip != null) break;
        }

        if (clip == null) Debug.LogWarning("[ShieldTrooperBuilder] 找不到音檔 " + clipName);
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty sound = serialized.FindProperty(field);
        sound.FindPropertyRelative("clip").objectReferenceValue = clip;
        sound.FindPropertyRelative("volume").floatValue = volume;
        sound.FindPropertyRelative("minInterval").floatValue = minInterval;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void Emitter(SerializedProperty emitter, Material material, Color colorA, Color colorB, int count, float delay, float lifetime,
        Vector2 radius, float height, Vector2 outward, Vector2 upward, float drag, Vector2 size, float endScale, float popTime, float spin, float fadeStart)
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
        emitter.FindPropertyRelative("gravity").floatValue = 0f;
        emitter.FindPropertyRelative("drag").floatValue = drag;
        emitter.FindPropertyRelative("startSize").vector2Value = size;
        emitter.FindPropertyRelative("endScale").floatValue = endScale;
        emitter.FindPropertyRelative("popTime").floatValue = popTime;
        emitter.FindPropertyRelative("spinSpeed").floatValue = spin;
        emitter.FindPropertyRelative("fadeStart").floatValue = fadeStart;
        emitter.FindPropertyRelative("erodeStart").floatValue = 1f;
        emitter.FindPropertyRelative("flatOnGround").boolValue = false;
    }

    private static void Set(Object target, params (string field, object value)[] values)
    {
        SerializedObject serialized = new SerializedObject(target);
        foreach ((string field, object value) in values)
        {
            SerializedProperty property = serialized.FindProperty(field);
            switch (value)
            {
                case Object reference: property.objectReferenceValue = reference; break;
                case null: property.objectReferenceValue = null; break;
                case float number: property.floatValue = number; break;
                case int whole: property.intValue = whole; break;
                case bool flag: property.boolValue = flag; break;
                case Vector2 vector: property.vector2Value = vector; break;
            }
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
