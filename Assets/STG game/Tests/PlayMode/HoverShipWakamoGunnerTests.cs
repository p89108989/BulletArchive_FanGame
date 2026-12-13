using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 氣墊船上的 Wakamo 自己開槍 (使用者 2026-12-11)：迫擊砲普攻時，Wakamo 用第一階段的六連射模組朝玩家開槍
// (前五發 180° 掃射 + 第六發對準玩家的 7 發扇形)，不丟傘；她站在甲板上 (約 20 m 高)，子彈要往下飛到玩家身上
public class HoverShipWakamoGunnerTests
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

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private PlayerHealth CreatePlayer(Vector3 position)
    {
        GameObject player = Track(new GameObject("Player"));
        player.SetActive(false);
        player.transform.position = position;
        PlayerHealth health = player.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 30);
        TestUtil.SetField(health, "invincibilityDuration", 0f);
        player.AddComponent<PlayerStatModifiers>();
        player.SetActive(true);
        return health;
    }

    // 甲板上 20 m 高的 Wakamo；時間縮短，動畫段不放慢
    private HoverShipWakamoGunner CreateGunner(out BossLineShooter shooter)
    {
        GameObject ship = Track(new GameObject("Ship"));
        ship.SetActive(false);
        GameObject muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(ship.transform, false);
        muzzle.transform.localPosition = new Vector3(0f, 20f, 0f);
        shooter = ship.AddComponent<BossLineShooter>();
        TestUtil.SetField(shooter, "keepVertical", true);
        HoverShipWakamoGunner gunner = ship.AddComponent<HoverShipWakamoGunner>();
        TestUtil.SetField(gunner, "muzzle", muzzle.transform);
        TestUtil.SetField(gunner, "shotTimes", new[] { 0.05f, 0.1f, 0.15f, 0.2f, 0.25f });
        TestUtil.SetField(gunner, "burstTime", 0.35f);
        TestUtil.SetField(gunner, "clipLength", 0.45f);
        TestUtil.SetField(gunner, "slowSpeed", 1f);
        ship.SetActive(true);
        return gunner;
    }

    [UnityTest]
    public IEnumerator Gunner_FiresTheSixShotPattern_FiveSweepingShotsThenAFanOfSeven()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 60f));
        HoverShipWakamoGunner gunner = CreateGunner(out BossLineShooter shooter);

        bool done = false;
        gunner.StartCoroutine(Run(gunner.Attack(player), () => done = true));
        Assert.IsTrue(gunner.IsRunning);
        float deadline = Time.time + 3f;
        while (!done && Time.time < deadline) yield return null;

        Assert.IsTrue(done);
        Assert.IsFalse(gunner.IsRunning);
        Assert.AreEqual(12, shooter.ShotsFired, "5 sweeping shots + a fan of 7");
        Assert.AreEqual(7, shooter.LastVolleySize);
    }

    // 從 20 m 高的甲板往下打：子彈方向朝下，飛到玩家的位置
    [UnityTest]
    public IEnumerator Gunner_ShotsComeDownFromTheDeck_AndHitThePlayer()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 60f));
        HoverShipWakamoGunner gunner = CreateGunner(out BossLineShooter shooter);

        bool done = false;
        gunner.StartCoroutine(Run(gunner.Attack(player), () => done = true));
        float deadline = Time.time + 3f;
        while (!done && Time.time < deadline) yield return null;
        yield return new WaitForSeconds(0.5f);

        Assert.Less(shooter.LastDirection.y, -0.1f, "aimed down at the player, not flying level over their head");
        Assert.Less(player.CurrentHealth, 30, "the fan in the player's direction hits");
    }

    // 使用者 2026-12-12：即使玩家站在最側邊，氣墊船上 Wakamo 的六連射掃射仍固定在下半場地 (不往船後方掃)
    [UnityTest]
    public IEnumerator Gunner_SixShotSweep_StaysStrictlyInLowerHalf_EvenWhenPlayerIsAtTheFarSide()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-90f, 0.31f, 5f));
        HoverShipWakamoGunner gunner = CreateGunner(out BossLineShooter shooter);

        bool done = false;
        var directions = new List<Vector3>();
        gunner.StartCoroutine(Run(gunner.Attack(player), () => done = true));
        int seen = 0;
        float deadline = Time.time + 3f;
        while (!done && Time.time < deadline)
        {
            if (shooter.ShotsFired > seen)
            {
                seen = shooter.ShotsFired;
                directions.Add(shooter.LastDirection);
            }
            yield return null;
        }

        Assert.IsTrue(done);
        Assert.Greater(directions.Count, 0);
        foreach (Vector3 dir in directions)
        {
            Assert.Greater(dir.z, 0f, "every shot fires forward into the lower half (+Z), never backward");
        }
    }

    // 氣墊船上 Wakamo 的六連射前五發直接瞄準玩家位置 (即使玩家在側邊，每一發仍對準玩家而非盲掃)
    [UnityTest]
    public IEnumerator Gunner_FirstFiveShots_AimAtThePlayerPosition()
    {
        PlayerHealth player = CreatePlayer(new Vector3(30f, 0.31f, 60f));
        HoverShipWakamoGunner gunner = CreateGunner(out BossLineShooter shooter);

        bool done = false;
        var firstFive = new List<Vector3>();
        gunner.StartCoroutine(Run(gunner.Attack(player), () => done = true));
        int seen = 0;
        float deadline = Time.time + 3f;
        while (!done && Time.time < deadline)
        {
            if (shooter.ShotsFired > seen)
            {
                seen = shooter.ShotsFired;
                if (seen <= 5) firstFive.Add(shooter.LastDirection);
            }
            yield return null;
        }

        Assert.IsTrue(done);
        Assert.Greater(firstFive.Count, 0);
        Vector3 expectedFlat = new Vector3(30f, 0f, 60f).normalized;
        foreach (Vector3 dir in firstFive)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z).normalized;
            Assert.Greater(Vector3.Dot(flat, expectedFlat), 0.99f, "shot aims directly at the player");
        }
    }

    // 迫擊砲普攻時 Wakamo 同時開槍；開完槍才收砲，下一招不會蓋掉她的動作
    [UnityTest]
    public IEnumerator Brain_NormalAttack_WakamoShootsToo()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 60f));
        HoverShipWakamoGunner gunner = CreateGunner(out BossLineShooter shooter);
        GameObject ship = gunner.gameObject;
        ship.SetActive(false);
        EnemyHealth health = ship.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 1000);
        HoverShipBrain brain = ship.AddComponent<HoverShipBrain>();
        TestUtil.SetField(brain, "gunner", gunner);
        TestUtil.SetField(brain, "normalCooldown", 0.05f);
        TestUtil.SetField(brain, "normalStartTime", 0f);
        TestUtil.SetField(brain, "normalEndTime", 0f);
        TestUtil.SetField(brain, "firstEx01", 999f);
        TestUtil.SetField(brain, "firstEx02", 999f);
        TestUtil.SetField(brain, "ex03HealthThresholds", new float[0]);
        ship.SetActive(true);
        yield return null;

        brain.StartFighting(player, player.GetComponent<PlayerStatModifiers>());
        float deadline = Time.time + 3f;
        while (shooter.ShotsFired == 0 && Time.time < deadline) yield return null;

        Assert.Greater(shooter.ShotsFired, 0, "Wakamo shoots during the mortar attack");
        Object.Destroy(brain);
    }

    // 加壓 C (2026-12-11)：ex01 電磁球的同時 Wakamo 也開槍
    [UnityTest]
    public IEnumerator Brain_Ex01_WakamoShootsDuringTheOrbs()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 60f));
        HoverShipWakamoGunner gunner = CreateGunner(out BossLineShooter shooter);
        GameObject ship = gunner.gameObject;
        ship.SetActive(false);
        EnemyHealth health = ship.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 1000);
        HoverShipBrain brain = ship.AddComponent<HoverShipBrain>();
        TestUtil.SetField(brain, "gunner", gunner);
        TestUtil.SetField(brain, "normalCooldown", 999f);
        TestUtil.SetField(brain, "firstEx01", 0f);
        TestUtil.SetField(brain, "ex01FireDelay", 0f);
        TestUtil.SetField(brain, "ex01Duration", 0.1f);
        TestUtil.SetField(brain, "firstEx02", 999f);
        TestUtil.SetField(brain, "ex03HealthThresholds", new float[0]);
        ship.SetActive(true);
        yield return null;

        brain.StartFighting(player, player.GetComponent<PlayerStatModifiers>());
        float deadline = Time.time + 3f;
        while (shooter.ShotsFired == 0 && Time.time < deadline) yield return null;

        Assert.Greater(shooter.ShotsFired, 0, "Wakamo shoots during ex01");
        Object.Destroy(brain);
    }

    private static IEnumerator Run(IEnumerator routine, System.Action onDone)
    {
        yield return routine;
        onDone();
    }
}
