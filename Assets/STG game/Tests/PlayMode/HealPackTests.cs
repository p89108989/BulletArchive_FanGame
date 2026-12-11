using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 補血包：
// 回血可以超過上限變成額外血量 (最多 maxOverheal)，受傷時先扣額外血量；血條用淡紫色疊一層表示額外血量；
// 醫療箱落地後玩家碰到就回血並消失 (已經全滿時留在地上)；
// 玩家擊毀砲台時依機率在玩家附近掉落 (系統直接清掉的砲台不掉)
public class HealPackTests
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
        foreach (HealPack pack in Object.FindObjectsByType<HealPack>(FindObjectsSortMode.None)) Object.Destroy(pack.gameObject);
    }

    private T Track<T>(T o) where T : Object
    {
        spawned.Add(o);
        return o;
    }

    private PlayerHealth CreatePlayer(Vector3 position = default)
    {
        GameObject go = Track(new GameObject("Player"));
        go.SetActive(false);
        go.tag = "Player";
        go.transform.position = position;
        Rigidbody body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        go.AddComponent<CapsuleCollider>();
        PlayerHealth health = go.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        TestUtil.SetField(health, "maxOverheal", 10);
        TestUtil.SetField(health, "invincibilityDuration", 0f);
        go.SetActive(true);
        return health;
    }

    // ---- 額外血量 ----

    [Test]
    public void Heal_AboveMax_BecomesOverheal_UpToTheCap()
    {
        PlayerHealth health = CreatePlayer();

        Assert.IsTrue(health.Heal(2));
        Assert.AreEqual(22, health.CurrentHealth);
        Assert.AreEqual(2, health.Overheal);

        health.Heal(100);
        Assert.AreEqual(30, health.CurrentHealth);
        Assert.AreEqual(10, health.Overheal);
        Assert.IsFalse(health.Heal(2), "already full, nothing healed");
    }

    [Test]
    public void Damage_TakesTheOverhealFirst()
    {
        PlayerHealth health = CreatePlayer();
        health.Heal(10);

        health.TakeDamage(4);

        Assert.AreEqual(26, health.CurrentHealth);
        Assert.AreEqual(6, health.Overheal);
    }

    [Test]
    public void Heal_WhileDead_DoesNothing()
    {
        PlayerHealth health = CreatePlayer();
        health.TakeDamage(100);

        Assert.IsFalse(health.Heal(2));
        Assert.AreEqual(0, health.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator HealthBar_ShowsOverhealAsASeparateLayer()
    {
        PlayerHealth health = CreatePlayer();
        GameObject go = Track(new GameObject("Bar", typeof(RectTransform)));
        go.SetActive(false);
        Image fill = NewFilled("Fill", go.transform);
        Image overheal = NewFilled("Overheal", go.transform);
        PlayerHealthBarUI bar = go.AddComponent<PlayerHealthBarUI>();
        TestUtil.SetField(bar, "playerHealth", health);
        TestUtil.SetField(bar, "fill", fill);
        TestUtil.SetField(bar, "overhealFill", overheal);
        go.SetActive(true);
        yield return null;
        Assert.AreEqual(0f, overheal.fillAmount, 0.001f);

        health.Heal(4);

        Assert.AreEqual(1f, fill.fillAmount, 0.001f);
        Assert.AreEqual(4f / 20f, overheal.fillAmount, 0.001f, "overheal measured against the normal max");
    }

    private static Image NewFilled(string name, Transform parent)
    {
        Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.type = Image.Type.Filled;
        return image;
    }

    // ---- 醫療箱 ----

    private HealPack CreatePack(Vector3 position, float landDelay)
    {
        GameObject go = Track(new GameObject("HealPack"));
        go.SetActive(false);
        go.transform.position = position;
        SphereCollider trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 2f;
        HealPack pack = go.AddComponent<HealPack>();
        TestUtil.SetField(pack, "healAmount", 2);
        TestUtil.SetField(pack, "landDelay", landDelay);
        go.SetActive(true);
        return pack;
    }

    [UnityTest]
    public IEnumerator Pack_TouchedAfterLanding_HealsAndDisappears()
    {
        PlayerHealth health = CreatePlayer();
        health.TakeDamage(5);
        HealPack pack = CreatePack(Vector3.zero, 0.2f);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(15, health.CurrentHealth, "still dropping: not yet");

        yield return new WaitForSeconds(0.4f);

        Assert.AreEqual(17, health.CurrentHealth);
        Assert.IsTrue(pack == null);
    }

    [UnityTest]
    public IEnumerator Pack_WhenPlayerIsFull_StaysOnTheGround()
    {
        PlayerHealth health = CreatePlayer();
        health.Heal(100);
        HealPack pack = CreatePack(Vector3.zero, 0f);
        yield return new WaitForSeconds(0.2f);

        Assert.IsTrue(pack != null);
        Assert.AreEqual(30, health.CurrentHealth);
    }

    // ---- 掉落 ----

    private EnemyHealth CreateTurret(float chance, GameObject packPrefab, Transform player)
    {
        GameObject go = Track(new GameObject("Turret"));
        go.SetActive(false);
        EnemyHealth health = go.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 1);
        HealPackDrop drop = go.AddComponent<HealPackDrop>();
        TestUtil.SetField(drop, "drops", new[] { new HealPackDrop.Drop { prefab = packPrefab, chance = chance } });
        TestUtil.SetField(drop, "player", player);
        go.SetActive(true);
        return health;
    }

    private GameObject PackPrefab()
    {
        GameObject prefab = Track(new GameObject("PackPrefab"));
        prefab.SetActive(false);
        prefab.AddComponent<SphereCollider>().isTrigger = true;
        prefab.AddComponent<HealPack>();
        return prefab;
    }

    [UnityTest]
    public IEnumerator TurretKilled_DropsAPackNearThePlayer()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0f, 40f));
        EnemyHealth turret = CreateTurret(1f, PackPrefab(), player.transform);
        yield return null;

        turret.TakeDamage(1);

        HealPack[] packs = Object.FindObjectsByType<HealPack>(FindObjectsSortMode.None);
        Assert.AreEqual(1, packs.Length);
        Vector3 offset = packs[0].transform.position - player.transform.position;
        offset.y = 0f;
        Assert.That(offset.magnitude, Is.InRange(5.9f, 12.1f));
    }

    [UnityTest]
    public IEnumerator ZeroChance_DropsNothing()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0f, 40f));
        EnemyHealth turret = CreateTurret(0f, PackPrefab(), player.transform);
        yield return null;

        turret.TakeDamage(1);

        Assert.AreEqual(0, Object.FindObjectsByType<HealPack>(FindObjectsSortMode.None).Length);
    }

    // 進入 Boss 戰時系統一次清掉所有砲台，不能掉一堆醫療箱
    [UnityTest]
    public IEnumerator Demolished_DropsNothing()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0f, 40f));
        EnemyHealth turret = CreateTurret(1f, PackPrefab(), player.transform);
        yield return null;

        turret.Demolish();

        Assert.AreEqual(0, Object.FindObjectsByType<HealPack>(FindObjectsSortMode.None).Length);
    }

    // 使用者 2026-12-11：砲台只擲一次骰 —— 40% 醫療箱、20% 彈藥箱、10% 增益道具、其餘 30% 不掉
    [Test]
    public void LootTable_OneRoll_PicksAtMostOneItem()
    {
        HealPackDrop.Drop[] drops =
        {
            new HealPackDrop.Drop { chance = 0.4f },
            new HealPackDrop.Drop { chance = 0.2f },
            new HealPackDrop.Drop { chance = 0.1f },
        };
        Assert.AreEqual(0, HealPackDrop.PickDrop(0f, drops));
        Assert.AreEqual(0, HealPackDrop.PickDrop(0.39f, drops));
        Assert.AreEqual(1, HealPackDrop.PickDrop(0.41f, drops));
        Assert.AreEqual(1, HealPackDrop.PickDrop(0.59f, drops));
        Assert.AreEqual(2, HealPackDrop.PickDrop(0.61f, drops));
        Assert.AreEqual(2, HealPackDrop.PickDrop(0.69f, drops));
        Assert.AreEqual(-1, HealPackDrop.PickDrop(0.71f, drops));
        Assert.AreEqual(-1, HealPackDrop.PickDrop(0.99f, drops));
    }

    // 落點在玩家附近，但不會超出場地
    [Test]
    public void DropSpot_IsNearThePlayer_InsideTheArena()
    {
        Vector2 min = new Vector2(-95f, 0f);
        Vector2 max = new Vector2(-5f, 79f);
        for (int i = 0; i < 200; i++)
        {
            Vector3 spot = HealPackDrop.PickSpot(new Vector3(-94f, 0f, 1f), 6f, 12f, min, max);

            Assert.That(spot.x, Is.InRange(min.x, max.x));
            Assert.That(spot.z, Is.InRange(min.y, max.y));
        }
    }
}
