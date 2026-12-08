using NUnit.Framework;

// Wakamo 的彈匣 (使用者 2026-12-07 指定)：一次裝 3 發一般 + 1 發強化 (×1.5)，強化的最後射；
// F 可以溢補，最多 8 發，補進來的先射 (像 stack)
public class ShotMagazineTests
{
    [Test]
    public void Load_FiresNormalsFirst_EmpoweredLast()
    {
        ShotMagazine magazine = new ShotMagazine(8);
        magazine.Load(3, 1);

        Assert.AreEqual(4, magazine.Count);
        bool[] fired = new bool[4];
        for (int i = 0; i < 4; i++) Assert.IsTrue(magazine.TryTake(out fired[i]));
        CollectionAssert.AreEqual(new[] { false, false, false, true }, fired);
        Assert.IsFalse(magazine.TryTake(out _), "empty");
    }

    [Test]
    public void Load_OnTopOfRemainingRounds_NewRoundsFireFirst()
    {
        ShotMagazine magazine = new ShotMagazine(8);
        magazine.Load(3, 1);
        magazine.TryTake(out _);
        magazine.TryTake(out _);
        // 剩：一般、強化 → 補 4 發疊在上面
        magazine.Load(3, 1);

        Assert.AreEqual(6, magazine.Count);
        bool[] fired = new bool[6];
        for (int i = 0; i < 6; i++) magazine.TryTake(out fired[i]);
        CollectionAssert.AreEqual(new[] { false, false, false, true, false, true }, fired);
    }

    [Test]
    public void Load_OverCapacity_DropsTheOldestRounds()
    {
        ShotMagazine magazine = new ShotMagazine(8);
        magazine.Load(3, 1);
        magazine.TryTake(out _);
        magazine.Load(3, 1);
        magazine.Load(3, 1);

        Assert.AreEqual(8, magazine.Count, "capped at 8");
        bool[] fired = new bool[8];
        for (int i = 0; i < 8; i++) magazine.TryTake(out fired[i]);
        // 最上面兩次補充的 8 發留下，最早那批剩的 3 發被擠掉
        CollectionAssert.AreEqual(new[] { false, false, false, true, false, false, false, true }, fired);
    }

    [Test]
    public void IsEmpoweredFromTop_ListsTheNextRoundFirst()
    {
        ShotMagazine magazine = new ShotMagazine(8);
        magazine.Load(3, 1);

        Assert.IsFalse(magazine.IsEmpoweredFromTop(0));
        Assert.IsTrue(magazine.IsEmpoweredFromTop(3));
    }

    [TestCase(8, 1.5f, 12)]
    [TestCase(5, 1.5f, 8)]
    [TestCase(3, 1.5f, 5)]
    [TestCase(7, 1.5f, 11)]
    public void EmpoweredDamage_RoundsHalfUp(int baseDamage, float multiplier, int expected)
    {
        Assert.AreEqual(expected, ShotMagazine.EmpoweredDamage(baseDamage, multiplier));
    }

    // 「任意 4 格」：先扣比較多的那一色，扣到兩色一樣再平分
    [TestCase(50f, 30f, 40f, 20f, 20f)]
    [TestCase(30f, 50f, 40f, 20f, 20f)]
    [TestCase(80f, 10f, 40f, 40f, 10f)]
    [TestCase(40f, 0f, 40f, 0f, 0f)]
    [TestCase(20f, 20f, 40f, 0f, 0f)]
    public void SpendFromFuller_TakesFromTheFullerColourFirst(float blue, float yellow, float cost, float blueAfter, float yellowAfter)
    {
        Assert.IsTrue(EnergySplit.SpendFromFuller(blue, yellow, cost, out float spendBlue, out float spendYellow));
        Assert.AreEqual(blueAfter, blue - spendBlue, 0.001f);
        Assert.AreEqual(yellowAfter, yellow - spendYellow, 0.001f);
    }

    [Test]
    public void SpendFromFuller_NotEnoughInTotal_Fails()
    {
        Assert.IsFalse(EnergySplit.SpendFromFuller(20f, 10f, 40f, out _, out _));
    }
}
