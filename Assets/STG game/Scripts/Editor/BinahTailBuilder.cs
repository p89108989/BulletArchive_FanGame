#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

// Binah 的尾巴 Prefab (由 BinahPrefabBuilder 呼叫)：
// 原始的 Binah_Original_Tail.glb 只有一個捲成鉤狀的靜態網格 (在本地 XY 平面上，沒有骨架、材質與動畫)，所以這裡：
// 1. 沿著尾巴的中心線綁一條骨骼鏈 (弧線部分依角度分段、尾端另外取幾段)，尾端兩側的刃鰭各一根骨骼 (可收合)，
//    算好每個頂點的權重 → 存成蒙皮網格
// 2. 用姿勢函式 (捲曲程度、根部傾角、左右擺動、刃鰭收合) 取樣成四段動畫：Appear (捲著、刃鰭收起冒出 → 伸直 → 張開刃鰭)、
//    Idle (末端左右輕晃)、Attack (像鞭子：根部先甩、尾端一節一節延遲跟上，最後尾端甩到地面)、Death (像 idle 晃一下 → 蜷曲起來 → 捲著沉入地底)
// 3. 套用 Binah 本體的材質 (同一張貼圖)、貼著尾巴外型的綠色護盾外皮 (與玩家護盾同一個效果)、破土揚沙、受擊判定、扇形警示與波沙
public static class BinahTailBuilder
{
    private const string TailModelPath = "Assets/STG game/resources/model/Boss_Binah/bundles/Assets/_MX/NPCs/Binah_Original/Model/Binah_Original_Tail.glb";
    private const string Folder = "Assets/STG game/resources/prefab/BinahFX";
    public const string PrefabPath = Folder + "/Binah_Tail.prefab";
    private const string MeshPath = Folder + "/Binah_Tail_Skinned.asset";
    private const string ControllerPath = Folder + "/Binah_Tail.controller";
    private const string ClipFolder = Folder + "/BinahTailClips";
    private const string BodyMaterialPath = "Assets/STG game/resources/prefab/Materials/Boss_Binah_Binah_Original.mat";
    private const string ChickenPrefabPath = "Assets/STG game/resources/prefab/Peroro_Minion.prefab";
    private const string ConeAreaMaterialPath = "Assets/STG game/resources/prefab/ShieldTrooper/ConeWarning_Area.mat";
    private const string ConeFillMaterialPath = "Assets/STG game/resources/prefab/ShieldTrooper/ConeWarning_Fill.mat";
    private const string DustMaterialPath = "Assets/STG game/resources/prefab/HealPack/Fx_Dust.mat";

    // 尾巴模型根部粗約 3.1 單位、與 Binah 身體末端同一個比例 (本體縮放 5 倍)。
    // 5 倍時伸直約 185 m (場地約 116 × 97 m、俯視攝影機高 66 m)，整條尾巴會穿出畫面，所以先取 3 倍 (伸直約 111 m、粗約 9 m)
    private const float TailScale = 3f;
    // 血量暫定和雞一樣 (使用者 2026-12-09)
    private const int TailHealth = 30;

    // ---- 中心線 (模型座標，尾巴捲在 XY 平面) ----
    // 弧線的圓心與角度範圍：根部在左下 (約 222°)，順時針繞過頂端到右下 (約 -44°)；尾端刀鰭在右下方 y < -11.5
    private static readonly Vector2 ArcCenter = new Vector2(-0.2f, -4.5f);
    private const float ArcStartAngle = 222f;
    private const float ArcSweep = 266f;
    private const int ArcSegments = 13;
    private const float TipStartY = -11.5f;
    private static readonly float[] TipBinEdges = { -11.5f, -14f, -16.5f, -18.5f };
    private static readonly Vector2 ArcRadiusRange = new Vector2(2.5f, 11f);

