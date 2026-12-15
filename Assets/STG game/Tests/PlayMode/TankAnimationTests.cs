#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// 戰車 (實際 Prefab) 的動畫：鎖定玩家時瞄準，衝撞開始時砲塔開一砲；被擊毀時原地播損毀動作，播完才消失
public class TankAnimationTests
{
    private GameObject player;
    private GameObject tank;

    [TearDown]
    public void TearDown()
    {
        if (tank != null) Object.Destroy(tank);
        if (player != null) Object.Destroy(player);
        foreach (LaneWarning warning in Object.FindObjectsByType<LaneWarning>(FindObjectsSortMode.None)) Object.Destroy(warning.gameObject);
    }

    private TankCharge CreateTank()
    {
        player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(-50.8f, 0.31f, 39.75f);
        player.AddComponent<CapsuleCollider>();
        player.AddComponent<PlayerHealth>();

        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/GameAssets/prefab/Tank.prefab");
        tank = Object.Instantiate(prefab);
        tank.SetActive(false);
        TankCharge charge = tank.GetComponent<TankCharge>();
        TestUtil.SetField(charge, "firstAppearDelay", 0.05f);
        TestUtil.SetField(charge, "dropWarningDuration", 0.1f);
        TestUtil.SetField(charge, "landRecoverDuration", 0.05f);
        TestUtil.SetField(charge, "lockDuration", 0.6f);
        TestUtil.SetField(charge, "target", player.transform);
        tank.SetActive(true);
        return charge;
    }

    private static Animator TankAnimator(TankCharge charge) => (Animator)TestUtil.GetField(charge, "animator");

    private static IEnumerator WaitUntil(Func<bool> condition, float timeout, string what)
    {
        for (float t = 0f; t < timeout; t += Time.deltaTime)
        {
            if (condition()) yield break;
            yield return null;
        }

        Assert.Fail("timed out waiting for " + what);
    }

    [UnityTest]
    public IEnumerator LockOn_Aims_ThenTheTurretFiresWhenTheChargeStarts()
    {
        TankCharge charge = CreateTank();
        Animator animator = TankAnimator(charge);

        yield return WaitUntil(() => animator.isActiveAndEnabled && animator.GetCurrentAnimatorStateInfo(0).IsName("Aim"), 4f, "aim while locking on");
        int weapon = animator.GetLayerIndex("Weapon");
        Assert.Greater(weapon, 0, "turret layer");
        yield return WaitUntil(() => animator.GetCurrentAnimatorStateInfo(weapon).IsName("Fire"), 3f, "turret fires as the charge starts");
    }

    [UnityTest]
    public IEnumerator Destroyed_PlaysTheWreckAnimation_ThenHides()
    {
        TankCharge charge = CreateTank();
        Animator animator = TankAnimator(charge);
        GameObject model = (GameObject)TestUtil.GetField(charge, "modelRoot");
        yield return WaitUntil(() => model.activeSelf, 4f, "tank on the field");
        yield return new WaitForSeconds(0.2f);

        tank.GetComponent<EnemyHealth>().TakeDamage(10000);
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(model.activeSelf, "wreck stays while the destroy animation plays");
        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Destroy"));

        yield return WaitUntil(() => !model.activeSelf, 4f, "wreck removed afterwards");
    }
}
#endif
