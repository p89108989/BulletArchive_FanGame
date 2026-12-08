#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// 一鍵建立可操作角色的 Animator Controller (BA 原始動畫，角色的 glb)：
// Base 層：Idle / Run / Dash (由 PlayerMovement 驅動) + Death (IsDead，只播一次) + 勝利 (Victory 觸發)。
// Attack 層：只蓋上半身與槍 (Avatar Mask)，射擊中播射擊循環，放開後播收槍再淡出，跑步時下半身照跑；
// 有 EX 施放動畫的角色，按 Q 時播 EX (ExSkill 觸發)。
// glb 內的動畫都是循環且不能改設定，只播一次的動畫另存不循環的副本。可重複執行，會就地重建同一個 Controller
public static class CharacterAnimatorBuilder
{
    private const string OutputFolder = "Assets/STG game/resources/model/animation";

    // 上半身遮罩包含的骨骼：脊椎以上 (含雙手、頭) 與槍 (BA 角色骨架共用)
    // Toki 的外骨骼 (bone_root_Machine) 也算：裝甲型態射擊時是外骨骼的手臂在動
    private static readonly string[] UpperBodyBones = { "Bip001 Spine", "Bip001_Weapon", "bone_root_Machine" };
    // 衝刺沒有專用動畫，用跑步加速播放
    private const float DashPlaybackSpeed = 1.8f;

    // 一個角色要用哪些動畫 (glb 內的名稱前綴) 與輸出到哪裡
    private class Spec
    {
        public string id;
        public string modelPath;
        public string controllerName;
        public string idle;
        public string move;
        public string attack;
        public string attackEnd;
        public string death;
        public string victoryStart;
        public string victoryLoop;
        // EX 施放 (上半身)：取 exStart ~ exEnd 秒；留空表示沒有
        public string exSkill;
        public float exStart;
        public float exEnd;
        // EX 播全身 (Base 層，整段播完，例如 Toki 裝甲的光束砲)；false = 只播上半身的 exStart ~ exEnd
        public bool exFullBody;
        // 換裝動作 (光柱後播一次，PlayerArmorForm 直接 Play "FormChange")：裝甲 = Exs01 外骨骼展開、一般 = FormRelease 收回；留空表示沒有
        public string formChange;
        // 射擊動作只取 attack 的 attackFrom ~ attackTo 秒並循環 (attackTo = 0 表示整段)
        public float attackFrom;
        public float attackTo;
        // 三連射角色 (半自動一組一組射)：每組播一次射擊動作，組與組之間播 attackDelay (舉槍等待)。
        // 原作射擊動作一次四下後座力，剪掉 volleyCutStart ~ volleyCutEnd 那一下變三下；volleyStart = 第一下後座力開始的時間
        public string attackDelay;
        public float volleyCutStart;
        public float volleyCutEnd;
        public float volleyStart;
        // F 能量球 (Arisu)：BurstLob 期間上半身播 lob 一次，之後循環 lobHoldFrom ~ lobHoldTo；留空表示沒有
        public string lob;
        public float lobHoldFrom;
        public float lobHoldTo;
        // Q 全彈發射 (Arisu)：FullBurstStart 觸發時播 fullBurst 的 fullBurstFrom ~ fullBurstHoldFrom (架起光束砲)，
        // 接著循環 fullBurstHoldFrom ~ fullBurstHoldTo 直到 FullBurst 變 false；留空表示沒有
        public string fullBurst;
        public float fullBurstFrom;
        public float fullBurstHoldFrom;
        public float fullBurstHoldTo;
        // 飄在空中的角色 (Arisu)：攻擊動作整個身體一起播 (Attack 層不加上半身遮罩)，
        // 邊移動邊攻擊時不用上半身射擊、下半身移動 (飄著平移看起來不怪)；沒在攻擊時照常播移動動作
        public bool fullBodyAttack;
        // 移動動作會把整個人 (Bip001 / Pelvis) 往前傾的角色 (Toki 裝甲 Move_Ing02)：攻擊層連這兩個節點一起蓋過，
        // 不然上半身射擊姿勢疊在前傾的骨盆上會整個人往前倒；腿還是照播移動
        public bool attackOverridesHips;
        // 換彈 (Wakamo 的彈匣)：Reloading 期間上半身播一次；留空表示沒有
        public string reload;

        public string ControllerPath => OutputFolder + "/" + controllerName + ".controller";
        public string MaskPath => OutputFolder + "/" + controllerName.Replace("_BA", "") + "_UpperBody.mask";
    }

