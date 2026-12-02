using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Rio 的特殊技能 (無人機轟炸)：
// 發動 — 花一次次數，無人機飛到 Boss / 最近的敵人身邊，到達後各造成一次傷害；目標不足時多的打 Boss (或最近的)
// 次數 — 每場有上限，用完不能發動；場上沒有敵人時不扣次數
// 道具 — 特殊敵人 (盾兵) 被打倒時掉落，撿到回復次數；次數已滿時留在地上
public class DroneStrikeTests
{
    private readonly List<Object> spawned = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in spawned)
        {
            if (o != null) Object.Destroy(o);
        }

        spawned.Clear();
        foreach (DroneChargePickup pickup in Object.FindObjectsByType<DroneChargePickup>(FindObjectsSortMode.None)) Object.Destroy(pickup.gameObject);
    }

    private T Track<T>(T o) where T : Object
    {
        spawned.Add(o);
        return o;
    }

    private PlayerDroneStrike CreatePlayer()
    {
        GameObject go = Track(new GameObject("Player"));
        go.SetActive(false);
        go.tag = "Player";
        Rigidbody body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        go.AddComponent<CapsuleCollider>();
        PlayerDroneStrike strike = go.AddComponent<PlayerDroneStrike>();
        TestUtil.SetField(strike, "flightTime", 0.2f);
        TestUtil.SetField(strike, "launchInterval", 0f);
        go.SetActive(true);
        return strike;
    }

    private EnemyHealth CreateEnemy(string name, Vector3 position, int maxHealth = 100, bool countsAsKill = true, bool boss = false)
    {
        GameObject go = Track(new GameObject(name));
        go.SetActive(false);
        go.transform.position = position;
        go.AddComponent<BoxCollider>().isTrigger = true;
        EnemyHealth health = go.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", maxHealth);
        TestUtil.SetField(health, "countsAsKill", countsAsKill);
        if (boss) go.AddComponent<BossDeathPerformance>();
        go.SetActive(true);
        return health;
    }

    [UnityTest]
    public IEnumerator Strike_HitsTheFiveNearest_WhenTheDronesArrive()
    {
        PlayerDroneStrike strike = CreatePlayer();
        EnemyHealth[] near = new EnemyHealth[5];
        for (int i = 0; i < 5; i++) near[i] = CreateEnemy("near" + i, new Vector3(5f + i * 3f, 0f, 0f));
        EnemyHealth far = CreateEnemy("far", new Vector3(0f, 0f, 80f));
        yield return null;

        Assert.IsTrue(strike.TryStrike());
        Assert.AreEqual(2, strike.Charges);
        Assert.AreEqual(100, near[0].CurrentHealth, "not yet: the drones are still flying");

        yield return new WaitForSeconds(0.5f);
        foreach (EnemyHealth enemy in near) Assert.AreEqual(70, enemy.CurrentHealth, enemy.name);
        Assert.AreEqual(100, far.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator Strike_FewEnemies_TheBossTakesTheExtraDrones()
    {
        PlayerDroneStrike strike = CreatePlayer();
        EnemyHealth minion = CreateEnemy("minion", new Vector3(5f, 0f, 0f));
        EnemyHealth boss = CreateEnemy("boss", new Vector3(0f, 0f, 60f), 1000, boss: true);
        yield return null;

        strike.TryStrike();
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(70, minion.CurrentHealth);
        Assert.AreEqual(1000 - 4 * 30, boss.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator Strike_SkipsEnergyShields_AndHitsTheBody()
    {
        PlayerDroneStrike strike = CreatePlayer();
        EnemyHealth shield = CreateEnemy("shield", new Vector3(3f, 0f, 0f), 40, countsAsKill: false);
        EnemyHealth body = CreateEnemy("body", new Vector3(6f, 0f, 0f), 500);
        yield return null;

        strike.TryStrike();
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(40, shield.CurrentHealth);
        Assert.AreEqual(500 - 5 * 30, body.CurrentHealth);
    }

    // 還沒出場 / 已經退場的敵人 (直升機、坦克把模型和碰撞體藏起來) 打不到，不能當目標
    [UnityTest]
    public IEnumerator Strike_SkipsEnemiesThatAreOffStage()
    {
        PlayerDroneStrike strike = CreatePlayer();
        EnemyHealth hidden = CreateEnemy("hidden", new Vector3(3f, 0f, 0f));
        GameObject model = new GameObject("Model");
        model.transform.SetParent(hidden.transform, false);
        Object.Destroy(hidden.GetComponent<BoxCollider>());
        model.AddComponent<BoxCollider>();
        model.SetActive(false);
        EnemyHealth visible = CreateEnemy("visible", new Vector3(10f, 0f, 0f), 500);
        yield return null;

        strike.TryStrike();
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(100, hidden.CurrentHealth);
        Assert.AreEqual(500 - 5 * 30, visible.CurrentHealth);
    }

    // 有特寫演出時：按下先播特寫，特寫結束才派出無人機；特寫中不能再發動
    private SkillCutIn AttachCutIn(PlayerDroneStrike strike)
    {
        GameObject go = Track(new GameObject("CutIn"));
        go.SetActive(false);
        SkillCutIn cutIn = go.AddComponent<SkillCutIn>();
        TestUtil.SetField(cutIn, "openTime", 0.05f);
        TestUtil.SetField(cutIn, "holdTime", 0.15f);
        TestUtil.SetField(cutIn, "closeTime", 0.05f);
        TestUtil.SetField(cutIn, "flashTime", 0.05f);
        TestUtil.SetField(strike, "cutIn", cutIn);
        return cutIn;
    }

    [UnityTest]
    public IEnumerator Strike_WithCutIn_DronesLeaveAfterTheCutIn()
    {
        PlayerDroneStrike strike = CreatePlayer();
        AttachCutIn(strike);
        EnemyHealth target = CreateEnemy("target", new Vector3(5f, 0f, 0f), 1000);
        yield return null;

        Assert.IsTrue(strike.TryStrike());
        Assert.AreEqual(2, strike.Charges);
        Assert.IsFalse(strike.TryStrike(), "cut-in still playing");

        yield return new WaitForSeconds(0.35f);
        Assert.AreEqual(1000, target.CurrentHealth, "cut-in 0.25 s + flight 0.2 s: not there yet");

        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(1000 - 5 * 30, target.CurrentHealth);
        Assert.AreEqual(2, strike.Charges);
    }

    // 發動時在 Rio 身邊放無人機登場演出 (面向和 Rio 一樣)
    [UnityTest]
    public IEnumerator Strike_SpawnsTheEscortAtThePlayer()
    {
        PlayerDroneStrike strike = CreatePlayer();
        strike.transform.SetPositionAndRotation(new Vector3(3f, 0f, 4f), Quaternion.Euler(0f, 90f, 0f));
        GameObject escort = Track(new GameObject("EscortTemplate"));
        escort.SetActive(false);
        TestUtil.SetField(strike, "escortPrefab", escort);
        CreateEnemy("target", new Vector3(10f, 0f, 0f), 1000);
        yield return null;

        strike.TryStrike();

        GameObject spawned = GameObject.Find("EscortTemplate(Clone)");
        Assert.IsNotNull(spawned);
        Track(spawned);
        Assert.IsTrue(spawned.activeSelf);
        Assert.AreEqual(new Vector3(3f, 0f, 4f), spawned.transform.position);
        Assert.AreEqual(90f, spawned.transform.eulerAngles.y, 0.01f);
    }

    [UnityTest]
    public IEnumerator Strike_EnemiesGoneDuringTheCutIn_GivesTheChargeBack()
    {
        PlayerDroneStrike strike = CreatePlayer();
        AttachCutIn(strike);
        EnemyHealth target = CreateEnemy("target", new Vector3(5f, 0f, 0f));
        yield return null;

        strike.TryStrike();
        target.TakeDamage(1000);
        yield return new WaitForSeconds(0.4f);

        Assert.AreEqual(3, strike.Charges);
    }

    [UnityTest]
    public IEnumerator Strike_NoEnemies_KeepsTheCharge()
    {
        PlayerDroneStrike strike = CreatePlayer();
        yield return null;

        Assert.IsFalse(strike.TryStrike());
        Assert.AreEqual(3, strike.Charges);
    }

    [UnityTest]
    public IEnumerator Strike_OutOfCharges_CannotStrike()
    {
        PlayerDroneStrike strike = CreatePlayer();
        CreateEnemy("target", new Vector3(5f, 0f, 0f), 100000);
        yield return null;

        Assert.IsTrue(strike.TryStrike());
        Assert.IsTrue(strike.TryStrike());
        Assert.IsTrue(strike.TryStrike());
        Assert.IsFalse(strike.TryStrike());
        Assert.AreEqual(0, strike.Charges);
    }

    [UnityTest]
    public IEnumerator AddCharges_StopsAtTheMaximum()
    {
        PlayerDroneStrike strike = CreatePlayer();
        CreateEnemy("target", new Vector3(5f, 0f, 0f), 100000);
        yield return null;

        Assert.IsFalse(strike.AddCharges(1), "already full");
        strike.TryStrike();
        Assert.IsTrue(strike.AddCharges(5));
        Assert.AreEqual(3, strike.Charges);
    }

    private DroneChargePickup CreatePickup(Vector3 position)
    {
        GameObject go = Track(new GameObject("Pickup"));
        go.transform.position = position;
        go.AddComponent<SphereCollider>().radius = 1.5f;
        return go.AddComponent<DroneChargePickup>();
    }

    [UnityTest]
    public IEnumerator Pickup_RestoresACharge_ButStaysWhileFull()
    {
        PlayerDroneStrike strike = CreatePlayer();
        CreateEnemy("target", new Vector3(30f, 0f, 0f), 100000);
        DroneChargePickup pickup = CreatePickup(Vector3.zero);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.IsTrue(pickup != null, "full: left on the ground");

        strike.TryStrike();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.IsTrue(pickup == null, "picked up");
        Assert.AreEqual(3, strike.Charges);
    }

    [UnityTest]
    public IEnumerator Drop_KilledSpecialEnemy_LeavesAPickup_DemolishedDoesNot()
    {
        CreatePlayer();
        GameObject template = Track(new GameObject("PickupTemplate"));
        template.SetActive(false);
        template.AddComponent<SphereCollider>();
        template.AddComponent<DroneChargePickup>();

        EnemyHealth killed = CreateEnemy("killed", new Vector3(20f, 5f, 0f));
        EnemyHealth demolished = CreateEnemy("demolished", new Vector3(-20f, 5f, 0f));
        foreach (EnemyHealth enemy in new[] { killed, demolished })
        {
            enemy.gameObject.SetActive(false);
            DroneChargeDrop drop = enemy.gameObject.AddComponent<DroneChargeDrop>();
            TestUtil.SetField(drop, "pickupPrefab", template);
            enemy.gameObject.SetActive(true);
        }

        yield return null;
        killed.TakeDamage(1000);
        demolished.Demolish();
        yield return null;

        DroneChargePickup[] pickups = Object.FindObjectsByType<DroneChargePickup>(FindObjectsSortMode.None);
        Assert.AreEqual(1, pickups.Length);
        Assert.AreEqual(20f, pickups[0].transform.position.x, 0.01f, "dropped where the enemy fell");
    }
}
