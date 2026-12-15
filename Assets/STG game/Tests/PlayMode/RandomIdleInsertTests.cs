#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 選角待機：Idle 每播完一輪抽一次，抽中就插播一次 Idle_Random (原作的做法)
public class RandomIdleInsertTests
{
    private const string RioSelectController = "Assets/STG game/GameAssets/prefab/CharacterSelect/CH0331_Select.controller";
    private GameObject model;

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(model);
    }

    private Animator CreateRio(float chance)
    {
        model = new GameObject("Rio");
        Animator animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RioSelectController);
        // 加快播放，不用等 5 秒一輪
        animator.speed = 10f;
        TestUtil.SetField(animator.GetBehaviour<RandomIdleInsert>(), "chancePerLoop", chance);
        return animator;
    }

    [UnityTest]
    public IEnumerator IdleLoop_WhenTheRollHits_PlaysTheRandomIdle()
    {
        Animator animator = CreateRio(1f);
        yield return new WaitForSeconds(0.7f);

        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("IdleRandom") || animator.GetNextAnimatorStateInfo(0).IsName("IdleRandom"));
    }

    [UnityTest]
    public IEnumerator IdleLoop_WhenTheRollMisses_KeepsIdling()
    {
        Animator animator = CreateRio(0f);
        yield return new WaitForSeconds(1.2f);

        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"));
        Assert.IsFalse(animator.IsInTransition(0));
    }
}
#endif
