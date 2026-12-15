using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Toki 裝甲型態 (Q) 的 Animator Controller：BA 的 *02 動畫 (戰鬥服 + 外骨骼)，射擊 = Public02 雙機槍，光束砲 Exs02 全身播；
// 射擊層要蓋到外骨骼的手臂 (機槍裝在外骨骼上)
public class TokiArmorControllerTests
{
    private const string Path = "Assets/STG game/GameAssets/model/animation/Toki_Armor_BA.controller";

    [Test]
    public void ArmorController_UsesTheArmorFormAnimations()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
        Assert.IsNotNull(controller, Path);

        Assert.AreEqual("CH0187_Normal_Idle02", State(controller, 0, "Idle").motion.name);
        Assert.AreEqual("CH0187_Move_Ing02", State(controller, 0, "Run").motion.name);
        Assert.AreEqual("CH0187_Exs02", State(controller, 0, "ExSkill").motion.name, "cannon on the whole body");
        Assert.AreEqual("CH0187_Public02_Fire", State(controller, 1, "Attack").motion.name, "Public02: both guns forward");
    }

    // 光柱後的換裝動作：變身 = Exs01 (外骨骼展開)，變回 = FormRelease；播完回 Idle，移動時馬上切到跑步 (變回時已可操作)
    [TestCase(Path, "CH0187_Exs01")]
    [TestCase("Assets/STG game/GameAssets/model/animation/Toki_BA.controller", "CH0187_FormRelease")]
    public void FormChange_PlaysTheTransformAction_ThenIdles(string controllerPath, string clip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        AnimatorState formChange = State(controller, 0, "FormChange");

        Assert.AreEqual(clip, formChange.motion.name);
        Assert.IsFalse(((AnimationClip)formChange.motion).isLooping);
        AnimatorStateTransition toIdle = Transition(formChange, "Idle");
        Assert.IsTrue(toIdle.hasExitTime);
        AnimatorStateTransition toRun = Transition(formChange, "Run");
        Assert.IsFalse(toRun.hasExitTime, "moving cuts the action");
        Assert.AreEqual("IsMoving", toRun.conditions[0].parameter);
        Assert.AreEqual(AnimatorConditionMode.If, toRun.conditions[0].mode);
    }

    private static AnimatorStateTransition Transition(AnimatorState from, string to)
    {
        foreach (AnimatorStateTransition transition in from.transitions)
        {
            if (transition.destinationState != null && transition.destinationState.name == to) return transition;
        }

        Assert.Fail(from.name + " has no transition to " + to);
        return null;
    }

    // 原作兩挺機槍一起朝前射的動作是 Public02 (4.67 秒)：原作時間軸 CH0187_Public2 的槍口火光在 0.97 ~ 3.47 秒，
    // 射擊動作只取這段並循環 (前面是舉槍、後面是過熱收槍)
    [Test]
    public void ArmorAttack_LoopsTheTwinGunFiringPartOfPublic02()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
        AnimationClip attack = (AnimationClip)State(controller, 1, "Attack").motion;
        AnimationClip source = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/STG game/GameAssets/model/animation/BA_Repaired/CH0187_Public02.anim");
        Assert.IsNotNull(source, "Public02 imported from the BA animation");

        Assert.AreEqual(2.5f, attack.length, 0.05f);
        Assert.IsTrue(attack.isLooping, "held trigger keeps firing");
        const string Arm = "CH0187/bone_root/bone_root_Machine/bone_Machine_bip01/bone_Machine_body_00/bone_Machine_body_02/bone_Machine_Arm_r_00/bone_Machine_Arm_R_01";
        EditorCurveBinding binding = EditorCurveBinding.FloatCurve(Arm, typeof(Transform), "m_LocalRotation.x");
        AnimationCurve fire = AnimationUtility.GetEditorCurve(attack, binding);
        AnimationCurve original = AnimationUtility.GetEditorCurve(source, binding);
        Assert.IsNotNull(fire, "right gun arm animated");
        Assert.AreEqual(original.Evaluate(0.9667f + 1f), fire.Evaluate(1f), 0.001f, "same pose as Public02, shifted to the firing part");

        // 射擊中雙臂一直在擺 (頭尾差到 90 度)：結尾淡入開頭的姿勢，循環接縫不跳
        foreach (string bone in new[] { Arm, Arm.Replace("Arm_r_00/bone_Machine_Arm_R_01", "Arm_L_00/bone_Machine_Arm_L_01") })
        {
            Assert.Less(Quaternion.Angle(Rotation(attack, bone, 0f), Rotation(attack, bone, attack.length)), 1f, bone + " loop seam");
        }
    }

    private static Quaternion Rotation(AnimationClip clip, string path, float time)
    {
        float Axis(string axis) => AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + axis)).Evaluate(time);
        return new Quaternion(Axis("x"), Axis("y"), Axis("z"), Axis("w"));
    }

    [Test]
    public void AttackLayer_CoversTheExoskeletonArms()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
        AvatarMask mask = controller.layers[1].avatarMask;
        bool machine = false;
        for (int i = 0; i < mask.transformCount; i++)
        {
            if (mask.GetTransformPath(i).EndsWith("bone_Machine_Arm_L_00")) machine = mask.GetTransformActive(i);
        }

        Assert.IsTrue(machine);
    }

    // Move_Ing02 把 Bip001 / Pelvis 往前傾 (飛行姿勢)，邊移動邊射擊時這兩個節點要由射擊動作控制，否則整個人往前倒；腿照播移動
    [Test]
    public void AttackLayer_OverridesHipTiltButNotLegs()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
        AvatarMask mask = controller.layers[1].avatarMask;
        bool bip = false, pelvis = false, thigh = true;
        for (int i = 0; i < mask.transformCount; i++)
        {
            string path = mask.GetTransformPath(i);
            if (path.EndsWith("/Bip001")) bip = mask.GetTransformActive(i);
            if (path.EndsWith("/Bip001 Pelvis")) pelvis = mask.GetTransformActive(i);
            if (path.EndsWith("/Bip001 L Thigh")) thigh = mask.GetTransformActive(i);
        }

        Assert.IsTrue(bip, "Bip001");
        Assert.IsTrue(pelvis, "Pelvis");
        Assert.IsFalse(thigh, "legs keep the move animation");
    }

    private static AnimatorState State(AnimatorController controller, int layer, string name)
    {
        foreach (ChildAnimatorState state in controller.layers[layer].stateMachine.states)
        {
            if (state.state.name == name) return state.state;
        }

        Assert.Fail(name + " missing in layer " + layer);
        return null;
    }
}
