using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// 拍技能影片用的展示模式 (使用者 2026-12-11，數字鍵 6)：能量無限、所有敵人不攻擊
public class ShowcaseModeTests
{
    private readonly List<Object> created = new List<Object>();

    private T Track<T>(T obj) where T : Object
    {
        created.Add(obj);
        return obj;
    }

    [TearDown]
    public void TearDown()
    {
        EnemyCeasefire.Set(false);
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null) Object.Destroy(created[i]);
        }
        created.Clear();
    }

    private static int ActiveBullets()
    {
        return Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None).Length;
    }

    private GameObject NewBulletTemplate()
    {
        GameObject bullet = Track(new GameObject("BulletTemplate"));
        bullet.AddComponent<SphereCollider>().isTrigger = true;
        bullet.AddComponent<EnemyBullet>();
        bullet.SetActive(false);
        return bullet;
    }

    [UnityTest]
    public IEnumerator Ceasefire_TurretsHoldFire()
    {
        EnemyCeasefire.Set(true);
        Transform target = Track(new GameObject("Target")).transform;
        target.position = new Vector3(0f, 0f, 50f);
        Transform turret = Track(new GameObject("Turret")).transform;
        GameObject go = Track(new GameObject("Spawner"));
        go.SetActive(false);
        EnemyBulletSpawner spawner = go.AddComponent<EnemyBulletSpawner>();
        TestUtil.SetField(spawner, "bulletPrefab", NewBulletTemplate());
        TestUtil.SetField(spawner, "spawnPoints", new[] { turret });
        TestUtil.SetField(spawner, "target", target);
        TestUtil.SetField(spawner, "fireInterval", 0.1f);
        TestUtil.SetField(spawner, "turretsPerVolley", 1);
        TestUtil.SetField(spawner, "staggerChance", 0f);
        go.SetActive(true);

        yield return new WaitForSeconds(0.35f);
        Assert.AreEqual(0, ActiveBullets());

        EnemyCeasefire.Set(false);
        yield return new WaitForSeconds(0.25f);
        Assert.Greater(ActiveBullets(), 0, "fires again once the ceasefire ends");
    }

    // Perorozilla / Binah 的攻擊都要先拿 BossAttackGate 的攻擊權
    [UnityTest]
    public IEnumerator Ceasefire_BossesCannotStartAnAttack()
    {
        BossAttackGate gate = Track(new GameObject("Boss")).AddComponent<BossAttackGate>();
        yield return null;

        EnemyCeasefire.Set(true);
        Assert.IsFalse(gate.TryAcquire(gate));

        EnemyCeasefire.Set(false);
        Assert.IsTrue(gate.TryAcquire(gate));
    }

    // 保險：漏網的攻擊 (已經飛出來的、接觸傷害) 也不扣血
    [UnityTest]
    public IEnumerator Ceasefire_PlayerTakesNoDamage()
    {
        PlayerHealth player = Track(new GameObject("Player")).AddComponent<PlayerHealth>();
        yield return null;
        int full = player.CurrentHealth;

        EnemyCeasefire.Set(true);
        player.TakeUnavoidableDamage(3);
        Assert.AreEqual(full, player.CurrentHealth);

        EnemyCeasefire.Set(false);
        player.TakeUnavoidableDamage(3);
        Assert.AreEqual(full - 3, player.CurrentHealth);
    }

    private class FakeSkill : MonoBehaviour, IChargedSkill
    {
        public int charges;
        public bool IsEquipped => true;
        public int Charges => charges;
        public int MaxCharges => 3;
        public float ActiveTimeRemaining => 0f;
        public float ActiveDuration => 0f;
        public event Action OnSkillStarted { add { } remove { } }

        public bool AddCharges(int amount)
        {
            if (charges >= MaxCharges) return false;
            charges = Mathf.Min(MaxCharges, charges + amount);
            return true;
        }
    }

    [UnityTest]
    public IEnumerator Showcase_InfiniteEnergyAndCharges_EnemiesStop_BulletsCleared()
    {
        GameObject player = Track(new GameObject("Player"));
        PlayerEnergy energy = player.AddComponent<PlayerEnergy>();
        FakeSkill skill = player.AddComponent<FakeSkill>();
        GameObject bullet = Track(Object.Instantiate(NewBulletTemplate()));
        bullet.SetActive(true);
        bullet.GetComponent<EnemyBullet>().Launch(Vector3.forward, 1f, BulletPolarity.Blue, b => b.gameObject.SetActive(false));

        GameObject go = Track(new GameObject("Showcase"));
        go.SetActive(false);
        ShowcaseShortcut showcase = go.AddComponent<ShowcaseShortcut>();
        TestUtil.SetField(showcase, "player", player);
        go.SetActive(true);
        yield return null;

        showcase.SetShowcase(true);
        Assert.IsTrue(showcase.IsOn);
        Assert.IsTrue(EnemyCeasefire.Active);
        Assert.IsFalse(bullet.activeSelf, "bullets already in the air are cleared");
        yield return null;
        Assert.AreEqual(energy.MaxEnergy, energy.GetEnergy(BulletPolarity.Blue), 0.01f);
        Assert.AreEqual(energy.MaxEnergy, energy.GetEnergy(BulletPolarity.Yellow), 0.01f);
        Assert.AreEqual(3, skill.Charges);

        energy.TrySpend(BulletPolarity.Blue, 50f);
        skill.charges = 0;
        yield return null;
        Assert.AreEqual(energy.MaxEnergy, energy.GetEnergy(BulletPolarity.Blue), 0.01f, "stays full");
        Assert.AreEqual(3, skill.Charges, "Q never runs out");

        showcase.SetShowcase(false);
        Assert.IsFalse(EnemyCeasefire.Active);
        energy.TrySpend(BulletPolarity.Blue, 50f);
        yield return null;
        Assert.Less(energy.GetEnergy(BulletPolarity.Blue), energy.MaxEnergy, "back to normal");
    }
}
