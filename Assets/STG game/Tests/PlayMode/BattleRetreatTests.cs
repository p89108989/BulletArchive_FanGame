using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 暫停選單的「撤退」(使用者 2026-12-11)：單一 Boss 戰 = 落敗 (DEFEAT)，無盡模式 = 勝利 (VICTORY)。
// 兩種都會停住時間、顯示結算
public class BattleRetreatTests
{
    private GameObject root;
    private GameSelection selection;

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        if (root != null) Object.Destroy(root);
        if (selection != null) Object.Destroy(selection);
    }

    private BattleFlow CreateFlow(bool endless)
    {
        root = new GameObject("Flow");
        BattleFlow flow = TestUtil.CreateBattleFlowWithResults(root, null, out _, out _);
        selection = ScriptableObject.CreateInstance<GameSelection>();
        selection.Select("CH0331", new BossProfile[0], endless);
        root.SetActive(false);
        TestUtil.SetField(flow, "gameSelection", selection);
        root.SetActive(true);
        return flow;
    }

    [UnityTest]
    public IEnumerator Retreat_FromASingleBossFight_IsADefeat()
    {
        BattleFlow flow = CreateFlow(false);
        int defeats = 0;
        int victories = 0;
        flow.OnDefeated += () => defeats++;
        flow.OnVictoryStarted += () => victories++;
        yield return null;
        yield return null;
        Assert.IsTrue(flow.IsBattleRunning);

        flow.Retreat();

        Assert.AreEqual(1, defeats);
        Assert.AreEqual(0, victories);
        Assert.IsFalse(flow.IsBattleRunning);
        Assert.AreEqual(0f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator Retreat_FromEndlessMode_IsAVictory()
    {
        BattleFlow flow = CreateFlow(true);
        int defeats = 0;
        int victories = 0;
        flow.OnDefeated += () => defeats++;
        flow.OnVictoryStarted += () => victories++;
        yield return null;
        yield return null;

        flow.Retreat();
        flow.Retreat();

        Assert.AreEqual(0, defeats);
        Assert.AreEqual(1, victories, "only once");
        Assert.AreEqual(0f, Time.timeScale);
    }
}