    // Rio：EX 原作 CH0331_Exs 共 5.5 秒 (前段蹲低操作裝置)，取 2.4~3.6 秒「站起來舉手下指令」那段，對上無人機起飛
    private static readonly Spec Rio = new Spec
    {
        id = "CH0331",
        modelPath = "Assets/STG game/resources/model/CH0331_調月リオ/bundles/Assets/_MX/AddressableAsset/Character/CH0331/CH0331.glb",
        controllerName = "Rio_BA",
        idle = "CH0331_Normal_Idle",
        move = "CH0331_Move_Ing",
        attack = "CH0331_Normal_Attack_Ing",
        attackEnd = "CH0331_Normal_Attack_End",
        death = "CH0331_Vital_Death",
        victoryStart = "CH0331_Victory_Start",
        victoryLoop = "CH0331_Victory_End",
        exSkill = "CH0331_Exs",
        exStart = 2.4f,
        exEnd = 3.6f,
    };

    // Toki：Q (外骨骼裝甲) 的動畫之後另外做，先不放 EX
    private static readonly Spec Toki = new Spec
    {
        id = "CH0187",
        modelPath = "Assets/STG game/resources/model/CH0187_飛鳥馬トキ/bundles/Assets/_MX/AddressableAsset/Character/CH0187/CH0187.glb",
        controllerName = "Toki_BA",
        idle = "CH0187_Normal_Idle01",
        move = "CH0187_Move_Ing01",
        attack = "CH0187_Normal_Attack_Ing01",
        attackEnd = "CH0187_Normal_Attack_End01",
        death = "CH0187_Vital_Death01",
        victoryStart = "CH0187_Victory_Start",
        victoryLoop = "CH0187_Victory_End",
        // Normal_Attack_Ing01 (0.8 秒)：後座力在 0.13 / 0.23 / 0.33 / 0.43 秒，剪掉 0.30~0.40 的第三下，前後姿勢幾乎相同
        attackDelay = "CH0187_Normal_Attack_Delay01",
        volleyCutStart = 0.30f,
        volleyCutEnd = 0.40f,
        volleyStart = 0.10f,
        formChange = "CH0187_FormRelease",
    };

    // Toki 裝甲型態 (Q)：BA 的 *02 動畫 (glb 裡沒有，從 BA 原始動畫匯入)，ExSkill = 光束砲 Exs02 全身整段
    private static readonly Spec TokiArmor = new Spec
    {
        id = "CH0187",
        modelPath = "Assets/STG game/resources/model/CH0187_飛鳥馬トキ/bundles/Assets/_MX/AddressableAsset/Character/CH0187/CH0187.glb",
        controllerName = "Toki_Armor_BA",
        idle = "CH0187_Normal_Idle02",
        move = "CH0187_Move_Ing02",
        // 兩挺機槍一起朝前射 = Public02 (原作時間軸 CH0187_Public2 槍口火光 0.97 ~ 3.47 秒；前面舉槍、後面過熱收槍)
        attack = "CH0187_Public02",
        attackFrom = 0.9667f,
        attackTo = 3.4667f,
        attackEnd = "CH0187_Normal_Attack_End02",
        death = "CH0187_Vital_Death02",
        victoryStart = "CH0187_Victory_Start",
        victoryLoop = "CH0187_Victory_End",
        exSkill = "CH0187_Exs02",
        exFullBody = true,
        formChange = "CH0187_Exs01",
        attackOverridesHips = true,
    };

    // Arisu：一般射擊一發一發 (每組 1 發)，原作 Normal_Attack_Ing (1.43 秒) 四下後座力在 0.23 / 0.43 / 0.63 / 0.83 秒，
    // 剪掉 0.37~0.97 只留第一下 (之後的收尾姿勢接得上)；組間播 Attack_Delay 舉槍
    // F：Public01 (槍朝上拋射)，播完還沒射完就循環 0.6~2.0 秒舉槍朝上的段落
    // Q：Exs01 前 1.6 秒是普通攻擊的動作，從 1.6 秒 (甩到腰際架起電磁砲) 開始，2.4~5.6 秒是架著發射光束的姿勢 (循環)
    private static readonly Spec Arisu = new Spec
    {
        id = "CH0334",
        modelPath = "Assets/STG game/resources/model/CH0334_天童アリス/bundles/Assets/_MX/AddressableAsset/Character/CH0334/CH0334.glb",
        controllerName = "Arisu_BA",
        idle = "CH0334_Normal_Idle",
        move = "CH0334_Move_Ing",
        attack = "CH0334_Normal_Attack_Ing",
        attackEnd = "CH0334_Normal_Attack_End",
        death = "CH0334_Vital_Death",
        victoryStart = "CH0334_Victory_Start",
        victoryLoop = "CH0334_Victory_End",
        attackDelay = "CH0334_Normal_Attack_Delay",
        volleyCutStart = 0.37f,
        volleyCutEnd = 0.97f,
        volleyStart = 0.15f,
        lob = "CH0334_Public01",
        lobHoldFrom = 0.6f,
        lobHoldTo = 2.0f,
        fullBurst = "CH0334_Exs01",
        fullBurstFrom = 1.6f,
        fullBurstHoldFrom = 2.4f,
        fullBurstHoldTo = 5.6f,
        fullBodyAttack = true,
    };

