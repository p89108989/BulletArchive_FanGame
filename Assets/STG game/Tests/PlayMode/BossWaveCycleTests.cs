using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Perorozilla 的波次事件 (使用者 2026-12-08)：召喚 → 雷射 → 吸收 依固定時間表進行，
// 事件之間的空檔石塊與水球照常丟；事件前先預約攻擊權，普通攻擊不會把事件往後擠
public class BossWaveCycleTests
{
    private GameObject boss;

    [TearDown]
    public void TearDown()
    {
        if (boss != null) Object.Destroy(boss);
    }

    [Test]
    public void Gate_Reserved_BlocksOthers_ButNotTheReserver()
    {
        boss = new GameObject("Boss");
        BossAttackGate gate = boss.AddComponent<BossAttackGate>();
        Object reserver = boss.transform;
        Object other = gate;

        gate.Reserve(reserver);

        Assert.IsFalse(gate.TryAcquire(other));
        Assert.IsTrue(gate.TryAcquire(reserver));
        gate.Release(reserver);
        Assert.IsTrue(gate.TryAcquire(other), "the reservation is used up once acquired");
    }

    [Test]
    public void Gate_HigherPriorityReservation_Overrides_ButNotTheOtherWay()
    {
        boss = new GameObject("Boss");
        BossAttackGate gate = boss.AddComponent<BossAttackGate>();
        Object waterBall = boss.transform;
        Object waveEvent = gate;

        gate.Reserve(waterBall, 0);
        gate.Reserve(waveEvent, 10);
        gate.Reserve(waterBall, 0);

        Assert.IsFalse(gate.TryAcquire(waterBall), "the wave event keeps its reservation");
        Assert.IsTrue(gate.TryAcquire(waveEvent));
    }

    // 預約記下事件開始的時間：來得及在那之前做完的普通攻擊照樣可以出手，事件前不會乾等
    [Test]
    public void Gate_AttackThatFinishesBeforeTheReservedStart_MayStillGo()
    {
        boss = new GameObject("Boss");
        BossAttackGate gate = boss.AddComponent<BossAttackGate>();
        Object waveEvent = gate;
        Object rocks = boss.transform;

        gate.Reserve(waveEvent, 10, Time.time + 4f);

        Assert.IsFalse(gate.TryAcquire(rocks, 5f), "would run into the event");
        Assert.IsFalse(gate.TryAcquire(rocks), "unknown length = not allowed");
        Assert.IsTrue(gate.TryAcquire(rocks, 3f), "a 3 s rock fits");
        gate.Release(rocks);
        Assert.IsTrue(gate.TryAcquire(waveEvent), "the reservation is still there for the event");
    }

    // 最貪心的普通攻擊：放掉攻擊權的同一幀就再搶回來
    private static IEnumerator GreedyBasicAttack(BossAttackGate gate, Object owner)
    {
        gate.TryAcquire(owner);
        while (true)
        {
            yield return new WaitForSeconds(0.3f);
            gate.Release(owner);
            gate.TryAcquire(owner);
        }
    }

