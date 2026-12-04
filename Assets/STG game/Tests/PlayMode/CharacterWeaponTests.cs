using NUnit.Framework;
using UnityEngine;

// 角色設定檔的武器數值套到 PlayerLaser 上 (每個角色一份，Rio 和 Toki 射速、傷害不同)
public class CharacterWeaponTests
{
    [Test]
    public void ApplyWeapon_UsesTheCharactersNumbers()
    {
        // 停用狀態下加元件不會跑 Awake (不需要子彈 Prefab)
        GameObject player = new GameObject("Player");
        player.SetActive(false);
        try
        {
            PlayerLaser laser = player.AddComponent<PlayerLaser>();
            CharacterWeaponStats stats = new CharacterWeaponStats
            {
                shotsPerSecond = 4f,
                shotDamage = 3,
                burstDuration = 6f,
                burstEnergyCost = 25f,
                burstDamagePerTick = 2,
                burstTickInterval = 0.2f,
            };

            laser.ApplyWeapon(stats);

            Assert.AreEqual(4f, TestUtil.GetField(laser, "shotsPerSecond"));
            Assert.AreEqual(3, TestUtil.GetField(laser, "shotDamage"));
            Assert.AreEqual(6f, laser.BurstDuration);
            Assert.AreEqual(25f, TestUtil.GetField(laser, "burstEnergyCost"));
            Assert.AreEqual(2, TestUtil.GetField(laser, "damagePerTick"));
            Assert.AreEqual(0.2f, TestUtil.GetField(laser, "tickInterval"));
        }
        finally
        {
            Object.DestroyImmediate(player);
        }
    }
}
