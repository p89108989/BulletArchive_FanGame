using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 使用者 2026-12-10 第三輪：打破紅符文有一顆能量球飛向 Wakamo (buff 不飛)；
// 角色身上有 buff 時周圍持續飄上升箭頭 (玩家撿到道具就開始)，有 debuff 時箭頭由上往下，效果結束才消失
public class HoverStatusEffectTests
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
        foreach (OverflowRune rune in Object.FindObjectsByType<OverflowRune>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(rune.gameObject);
        foreach (BuffPickup pickup in Object.FindObjectsByType<BuffPickup>(FindObjectsSortMode.None)) Object.Destroy(pickup.gameObject);
        foreach (HomingOrb orb in Object.FindObjectsByType<HomingOrb>(FindObjectsSortMode.None)) Object.Destroy(orb.gameObject);
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private HoverOverflowMechanic CreateMechanic(out PlayerHealth player, out PlayerStatModifiers stats, out EnemyHealth boss, float bombDuration)
    {
        GameObject playerObject = Track(new GameObject("Player"));
        playerObject.transform.position = new Vector3(-50f, 0f, 70f);
        player = playerObject.AddComponent<PlayerHealth>();
        stats = playerObject.AddComponent<PlayerStatModifiers>();

        GameObject bossObject = Track(new GameObject("Boss"));
        bossObject.transform.position = new Vector3(-50f, 0f, 35f);
        boss = bossObject.AddComponent<EnemyHealth>();
        TestUtil.SetField(boss, "maxHealth", 500);

        HoverOverflowMechanic mechanic = bossObject.AddComponent<HoverOverflowMechanic>();
        TestUtil.SetField(mechanic, "bombDuration", bombDuration);
        TestUtil.SetField(mechanic, "stunDuration", 0.3f);
        TestUtil.SetField(mechanic, "castDuration", 0f);
        TestUtil.SetField(mechanic, "runeSpawnDelay", 0f);
        TestUtil.SetField(mechanic, "buffRunePrefab", CreateRunePrefab("BuffRune"));
        TestUtil.SetField(mechanic, "debuffRunePrefab", CreateRunePrefab("DebuffRune"));
        return mechanic;
    }

    private OverflowRune CreateRunePrefab(string name)
    {
        GameObject go = Track(new GameObject(name));
        go.SetActive(false);
        EnemyHealth health = go.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        TestUtil.SetField(health, "countsAsKill", false);
        go.AddComponent<SphereCollider>();
        return go.AddComponent<OverflowRune>();
    }

    private StatusArrows CreateArrowsPrefab()
    {
        GameObject root = Track(new GameObject("StatusArrows"));
        root.SetActive(false);
        GameObject rising = new GameObject("Rising");
        rising.transform.SetParent(root.transform);
        GameObject falling = new GameObject("Falling");
        falling.transform.SetParent(root.transform);
        StatusArrows arrows = root.AddComponent<StatusArrows>();
        TestUtil.SetField(arrows, "rising", rising);
        TestUtil.SetField(arrows, "falling", falling);
        return arrows;
    }

    private static OverflowRune FirstRune(HoverOverflowMechanic mechanic, OverflowRune.RuneKind kind)
    {
        foreach (OverflowRune rune in mechanic.Runes)
        {
            if (rune != null && rune.Kind == kind) return rune;
        }
        return null;
    }

    [UnityTest]
    public IEnumerator BreakingARedRune_SendsAnEnergyOrbToWakamo_ButBuffRunesDoNot()
    {
        HoverOverflowMechanic mechanic = CreateMechanic(out PlayerHealth player, out PlayerStatModifiers stats, out EnemyHealth boss, 5f);
        GameObject orbPrefab = Track(new GameObject("DebuffOrb"));
        orbPrefab.AddComponent<HomingOrb>();
        orbPrefab.SetActive(false);
        TestUtil.SetField(mechanic, "debuffOrbPrefab", orbPrefab.GetComponent<HomingOrb>());
        mechanic.Initialize(boss, player, stats, new Vector2(-100f, -10f), new Vector2(0f, 80f));
        mechanic.Begin();
        yield return null;

        OverflowRune buff = FirstRune(mechanic, OverflowRune.RuneKind.Buff);
        // 第一顆 buff 符文是藍色，黃色攻擊打得破
        buff.GetComponent<EnemyHealth>().TakeDamage(999, AttackColor.Yellow);
        Assert.IsTrue(buff.IsBroken);
        yield return null;
        Assert.AreEqual(0, Object.FindObjectsByType<HomingOrb>(FindObjectsSortMode.None).Length, "no orb flies to the player");

        OverflowRune red = FirstRune(mechanic, OverflowRune.RuneKind.Debuff);
        Vector3 runePosition = red.transform.position;
        red.OnBossShotHit();
        red.OnBossShotHit();
        yield return null;
        HomingOrb[] orbs = Object.FindObjectsByType<HomingOrb>(FindObjectsSortMode.None);
        Assert.AreEqual(1, orbs.Length, "one orb per red rune");
        float startDistance = Vector3.Distance(runePosition, boss.transform.position);
        Assert.Less(Vector3.Distance(orbs[0].transform.position, boss.transform.position), startDistance + 0.5f);

        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(0, Object.FindObjectsByType<HomingOrb>(FindObjectsSortMode.None).Length, "the orb lands on Wakamo and disappears");
    }

    [UnityTest]
    public IEnumerator Arrows_RiseOnThePlayerFromThePickupUntilTheBuffEnds_AndFallOnWakamoWhileDebuffed()
    {
        HoverOverflowMechanic mechanic = CreateMechanic(out PlayerHealth player, out PlayerStatModifiers stats, out EnemyHealth boss, 0.4f);
        TestUtil.SetField(mechanic, "statusArrowsPrefab", CreateArrowsPrefab());
        mechanic.Initialize(boss, player, stats, new Vector2(-100f, -10f), new Vector2(0f, 80f));
        yield return null;

        StatusArrows onPlayer = player.GetComponentInChildren<StatusArrows>(true);
        StatusArrows onBoss = boss.GetComponentInChildren<StatusArrows>(true);
        Assert.IsNotNull(onPlayer, "the player has status arrows");
        Assert.IsNotNull(onBoss, "Wakamo has status arrows");
        Assert.IsFalse(onPlayer.ShowingBuff || onPlayer.ShowingDebuff || onBoss.ShowingBuff || onBoss.ShowingDebuff);

        mechanic.Begin();
        yield return null;
        mechanic.StoreBuff(PlayerStatKind.Damage);
        Assert.IsTrue(onPlayer.ShowingBuff, "rising arrows as soon as the item is picked up");

        foreach (OverflowRune rune in mechanic.Runes)
        {
            if (rune.Kind != OverflowRune.RuneKind.Debuff) continue;
            rune.OnBossShotHit();
            rune.OnBossShotHit();
            break;
        }
        Assert.IsTrue(onBoss.ShowingDebuff, "falling arrows on Wakamo with a debuff stack");
        Assert.IsFalse(onBoss.ShowingBuff);

        // 只有一層 → 引爆成功，玩家吃 debuff、存著的 buff 作廢
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(mechanic.IsRunning);
        Assert.IsTrue(onPlayer.ShowingDebuff, "falling arrows while the player is debuffed");
        Assert.IsFalse(onPlayer.ShowingBuff, "the stored buff was lost");
        Assert.IsFalse(onBoss.ShowingDebuff, "Wakamo's stacks are gone after the result");

        mechanic.EndPhase();
        Assert.IsFalse(onPlayer.ShowingDebuff, "effects end with the phase");
    }

    [UnityTest]
    public IEnumerator StunnedWakamo_HasFallingArrows_AndTheBuffedPlayerKeepsRisingOnes()
    {
        HoverOverflowMechanic mechanic = CreateMechanic(out PlayerHealth player, out PlayerStatModifiers stats, out EnemyHealth boss, 0.4f);
        TestUtil.SetField(mechanic, "statusArrowsPrefab", CreateArrowsPrefab());
        mechanic.Initialize(boss, player, stats, new Vector2(-100f, -10f), new Vector2(0f, 80f));
        mechanic.Begin();
        yield return null;
        mechanic.StoreBuff(PlayerStatKind.FireRate);
        foreach (OverflowRune rune in mechanic.Runes)
        {
            if (rune.Kind != OverflowRune.RuneKind.Debuff) continue;
            rune.OnBossShotHit();
            rune.OnBossShotHit();
        }

        yield return new WaitForSeconds(0.5f);
        StatusArrows onPlayer = player.GetComponentInChildren<StatusArrows>(true);
        StatusArrows onBoss = boss.GetComponentInChildren<StatusArrows>(true);
        Assert.IsTrue(mechanic.IsStunned);
        Assert.IsTrue(onBoss.ShowingDebuff, "stunned = debuffed");
        Assert.IsTrue(onPlayer.ShowingBuff, "the buff is now active");

        yield return new WaitForSeconds(0.4f);
        Assert.IsFalse(mechanic.IsStunned);
        Assert.IsFalse(onBoss.ShowingDebuff);
        Assert.IsTrue(onPlayer.ShowingBuff, "the buff lasts until the next mechanic");
    }
}