    // Wakamo：一般射擊一發一發 (彈匣)，原作 Normal_Attack_Ing (1.5 秒) 本來就只有一下後座力 (約 0.37 秒)，整段當作一發的射擊動作，
    // 從 0.33 秒 (後座力前) 開始播；組間播 Attack_Delay 舉槍。換彈播 Normal_Reload (2.33 秒 = PlayerMagazine 的換彈時間)。
    // Q：Exs 的 0.7~2.4 秒 (舉槍指向前方、連開幾槍)
    private static readonly Spec Wakamo = new Spec
    {
        id = "CH0175",
        modelPath = "Assets/STG game/resources/model/CH0175_狐坂ワカモ/bundles/Assets/_MX/AddressableAsset/Character/CH0175/CH0175.glb",
        controllerName = "Wakamo_BA",
        idle = "CH0175_Normal_Idle",
        move = "CH0175_Move_Ing",
        attack = "CH0175_Normal_Attack_Ing",
        attackEnd = "CH0175_Normal_Attack_End",
        death = "CH0175_Vital_Death",
        victoryStart = "CH0175_Victory_Start",
        victoryLoop = "CH0175_Victory_End",
        attackDelay = "CH0175_Normal_Attack_Delay",
        volleyStart = 0.33f,
        exSkill = "CH0175_Exs",
        exStart = 0.7f,
        exEnd = 2.4f,
        reload = "CH0175_Normal_Reload",
    };

    [MenuItem("Tools/STG/Build Wakamo Animator")]
    public static void BuildWakamo() => Build(Wakamo);

    [MenuItem("Tools/STG/Build Arisu Animator")]
    private static void BuildArisu() => Build(Arisu);

    [MenuItem("Tools/STG/Build Rio Animator")]
    private static void BuildRio() => Build(Rio);

    [MenuItem("Tools/STG/Build Toki Animator")]
    private static void BuildToki()
    {
        Build(Toki);
        Build(TokiArmor);
    }