    // 水球冷卻好了就排隊預約：石塊連續丟也插得進去 (使用者：水球 9 秒一顆)
    [UnityTest]
    public IEnumerator WaterBall_GetsItsTurn_EvenBetweenBackToBackRocks()
    {
        boss = new GameObject("Boss");
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        BossAttackGate gate = boss.AddComponent<BossAttackGate>();
        BossWaterBallAttack water = boss.AddComponent<BossWaterBallAttack>();
        GameObject placeholder = new GameObject("Placeholder");
        placeholder.SetActive(false);
        placeholder.transform.SetParent(boss.transform);
        TestUtil.SetField(water, "animator", boss.AddComponent<Animator>());
        TestUtil.SetField(water, "mouth", boss.transform);
        TestUtil.SetField(water, "waterBallPrefab", placeholder);
        TestUtil.SetField(water, "ripplePrefab", placeholder);
        TestUtil.SetField(water, "target", boss.transform);
        TestUtil.SetField(water, "firstAttackDelay", 0.1f);
        // 只看有沒有輪到，不讓它真的丟
        TestUtil.SetField(water, "throwDelay", 5f);
        Object rocks = boss.transform;
        boss.SetActive(true);
        water.StartCoroutine(GreedyBasicAttack(gate, rocks));

        var ownerField = typeof(BossAttackGate).GetField("owner", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        bool waterGotTurn = false;
        for (float elapsed = 0f; elapsed < 1f && !waterGotTurn; elapsed += Time.deltaTime)
        {
            waterGotTurn = (Object)ownerField.GetValue(gate) == water;
            yield return null;
        }

        Assert.IsTrue(waterGotTurn);
    }

    // 一直搶攻擊權的普通攻擊 (每次佔 0.3 秒)
    private static IEnumerator BusyBasicAttack(BossAttackGate gate, Object owner)
    {
        while (true)
        {
            if (gate.TryAcquire(owner))
            {
                yield return new WaitForSeconds(0.3f);
                gate.Release(owner);
            }
            yield return null;
        }
    }

    // 普通攻擊不能斷：輪到石塊時 Boss 正在做別的，等那招做完就丟，而不是整次跳過
    [UnityTest]
    public IEnumerator Debris_WaitingForTurn_ThrowsRightAfterTheOtherAttack()
    {
        boss = new GameObject("Boss");
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        BossAttackGate gate = boss.AddComponent<BossAttackGate>();
        BossDebrisAttack debris = boss.AddComponent<BossDebrisAttack>();
        GameObject placeholder = new GameObject("Placeholder");
        placeholder.SetActive(false);
        placeholder.transform.SetParent(boss.transform);
        TestUtil.SetField(debris, "animator", boss.AddComponent<Animator>());
        TestUtil.SetField(debris, "mouth", boss.transform);
        TestUtil.SetField(debris, "debrisPrefabs", new[] { placeholder });
        TestUtil.SetField(debris, "strikePrefab", placeholder);
        TestUtil.SetField(debris, "target", boss.transform);
        TestUtil.SetField(debris, "firstAttackDelay", 0f);
        TestUtil.SetField(debris, "attackInterval", 1f);
        // 這個測試只看何時拿到攻擊權，不讓它真的吐石塊
        TestUtil.SetField(debris, "spitDelay", 5f);
        TestUtil.SetField(debris, "attackDuration", 6f);
        TestUtil.SetField(debris, "waitForTurn", true);
        Object other = boss.transform;
        gate.TryAcquire(other);
        boss.SetActive(true);

        for (float elapsed = 0f; elapsed < 0.4f; elapsed += Time.deltaTime) yield return null;
        gate.Release(other);
        for (float elapsed = 0f; elapsed < 0.15f; elapsed += Time.deltaTime) yield return null;

        Assert.IsFalse(gate.TryAcquire(other), "the rocks took the turn right away instead of waiting for the next 1 s tick");
    }

    [UnityTest]
    public IEnumerator Cycle_RunsSummonLaserAbsorb_OnSchedule_EvenWithBasicAttacksRunning()
    {
        boss = new GameObject("Boss");
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        BossAttackGate gate = boss.AddComponent<BossAttackGate>();
        FakeWaveStep summon = boss.AddComponent<FakeWaveStep>();
        FakeWaveStep laser = boss.AddComponent<FakeWaveStep>();
        FakeWaveStep absorb = boss.AddComponent<FakeWaveStep>();
        BossWaveCycle cycle = boss.AddComponent<BossWaveCycle>();
        TestUtil.SetField(cycle, "summonStep", summon);
        TestUtil.SetField(cycle, "laserStep", laser);
        TestUtil.SetField(cycle, "absorbStep", absorb);
        TestUtil.SetField(cycle, "firstWaveDelay", 0.4f);
        TestUtil.SetField(cycle, "laserTime", 0.8f);
        TestUtil.SetField(cycle, "absorbTime", 1.6f);
        TestUtil.SetField(cycle, "restAfterAbsorb", 0.5f);
        TestUtil.SetField(cycle, "reserveLead", 0.35f);
        boss.SetActive(true);
        float start = Time.time;
        cycle.StartCoroutine(BusyBasicAttack(gate, boss.transform));

        // 第一波 0.4 召喚、1.2 雷射、2.0 吸收 (0.1 秒) → 休息 0.5 → 2.6 第二波召喚
        for (float elapsed = 0f; elapsed < 2.9f; elapsed += Time.deltaTime) yield return null;

        Assert.AreEqual(2, summon.startTimes.Count, "two waves");
        Assert.AreEqual(0.4f, summon.startTimes[0] - start, 0.1f);
        Assert.AreEqual(1.2f, laser.startTimes[0] - start, 0.1f, "laser at summon + laserTime");
        Assert.AreEqual(2.0f, absorb.startTimes[0] - start, 0.1f, "absorb at summon + absorbTime");
        Assert.AreEqual(2.6f, summon.startTimes[1] - start, 0.15f, "rest after the absorb finishes");
    }
}