    // ---- 動畫 ----
    private const float SampleRate = 30f;
    private const float AppearLength = 1.6f;
    private const float IdleLength = 2.4f;
    private const float AttackLength = 1.4f;
    private const float DeathLength = 2.2f;
    // 死亡煙塵的噴發時間 (秒)；粒子再飄 1.4~2.2 秒才散
    private const float DeathDustDuration = 0.6f;
    // 鞭甩：根部 0 ~ WindupEnd 往後仰蓄力，WindupEnd ~ SlamEnd 往前甩到底；之後每往尾端一節延遲 WhipDelay 秒，
    // 所以尾端在 SlamEnd + (節數 - 1) × WhipDelay 才甩到地面 (BinahTail.slamTime 由此算出)
    private const float WindupEnd = 0.38f;
    private const float SlamEnd = 0.58f;
    private const float WhipDelay = 0.014f;
    // 甩到底時根部稍微壓過水平 (拍進沙裡的力道感)
    private const float SlamAngle = -2f;
    // 死亡時蜷曲的延遲 (根部先捲、尾端一節一節跟上)
    private const float CurlDelay = 0.012f;
    // 伸直時還留一點捲曲 (看起來像蛇尾，不是一根棍子)
    private const float IdleCurl = 0.12f;
    private const float StraightBaseAngle = 90f;
    // 冒出前 / 縮回後根部在地底多深 (模型單位)
    private const float HiddenDepth = 16f;
    // 平常根部埋在地下的深度 (世界公尺)：尾巴放大後太長，使用者在 Play Mode 往下調 37.2 m 才看得到刃尾 (2026-12-09)。
    // 拍擊時根部會竄回地面，尾巴才是拍在沙上，不會整條躺在地底
    private const float BuryDepthMeters = 37.2f;
    private const float BuryDepth = BuryDepthMeters / TailScale;
    // 死亡蜷曲時根部往上抬多少 (m)：根部埋在地下，原地捲起來整團都在沙面下看不到，抬起來捲曲的尾巴才露出沙面
    private const float DeathCurlLiftMeters = 25f;
    private const float IdleSwayAngle = 9f;
    private const float IdleSwayPhase = 0.55f;

    // ---- 刃鰭 ----
    // 尾端兩側往外張的刃鰭 (|z| > 2.5、y < -14.5)：支點在最後一根骨骼起點的左右兩側，繞骨骼本地 Y 往尾端方向收合
    private const float FinMinY = -14.2f;
    private const float FinPivotZ = 2f;
    private static readonly Vector2 FinBlendZ = new Vector2(1.8f, 2.6f);
    private const float FinFoldAngle = 55f;

    // ---- 拍擊 / 護盾 ----
    // 尾巴放大後拍下的範圍很長，扇形改窄一點，玩家往側邊閃得掉
    private const float WaveAngle = 30f;
    private const float WarningDuration = 1.2f;
    private const string RimMaterialPath = Folder + "/Binah_TailShieldRim_Green.mat";
    // 與玩家護盾 (ShieldRimBuilder) 同一個 STG/ShieldRim 效果，只換成綠色；尾巴粗很多，外皮往外推遠一點才看得到
    private static readonly Color RimGreen = new Color(0.1f, 0.85f, 0.25f, 1f);
    private const float RimInflate = 0.8f;

    private struct Pose
    {
        public float height;
        public float baseAngle;
        public float curl;
        public float sway;
        public float swayPhase;
        // 刃鰭收合程度 (0 = 張開，1 = 收起)
        public float fold;
    }

    public static BinahTail Build()
    {
        Mesh source = LoadSourceMesh();
        if (source == null)
        {
            Debug.LogError("[BinahTailBuilder] 找不到尾巴網格 " + TailModelPath);
            return null;
        }

        EnsureFolder(ClipFolder);
        List<Vector3> centerline = ExtractCenterline(source);
        int boneCount = centerline.Count - 1;
        float[] lengths = new float[boneCount];
        float[] bindAngles = new float[boneCount];
        Matrix4x4[] bindposes = new Matrix4x4[boneCount + 2];
        float straightLength = 0f;
        for (int k = 0; k < boneCount; k++)
        {
            Vector3 segment = centerline[k + 1] - centerline[k];
            lengths[k] = segment.magnitude;
            straightLength += lengths[k];
            bindAngles[k] = Mathf.Atan2(segment.y, segment.x) * Mathf.Rad2Deg;
            bindposes[k] = Matrix4x4.TRS(centerline[k], Quaternion.Euler(0f, 0f, bindAngles[k]), Vector3.one).inverse;
        }

        // 刃鰭骨骼：接在最後一根骨骼的起點左右兩側，方向與最後一根骨骼相同
        Matrix4x4 lastBone = Matrix4x4.TRS(centerline[boneCount - 1], Quaternion.Euler(0f, 0f, bindAngles[boneCount - 1]), Vector3.one);
        bindposes[boneCount] = (lastBone * Matrix4x4.Translate(new Vector3(0f, 0f, FinPivotZ))).inverse;
        bindposes[boneCount + 1] = (lastBone * Matrix4x4.Translate(new Vector3(0f, 0f, -FinPivotZ))).inverse;

        Mesh skinned = SaveSkinnedMesh(source, centerline, bindposes, boneCount);
        float slamTime = SlamEnd + (boneCount - 1) * WhipDelay;
        AnimatorController controller = BuildController(boneCount, bindAngles);
        return BuildPrefab(skinned, controller, lengths, bindAngles, straightLength, slamTime);
    }

