using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 砲台齊射：每輪挑 turretsPerVolley 座「還在」的砲台 (輪流、同一輪不重複)，每座打 bulletsPerShot 範圍內隨機的發數；
// 每座砲台一組扇形同時射出 (每發顏色各自隨機、夾角隨機)
public class TurretVolleyTests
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
    }

    private T Track<T>(T o) where T : Object
    {
        spawned.Add(o);
        return o;
    }

    private EnemyBulletSpawner CreateSpawner(int turrets, int perVolley, Vector2Int bullets, out Transform[] points, int destroyedTurrets = 0, float staggerChance = 0f)
    {
        GameObject bullet = Track(new GameObject("BulletTemplate"));
        bullet.AddComponent<SphereCollider>().isTrigger = true;
        bullet.AddComponent<EnemyBullet>();
        bullet.SetActive(false);

        Transform target = Track(new GameObject("Target")).transform;
        target.position = new Vector3(0f, 0f, 50f);
        points = new Transform[turrets];
        for (int i = 0; i < turrets; i++)
        {
            points[i] = Track(new GameObject("Turret" + i)).transform;
            points[i].position = new Vector3(i * 10f, 0f, 0f);
            // 啟用發射器時就會射第一輪，被摧毀的砲台要在那之前關掉
            if (i < destroyedTurrets) points[i].gameObject.SetActive(false);
        }

        GameObject go = Track(new GameObject("Spawner"));
        go.SetActive(false);
        EnemyBulletSpawner spawner = go.AddComponent<EnemyBulletSpawner>();
        TestUtil.SetField(spawner, "bulletPrefab", bullet);
        TestUtil.SetField(spawner, "spawnPoints", points);
        TestUtil.SetField(spawner, "target", target);
        // 齊射輪等 0.2 秒開火 (下一輪在 0.4 秒)：等 FirstRound 就只看到第一輪
        TestUtil.SetField(spawner, "fireInterval", 0.2f);
        TestUtil.SetField(spawner, "turretsPerVolley", perVolley);
        TestUtil.SetField(spawner, "bulletsPerShot", bullets);
        TestUtil.SetField(spawner, "staggerChance", staggerChance);
        TestUtil.SetField(spawner, "staggerTimes", new[] { 0.1f, 0.2f, 0.3f });
        go.SetActive(true);
        return spawner;
    }

    // 等到第一輪齊射開火、第二輪還沒開火的時間點
    private static WaitForSeconds FirstRound() => new WaitForSeconds(0.3f);

    // 依序開火：一輪開始後在 staggerTimes 的時間點一座接一座開火，最後一座開火後這一輪才結束，下一輪接著開始
    [UnityTest]
    public IEnumerator Staggered_TurretsFireOneAfterAnother_ThenTheNextRoundStarts()
    {
        CreateSpawner(5, 3, new Vector2Int(2, 2), out _, staggerChance: 1f);
        yield return null;
        Assert.AreEqual(0, ActiveBullets(), "first turret waits for 0.1s");

        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(2, ActiveBullets(), "one turret so far");

        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(6, ActiveBullets(), "all three at 0.1 / 0.2 / 0.3; the next round's first shot is at 0.4");

        yield return new WaitForSeconds(0.1f);
        Assert.AreEqual(8, ActiveBullets(), "next round started after the third turret");
    }

    // 齊射：先等 fireInterval 秒，3 座一起開火
    [UnityTest]
    public IEnumerator Volley_WaitsTheInterval_ThenAllFireTogether()
    {
        CreateSpawner(5, 3, new Vector2Int(2, 2), out _, staggerChance: 0f);
        yield return new WaitForSeconds(0.1f);
        Assert.AreEqual(0, ActiveBullets(), "still waiting");

        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(6, ActiveBullets());
    }

    private static int ActiveBullets()
    {
        int count = 0;
        foreach (EnemyBullet bullet in Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None))
        {
            if (bullet.gameObject.activeInHierarchy) count++;
        }

        return count;
    }

    [UnityTest]
    public IEnumerator Volley_ThreeTurrets_FireAFanEach()
    {
        CreateSpawner(5, 3, new Vector2Int(4, 4), out _);
        yield return FirstRound();

        Assert.AreEqual(12, ActiveBullets(), "3 turrets x 4 bullets, all at once");
    }

    [UnityTest]
    public IEnumerator Volley_SkipsDestroyedTurrets()
    {
        CreateSpawner(4, 3, new Vector2Int(2, 2), out _, 2);
        yield return FirstRound();

        Assert.AreEqual(4, ActiveBullets(), "only 2 turrets left, no turret fires twice in one volley");
    }

    [UnityTest]
    public IEnumerator Volley_BulletCountStaysInRange()
    {
        CreateSpawner(1, 1, new Vector2Int(2, 3), out _);
        yield return FirstRound();

        Assert.That(ActiveBullets(), Is.InRange(2, 3));
    }

    // 每座砲台每輪只射一組扇形，之後不會再補射
    [UnityTest]
    public IEnumerator EachTurret_FiresASingleFan()
    {
        CreateSpawner(1, 1, new Vector2Int(3, 3), out _);
        yield return FirstRound();

        Assert.AreEqual(3, ActiveBullets());
    }

    // 同一組扇形裡每一發的顏色各自隨機：多射幾組，一定會出現同一組裡混色的情況
    [UnityTest]
    public IEnumerator BulletsInAFan_CanHaveDifferentColors()
    {
        CreateSpawner(20, 20, new Vector2Int(3, 3), out _);
        yield return FirstRound();

        var colors = new HashSet<BulletPolarity>();
        foreach (EnemyBullet bullet in Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None))
        {
            if (bullet.gameObject.activeInHierarchy) colors.Add(bullet.Polarity);
        }

        Assert.AreEqual(2, colors.Count, "with mixed colors per bullet both blue and yellow show up");
        Assert.That(MixedFans(), Is.GreaterThan(0));
    }

    // 依發射點分組 (同一座砲台的子彈從同一個位置出發)，數有幾組是混色的
    private static int MixedFans()
    {
        var byTurret = new Dictionary<float, HashSet<BulletPolarity>>();
        foreach (EnemyBullet bullet in Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None))
        {
            if (!bullet.gameObject.activeInHierarchy) continue;

            float key = Mathf.Round(bullet.transform.position.x / 10f);
            if (!byTurret.TryGetValue(key, out HashSet<BulletPolarity> set)) byTurret[key] = set = new HashSet<BulletPolarity>();
            set.Add(bullet.Polarity);
        }

        int mixed = 0;
        foreach (HashSet<BulletPolarity> set in byTurret.Values)
        {
            if (set.Count > 1) mixed++;
        }

        return mixed;
    }
}
