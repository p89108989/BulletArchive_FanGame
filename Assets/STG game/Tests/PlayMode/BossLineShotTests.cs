using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Boss Wakamo 的子彈：和玩家版 Wakamo 一樣的長線條 (紅色)，直線飛、打到玩家扣血後消失；
// 路上的紅色符文 (IBossShotTarget) 會被通知一次，子彈穿過去繼續飛
public class BossLineShotTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    private class FakeTarget : IBossShotTarget
    {
        public Vector3 position;
        public int hits;
        public bool IsHitBy(Vector3 from, Vector3 to, float radius) => BossLineShooter.SegmentHits(from, to, position, radius + 1f);
        public void OnBossShotHit() => hits++;
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created) Object.Destroy(go);
        created.Clear();
    }

    private PlayerHealth CreatePlayer(Vector3 position)
    {
        GameObject player = new GameObject("Player");
        created.Add(player);
        player.SetActive(false);
        player.transform.position = position;
        PlayerHealth health = player.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        TestUtil.SetField(health, "invincibilityDuration", 0f);
        player.SetActive(true);
        return health;
    }

    private BossLineShooter CreateShooter(PlayerHealth player)
    {
        GameObject boss = new GameObject("Boss");
        created.Add(boss);
        BossLineShooter shooter = boss.AddComponent<BossLineShooter>();
        TestUtil.SetField(shooter, "speed", 100f);
        shooter.SetTarget(player);
        return shooter;
    }

    [UnityTest]
    public IEnumerator Shot_HitsThePlayerItIsAimedAt()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        BossLineShooter shooter = CreateShooter(player);
        yield return null;

        shooter.Fire(new Vector3(0f, 2f, 0f), Vector3.forward);
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(17, player.CurrentHealth, "3 damage per shot");
        Assert.AreEqual(0, shooter.ActiveCount, "gone after hitting");
    }

    [UnityTest]
    public IEnumerator Shot_MissesAPlayerOffItsLine()
    {
        PlayerHealth player = CreatePlayer(new Vector3(8f, 0f, 30f));
        BossLineShooter shooter = CreateShooter(player);
        yield return null;

        shooter.Fire(Vector3.zero, Vector3.forward);
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(20, player.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator Shot_PassesThroughARune_TellingItOnce_ThenHitsThePlayerBehind()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 60f));
        BossLineShooter shooter = CreateShooter(player);
        FakeTarget rune = new FakeTarget { position = new Vector3(0f, 0f, 30f) };
        BossLineShooter.Register(rune);
        yield return null;

        try
        {
            shooter.Fire(Vector3.zero, Vector3.forward);
            yield return new WaitForSeconds(1f);
        }
        finally
        {
            BossLineShooter.Unregister(rune);
        }

        Assert.AreEqual(1, rune.hits);
        Assert.AreEqual(17, player.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator Shot_ExpiresAfterItsRange()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, -30f));
        BossLineShooter shooter = CreateShooter(player);
        TestUtil.SetField(shooter, "range", 20f);
        yield return null;

        shooter.Fire(Vector3.zero, Vector3.forward);
        Assert.AreEqual(1, shooter.ActiveCount);
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(0, shooter.ActiveCount);
    }

    [Test]
    public void SegmentHits_UsesHorizontalDistanceToTheSegment()
    {
        Assert.IsTrue(BossLineShooter.SegmentHits(Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(0.9f, 5f, 5f), 1f), "height is ignored");
        Assert.IsFalse(BossLineShooter.SegmentHits(Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(1.1f, 0f, 5f), 1f));
        Assert.IsFalse(BossLineShooter.SegmentHits(Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 11.5f), 1f));
    }
}
