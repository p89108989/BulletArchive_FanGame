using NUnit.Framework;
using UnityEngine;

// Endless Nightmare (使用者 2026-12-11) 的階段 / 回合規則：
// 階段 1 = 開場 + Perorozilla、2 = 打完 Perorozilla (Binah)、3 = 再打完 Binah (HoverCraft)、4 = 第 2 回合起；
// 第 2 回合起 Boss 傷害 ×1.2、攻擊間隔 ×0.9 逐回合疊加，第 5 回合封頂
public class EndlessNightmareRulesTests
{
    [Test]
    public void Stage_AdvancesPerBossCleared_AndStopsAtFour()
    {
        Assert.AreEqual(1, EndlessNightmare.StageFor(0, 4));
        Assert.AreEqual(2, EndlessNightmare.StageFor(1, 4));
        Assert.AreEqual(3, EndlessNightmare.StageFor(2, 4));
        Assert.AreEqual(4, EndlessNightmare.StageFor(3, 4));
        Assert.AreEqual(4, EndlessNightmare.StageFor(10, 4));
    }

    [Test]
    public void Round_IsThreeBossesEach()
    {
        Assert.AreEqual(1, EndlessNightmare.RoundFor(0, 3));
        Assert.AreEqual(1, EndlessNightmare.RoundFor(2, 3));
        Assert.AreEqual(2, EndlessNightmare.RoundFor(3, 3));
        Assert.AreEqual(5, EndlessNightmare.RoundFor(12, 3));
    }

    [Test]
    public void BossBuff_CompoundsFromRoundTwo_CappedAtRoundFive()
    {
        Assert.AreEqual(1f, EndlessNightmare.BuffFor(1.2f, 1, 5), 0.0001f);
        Assert.AreEqual(1.2f, EndlessNightmare.BuffFor(1.2f, 2, 5), 0.0001f);
        Assert.AreEqual(1.44f, EndlessNightmare.BuffFor(1.2f, 3, 5), 0.0001f);
        Assert.AreEqual(Mathf.Pow(1.2f, 4f), EndlessNightmare.BuffFor(1.2f, 5, 5), 0.0001f);
        Assert.AreEqual(Mathf.Pow(1.2f, 4f), EndlessNightmare.BuffFor(1.2f, 9, 5), 0.0001f);
        Assert.AreEqual(0.81f, EndlessNightmare.BuffFor(0.9f, 3, 5), 0.0001f);
    }

    // 1~3 發、3 發機率 20%：其餘平均分給 1、2 發
    [Test]
    public void TurretShots_MaxHasItsOwnChance_RestIsUniform()
    {
        Vector2Int range = new Vector2Int(1, 3);
        Assert.AreEqual(3, EndlessNightmare.RollShots(range, 0.2f, 0.1f, 0.9f));
        Assert.AreEqual(1, EndlessNightmare.RollShots(range, 0.2f, 0.5f, 0.1f));
        Assert.AreEqual(2, EndlessNightmare.RollShots(range, 0.2f, 0.5f, 0.9f));
        Assert.AreEqual(2, EndlessNightmare.RollShots(new Vector2Int(2, 3), 0.4f, 0.5f, 0.99f));
        Assert.AreEqual(3, EndlessNightmare.RollShots(new Vector2Int(2, 3), 0.4f, 0.39f, 0.0f));
    }

    // 使用者給的各階段數值 (後面的階段繼承前面加入的東西)
    [Test]
    public void DefaultStages_MatchTheDesign()
    {
        EndlessNightmare.StageSettings[] stages = EndlessNightmare.DefaultStages();
        Assert.AreEqual(4, stages.Length);

        Assert.AreEqual(new Vector2Int(1, 2), stages[0].turretShots);
        Assert.AreEqual(0f, stages[0].turretShieldChance);
        Assert.IsFalse(stages[0].energyBallShot);
        Assert.AreEqual(0.55f, stages[0].trooperChance, 0.0001f);
        Assert.AreEqual(0f, stages[0].minionChance);

        Assert.AreEqual(new Vector2Int(1, 3), stages[1].turretShots);
        Assert.AreEqual(0.2f, stages[1].maxShotChance, 0.0001f);
        Assert.AreEqual(0.3f, stages[1].turretShieldChance, 0.0001f);
        Assert.IsTrue(stages[1].energyBallShot);
        Assert.AreEqual(0.8f, stages[1].trooperChance, 0.0001f);
        Assert.AreEqual(0.6f, stages[1].minionChance, 0.0001f);
        Assert.IsFalse(stages[1].tailMinions);

        Assert.AreEqual(new Vector2Int(2, 3), stages[2].turretShots);
        Assert.AreEqual(0.4f, stages[2].maxShotChance, 0.0001f);
        Assert.AreEqual(0.5f, stages[2].turretShieldChance, 0.0001f);
        Assert.AreEqual(1f, stages[2].trooperChance, 0.0001f);
        Assert.AreEqual(0.8f, stages[2].minionChance, 0.0001f);
        Assert.IsTrue(stages[2].tailMinions);
        Assert.AreEqual(0f, stages[2].ringMissileChance);

        Assert.AreEqual(new Vector2Int(2, 3), stages[3].turretShots);
        Assert.AreEqual(0.7f, stages[3].turretShieldChance, 0.0001f);
        Assert.AreEqual(1f, stages[3].minionChance, 0.0001f);
        Assert.IsTrue(stages[3].energyBallShot);
        Assert.IsTrue(stages[3].tailMinions);
        Assert.AreEqual(0.8f, stages[3].ringMissileChance, 0.0001f);
        Assert.AreEqual(0.8f, stages[3].turretRespawnScale, 0.0001f);
        Assert.AreEqual(1f, stages[2].turretRespawnScale, 0.0001f);
    }
}
