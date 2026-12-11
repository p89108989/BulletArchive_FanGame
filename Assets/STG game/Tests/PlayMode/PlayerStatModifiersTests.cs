using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 玩家的 buff / debuff (HoverCraft 第一階段的溢傷機制給的)：射速、移速、傷害三種，
// 射速同時影響換彈 (Wakamo)。同一種同方向不重複疊，ClearAll 回到 1 倍
public class PlayerStatModifiersTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created) Object.Destroy(go);
        created.Clear();
    }

    private PlayerStatModifiers CreateStats(out GameObject player)
    {
        player = new GameObject("Player");
        created.Add(player);
        return player.AddComponent<PlayerStatModifiers>();
    }

    [Test]
    public void Buffs_RaiseTheRightStat_AndDoNotStack()
    {
        PlayerStatModifiers stats = CreateStats(out _);

        stats.Apply(PlayerStatKind.FireRate, true);
        stats.Apply(PlayerStatKind.FireRate, true);
        stats.Apply(PlayerStatKind.MoveSpeed, true);
        stats.Apply(PlayerStatKind.Damage, true);

        Assert.AreEqual(1.3f, stats.FireRate, 0.001f);
        Assert.AreEqual(1.3f, stats.ReloadSpeed, 0.001f, "Wakamo also reloads faster");
        Assert.AreEqual(1.25f, stats.MoveSpeed, 0.001f);
        Assert.AreEqual(1.3f, stats.Damage, 0.001f);
    }

    [Test]
    public void Debuffs_Lower_AndClearAllResets()
    {
        PlayerStatModifiers stats = CreateStats(out _);
        int changes = 0;
        stats.OnChanged += () => changes++;

        stats.Apply(PlayerStatKind.MoveSpeed, false);
        stats.Apply(PlayerStatKind.FireRate, false);
        Assert.AreEqual(0.75f, stats.MoveSpeed, 0.001f);
        Assert.AreEqual(0.75f, stats.FireRate, 0.001f);
        Assert.AreEqual(0.75f, stats.ReloadSpeed, 0.001f);

        stats.ClearAll();
        Assert.AreEqual(1f, stats.MoveSpeed);
        Assert.AreEqual(1f, stats.FireRate);
        Assert.AreEqual(1f, stats.ReloadSpeed);
        Assert.AreEqual(1f, stats.Damage);
        Assert.AreEqual(3, changes);
    }

    [Test]
    public void ScaledDamage_RoundsAndNeverDropsBelowOne()
    {
        Assert.AreEqual(10, PlayerStatModifiers.ScaleDamage(8, 1.3f), "8 × 1.3 = 10.4");
        Assert.AreEqual(6, PlayerStatModifiers.ScaleDamage(8, 0.75f));
        Assert.AreEqual(1, PlayerStatModifiers.ScaleDamage(1, 0.75f));
        Assert.AreEqual(8, PlayerStatModifiers.ScaleDamage(8, 1f));
    }

    [Test]
    public void Movement_UsesTheMoveSpeedMultiplier()
    {
        PlayerStatModifiers stats = CreateStats(out GameObject player);
        player.AddComponent<Rigidbody>();
        PlayerMovement movement = player.AddComponent<PlayerMovement>();
        TestUtil.SetField(movement, "moveSpeed", 8f);

        Assert.AreEqual(8f, movement.CurrentMoveSpeed, 0.001f);
        stats.Apply(PlayerStatKind.MoveSpeed, true);
        Assert.AreEqual(10f, movement.CurrentMoveSpeed, 0.001f);
    }

    [UnityTest]
    public IEnumerator Magazine_ShootsAndReloadsFaster_WithAFireRateBuff()
    {
        GameObject player = new GameObject("Player");
        created.Add(player);
        player.SetActive(false);
        PlayerStatModifiers stats = player.AddComponent<PlayerStatModifiers>();
        PlayerMagazine magazine = player.AddComponent<PlayerMagazine>();
        TestUtil.SetField(magazine, "shotInterval", 0.4f);
        TestUtil.SetField(magazine, "reloadTime", 0.8f);
        player.SetActive(true);
        stats.Apply(PlayerStatKind.FireRate, true);

        Assert.IsTrue(magazine.TryFire(out _));
        yield return new WaitForSeconds(0.4f / 1.3f + 0.03f);
        Assert.IsTrue(magazine.TryFire(out _), "0.4 s / 1.3 ≈ 0.31 s between shots");
        yield return new WaitForSeconds(0.4f / 1.3f + 0.03f);
        Assert.IsTrue(magazine.TryFire(out _));
        yield return new WaitForSeconds(0.4f / 1.3f + 0.03f);
        Assert.IsTrue(magazine.TryFire(out _));
        Assert.IsTrue(magazine.IsReloading);

        yield return new WaitForSeconds(0.8f / 1.3f + 0.05f);
        Assert.IsFalse(magazine.IsReloading, "0.8 s / 1.3 ≈ 0.62 s reload");
    }
}
