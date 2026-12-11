using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 溢傷機制的符文 (使用者 2026-12-10)：
// buff 符文 (藍 / 黃 / 綠) 20 血，依顏色要用對應攻擊打 (藍吃黃、黃吃藍、綠吃綠；綠打藍黃減半)，破掉掉出 buff 道具；
// 紅色 debuff 符文玩家打不動，被 Wakamo 的子彈打 2 下就破
public class OverflowRuneTests
{
    private readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in created)
        {
            if (o != null) Object.Destroy(o);
        }
        created.Clear();
        foreach (BuffPickup pickup in Object.FindObjectsByType<BuffPickup>(FindObjectsSortMode.None)) Object.Destroy(pickup.gameObject);
    }

    private BuffPickup CreatePickupPrefab()
    {
        GameObject go = new GameObject("PickupPrefab");
        created.Add(go);
        go.SetActive(false);
        SphereCollider trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 2f;
        return go.AddComponent<BuffPickup>();
    }

    private OverflowRune CreateRune(OverflowRune.RuneKind kind, AttackColor color, out EnemyHealth health)
    {
        GameObject go = new GameObject("Rune");
        created.Add(go);
        go.SetActive(false);
        health = go.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        OverflowRune rune = go.AddComponent<OverflowRune>();
        BuffPickup prefab = CreatePickupPrefab();
        TestUtil.SetField(rune, "pickupPrefabs", new[] { prefab, prefab, prefab });
        go.SetActive(true);
        rune.Setup(kind, color);
        return rune;
    }

    [UnityTest]
    public IEnumerator Model_FloatsUpAndDown_WithoutSpinning()
    {
        GameObject go = new GameObject("Rune");
        created.Add(go);
        go.SetActive(false);
        go.AddComponent<EnemyHealth>();
        Transform model = new GameObject("Model").transform;
        model.SetParent(go.transform, false);
        model.localPosition = new Vector3(0f, 2f, 0f);
        OverflowRune rune = go.AddComponent<OverflowRune>();
        TestUtil.SetField(rune, "floatingModel", model);
        TestUtil.SetField(rune, "floatHeight", 1f);
        TestUtil.SetField(rune, "floatPeriod", 0.4f);
        go.SetActive(true);
        Quaternion rotation = model.localRotation;

        float lowest = float.MaxValue;
        float highest = float.MinValue;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            yield return null;
            lowest = Mathf.Min(lowest, model.localPosition.y);
            highest = Mathf.Max(highest, model.localPosition.y);
            Assert.AreEqual(0f, Quaternion.Angle(rotation, model.localRotation), 0.01f, "no spinning");
        }

        Assert.Greater(highest - lowest, 1.2f, "bobs about ±1 m");
        Assert.AreEqual(2f, (highest + lowest) * 0.5f, 0.3f, "around where it was placed");
    }

    [Test]
    public void Tint_IsBrightened_AndGlows_InTheRuneColour()
    {
        GameObject go = new GameObject("Rune");
        created.Add(go);
        go.SetActive(false);
        go.AddComponent<EnemyHealth>();
        GameObject model = GameObject.CreatePrimitive(PrimitiveType.Cube);
        created.Add(model);
        model.transform.SetParent(go.transform);
        MeshRenderer renderer = model.GetComponent<MeshRenderer>();
        OverflowRune rune = go.AddComponent<OverflowRune>();
        TestUtil.SetField(rune, "tinted", new Renderer[] { renderer });
        go.SetActive(true);

        rune.Setup(OverflowRune.RuneKind.Buff, AttackColor.Blue);

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        Color baseColour = block.GetColor("_BaseColor");
        Color glow = block.GetColor("_EmissionColor");
        Assert.Greater(baseColour.b, 1f, "brighter than the plain blue (0.3, 0.6, 1)");
        Assert.Greater(glow.b, 1.2f, "glows brightly in blue (third round: brighter)");
        Assert.Greater(glow.b, glow.r);
    }

    [Test]
    public void BlueBuffRune_IgnoresBlue_BreaksFromYellow_AndDropsABuff()
    {
        OverflowRune rune = CreateRune(OverflowRune.RuneKind.Buff, AttackColor.Blue, out EnemyHealth health);
        BuffPickup dropped = null;
        rune.OnBroken += (r, pickup) => dropped = pickup;

        health.TakeDamage(30, AttackColor.Blue);
        Assert.AreEqual(20, health.CurrentHealth, "same colour does nothing");

        health.TakeDamage(20, AttackColor.Yellow);
        Assert.IsTrue(rune.IsBroken);
        Assert.IsNotNull(dropped, "a buff item drops where the rune was");
        Assert.IsTrue(dropped.gameObject.activeSelf);
        created.Add(dropped.gameObject);
    }

    [Test]
    public void YellowBuffRune_TakesHalfFromGreen()
    {
        CreateRune(OverflowRune.RuneKind.Buff, AttackColor.Yellow, out EnemyHealth health);

        health.TakeDamage(20, AttackColor.Green);
        Assert.AreEqual(10, health.CurrentHealth);
        health.TakeDamage(20, AttackColor.Yellow);
        Assert.AreEqual(10, health.CurrentHealth);
    }

    [Test]
    public void GreenBuffRune_OnlyGreenHurtsIt()
    {
        CreateRune(OverflowRune.RuneKind.Buff, AttackColor.Green, out EnemyHealth health);

        health.TakeDamage(20, AttackColor.Blue);
        health.TakeDamage(20, AttackColor.Yellow);
        Assert.AreEqual(20, health.CurrentHealth);
        health.TakeDamage(20, AttackColor.Green);
        Assert.IsTrue(health.IsDead);
    }

    [Test]
    public void RedRune_ThePlayerCannotHurtIt_TwoBossShotsBreakIt()
    {
        OverflowRune rune = CreateRune(OverflowRune.RuneKind.Debuff, AttackColor.Red, out EnemyHealth health);
        int broken = 0;
        BuffPickup dropped = null;
        rune.OnBroken += (r, pickup) => { broken++; dropped = pickup; };

        health.TakeDamage(999, AttackColor.Blue);
        health.TakeDamage(999);
        Assert.AreEqual(20, health.CurrentHealth);

        rune.OnBossShotHit();
        Assert.IsFalse(rune.IsBroken);
        rune.OnBossShotHit();
        Assert.IsTrue(rune.IsBroken);
        Assert.AreEqual(1, broken);
        Assert.IsNull(dropped, "red runes drop nothing");

        rune.OnBossShotHit();
        Assert.AreEqual(1, broken, "only breaks once");
    }

    [Test]
    public void RedRune_IsHitByAShotPassingOverIt()
    {
        OverflowRune rune = CreateRune(OverflowRune.RuneKind.Debuff, AttackColor.Red, out _);
        rune.transform.position = new Vector3(0f, 0f, 10f);

        Assert.IsTrue(rune.IsHitBy(new Vector3(0f, 3f, 0f), new Vector3(0f, 3f, 20f), 1f));
        Assert.IsFalse(rune.IsHitBy(new Vector3(10f, 3f, 0f), new Vector3(10f, 3f, 20f), 1f));
    }

    [UnityTest]
    public IEnumerator Pickup_TouchedByThePlayer_ReportsItsKind_AndDisappears()
    {
        BuffPickup prefab = CreatePickupPrefab();
        BuffPickup pickup = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
        created.Add(pickup.gameObject);
        pickup.Initialize(PlayerStatKind.Damage);
        pickup.gameObject.SetActive(true);
        PlayerStatKind? collected = null;
        pickup.OnCollected += p => collected = p.Kind;

        GameObject player = new GameObject("Player");
        created.Add(player);
        player.tag = "Player";
        Rigidbody body = player.AddComponent<Rigidbody>();
        body.isKinematic = true;
        player.AddComponent<CapsuleCollider>();
        player.AddComponent<PlayerHealth>();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        yield return null;

        Assert.AreEqual(PlayerStatKind.Damage, collected);
        Assert.IsTrue(pickup == null, "removed once collected");
    }
}
