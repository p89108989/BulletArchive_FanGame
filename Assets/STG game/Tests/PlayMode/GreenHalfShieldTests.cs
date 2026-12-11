using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 使用者 2026-12-10：所有藍、黃護盾被綠色攻擊打到時傷害減半 (雞的屬性盾、盾兵的能量盾…)
public class GreenHalfShieldTests
{
    private readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in spawned)
        {
            if (go != null) Object.Destroy(go);
        }
        spawned.Clear();
    }

    private ColorShield CreateShieldedEnemy(AttackColor color, out EnemyHealth health)
    {
        GameObject enemy = new GameObject("Chicken");
        spawned.Add(enemy);
        enemy.SetActive(false);
        health = enemy.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 100);
        ColorShield shield = enemy.AddComponent<ColorShield>();
        TestUtil.SetField(shield, "shieldHealth", 10);
        enemy.SetActive(true);
        shield.SetColor(color);
        return shield;
    }

    [Test]
    public void GreenOnABlueShield_DealsHalf()
    {
        ColorShield shield = CreateShieldedEnemy(AttackColor.Blue, out EnemyHealth health);

        health.TakeDamage(10, AttackColor.Green);
        Assert.IsFalse(shield.IsBroken, "10 green = 5 on a blue shield");
        health.TakeDamage(10, AttackColor.Green);
        Assert.IsTrue(shield.IsBroken);
        Assert.AreEqual(100, health.CurrentHealth, "the body is untouched while the shield holds");
    }

    [Test]
    public void GreenOnAYellowShield_CarriesOddPoints()
    {
        ColorShield shield = CreateShieldedEnemy(AttackColor.Yellow, out EnemyHealth health);

        for (int i = 0; i < 19; i++) health.TakeDamage(1, AttackColor.Green);
        Assert.IsFalse(shield.IsBroken, "19 × 0.5 = 9.5");
        health.TakeDamage(1, AttackColor.Green);
        Assert.IsTrue(shield.IsBroken, "the half points add up to 10");
    }

    [Test]
    public void TheRightPolarity_StillDealsFullDamage_AndGreenShieldsAreUnchanged()
    {
        ColorShield blue = CreateShieldedEnemy(AttackColor.Blue, out EnemyHealth blueHealth);
        ColorShield green = CreateShieldedEnemy(AttackColor.Green, out EnemyHealth greenHealth);

        blueHealth.TakeDamage(10, AttackColor.Yellow);
        greenHealth.TakeDamage(10, AttackColor.Green);

        Assert.IsTrue(blue.IsBroken);
        Assert.IsTrue(green.IsBroken);
    }

    [Test]
    public void GreenOnATroopersEnergyShield_DealsHalf()
    {
        GameObject shieldObject = new GameObject("EnergyShield");
        spawned.Add(shieldObject);
        shieldObject.SetActive(false);
        EnemyHealth health = shieldObject.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        shieldObject.AddComponent<EnergyShield>();
        shieldObject.SetActive(true);

        health.TakeDamage(10);
        Assert.AreEqual(15, health.CurrentHealth, "skills / colourless shots are green");
        health.TakeDamage(5, AttackColor.Blue);
        Assert.AreEqual(10, health.CurrentHealth, "blue / yellow shots still hit in full");
    }
}
