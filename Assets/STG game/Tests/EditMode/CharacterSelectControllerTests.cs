using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;

// 選角角色的 Idle ⇄ Pickup 不能交叉淡入：BA 模型的武器骨架掛在 Bip001 底下而不是手上，
// 兩個動作混合時武器會自己轉一圈穿過身體 (ワカモ 的長槍最明顯)，所以直接切換
public class CharacterSelectControllerTests
{
    [TestCase("CH0331")]
    [TestCase("CH0187")]
    [TestCase("CH0334")]
    [TestCase("CH0175")]
    public void IdleAndPickup_SwitchWithoutCrossFade(string id)
    {
        AnimatorController controller = Load(id);

        int transitions = 0;
        foreach (ChildAnimatorState state in controller.layers[0].stateMachine.states)
        {
            foreach (AnimatorStateTransition transition in state.state.transitions)
            {
                bool pickup = state.state.name == "Pickup" || transition.destinationState.name == "Pickup";
                if (!pickup) continue;
                Assert.AreEqual(0f, transition.duration, id + " " + state.state.name + " -> " + transition.destinationState.name);
                transitions++;
            }
        }

        Assert.GreaterOrEqual(transitions, 2, "Idle -> Pickup and back");
    }

    // 原作待機偶爾插播 Formation_Idle_Random (有這個動作的角色才有)：Idle 每播完一輪抽一次，播完回 Idle
    [TestCase("CH0331", true)]
    [TestCase("CH0334", true)]
    [TestCase("CH0187", false)]
    [TestCase("CH0175", false)]
    public void RandomIdle_IsInsertedForCharactersThatHaveIt(string id, bool hasRandom)
    {
        AnimatorController controller = Load(id);
        AnimatorState idle = null;
        AnimatorState random = null;
        foreach (ChildAnimatorState state in controller.layers[0].stateMachine.states)
        {
            if (state.state.name == "Idle") idle = state.state;
            if (state.state.name == "IdleRandom") random = state.state;
        }

        Assert.IsNotNull(idle);
        if (!hasRandom)
        {
            Assert.IsNull(random, id + " has no random idle in BA");
            return;
        }

        Assert.IsNotNull(random, id);
        StringAssert.StartsWith(id + "_Formation_Idle_Random", random.motion.name);
        Assert.AreEqual(1, idle.behaviours.Length, "idle rolls for the random insert");
        Assert.IsInstanceOf<RandomIdleInsert>(idle.behaviours[0]);

        bool back = false;
        foreach (AnimatorStateTransition transition in random.transitions)
        {
            if (transition.destinationState == idle && transition.hasExitTime) back = true;
        }

        Assert.IsTrue(back, "random plays once, then back to idle");
    }

    private static AnimatorController Load(string id)
    {
        string path = "Assets/STG game/GameAssets/prefab/CharacterSelect/" + id + "_Select.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        Assert.IsNotNull(controller, path);
        return controller;
    }
}
