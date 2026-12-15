using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 死亡動畫必須在 Game Over 暫停 (timeScale = 0) 下照常播放；
// 發動無人機轟炸時上半身播 EX 施放動作；勝利時 (時間暫停中) 播勝利動作
public class PlayerAnimationDriverTests
{
    private GameObject playerObject;
    private PlayerHealth health;
    private Animator animator;

    [SetUp]
    public void SetUp()
    {
        playerObject = new GameObject("Player");
        playerObject.SetActive(false);
        health = playerObject.AddComponent<PlayerHealth>();
        playerObject.AddComponent<PlayerAnimationDriver>();
        animator = playerObject.GetComponent<Animator>();
        playerObject.SetActive(true);
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(playerObject);
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator Died_SwitchesAnimatorToUnscaledTime()
    {
        yield return null;
        Assert.AreEqual(AnimatorUpdateMode.Normal, animator.updateMode, "precondition");

        health.TakeDamage(health.MaxHealth);

        Assert.AreEqual(AnimatorUpdateMode.UnscaledTime, animator.updateMode);
    }

#if UNITY_EDITOR
    private const string RioControllerPath = "Assets/STG game/GameAssets/model/animation/Rio_BA.controller";

    // 真正的 Rio 控制器 + 指定元件的玩家
    private GameObject CreateRio(out Animator rioAnimator, System.Action<GameObject> addComponents)
    {
        GameObject go = new GameObject("Rio");
        go.SetActive(false);
        go.AddComponent<CapsuleCollider>();
        rioAnimator = go.AddComponent<Animator>();
        rioAnimator.runtimeAnimatorController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RioControllerPath);
        go.AddComponent<PlayerHealth>();
        addComponents(go);
        go.AddComponent<PlayerAnimationDriver>();
        go.SetActive(true);
        return go;
    }

    [UnityTest]
    public IEnumerator DroneStrike_PlaysTheExSkillOnTheUpperBody()
    {
        GameObject rio = CreateRio(out Animator rioAnimator, go => go.AddComponent<PlayerDroneStrike>());
        GameObject enemy = new GameObject("Enemy");
        enemy.AddComponent<BoxCollider>();
        enemy.AddComponent<EnemyHealth>();
        enemy.transform.position = new Vector3(10f, 0f, 0f);
        yield return null;

        Assert.IsTrue(rio.GetComponent<PlayerDroneStrike>().TryStrike());
        yield return new WaitForSeconds(0.3f);

        int upperBody = rioAnimator.GetLayerIndex("Attack");
        Assert.IsTrue(rioAnimator.GetCurrentAnimatorStateInfo(upperBody).IsName("ExSkill"), "upper body casts");
        Object.Destroy(rio);
        Object.Destroy(enemy);
    }

    private const string TokiControllerPath = "Assets/STG game/GameAssets/model/animation/Toki_BA.controller";

    // Toki 三連射：每組從頭播一次射擊動作 (三下後座力)，組與組之間按著板機就舉槍等待 (BA 的 Attack_Delay)
    [UnityTest]
    public IEnumerator Volley_PlaysTheBurstOnce_ThenHoldsAim()
    {
        GameObject toki = CreateRio(out Animator tokiAnimator, go => { });
        tokiAnimator.runtimeAnimatorController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(TokiControllerPath);
        PlayerAnimationDriver driver = toki.GetComponent<PlayerAnimationDriver>();
        int upperBody = tokiAnimator.GetLayerIndex("Attack");
        yield return null;

        // 沒有雷射元件：關掉驅動器的每幀更新，參數由測試設定 (PlayVolley 照樣可呼叫)
        driver.enabled = false;
        tokiAnimator.SetBool("FiresInVolleys", true);
        tokiAnimator.SetBool("IsAttacking", true);
        yield return new WaitForSeconds(0.2f);
        Assert.IsFalse(tokiAnimator.GetCurrentAnimatorStateInfo(upperBody).IsName("Attack"), "holding the trigger between groups does not loop the full-auto animation");

        driver.PlayVolley();
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(tokiAnimator.GetCurrentAnimatorStateInfo(upperBody).IsName("Volley"), "burst plays");

        yield return new WaitForSeconds(0.8f);
        Assert.IsTrue(tokiAnimator.GetCurrentAnimatorStateInfo(upperBody).IsName("AttackDelay"), "holds aim between groups instead of looping the burst");

        driver.PlayVolley();
        yield return new WaitForSeconds(0.15f);
        Assert.IsTrue(tokiAnimator.GetCurrentAnimatorStateInfo(upperBody).IsName("Volley"), "next group restarts the burst");
        Object.Destroy(toki);
    }

    // 連射角色 (Rio) 沒有三連射動作：呼叫也不會出錯
    [UnityTest]
    public IEnumerator Volley_OnAControllerWithoutIt_DoesNothing()
    {
        GameObject rio = CreateRio(out Animator rioAnimator, go => { });
        yield return null;

        rio.GetComponent<PlayerAnimationDriver>().PlayVolley();
        yield return null;

        LogAssert.NoUnexpectedReceived();
        Object.Destroy(rio);
    }

    [UnityTest]
    public IEnumerator Victory_PlaysTheVictoryPose_WhileTheGameIsPaused()
    {
        GameObject flowObject = new GameObject("BattleFlow");
        BattleFlow flow = flowObject.AddComponent<BattleFlow>();
        GameObject rio = CreateRio(out Animator rioAnimator, go => { });
        TestUtil.SetField(rio.GetComponent<PlayerAnimationDriver>(), "battleFlow", flow);
        rio.SetActive(false);
        rio.SetActive(true);
        yield return null;
        yield return null;

        flow.ShowVictory();
        Assert.AreEqual(0f, Time.timeScale, "victory pauses the game");
        yield return new WaitForSecondsRealtime(0.4f);

        Assert.AreEqual(AnimatorUpdateMode.UnscaledTime, rioAnimator.updateMode);
        Assert.IsTrue(rioAnimator.GetCurrentAnimatorStateInfo(0).IsName("VictoryStart"), "victory pose");
        Object.Destroy(rio);
        Object.Destroy(flowObject);
    }

    // 暫停選單撤退 (單一 Boss 戰 = 落敗)：角色還活著，但要播落敗 (倒地) 動作
    [UnityTest]
    public IEnumerator RetreatDefeat_PlaysTheDeathPose_WhileTheGameIsPaused()
    {
        GameObject flowObject = new GameObject("BattleFlow");
        BattleFlow flow = flowObject.AddComponent<BattleFlow>();
        GameObject rio = CreateRio(out Animator rioAnimator, go => { });
        TestUtil.SetField(rio.GetComponent<PlayerAnimationDriver>(), "battleFlow", flow);
        rio.SetActive(false);
        rio.SetActive(true);
        yield return null;
        yield return null;

        flow.Retreat();
        Assert.AreEqual(0f, Time.timeScale);
        yield return new WaitForSecondsRealtime(0.4f);

        Assert.AreEqual(AnimatorUpdateMode.UnscaledTime, rioAnimator.updateMode);
        Assert.IsTrue(rioAnimator.GetBool("IsDead"), "defeat pose");
        Object.Destroy(rio);
        Object.Destroy(flowObject);
    }
#endif
}
