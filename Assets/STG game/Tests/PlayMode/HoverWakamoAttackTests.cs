using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// HoverCraft 第一階段 Wakamo 的攻擊與大腦 (使用者 2026-12-10)：
// 普通攻擊 1.5 秒冷卻一發；Exs 六連射 = 5 發逆時針掃射 + 1 次扇形 (7 發)；
// 溢傷機制優先觸發；暈眩中不出手；開場結束 (StartFighting) 前不出手
public class HoverWakamoAttackTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.Destroy(go);
        }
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
        player.SetActive(true);
        return health;
    }

    private HoverWakamoBrain CreateBoss(PlayerHealth player, bool withSixShot, out BossLineShooter shooter, out HoverOverflowMechanic mechanic)
    {
        GameObject boss = new GameObject("Wakamo");
        created.Add(boss);
        boss.SetActive(false);
        EnemyHealth health = boss.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 500);
        shooter = boss.AddComponent<BossLineShooter>();
        // 子彈飛不到玩家 (只數射了幾發)
        TestUtil.SetField(shooter, "range", 1f);
        TestUtil.SetField(shooter, "poolSize", 32);
        HoverWakamoNormalAttack normal = boss.AddComponent<HoverWakamoNormalAttack>();
        TestUtil.SetField(normal, "windup", 0.05f);
        TestUtil.SetField(normal, "recover", 0.05f);
        HoverWakamoSixShot sixShot = boss.AddComponent<HoverWakamoSixShot>();
        TestUtil.SetField(sixShot, "shotTimes", new[] { 0.1f, 0.15f, 0.2f, 0.25f, 0.3f });
        TestUtil.SetField(sixShot, "burstTime", 0.4f);
        TestUtil.SetField(sixShot, "slowFrom", 0.1f);
        TestUtil.SetField(sixShot, "slowUntil", 0.3f);
        TestUtil.SetField(sixShot, "clipLength", 0.5f);
        TestUtil.SetField(sixShot, "firstDelay", withSixShot ? 0f : 999f);
        mechanic = boss.AddComponent<HoverOverflowMechanic>();
        HoverWakamoBrain brain = boss.AddComponent<HoverWakamoBrain>();
        boss.SetActive(true);
        brain.Initialize(player, null, new Vector2(-100f, -100f), new Vector2(100f, 100f));
        return brain;
    }

    [UnityTest]
    public IEnumerator BeforeTheOpeningEnds_SheDoesNotShoot()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        CreateBoss(player, false, out BossLineShooter shooter, out _);

        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(0, shooter.ShotsFired);
    }

    [UnityTest]
    public IEnumerator NormalAttack_OneShotEveryCooldown_AimedAtThePlayer()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        HoverWakamoBrain brain = CreateBoss(player, false, out BossLineShooter shooter, out _);

        brain.StartFighting();
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(1, shooter.ShotsFired);
        yield return new WaitForSeconds(1.0f);
        Assert.AreEqual(1, shooter.ShotsFired, "1.5 s cooldown");
        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(2, shooter.ShotsFired);
        Assert.AreEqual(0f, Vector3.Angle(shooter.LastDirection, Vector3.forward), 1f);
    }

    [UnityTest]
    public IEnumerator SixShot_FiresFiveSweepShotsThenASevenShotFan()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        HoverWakamoBrain brain = CreateBoss(player, true, out BossLineShooter shooter, out _);

        brain.StartFighting();
        yield return new WaitForSeconds(0.1f);
        Assert.IsTrue(brain.IsAttacking);
        float timeout = Time.time + 2f;
        while (shooter.ShotsFired < 12 && Time.time < timeout) yield return null;

        Assert.AreEqual(12, shooter.ShotsFired, "5 + 7");
        Assert.AreEqual(7, shooter.LastVolleySize, "the last 7 leave together as a fan");
    }

    // 音效 (2026-12-11)：六連射時講 wakamo_exskill_level_1
    [UnityTest]
    public IEnumerator SixShot_SheCallsOutHerExSkill()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        HoverWakamoBrain brain = CreateBoss(player, true, out _, out _);
        AudioClip line = AudioClip.Create("ExLine", 441, 1, 44100, false);
        TestUtil.SetField(brain.GetComponent<HoverWakamoSixShot>(), "voice", new SoundEffect(line, 1f));
        bool spoke = false;
        System.Action<AudioClip> record = clip => spoke |= clip == line;
        GameAudio.OnSfxPlayed += record;
        try
        {
            brain.StartFighting();
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(spoke);
        }
        finally
        {
            GameAudio.OnSfxPlayed -= record;
        }
    }

    [UnityTest]
    public IEnumerator SixShot_SheFacesEveryShotsDirection()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        HoverWakamoBrain brain = CreateBoss(player, true, out BossLineShooter shooter, out _);

        brain.StartFighting();
        float timeout = Time.time + 2f;
        int checkedShots = 0;
        int seen = 0;
        while (shooter.ShotsFired < 5 && Time.time < timeout)
        {
            yield return null;
            if (shooter.ShotsFired == seen) continue;

            seen = shooter.ShotsFired;
            Vector3 shot = shooter.LastDirection;
            shot.y = 0f;
            Assert.Less(Vector3.Angle(brain.transform.forward, shot), 1f, "shot " + seen);
            checkedShots++;
        }
        Assert.GreaterOrEqual(checkedShots, 3, "the sweep crosses 180°, so she has to keep turning");
    }

    [UnityTest]
    public IEnumerator MechanicIntro_SheStopsAttacking_UntilTheCallsignEnds()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        HoverWakamoBrain brain = CreateBoss(player, false, out BossLineShooter shooter, out HoverOverflowMechanic mechanic);
        TestUtil.SetField(mechanic, "bombDuration", 5f);
        TestUtil.SetField(mechanic, "castDuration", 0.6f);
        TestUtil.SetField(mechanic, "runeSpawnDelay", 0.3f);
        TestUtil.SetField(brain.GetComponent<HoverWakamoNormalAttack>(), "cooldown", 0.1f);
        brain.StartFighting();
        yield return new WaitForSeconds(0.3f);

        TestUtil.SetField(mechanic, "openingTriggerAt", Time.time);
        yield return new WaitForSeconds(0.1f);
        int before = shooter.ShotsFired;
        yield return new WaitForSeconds(0.35f);
        Assert.IsTrue(mechanic.IsCasting);
        Assert.AreEqual(before, shooter.ShotsFired, "no shots during the performance");

        yield return new WaitForSeconds(0.5f);
        Assert.IsFalse(mechanic.IsCasting);
        Assert.Greater(shooter.ShotsFired, before, "back to shooting once the runes are out");
    }


    [UnityTest]
    public IEnumerator Stunned_SheStopsShooting()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        HoverWakamoBrain brain = CreateBoss(player, false, out BossLineShooter shooter, out HoverOverflowMechanic mechanic);
        TestUtil.SetField(mechanic, "<IsStunned>k__BackingField", true);

        brain.StartFighting();
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(0, shooter.ShotsFired);

        TestUtil.SetField(mechanic, "<IsStunned>k__BackingField", false);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(1, shooter.ShotsFired);
    }

    [UnityTest]
    public IEnumerator OverflowMechanic_StartsWhenDue_AndSheKeepsShootingDuringIt()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        HoverWakamoBrain brain = CreateBoss(player, false, out BossLineShooter shooter, out HoverOverflowMechanic mechanic);
        TestUtil.SetField(mechanic, "bombDuration", 5f);
        TestUtil.SetField(mechanic, "castDuration", 0.05f);
        TestUtil.SetField(mechanic, "runeSpawnDelay", 0f);

        brain.StartFighting();
        brain.GetComponent<EnemyHealth>().TakeDamage(325);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(mechanic.IsRunning, "35%");
        // 觸發時打斷的普通攻擊已經開始算 1.5 秒冷卻
        yield return new WaitForSeconds(1.6f);

        Assert.IsTrue(mechanic.IsRunning);
        Assert.GreaterOrEqual(shooter.ShotsFired, 1, "she still shoots so the player can lure her onto red runes");
    }

    [UnityTest]
    public IEnumerator Death_EndsThePhase_AndSheStops()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        HoverWakamoBrain brain = CreateBoss(player, false, out BossLineShooter shooter, out HoverOverflowMechanic mechanic);
        brain.StartFighting();
        yield return new WaitForSeconds(0.1f);

        brain.GetComponent<EnemyHealth>().TakeDamage(999);
        int shots = shooter.ShotsFired;
        yield return new WaitForSeconds(2f);

        Assert.AreEqual(shots, shooter.ShotsFired);
        Assert.IsFalse(mechanic.ShouldTrigger);
    }

    [UnityTest]
    public IEnumerator SheTurnsToFaceThePlayer()
    {
        PlayerHealth player = CreatePlayer(new Vector3(30f, 0f, 0f));
        HoverWakamoBrain brain = CreateBoss(player, false, out _, out _);
        brain.StartFighting();

        yield return new WaitForSeconds(0.6f);

        Assert.Less(Vector3.Angle(brain.transform.forward, Vector3.right), 5f);
    }
}
