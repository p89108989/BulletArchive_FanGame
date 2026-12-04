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

    private PlayerDroneStrike CreatePlayer(bool withHealth = false)
    {
        GameObject go = Track(new GameObject("Player"));
        go.SetActive(false);
        go.tag = "Player";
        Rigidbody body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        go.AddComponent<CapsuleCollider>();
        if (withHealth) go.AddComponent<PlayerHealth>();
        PlayerDroneStrike strike = go.AddComponent<PlayerDroneStrike>();
        // 演出 (降下 → 繞圈轟炸 → 飛走) 加速 20 倍：0.3 秒左右就全部炸完
        TestUtil.SetField(strike, "playbackSpeed", 20f);
        TestUtil.SetField(strike, "sortieInterval", 0f);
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

    // 三個角色的 Q 都和 Toki 一樣回 10 血 (可超過上限)
    [UnityTest]
    public IEnumerator Strike_HealsRio()
    {
        PlayerDroneStrike strike = CreatePlayer(true);
        PlayerHealth health = strike.GetComponent<PlayerHealth>();
        CreateEnemy("enemy", new Vector3(5f, 0f, 0f));
        yield return null;
        int before = health.CurrentHealth;

        Assert.IsTrue(strike.TryStrike());

        Assert.AreEqual(before + 10, health.CurrentHealth);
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
        Assert.AreEqual(100, near[0].CurrentHealth, "not yet: the drones are still coming down");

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

        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(1000, target.CurrentHealth, "cut-in (0.25 s) still playing");

        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(1000 - 5 * 30, target.CurrentHealth);
        Assert.AreEqual(2, strike.Charges);
    }

    // 每個目標一組無人機：在目標身上降下 → 繞圈期間分幾次轟炸 (總傷害不變) → 飛走後移除；目標移動時跟著走
    [UnityTest]
    public IEnumerator Strike_DronesCircleTheTarget_BombSeveralTimes_ThenLeave()
    {
        PlayerDroneStrike strike = CreatePlayer();
        TestUtil.SetField(strike, "playbackSpeed", 4f);
        GameObject sortie = Track(new GameObject("SortieTemplate"));
        sortie.SetActive(false);
        TestUtil.SetField(strike, "sortiePrefab", sortie);
        EnemyHealth target = CreateEnemy("target", new Vector3(10f, 0f, 0f), 1000);
        yield return null;

        strike.TryStrike();
        yield return new WaitForSeconds(0.25f);
        GameObject[] sorties = System.Array.FindAll(Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None), g => g.name == "SortieTemplate(Clone)");
        Assert.AreEqual(5, sorties.Length, "one drone pair per assigned target slot");
        Assert.AreEqual(1000, target.CurrentHealth, "still coming down");

        target.transform.position = new Vector3(20f, 0f, 0f);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(20f, sorties[0].transform.position.x, 0.01f, "follows the target");
        Assert.That(target.CurrentHealth, Is.InRange(1000 - 5 * 30 + 1, 999), "bombing in several hits, not all at once");

        yield return new WaitForSeconds(0.7f);
        Assert.AreEqual(1000 - 5 * 30, target.CurrentHealth, "same total damage");

        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(System.Array.TrueForAll(sorties, s => s == null), "drones fly off and are removed");
    }

    // 無人機組有外觀元件時：繞圈半徑依目標體型收緊 (無人機大小不變)，每次轟炸都開火
    [UnityTest]
    public IEnumerator Strike_FitsTheOrbitToTheTarget_AndFiresOnEveryBomb()
    {
        PlayerDroneStrike strike = CreatePlayer();
        TestUtil.SetField(strike, "playbackSpeed", 4f);
        TestUtil.SetField(strike, "droneCount", 1);
        GameObject sortie = Track(new GameObject("SortieTemplate"));
        sortie.SetActive(false);
        Transform drone = new GameObject("Drone").transform;
        drone.SetParent(sortie.transform, false);
        DroneSortieVisual visual = sortie.AddComponent<DroneSortieVisual>();
        TestUtil.SetField(visual, "drones", new[] { drone });
        GameObject flash = Track(new GameObject("ShotFlash"));
        flash.SetActive(false);
        TestUtil.SetField(visual, "muzzleFlashPrefab", flash);
        TestUtil.SetField(visual, "shotsPerVolley", 1);
        TestUtil.SetField(strike, "sortiePrefab", sortie);
        // 半徑 1 的小目標：無人機最小 16 倍，動畫繞圈半徑約 0.8 → 不收緊的話會繞在 12.8m 外
        CreateEnemy("target", new Vector3(10f, 0f, 0f), 1000);
        yield return null;

        strike.TryStrike();
        yield return new WaitForSeconds(0.2f);
        DroneSortieVisual spawned = Object.FindFirstObjectByType<DroneSortieVisual>();
        Assert.Less(spawned.OrbitScale, 0.5f, "orbit pulled in toward a small target");

        yield return new WaitForSeconds(1.0f);
        GameObject[] flashes = System.Array.FindAll(Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None), g => g.name == "ShotFlash(Clone)");
        Assert.AreEqual(3, flashes.Length, "one volley per bomb");
        foreach (GameObject g in flashes) Object.Destroy(g);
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