    private static Mesh LoadSourceMesh()
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(TailModelPath))
        {
            if (asset is Mesh mesh) return mesh;
        }

        return null;
    }

    // 中心線：弧線部分依角度分段取每段頂點的平均位置；尾端 (刀鰭) 依高度分段取平均
    private static List<Vector3> ExtractCenterline(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        Vector2[] sums = new Vector2[ArcSegments + TipBinEdges.Length - 1];
        int[] counts = new int[sums.Length];
        float step = ArcSweep / ArcSegments;
        foreach (Vector3 vertex in vertices)
        {
            int bin;
            if (vertex.y < TipStartY && vertex.x > -2f)
            {
                bin = -1;
                for (int i = 0; i < TipBinEdges.Length - 1; i++)
                {
                    if (vertex.y <= TipBinEdges[i] && vertex.y > TipBinEdges[i + 1]) bin = ArcSegments + i;
                }

                if (bin < 0) bin = sums.Length - 1;
            }
            else
            {
                Vector2 offset = new Vector2(vertex.x, vertex.y) - ArcCenter;
                float radius = offset.magnitude;
                if (radius < ArcRadiusRange.x || radius > ArcRadiusRange.y) continue;

                float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
                float along = Mathf.Repeat(ArcStartAngle + 10f - angle, 360f) - 10f;
                bin = Mathf.Clamp(Mathf.FloorToInt(along / step), 0, ArcSegments - 1);
            }

            sums[bin] += new Vector2(vertex.x, vertex.y);
            counts[bin]++;
        }

        List<Vector3> points = new List<Vector3>();
        for (int i = 0; i < sums.Length; i++)
        {
            if (counts[i] == 0) continue;
            Vector2 average = sums[i] / counts[i];
            points.Add(new Vector3(average.x, average.y, 0f));
        }

        // 根部切面往外延伸半段，讓第一根骨骼從切面開始
        Vector3 first = points[0] - (points[1] - points[0]) * 0.5f;
        points.Insert(0, first);
        return points;
    }

    // 每個頂點投影到最近的中心線線段，依位置在相鄰兩根骨骼間線性分配權重；
    // 尾端往兩側張開的刃鰭再依離中心的距離漸漸交給刃鰭骨骼 (根部平滑過渡，不會裂開)
    private static Mesh SaveSkinnedMesh(Mesh source, List<Vector3> centerline, Matrix4x4[] bindposes, int boneCount)
    {
        Mesh mesh = Object.Instantiate(source);
        mesh.name = "Binah_Tail_Skinned";
        Vector3[] vertices = mesh.vertices;
        BoneWeight[] weights = new BoneWeight[vertices.Length];
        for (int v = 0; v < vertices.Length; v++)
        {
            Vector3 point = new Vector3(vertices[v].x, vertices[v].y, 0f);
            float best = float.MaxValue;
            float along = 0f;
            for (int k = 0; k < boneCount; k++)
            {
                Vector3 a = centerline[k];
                Vector3 segment = centerline[k + 1] - a;
                float t = Mathf.Clamp01(Vector3.Dot(point - a, segment) / segment.sqrMagnitude);
                float distance = (a + segment * t - point).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                along = k + t;
            }

            // 骨骼 k 的中心在 k + 0.5：在兩根骨骼中心之間線性混合
            float blend = Mathf.Clamp(along - 0.5f, 0f, boneCount - 1);
            int lower = Mathf.Min(Mathf.FloorToInt(blend), boneCount - 1);
            int upper = Mathf.Min(lower + 1, boneCount - 1);
            float upperWeight = blend - lower;
            float finWeight = vertices[v].y < FinMinY ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinBlendZ.x, FinBlendZ.y, Mathf.Abs(vertices[v].z))) : 0f;
            int fin = vertices[v].z > 0f ? boneCount : boneCount + 1;
            weights[v] = SortedWeight(lower, (1f - upperWeight) * (1f - finWeight), upper, upperWeight * (1f - finWeight), fin, finWeight);
        }

        // 先設 bindposes：權重的骨骼索引超出目前 bindposes 數量時會被丟掉
        mesh.bindposes = bindposes;
        mesh.boneWeights = weights;
        mesh.RecalculateBounds();

        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, MeshPath);
            return mesh;
        }

        // 保留 GUID，Prefab 的參照不會斷。CopySerialized 不會更新既有網格的蒙皮權重 (每頂點骨骼數變了時會留著舊的)，所以再明確寫入一次
        EditorUtility.CopySerialized(mesh, existing);
        existing.bindposes = bindposes;
        existing.boneWeights = weights;
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    // Unity 要求權重由大到小排列 (第一個是 0 時後面的影響會被忽略)，所以三個影響先排序再填入
    private static BoneWeight SortedWeight(int boneA, float weightA, int boneB, float weightB, int boneC, float weightC)
    {
        int[] bones = { boneA, boneB, boneC };
        float[] weights = { weightA, weightB, weightC };
        System.Array.Sort(weights, bones);
        return new BoneWeight
        {
            boneIndex0 = bones[2], weight0 = weights[2],
            boneIndex1 = bones[1], weight1 = weights[1],
            boneIndex2 = bones[0], weight2 = weights[0],
        };
    }

    // ---- 動畫 ----

    private static AnimatorController BuildController(int boneCount, float[] bindAngles)
    {
        AnimationClip appear = SaveClip("Binah_Tail_Appear", AppearLength, false, 0f, t => AppearPose(t, bindAngles[0]), boneCount, bindAngles);
        AnimationClip idle = SaveClip("Binah_Tail_Idle", IdleLength, true, 0f, IdlePose, boneCount, bindAngles);
        AnimationClip attack = SaveClip("Binah_Tail_Attack", AttackLength, false, WhipDelay, AttackPose, boneCount, bindAngles);
        AnimationClip death = SaveClip("Binah_Tail_Death", DeathLength, false, CurlDelay, t => DeathPose(t, bindAngles[0]), boneCount, bindAngles);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states) machine.RemoveState(child.state);
        foreach (AnimatorStateTransition transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
        while (controller.parameters.Length > 0) controller.RemoveParameter(0);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

        AnimatorState appearState = AddState(machine, "Appear", appear);
        AnimatorState idleState = AddState(machine, "Idle", idle);
        AnimatorState attackState = AddState(machine, "Attack", attack);
        AnimatorState deathState = AddState(machine, "Death", death);
        machine.defaultState = appearState;

        AddExit(appearState, idleState, 0.1f);
        AnimatorStateTransition toAttack = idleState.AddTransition(attackState);
        toAttack.hasExitTime = false;
        toAttack.hasFixedDuration = true;
        toAttack.duration = 0.05f;
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        AddExit(attackState, idleState, 0.15f);

        AnimatorStateTransition toDeath = machine.AddAnyStateTransition(deathState);
        toDeath.hasExitTime = false;
        toDeath.hasFixedDuration = true;
        toDeath.duration = 0.1f;
        toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = clip;
        return state;
    }

    private static void AddExit(AnimatorState from, AnimatorState to, float duration)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = 1f;
        transition.hasFixedDuration = true;
        transition.duration = duration;
    }

    // 捲著、刃鰭收起從地底冒出 (前 40%) → 伸直 (稍微過頭再回來) → 最後張開刃鰭
    private static Pose AppearPose(float time, float curledBase)
    {
        float u = time / AppearLength;
        if (u < 0.4f)
        {
            float rise = EaseOut(u / 0.4f);
            return new Pose { height = Mathf.Lerp(-HiddenDepth - BuryDepth, -BuryDepth, rise), baseAngle = curledBase, curl = 1f, fold = 1f };
        }

        float open = EaseOutBack(Mathf.Clamp01((u - 0.4f) / 0.38f));
        float spread = u < 0.78f ? 0f : EaseOutBack((u - 0.78f) / 0.22f);
        return new Pose
        {
            height = -BuryDepth,
            baseAngle = Mathf.LerpUnclamped(curledBase, StraightBaseAngle, open),
            curl = Mathf.LerpUnclamped(1f, IdleCurl, open),
            fold = 1f - spread,
        };
    }

    // 末端左右輕晃 (像蛇尾)：擺動幅度往尾端越來越大、相位一節一節往後傳；根部也微微前後擺，刃鰭跟著輕輕開合
    private static Pose IdlePose(float time)
    {
        float phase = time / IdleLength * Mathf.PI * 2f;
        return new Pose
        {
            height = -BuryDepth,
            baseAngle = StraightBaseAngle + Mathf.Sin(phase) * 3f,
            curl = IdleCurl + Mathf.Sin(phase + 1f) * 0.03f,
            sway = IdleSwayAngle,
            swayPhase = phase,
            fold = 0.04f * (1f + Mathf.Sin(phase * 2f)),
        };
    }

    // 根部的動作 (鞭甩的「手」)：往後仰蓄力、尾巴反拱 → 加速往前甩到貼地 → 微微彈起 → 回到伸直。
    // SaveClip 讓每往尾端一節晚 WhipDelay 秒照這條曲線走，所以根部先到、尾端被甩出去最後才拍到地面
    private static Pose AttackPose(float time)
    {
        const float settleEnd = 0.9f;
        if (time < WindupEnd)
        {
            float w = EaseOut(time / WindupEnd);
            return new Pose { height = -BuryDepth, baseAngle = Mathf.Lerp(StraightBaseAngle, 122f, w), curl = Mathf.Lerp(IdleCurl, -0.18f, w) };
        }

        if (time < SlamEnd)
        {
            float s = EaseIn((time - WindupEnd) / (SlamEnd - WindupEnd));
            // 甩下的同時根部竄出地面，尾巴貼著沙面拍下
            return new Pose { height = Mathf.Lerp(-BuryDepth, 0f, s), baseAngle = Mathf.Lerp(122f, SlamAngle, s), curl = Mathf.Lerp(-0.18f, 0f, s) };
        }

        // 拍到底後只往上回彈 (不再往下)，尾端最低點才會落在拍地那一刻
        if (time < settleEnd)
        {
            float settle = EaseOut((time - SlamEnd) / (settleEnd - SlamEnd));
            return new Pose { baseAngle = Mathf.Lerp(SlamAngle, 5f, settle), curl = 0f };
        }

        float r = EaseInOut((time - settleEnd) / (AttackLength - settleEnd));
        return new Pose { height = Mathf.Lerp(0f, -BuryDepth, r), baseAngle = Mathf.Lerp(5f, StraightBaseAngle, r), curl = Mathf.Lerp(0f, IdleCurl, r) };
    }

    // 前 40% 像 idle 一樣晃 (晃得稍大、像在掙扎) → 蜷曲起來、刃鰭收起 (回到冒出來時的捲曲姿勢，尾端稍晚跟上) → 捲著沉入地底
    private static Pose DeathPose(float time, float curledBase)
    {
        float u = time / DeathLength;
        float phase = time / IdleLength * Mathf.PI * 2f;
        float curlUp = EaseInOut(Mathf.Clamp01((u - 0.4f) / 0.26f));
        float sink = EaseIn(Mathf.Clamp01((u - 0.7f) / 0.3f));
        return new Pose
        {
            height = Mathf.Lerp(-BuryDepth + curlUp * DeathCurlLiftMeters / TailScale, -HiddenDepth - BuryDepth, sink),
            baseAngle = Mathf.Lerp(StraightBaseAngle + Mathf.Sin(phase) * 4f, curledBase, curlUp),
            curl = Mathf.Lerp(IdleCurl, 1f, curlUp),
            sway = IdleSwayAngle * 1.3f * (1f - curlUp),
            swayPhase = phase,
            fold = curlUp,
        };
    }

    // 依姿勢函式每 1/SampleRate 秒取樣一次，寫入每根骨骼 (含刃鰭) 的旋轉 (根骨骼另外有位置)。
    // chainDelay > 0 時第 k 節取 time - k × chainDelay 的姿勢 (鞭子 / 無力垂落那種一節一節傳下去的延遲)
    private static AnimationClip SaveClip(string name, float length, bool loop, float chainDelay, System.Func<float, Pose> pose, int boneCount, float[] bindAngles)
    {
        int frames = Mathf.CeilToInt(length * SampleRate);
        string[] paths = BonePaths(boneCount);
        int curveCount = paths.Length;
        AnimationCurve[,] rotation = new AnimationCurve[curveCount, 4];
        for (int b = 0; b < curveCount; b++)
        {
            for (int c = 0; c < 4; c++) rotation[b, c] = new AnimationCurve();
        }

        AnimationCurve rootY = new AnimationCurve();
        for (int f = 0; f <= frames; f++)
        {
            float time = Mathf.Min(length, f / SampleRate);
            float sampleTime = loop && f == frames ? 0f : time;
            System.Func<int, Pose> poseOf = bone => pose(Mathf.Max(0f, sampleTime - bone * chainDelay));
            Pose p = poseOf(0);
            rootY.AddKey(time, p.height);
            for (int b = 0; b < curveCount; b++)
            {
                Quaternion q = b < boneCount ? BoneRotation(b, boneCount, poseOf, bindAngles) : FinRotation(b == boneCount, poseOf(boneCount - 1));
                rotation[b, 0].AddKey(time, q.x);
                rotation[b, 1].AddKey(time, q.y);
                rotation[b, 2].AddKey(time, q.z);
                rotation[b, 3].AddKey(time, q.w);
            }
        }

        string path = ClipFolder + "/" + name + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = name };
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        clip.frameRate = SampleRate;
        string[] components = { "x", "y", "z", "w" };
        for (int b = 0; b < curveCount; b++)
        {
            for (int c = 0; c < 4; c++)
            {
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(paths[b], typeof(Transform), "m_LocalRotation." + components[c]), rotation[b, c]);
            }
        }

        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(paths[0], typeof(Transform), "m_LocalPosition.y"), rootY);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(paths[0], typeof(Transform), "m_LocalPosition.x"), AnimationCurve.Constant(0f, length, 0f));
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(paths[0], typeof(Transform), "m_LocalPosition.z"), AnimationCurve.Constant(0f, length, 0f));
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        clip.EnsureQuaternionContinuity();
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // 根骨骼：繞 Z 的傾角 (90 = 直立朝上)；其他骨骼：捲曲程度 × 原本模型的轉角 + 往尾端越大的左右擺動 (繞本地 Y)。
    // 有延遲時，第 k 節的絕對方向 = 第 k 節那個時間點的根部傾角，所以相對前一節要再補上兩者傾角的差
    private static Quaternion BoneRotation(int bone, int boneCount, System.Func<int, Pose> poseOf, float[] bindAngles)
    {
        Pose pose = poseOf(bone);
        if (bone == 0) return Quaternion.Euler(0f, 0f, pose.baseAngle);

        float lag = pose.baseAngle - poseOf(bone - 1).baseAngle;
        float bend = Mathf.DeltaAngle(bindAngles[bone - 1], bindAngles[bone]) * pose.curl + lag;
        float weight = Mathf.Pow((float)bone / (boneCount - 1), 1.5f);
        float sway = pose.sway * weight * Mathf.Sin(pose.swayPhase - bone * IdleSwayPhase);
        return Quaternion.Euler(0f, sway, bend);
    }

    // 刃鰭繞骨骼本地 Y 往尾端方向收合 (左側 +、右側 -)
    private static Quaternion FinRotation(bool left, Pose pose)
    {
        return Quaternion.Euler(0f, (left ? 1f : -1f) * FinFoldAngle * pose.fold, 0f);
    }

    // Bone_0 ~ Bone_n-1 一路往下接，最後一根底下再掛 Fin_L / Fin_R
    private static string[] BonePaths(int boneCount)
    {
        string[] paths = new string[boneCount + 2];
        string path = "Model";
        for (int b = 0; b < boneCount; b++)
        {
            path += "/Bone_" + b;
            paths[b] = path;
        }

        paths[boneCount] = path + "/Fin_L";
        paths[boneCount + 1] = path + "/Fin_R";
        return paths;
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    private static float EaseIn(float t) => t * t;
    private static float EaseInOut(float t) => t * t * (3f - 2f * t);

    private static float EaseOutBack(float t)
    {
        const float overshoot = 1.4f;
        float x = t - 1f;
        return 1f + (overshoot + 1f) * x * x * x + overshoot * x * x;
    }

    // ---- Prefab ----

    private static BinahTail BuildPrefab(Mesh skinned, AnimatorController controller, float[] lengths, float[] bindAngles, float straightLength, float slamTime)
    {
        GameObject root = new GameObject("Binah_Tail");
        try
        {
            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            GameObject model = new GameObject("Model");
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * TailScale;
            Transform[] bones = CreateBones(model.transform, lengths, bindAngles);

            SkinnedMeshRenderer skin = model.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = skinned;
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(BodyMaterialPath);
            skin.updateWhenOffscreen = true;
            skin.shadowCastingMode = ShadowCastingMode.On;

            // 受擊判定掛在根骨骼上：跟著尾巴冒出、拍下
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            GameObject hitBox = new GameObject("HitBox");
            hitBox.layer = enemyLayer;
            hitBox.transform.SetParent(bones[0], false);
            CapsuleCollider capsule = hitBox.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.direction = 0;
            capsule.height = straightLength * 0.9f;
            capsule.radius = 3.5f;
            capsule.center = new Vector3(straightLength * 0.45f, 0f, 0f);

            SkinnedMeshRenderer rim = CreateShieldRim(model.transform, skin);
            BinahCannonFxBuilder.CreateSandBurst(root.transform, "AppearDust", 10f, new Vector2(10f, 22f), 70, new Vector2(12f, 30f));
            ParticleSystem deathDust = CreateDeathDust(root.transform);

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            Set(health, "maxHealth", TailHealth);
            root.AddComponent<EnemyHitFlash>();
            ConfigureShield(root.AddComponent<ColorShield>(), rim);

            BinahTail tail = root.AddComponent<BinahTail>();
            SerializedObject serialized = new SerializedObject(tail);
            serialized.FindProperty("animator").objectReferenceValue = animator;
            serialized.FindProperty("coneWarning").objectReferenceValue = CreateConeWarning(root.transform);
            serialized.FindProperty("sandWave").objectReferenceValue = CreateSandWave(root.transform);
            serialized.FindProperty("deathDust").objectReferenceValue = deathDust;
            serialized.FindProperty("appearDuration").floatValue = AppearLength;
            serialized.FindProperty("attackDelay").floatValue = 2f;
            serialized.FindProperty("cooldown").floatValue = 5f;
            serialized.FindProperty("slamTime").floatValue = slamTime;
            serialized.FindProperty("warningDuration").floatValue = WarningDuration;
            serialized.FindProperty("waveAngle").floatValue = WaveAngle;
            serialized.FindProperty("deathDuration").floatValue = DeathLength;
            serialized.FindProperty("damage").intValue = 2;
            serialized.FindProperty("waveRange").floatValue = straightLength * TailScale + 10f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(false);
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath).GetComponent<BinahTail>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 骨骼鏈：Bone_0 在根部 (地面原點、直立)，之後每根接在前一根的 +X 末端；本地旋轉 = 原本模型的轉角 (綁定姿勢)
    private static Transform[] CreateBones(Transform model, float[] lengths, float[] bindAngles)
    {
        Transform[] bones = new Transform[lengths.Length];
        Transform parent = model;
        for (int b = 0; b < lengths.Length; b++)
        {
            Transform bone = new GameObject("Bone_" + b).transform;
            bone.SetParent(parent, false);
            bone.localPosition = b == 0 ? Vector3.zero : new Vector3(lengths[b - 1], 0f, 0f);
            bone.localRotation = b == 0 ? Quaternion.Euler(0f, 0f, StraightBaseAngle) : Quaternion.Euler(0f, 0f, Mathf.DeltaAngle(bindAngles[b - 1], bindAngles[b]) * IdleCurl);
            bones[b] = bone;
            parent = bone;
        }

        Transform finLeft = new GameObject("Fin_L").transform;
        finLeft.SetParent(parent, false);
        finLeft.localPosition = new Vector3(0f, 0f, FinPivotZ);
        Transform finRight = new GameObject("Fin_R").transform;
        finRight.SetParent(parent, false);
        finRight.localPosition = new Vector3(0f, 0f, -FinPivotZ);

        Transform[] all = new Transform[bones.Length + 2];
        bones.CopyTo(all, 0);
        all[bones.Length] = finLeft;
        all[bones.Length + 1] = finRight;
        return all;
    }

    // 綠盾外觀：跟玩家護盾一樣 (ShieldRimBuilder)，複製尾巴的蒙皮網格、共用同一副骨架，套 STG/ShieldRim 的發光外皮
    // 縮回地底時揚起的煙塵：比破土時大、飄得久，沙堆在煙塵散掉時冒出來 (BinahTailSpawner.duneDelay)；
    // 死亡時才播，播完自己刪除 (尾巴本體已經先被移除)
    private static ParticleSystem CreateDeathDust(Transform parent)
    {
        ParticleSystem dust = BinahCannonFxBuilder.CreateSandBurst(parent, "DeathDust", 12f, new Vector2(16f, 30f), 90, new Vector2(8f, 20f)).GetComponent<ParticleSystem>();
        ParticleSystem.MainModule main = dust.main;
        main.playOnAwake = false;
        main.duration = DeathDustDuration;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
        main.stopAction = ParticleSystemStopAction.Destroy;
        return dust;
    }

    private static SkinnedMeshRenderer CreateShieldRim(Transform model, SkinnedMeshRenderer body)
    {
        GameObject rimObject = new GameObject("ShieldRim");
        rimObject.transform.SetParent(model, false);
        SkinnedMeshRenderer rim = rimObject.AddComponent<SkinnedMeshRenderer>();
        rim.sharedMesh = body.sharedMesh;
        rim.bones = body.bones;
        rim.rootBone = body.rootBone;
        rim.updateWhenOffscreen = true;
        rim.shadowCastingMode = ShadowCastingMode.Off;
        rim.receiveShadows = false;
        rim.sharedMaterial = GetOrCreateRimMaterial();
        return rim;
    }

    private static Material GetOrCreateRimMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(RimMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("STG/ShieldRim"));
            AssetDatabase.CreateAsset(material, RimMaterialPath);
        }

        material.SetColor("_Color", RimGreen);
        material.SetFloat("_Inflate", RimInflate);
        EditorUtility.SetDirty(material);
        return material;
    }

    // 綠色屬性盾 (只有綠色攻擊破得了)：外觀是貼著尾巴的綠色外皮；破盾 / 削盾的聲音沿用小雞的四色盾
    private static void ConfigureShield(ColorShield shield, SkinnedMeshRenderer rim)
    {
        SerializedObject serialized = new SerializedObject(shield);
        serialized.FindProperty("color").enumValueIndex = (int)AttackColor.Green;
        serialized.FindProperty("sphere").objectReferenceValue = rim;
        serialized.FindProperty("appearDelay").floatValue = AppearLength;
        SerializedProperty materials = serialized.FindProperty("colorMaterials");
        materials.arraySize = 4;
        for (int i = 0; i < materials.arraySize; i++) materials.GetArrayElementAtIndex(i).objectReferenceValue = null;
        materials.GetArrayElementAtIndex((int)AttackColor.Green).objectReferenceValue = rim.sharedMaterial;

        GameObject chicken = AssetDatabase.LoadAssetAtPath<GameObject>(ChickenPrefabPath);
        ColorShield chickenShield = chicken != null ? chicken.GetComponent<ColorShield>() : null;
        if (chickenShield != null)
        {
            SerializedObject source = new SerializedObject(chickenShield);
            serialized.CopyFromSerializedProperty(source.FindProperty("breakSound"));
            serialized.CopyFromSerializedProperty(source.FindProperty("hitSound"));
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 拍地前的扇形警示：沿用盾兵散彈的紅色扇形材質
    private static ConeWarning CreateConeWarning(Transform root)
    {
        GameObject go = new GameObject("ConeWarning");
        go.transform.SetParent(root, false);
        ConeWarning cone = go.AddComponent<ConeWarning>();
        SerializedObject serialized = new SerializedObject(cone);
        serialized.FindProperty("areaMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ConeAreaMaterialPath);
        serialized.FindProperty("fillMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(ConeFillMaterialPath);
        serialized.FindProperty("angle").floatValue = WaveAngle;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return cone;
    }

    // 扇形波沙：米色卡通煙團 (STG/ToonDust，與醫療箱落地煙同一個材質)
    private static BinahSandWave CreateSandWave(Transform root)
    {
        GameObject go = new GameObject("SandWave");
        go.transform.SetParent(root, false);
        BinahSandWave wave = go.AddComponent<BinahSandWave>();
        Set(wave, "puffMaterial", AssetDatabase.LoadAssetAtPath<Material>(DustMaterialPath));
        return wave;
    }

    private static void Set(Object target, string property, object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty field = serialized.FindProperty(property);
        switch (value)
        {
            case int i: field.intValue = i; break;
            case float f: field.floatValue = f; break;
            case Object o: field.objectReferenceValue = o; break;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
#endif