    private static void Build(Spec spec)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[CharacterAnimatorBuilder] 請先離開 Play Mode 再執行。");
            return;
        }

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(spec.modelPath);
        if (model == null)
        {
            Debug.LogError("[CharacterAnimatorBuilder] 找不到模型 " + spec.modelPath);
            return;
        }

        AnimationClip idle = FindClip(spec, spec.idle);
        AnimationClip move = FindClip(spec, spec.move);
        AnimationClip attack = FindClip(spec, spec.attack);
        if (spec.attackTo > 0f) attack = CreateSegmentCopy(attack, spec.attackFrom, spec.attackTo, OutputFolder + "/" + spec.attack + "_Fire.anim", true);
        AnimationClip attackEnd = FindClip(spec, spec.attackEnd);
        AnimationClip death = CreateNonLoopingCopy(FindClip(spec, spec.death), OutputFolder + "/" + spec.id + "_Vital_Death_Once.anim");
        AnimationClip exSkill = string.IsNullOrEmpty(spec.exSkill) ? null
            : spec.exFullBody ? FindClip(spec, spec.exSkill)
            : CreateSegmentCopy(FindClip(spec, spec.exSkill), spec.exStart, spec.exEnd, OutputFolder + "/" + spec.id + "_Exs_Command.anim", false);
        AnimationClip victoryStart = CreateNonLoopingCopy(FindClip(spec, spec.victoryStart), OutputFolder + "/" + spec.id + "_Victory_Start_Once.anim");
        AnimationClip victoryLoop = FindClip(spec, spec.victoryLoop);
        AvatarMask upperBody = spec.fullBodyAttack ? null : CreateUpperBodyMask(model.transform, spec.MaskPath, spec.attackOverridesHips);
        bool volley = !string.IsNullOrEmpty(spec.attackDelay);
        // 沒有要剪的段落 (volleyCutEnd <= volleyCutStart)：整段射擊動作只播一次
        AnimationClip volleyClip = !volley ? null
            : spec.volleyCutEnd > spec.volleyCutStart
                ? CreateClipWithoutSegment(attack, spec.volleyCutStart, spec.volleyCutEnd, OutputFolder + "/" + spec.id + "_Normal_Attack_Volley.anim")
                : CreateNonLoopingCopy(attack, OutputFolder + "/" + spec.id + "_Normal_Attack_Volley.anim");
        AnimationClip attackDelay = volley ? FindClip(spec, spec.attackDelay) : null;

        AnimatorController controller = GetOrCreateController(spec.ControllerPath);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsDashing", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        controller.AddParameter("ExSkill", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Victory", AnimatorControllerParameterType.Trigger);
        if (volley)
        {
            controller.AddParameter("Volley", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("FiresInVolleys", AnimatorControllerParameterType.Bool);
        }

        if (!string.IsNullOrEmpty(spec.lob)) controller.AddParameter("BurstLob", AnimatorControllerParameterType.Bool);
        if (!string.IsNullOrEmpty(spec.reload)) controller.AddParameter("Reloading", AnimatorControllerParameterType.Bool);
        if (!string.IsNullOrEmpty(spec.fullBurst))
        {
            controller.AddParameter("FullBurst", AnimatorControllerParameterType.Bool);
            controller.AddParameter("FullBurstStart", AnimatorControllerParameterType.Trigger);
        }

        BuildBaseLayer(controller.layers[0].stateMachine, idle, move, death, victoryStart, victoryLoop, spec.exFullBody ? exSkill : null);
        if (!string.IsNullOrEmpty(spec.formChange)) AddFormChange(controller.layers[0].stateMachine, FindClip(spec, spec.formChange));
        AnimatorStateMachine attackMachine = BuildAttackLayer(controller, upperBody, attack, attackEnd, spec.exFullBody ? null : exSkill);
        if (volley) AddVolleyStates(attackMachine, volleyClip, attackDelay, attackEnd, spec.volleyStart / volleyClip.length);
        if (!string.IsNullOrEmpty(spec.lob)) AddLobStates(attackMachine, spec);
        if (!string.IsNullOrEmpty(spec.fullBurst)) AddFullBurstStates(attackMachine, spec);
        if (!string.IsNullOrEmpty(spec.reload)) AddReloadState(attackMachine, CreateNonLoopingCopy(FindClip(spec, spec.reload), OutputFolder + "/" + spec.reload + "_Once.anim"));
        if (spec.fullBodyAttack) SkipAttackEnd(attackMachine);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("[CharacterAnimatorBuilder] 已建立 " + spec.ControllerPath);
    }

    private static void BuildBaseLayer(AnimatorStateMachine machine, AnimationClip idle, AnimationClip move, AnimationClip death, AnimationClip victoryStart, AnimationClip victoryLoop, AnimationClip fullBodyEx)
    {
        // 勝利：Victory_Start 播一次，接著循環 Victory_End (VICTORY 字卡、結算面板時時間暫停，驅動器會改用不受 timeScale 影響的更新)
        AnimatorState victoryStartState = machine.AddState("VictoryStart");
        victoryStartState.motion = victoryStart;
        AnimatorState victoryLoopState = machine.AddState("VictoryLoop");
        victoryLoopState.motion = victoryLoop;
        AnimatorStateTransition toVictory = AddTransition(machine.AddAnyStateTransition(victoryStartState), 0.2f);
        toVictory.AddCondition(AnimatorConditionMode.If, 0f, "Victory");
        toVictory.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
        toVictory.canTransitionToSelf = false;
        AnimatorStateTransition victoryToLoop = AddTransition(victoryStartState.AddTransition(victoryLoopState), 0.2f);
        victoryToLoop.hasExitTime = true;
        victoryToLoop.exitTime = 0.95f;

        AnimatorState idleState = machine.AddState("Idle");
        idleState.motion = idle;
        AnimatorState runState = machine.AddState("Run");
        runState.motion = move;
        AnimatorState dashState = machine.AddState("Dash");
        dashState.motion = move;
        dashState.speed = DashPlaybackSpeed;
        AnimatorState deathState = machine.AddState("Death");
        deathState.motion = death;
        machine.defaultState = idleState;

        AddTransition(idleState.AddTransition(runState), 0.1f).AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        AddTransition(runState.AddTransition(idleState), 0.1f).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

        AnimatorStateTransition toDash = AddTransition(machine.AddAnyStateTransition(dashState), 0.05f);
        toDash.AddCondition(AnimatorConditionMode.If, 0f, "IsDashing");
        toDash.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
        toDash.canTransitionToSelf = false;

        AnimatorStateTransition dashToRun = AddTransition(dashState.AddTransition(runState), 0.1f);
        dashToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDashing");
        dashToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        AnimatorStateTransition dashToIdle = AddTransition(dashState.AddTransition(idleState), 0.1f);
        dashToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDashing");
        dashToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

        // 全身 EX (Toki 裝甲的光束砲)：整段播完回 Idle；期間不能操作，所以不會被移動打斷
        if (fullBodyEx != null)
        {
            AnimatorState exState = machine.AddState("ExSkill");
            exState.motion = fullBodyEx;
            AnimatorStateTransition toEx = AddTransition(machine.AddAnyStateTransition(exState), 0.15f);
            toEx.AddCondition(AnimatorConditionMode.If, 0f, "ExSkill");
            toEx.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            toEx.canTransitionToSelf = false;
            AnimatorStateTransition exToIdle = AddTransition(exState.AddTransition(idleState), 0.2f);
            exToIdle.hasExitTime = true;
            exToIdle.exitTime = 1f;
        }

        // 死亡從任何狀態切入且不再離開 (重新開始會重新載入場景)
        AnimatorStateTransition toDeath = AddTransition(machine.AddAnyStateTransition(deathState), 0.15f);
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
        toDeath.canTransitionToSelf = false;
    }

    // 換裝動作：沒有進入條件 (程式直接 Play)，播完一次回 Idle、移動就切跑步；死亡仍可從 AnyState 打斷
    private static void AddFormChange(AnimatorStateMachine machine, AnimationClip clip)
    {
        if (clip == null) return;

        // glb 把 Exs01 標成循環 (BA 原作不循環)，只播一次才接得回 Idle
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);

        AnimatorState idleState = null;
        AnimatorState runState = null;
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == "Idle") idleState = child.state;
            if (child.state.name == "Run") runState = child.state;
        }

        AnimatorState formState = machine.AddState("FormChange");
        formState.motion = clip;
        AnimatorStateTransition toIdle = AddTransition(formState.AddTransition(idleState), 0.2f);
        toIdle.hasExitTime = true;
        toIdle.exitTime = 1f;
        // 變回 (FormRelease) 時玩家已可操作：一移動就切到跑步，不用等動作播完 (變身 Exs01 期間鎖住，不會觸發)
        AddTransition(formState.AddTransition(runState), 0.15f).AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
    }

    // Empty (不覆蓋) → Attack 循環 → 放開後 AttackEnd 收槍 → Empty；死亡時立即淡出，讓死亡動畫完整顯示
    private static AnimatorStateMachine BuildAttackLayer(AnimatorController controller, AvatarMask mask, AnimationClip attack, AnimationClip attackEnd, AnimationClip exSkill)
    {
        AnimatorStateMachine machine = new AnimatorStateMachine { name = "Attack" };
        AssetDatabase.AddObjectToAsset(machine, controller);
        machine.hideFlags = HideFlags.HideInHierarchy;

        AnimatorState empty = machine.AddState("Empty");
        AnimatorState attackState = machine.AddState("Attack");
        attackState.motion = attack;
        AnimatorState endState = machine.AddState("AttackEnd");
        endState.motion = attackEnd;
        machine.defaultState = empty;

        AnimatorStateTransition startFiring = AddTransition(empty.AddTransition(attackState), 0.1f);
        startFiring.AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");
        startFiring.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
        AddTransition(attackState.AddTransition(endState), 0.1f).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
        AddTransition(endState.AddTransition(attackState), 0.1f).AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");

        AnimatorStateTransition endToEmpty = AddTransition(endState.AddTransition(empty), 0.2f);
        endToEmpty.hasExitTime = true;
        endToEmpty.exitTime = 0.8f;

        // EX 施放 (按 Q)：上半身舉手下指令，腳照常移動；播完回 Empty，途中開火就改成射擊。沒有 EX 動畫的角色不建
        if (exSkill != null)
        {
            AnimatorState exState = machine.AddState("ExSkill");
            exState.motion = exSkill;
            AnimatorStateTransition toEx = AddTransition(machine.AddAnyStateTransition(exState), 0.1f);
            toEx.AddCondition(AnimatorConditionMode.If, 0f, "ExSkill");
            toEx.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            toEx.canTransitionToSelf = false;
            AnimatorStateTransition exToEmpty = AddTransition(exState.AddTransition(empty), 0.2f);
            exToEmpty.hasExitTime = true;
            exToEmpty.exitTime = 0.9f;
            AddTransition(exState.AddTransition(attackState), 0.15f).AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");
        }

        AnimatorStateTransition deathCancel = AddTransition(machine.AddAnyStateTransition(empty), 0.1f);
        deathCancel.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
        deathCancel.canTransitionToSelf = false;

        controller.AddLayer(new AnimatorControllerLayer
        {
            name = "Attack",
            stateMachine = machine,
            avatarMask = mask,
            defaultWeight = 1f,
            blendingMode = AnimatorLayerBlendingMode.Override,
        });
        return machine;
    }

    // 三連射：每組開始 (Volley trigger) 從第一下後座力播一次射擊動作；播完還按著板機就舉槍等待 (AttackDelay)，放開就收槍。
    // 原本的循環射擊 (Attack) 留給 F 的全自動綠色子彈
    private static void AddVolleyStates(AnimatorStateMachine machine, AnimationClip volleyClip, AnimationClip attackDelay, AnimationClip attackEnd, float startOffset)
    {
        AnimatorState volleyState = machine.AddState("Volley");
        volleyState.motion = volleyClip;
        AnimatorState delayState = machine.AddState("AttackDelay");
        delayState.motion = attackDelay;
        AnimatorState endState = null;
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == "AttackEnd") endState = child.state;
            // 一組一組射時按著板機不進循環射擊 (那是 F 全自動用的)，由 Volley trigger 播三連射
            foreach (AnimatorStateTransition transition in child.state.transitions)
            {
                if (transition.destinationState != null && transition.destinationState.name == "Attack")
                {
                    transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "FiresInVolleys");
                }
            }
        }

        AnimatorStateTransition toVolley = AddTransition(machine.AddAnyStateTransition(volleyState), 0.05f);
        toVolley.AddCondition(AnimatorConditionMode.If, 0f, "Volley");
        toVolley.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
        toVolley.offset = startOffset;
        toVolley.canTransitionToSelf = true;

        AnimatorStateTransition holdAim = AddTransition(volleyState.AddTransition(delayState), 0.1f);
        holdAim.hasExitTime = true;
        holdAim.exitTime = 1f;
        holdAim.AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");
        AnimatorStateTransition release = AddTransition(volleyState.AddTransition(endState), 0.1f);
        release.hasExitTime = true;
        release.exitTime = 1f;
        release.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
        AddTransition(delayState.AddTransition(endState), 0.1f).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
    }

    // 換彈：Reloading 期間上半身從任何動作切進來播一次 (換彈中不能射，不會被射擊打斷)；換完 (或 F 快速裝填) 淡回 Empty
    private static void AddReloadState(AnimatorStateMachine machine, AnimationClip clip)
    {
        AnimatorState reloadState = machine.AddState("Reload");
        reloadState.motion = clip;
        AnimatorState empty = FindState(machine, "Empty");

        AnimatorStateTransition toReload = AddTransition(machine.AddAnyStateTransition(reloadState), 0.1f);
        toReload.AddCondition(AnimatorConditionMode.If, 0f, "Reloading");
        toReload.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
        toReload.canTransitionToSelf = false;
        AddTransition(reloadState.AddTransition(empty), 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "Reloading");
    }

    // F 能量球 (BurstLob)：從任何上半身動作切進 Lob 播一次，播完還在拋射就循環 LobHold；射完 (BurstLob = false) 收槍
    private static void AddLobStates(AnimatorStateMachine machine, Spec spec)
    {
        AnimationClip source = FindClip(spec, spec.lob);
        AnimationClip lobClip = CreateNonLoopingCopy(source, OutputFolder + "/" + spec.lob + ".anim");
        AnimationClip holdClip = CreateSegmentCopy(source, spec.lobHoldFrom, spec.lobHoldTo, OutputFolder + "/" + spec.lob + "_Hold.anim", true);
        AnimatorState endState = FindState(machine, "AttackEnd");

        AnimatorState lobState = machine.AddState("Lob");
        lobState.motion = lobClip;
        AnimatorState holdState = machine.AddState("LobHold");
        holdState.motion = holdClip;

        // 從一般的上半身狀態切進 Lob (不用 AnyState：LobHold 中 BurstLob 仍是 true，會被切回 Lob 重播)；
        // 放在各狀態轉場的最前面，比「按住射擊 → Attack」優先
        foreach (ChildAnimatorState child in machine.states)
        {
            AnimatorState from = child.state;
            if (from == lobState || from == holdState) continue;

            AnimatorStateTransition toLob = AddTransition(from.AddTransition(lobState), 0.1f);
            toLob.AddCondition(AnimatorConditionMode.If, 0f, "BurstLob");
            toLob.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            AnimatorStateTransition[] transitions = from.transitions;
            System.Array.Copy(transitions, 0, transitions, 1, transitions.Length - 1);
            transitions[0] = toLob;
            from.transitions = transitions;
        }

        AnimatorStateTransition hold = AddTransition(lobState.AddTransition(holdState), 0.2f);
        hold.hasExitTime = true;
        hold.exitTime = 1f;
        AddTransition(lobState.AddTransition(endState), 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "BurstLob");
        AddTransition(holdState.AddTransition(endState), 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "BurstLob");
    }

    // Q 全彈發射：FullBurstStart 觸發時架起光束砲 (FullBurstStart 狀態)，接著循環架著發射的姿勢，FullBurst = false 時收槍
    private static void AddFullBurstStates(AnimatorStateMachine machine, Spec spec)
    {
        AnimationClip source = FindClip(spec, spec.fullBurst);
        AnimationClip startClip = CreateSegmentCopy(source, spec.fullBurstFrom, spec.fullBurstHoldFrom, OutputFolder + "/" + spec.fullBurst + "_BeamStart.anim", false);
        AnimationClip holdClip = CreateSegmentCopy(source, spec.fullBurstHoldFrom, spec.fullBurstHoldTo, OutputFolder + "/" + spec.fullBurst + "_BeamHold.anim", true);
        AnimatorState endState = FindState(machine, "AttackEnd");

        AnimatorState startState = machine.AddState("FullBurstStart");
        startState.motion = startClip;
        AnimatorState holdState = machine.AddState("FullBurstHold");
        holdState.motion = holdClip;

        AnimatorStateTransition toStart = AddTransition(machine.AddAnyStateTransition(startState), 0.1f);
        toStart.AddCondition(AnimatorConditionMode.If, 0f, "FullBurstStart");
        toStart.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
        toStart.canTransitionToSelf = false;

        AnimatorStateTransition hold = AddTransition(startState.AddTransition(holdState), 0.1f);
        hold.hasExitTime = true;
        hold.exitTime = 1f;
        AddTransition(startState.AddTransition(endState), 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0f, "FullBurst");
        AddTransition(holdState.AddTransition(endState), 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0f, "FullBurst");
    }

    // 全身播攻擊的角色：BA 停下攻擊會播收槍 (AttackEnd) 才移動，這遊戲是邊移動邊射擊，
    // 一放開就直接淡回 Empty (露出 Base 層的移動 / 待機)，收槍動作整個拿掉
    private static void SkipAttackEnd(AnimatorStateMachine machine)
    {
        AnimatorState endState = FindState(machine, "AttackEnd");
        AnimatorState empty = FindState(machine, "Empty");
        if (endState == null || empty == null) return;

        foreach (ChildAnimatorState child in machine.states)
        {
            foreach (AnimatorStateTransition transition in child.state.transitions)
            {
                if (transition.destinationState != endState) continue;

                transition.destinationState = empty;
                transition.duration = AttackReleaseBlend;
            }
        }

        machine.RemoveState(endState);
    }

    // 放開射擊後淡回移動 / 待機的時間 (秒)
    private const float AttackReleaseBlend = 0.15f;

    private static AnimatorState FindState(AnimatorStateMachine machine, string name)
    {
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == name) return child.state;
        }

        return null;
    }

    // 剪掉 cutStart ~ cutEnd 這段，後面接上 (不循環)；用來把四連發的射擊動作改成三連發
    private static AnimationClip CreateClipWithoutSegment(AnimationClip source, float cutStart, float cutEnd, string path)
    {
        AnimationClip copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (copy == null)
        {
            copy = new AnimationClip();
            AssetDatabase.CreateAsset(copy, path);
        }

        copy.ClearCurves();
        copy.frameRate = 60f;
        float removed = cutEnd - cutStart;
        float length = source.length - removed;
        int frames = Mathf.CeilToInt(length * copy.frameRate);
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
            Keyframe[] keys = new Keyframe[frames + 1];
            for (int i = 0; i <= frames; i++)
            {
                float time = Mathf.Min(i / copy.frameRate, length);
                float sourceTime = time < cutStart ? time : time + removed;
                keys[i] = new Keyframe(time, curve.Evaluate(sourceTime));
            }

            AnimationUtility.SetEditorCurve(copy, binding, new AnimationCurve(keys));
        }

        copy.EnsureQuaternionContinuity();
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(copy, settings);
        EditorUtility.SetDirty(copy);
        return copy;
    }

    private static AnimatorStateTransition AddTransition(AnimatorStateTransition transition, float duration)
    {
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        return transition;
    }

    // 既有的 Controller 就地清空重建 (保留資產 GUID，場景上的引用不會斷)
    private static AnimatorController GetOrCreateController(string controllerPath)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null) return AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        while (controller.layers.Length > 1) controller.RemoveLayer(controller.layers.Length - 1);
        while (controller.parameters.Length > 0) controller.RemoveParameter(0);

        AnimatorStateMachine baseMachine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in baseMachine.states) baseMachine.RemoveState(child.state);
        foreach (AnimatorStateTransition transition in baseMachine.anyStateTransitions) baseMachine.RemoveAnyStateTransition(transition);
        return controller;
    }

    // 遮罩的骨骼路徑要相對於 Animator 所在物件 (玩家根物件)，模型根節點 CH0331 掛在玩家底下，與 glb 匯入後的路徑一致
    private static AvatarMask CreateUpperBodyMask(Transform modelRoot, string maskPath, bool includeHips)
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, maskPath);
        }

        mask.transformCount = 0;
        mask.AddTransformPath(modelRoot, true);
        for (int i = 0; i < mask.transformCount; i++)
        {
            string path = mask.GetTransformPath(i);
            mask.SetTransformActive(i, IsUpperBody(path) || (includeHips && IsHip(path)));
        }

        EditorUtility.SetDirty(mask);
        return mask;
    }

    private static bool IsUpperBody(string path)
    {
        for (int i = 0; i < UpperBodyBones.Length; i++)
        {
            if (path.Contains("/" + UpperBodyBones[i])) return true;
        }
        return false;
    }

    // 只有節點本身，不含底下的腿
    private static bool IsHip(string path)
    {
        return path.EndsWith("/Bip001") || path.EndsWith("/Bip001 Pelvis");
    }

    // 循環片段結尾淡入「開頭之前」的動作，結尾剛好接回開頭的姿勢 (原作動作不是為循環做的，頭尾姿勢差很多)
    private const float LoopBlendTime = 0.3f;
    private const string RotationProperty = "m_LocalRotation.";
    private static readonly string[] RotationAxes = { "x", "y", "z", "w" };

    // 取動畫的其中一段 (start ~ end 秒) 另存成片段：逐條曲線以 30fps 重新取樣並平移到 0 秒開始。
    // loop = 循環播放，最後 LoopBlendTime 秒交叉淡入，循環接縫不跳
    private static AnimationClip CreateSegmentCopy(AnimationClip source, float start, float end, string path, bool loop)
    {
        AnimationClip copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (copy == null)
        {
            copy = new AnimationClip();
            AssetDatabase.CreateAsset(copy, path);
        }

        copy.ClearCurves();
        copy.frameRate = 30f;
        float length = end - start;
        float blend = loop ? Mathf.Min(LoopBlendTime, length * 0.5f, start) : 0f;
        int frames = Mathf.CeilToInt(length * copy.frameRate);
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
        {
            bool rotation = binding.propertyName.StartsWith(RotationProperty);
            // 旋轉要四個分量一起插值 (各分量分開插值會變形)，由 w 那條一次寫入四條
            if (rotation && !binding.propertyName.EndsWith("w")) continue;

            AnimationCurve[] curves = rotation ? RotationCurves(source, binding) : new[] { AnimationUtility.GetEditorCurve(source, binding) };
            if (curves == null) continue;

            Keyframe[][] keys = new Keyframe[curves.Length][];
            for (int c = 0; c < curves.Length; c++) keys[c] = new Keyframe[frames + 1];
            for (int i = 0; i <= frames; i++)
            {
                float time = Mathf.Min(i / copy.frameRate, length);
                float weight = blend > 0f ? Mathf.Clamp01((time - (length - blend)) / blend) : 0f;
                if (rotation)
                {
                    Quaternion value = Quaternion.Slerp(Evaluate(curves, start + time), Evaluate(curves, start + time - length), weight);
                    for (int c = 0; c < 4; c++) keys[c][i] = new Keyframe(time, value[c]);
                }
                else
                {
                    keys[0][i] = new Keyframe(time, Mathf.Lerp(curves[0].Evaluate(start + time), curves[0].Evaluate(start + time - length), weight));
                }
            }

            for (int c = 0; c < curves.Length; c++)
            {
                EditorCurveBinding target = binding;
                if (rotation) target.propertyName = RotationProperty + RotationAxes[c];
                AnimationUtility.SetEditorCurve(copy, target, new AnimationCurve(keys[c]));
            }
        }

        copy.EnsureQuaternionContinuity();
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(copy, settings);
        EditorUtility.SetDirty(copy);
        return copy;
    }

    // 同一根骨頭的 x/y/z/w 旋轉曲線；缺任何一條就回傳 null
    private static AnimationCurve[] RotationCurves(AnimationClip source, EditorCurveBinding w)
    {
        AnimationCurve[] curves = new AnimationCurve[4];
        for (int c = 0; c < 4; c++)
        {
            EditorCurveBinding axis = w;
            axis.propertyName = RotationProperty + RotationAxes[c];
            curves[c] = AnimationUtility.GetEditorCurve(source, axis);
            if (curves[c] == null) return null;
        }

        return curves;
    }

    private static Quaternion Evaluate(AnimationCurve[] rotation, float time)
    {
        return new Quaternion(rotation[0].Evaluate(time), rotation[1].Evaluate(time), rotation[2].Evaluate(time), rotation[3].Evaluate(time));
    }

    private static AnimationClip CreateNonLoopingCopy(AnimationClip source, string path)
    {
        AnimationClip copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (copy == null)
        {
            copy = new AnimationClip();
            AssetDatabase.CreateAsset(copy, path);
        }

        EditorUtility.CopySerialized(source, copy);
        copy.name = System.IO.Path.GetFileNameWithoutExtension(path);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(copy, settings);
        EditorUtility.SetDirty(copy);
        return copy;
    }

    private static AnimationClip AnyClip(string modelPath)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) return clip;
        }

        return null;
    }

    // glb 內的動畫名稱帶有雜湊後綴 (例如 CH0331_Normal_Idle--79c8...)，以前綴比對；
    // glb 的旋轉曲線是壞的，改用 BA 原始動畫修好的版本 (見 BaClipRepair)
    private static AnimationClip FindClip(Spec spec, string name)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(spec.modelPath))
        {
            if (asset is AnimationClip clip && clip.name.StartsWith(name + "--")) return BaClipRepair.Repair(clip);
        }

        // glb 裡沒有的 (例如 Toki 裝甲型態的 *02)：直接從 BA 原始動畫匯入，骨頭路徑照同一個模型的其他動畫
        AnimationClip imported = BaClipRepair.Import(name, AnyClip(spec.modelPath));
        if (imported != null) return imported;

        Debug.LogError("[CharacterAnimatorBuilder] 找不到動畫 " + name);
        return null;
    }
}
#endif
