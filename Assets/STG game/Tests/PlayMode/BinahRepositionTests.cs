using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Binah 換位：Move_Start 潛入 → 在地底換到新位置 (期間打不到) → Move_End 竄出，竄出時潑沙並通知外部 (例如生成沙堆)
public class BinahRepositionTests
{
    private GameObject boss;
    private GameObject splashPrefab;
    private BoxCollider body;
    private BinahReposition reposition;

    [SetUp]
    public void SetUp()
    {
        splashPrefab = new GameObject("Splash");
        splashPrefab.SetActive(false);

        boss = new GameObject("Binah");
        boss.SetActive(false);
        body = new GameObject("Body").AddComponent<BoxCollider>();
        body.transform.SetParent(boss.transform);
        reposition = boss.AddComponent<BinahReposition>();
        TestUtil.SetField(reposition, "diveDuration", 0.2f);
        TestUtil.SetField(reposition, "emergeDelay", 0.1f);
        TestUtil.SetField(reposition, "settleDuration", 0.2f);
        TestUtil.SetField(reposition, "splashPrefab", splashPrefab);
        boss.SetActive(true);
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(boss);
        Object.Destroy(splashPrefab);
        foreach (GameObject leftover in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (leftover.name.StartsWith("Splash(Clone)")) Object.Destroy(leftover);
        }
    }

    [UnityTest]
    public IEnumerator MoveTo_DivesTeleportsAndEmerges()
    {
        Vector3 destination = new Vector3(20f, -5f, 30f);
        int emerged = 0;
        reposition.OnEmerged += () => emerged++;

        reposition.StartCoroutine(reposition.MoveTo(destination, Quaternion.Euler(0f, 90f, 0f)));
        yield return null;
        Assert.IsTrue(reposition.IsMoving);
        Assert.AreEqual(Vector3.zero, boss.transform.position, "still diving at the old spot");

        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(destination, boss.transform.position);
        Assert.AreEqual(90f, boss.transform.eulerAngles.y, 0.01f);
        Assert.IsFalse(body.enabled, "can't be hit while underground");
        Assert.AreEqual(0, emerged);

        yield return new WaitForSeconds(0.15f);
        Assert.IsTrue(body.enabled, "hittable again once it breaks the surface");
        Assert.AreEqual(1, emerged);
        Assert.IsNotNull(GameObject.Find("Splash(Clone)"), "sand splashes on emergence");

        yield return new WaitForSeconds(0.3f);
        Assert.IsFalse(reposition.IsMoving);
    }

    // 實機 bug：換位時剛好在播普通攻擊 → MoveStart 觸發器卡在佇列裡；龍車把動畫定格在 MoveIng、竄出後回到 Idle，
    // 殘留的 MoveStart 又把 Binah 拉回地底的 MoveIng 迴圈 (再也沒有 MoveEnd)，結果人不見了、攻擊照打
    [UnityTest]
    public IEnumerator MoveTo_DuringAnAttack_DivesAtOnce_AndNeverGetsStuckUnderground()
    {
        GameObject modelObject = new GameObject("Model");
        modelObject.transform.SetParent(boss.transform);
        Animator animator = modelObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/STG game/GameAssets/prefab/Boss_Binah.controller");
        TestUtil.SetField(reposition, "animator", animator);
        animator.Play("Attack", 0, 0f);
        yield return null;

        bool sawDive = false;
        reposition.StartCoroutine(reposition.MoveTo(Vector3.zero, Quaternion.identity, () => FreezeLikeTheDragon(animator, () => sawDive = true)));
        while (reposition.IsMoving) yield return null;
        Assert.IsTrue(sawDive, "dives right away instead of finishing the attack first");

        // 普通攻擊整段 (約 2.9 秒) 播完也不能再被殘留的觸發器拉回地底
        yield return new WaitForSeconds(3.5f);
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        Assert.IsFalse(state.IsName("MoveStart") || state.IsName("MoveIng"), "back above ground, not looping underground");
        Assert.IsFalse(animator.GetBool("MoveStart"), "no stale dive trigger left behind");
    }

    // 模擬龍車：在地底時把動畫定格在 MoveIng 第一格，結束時恢復
    private static IEnumerator FreezeLikeTheDragon(Animator animator, System.Action onDiving)
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
        if (state.IsName("MoveStart") || state.IsName("MoveIng") || next.IsName("MoveStart") || next.IsName("MoveIng")) onDiving();
        animator.Play("MoveIng", 0, 0f);
        animator.Update(0f);
        animator.speed = 0f;
        yield return new WaitForSeconds(0.2f);
        animator.speed = 1f;
    }
}
