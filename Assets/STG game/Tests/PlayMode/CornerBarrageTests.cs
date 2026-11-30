using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 角落特殊射擊：每隔一段時間從四個角落中隨機挑一組對角 (0&2 或 1&3) 同時掃射，
// 每台依序射 shotCount 發 (不瞄準玩家，沿角度掃過去)；被摧毀的砲台不射；Boss 戰期間不發動
public class CornerBarrageTests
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

    // 四個角落依環狀順序：(0,0) → (0,100) → (100,100) → (100,0)
    private static readonly Vector3[] CornerPositions =
    {
        new Vector3(0f, 5f, 0f), new Vector3(0f, 5f, 100f), new Vector3(100f, 5f, 100f), new Vector3(100f, 5f, 0f),
    };

    private CornerBarrage Create(out Transform[] corners, int destroyed = -1, bool bossPhase = false)
    {
        GameObject bullet = Track(new GameObject("BulletTemplate"));
        bullet.AddComponent<SphereCollider>().isTrigger = true;
        bullet.AddComponent<EnemyBullet>();
        bullet.SetActive(false);

        corners = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            corners[i] = Track(new GameObject("Corner" + i)).transform;
            corners[i].position = CornerPositions[i];
            if (i == destroyed) corners[i].gameObject.SetActive(false);
        }

        GameObject go = Track(new GameObject("Barrage"));
        go.SetActive(false);
        CornerBarrage barrage = go.AddComponent<CornerBarrage>();
        TestUtil.SetField(barrage, "bulletPrefab", bullet);
        TestUtil.SetField(barrage, "corners", corners);
        TestUtil.SetField(barrage, "firstDelay", 0f);
        TestUtil.SetField(barrage, "interval", 100f);
        TestUtil.SetField(barrage, "shotCount", 10);
        TestUtil.SetField(barrage, "shotInterval", 0.02f);
        // 子彈飛很慢：還留在角落附近，方便判斷是哪一台射的
        TestUtil.SetField(barrage, "bulletSpeed", 1f);
        // 延遲為 0 時一啟用就射第一發，Boss 戰要在那之前就切換
        if (bossPhase) barrage.OnCombatPhaseChanged(CombatPhase.Boss);
        go.SetActive(true);
        return barrage;
    }

    private static List<EnemyBullet> ActiveBullets()
    {
        var list = new List<EnemyBullet>();
        foreach (EnemyBullet bullet in Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None))
        {
            if (bullet.gameObject.activeInHierarchy) list.Add(bullet);
        }

        return list;
    }

    // 各角落附近 (10m 內) 有幾發子彈
    private static int[] CountPerCorner(List<EnemyBullet> bullets)
    {
        int[] counts = new int[4];
        foreach (EnemyBullet bullet in bullets)
        {
            for (int i = 0; i < 4; i++)
            {
                if (Vector3.Distance(bullet.transform.position, CornerPositions[i]) < 10f) counts[i]++;
            }
        }

        return counts;
    }

    [UnityTest]
    public IEnumerator Barrage_TwoDiagonalCorners_Fire10Each()
    {
        Create(out _);
        yield return new WaitForSeconds(0.5f);

        int[] counts = CountPerCorner(ActiveBullets());
        bool pairA = counts[0] == 10 && counts[2] == 10 && counts[1] == 0 && counts[3] == 0;
        bool pairB = counts[1] == 10 && counts[3] == 10 && counts[0] == 0 && counts[2] == 0;
        Assert.IsTrue(pairA || pairB, "counts = " + string.Join(",", counts));
    }

    // 子彈是依序射出，不是一次全部
    [UnityTest]
    public IEnumerator Barrage_ShotsComeOneAfterAnother()
    {
        Create(out _);
        yield return null;

        Assert.That(ActiveBullets().Count, Is.InRange(1, 4));
    }

    // 掃射方向都朝場內 (不瞄準玩家)：子彈往兩面牆之間飛
    [UnityTest]
    public IEnumerator Barrage_ShootsIntoTheArena()
    {
        Create(out _);
        yield return new WaitForSeconds(0.5f);
        yield return new WaitForSeconds(0.5f);

        Vector3 center = new Vector3(50f, 5f, 50f);
        foreach (EnemyBullet bullet in ActiveBullets())
        {
            int nearest = 0;
            for (int i = 1; i < 4; i++)
            {
                if (Vector3.Distance(bullet.transform.position, CornerPositions[i]) < Vector3.Distance(bullet.transform.position, CornerPositions[nearest])) nearest = i;
            }

            Vector3 inward = (center - CornerPositions[nearest]).normalized;
            Vector3 moved = (bullet.transform.position - CornerPositions[nearest]).normalized;
            Assert.Less(Vector3.Angle(inward, moved), 26f, "within 20~70 of the walls = within 25 of the diagonal");
        }
    }

    [UnityTest]
    public IEnumerator Barrage_DestroyedCorner_DoesNotFire()
    {
        Create(out _, 0);
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(0, CountPerCorner(ActiveBullets())[0]);
    }

    [UnityTest]
    public IEnumerator Barrage_BossPhase_DoesNotFire()
    {
        Create(out _, bossPhase: true);
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(0, ActiveBullets().Count);
    }
}
