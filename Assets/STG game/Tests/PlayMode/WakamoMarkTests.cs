#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Wakamo 的 Q (使用者 2026-12-07 指定)：場上所有敵人掛印記 (纏繞紅煙)，期間受到的傷害記下來，時間到一次引爆 (粒子炸開)。
// 印記期間被打倒的敵人不引爆；和其他角色一樣每場 3 次、發動時回 5 血
public class WakamoMarkTests
{
    private const float MarkDuration = 0.5f;

    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created) Object.Destroy(go);
        created.Clear();
        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(ps.gameObject);
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private PlayerDetonationMark CreatePlayer(out PlayerHealth health)
    {
        GameObject go = Track(new GameObject("Player"));
        go.SetActive(false);
        health = go.AddComponent<PlayerHealth>();
        PlayerDetonationMark skill = go.AddComponent<PlayerDetonationMark>();
        TestUtil.SetField(skill, "markDuration", MarkDuration);
        GameObject smoke = Track(new GameObject("SmokeTemplate"));
        smoke.AddComponent<ParticleSystem>();
        GameObject blast = Track(new GameObject("BlastTemplate"));
        blast.AddComponent<ParticleSystem>();
        TestUtil.SetField(skill, "markEffectPrefab", smoke);
        TestUtil.SetField(skill, "detonationEffectPrefab", blast);
        go.SetActive(true);
        return skill;
    }

    private EnemyHealth CreateEnemy(Vector3 position)
    {
        GameObject enemy = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        enemy.transform.position = position;
        return enemy.AddComponent<EnemyHealth>();
    }

    [UnityTest]
    public IEnumerator Q_MarksEveryEnemy_AndDetonatesTheDamageTakenMeanwhile()
    {
        PlayerDetonationMark skill = CreatePlayer(out _);
        EnemyHealth a = CreateEnemy(new Vector3(0f, 0f, 10f));
        EnemyHealth b = CreateEnemy(new Vector3(10f, 0f, 10f));
        yield return null;

        Assert.IsTrue(skill.TryActivate());
        yield return null;
        Assert.IsTrue(a.GetComponent<DetonationMark>().IsActive);
        Assert.IsTrue(b.GetComponent<DetonationMark>().IsActive);

        a.TakeDamage(10);
        a.TakeDamage(5);
        yield return new WaitForSeconds(MarkDuration * 0.5f);
        Assert.AreEqual(a.MaxHealth - 15, a.CurrentHealth, "nothing extra before it detonates");

        // 引爆 = 基礎 10 點 (使用者 2026-12-08) + 期間受到的傷害 × 1
        yield return new WaitForSeconds(MarkDuration);
        Assert.AreEqual(a.MaxHealth - 15 - (15 + 10), a.CurrentHealth, "detonation repeats the 15 taken while marked, plus the base 10");
        Assert.AreEqual(b.MaxHealth - 10, b.CurrentHealth, "not hit while marked = still the base 10");
        Assert.IsFalse(a.GetComponent<DetonationMark>().IsActive);
    }

    [UnityTest]
    public IEnumerator Mark_ShowsSmokeWhileActive_AndABlastOnDetonation()
    {
        PlayerDetonationMark skill = CreatePlayer(out _);
        EnemyHealth enemy = CreateEnemy(new Vector3(0f, 0f, 10f));
        yield return null;
        skill.TryActivate();
        yield return null;

        DetonationMark mark = enemy.GetComponent<DetonationMark>();
        Assert.IsNotNull(mark.Smoke, "red smoke spawned");
        Assert.IsTrue(mark.Smoke.activeInHierarchy);
        enemy.TakeDamage(3);

        yield return new WaitForSeconds(MarkDuration + 0.1f);
        Assert.IsFalse(mark.Smoke.activeInHierarchy, "smoke gone after the blast");
        Assert.AreEqual(1, mark.Detonations);
    }

    [UnityTest]
    public IEnumerator EnemyKilledWhileMarked_DoesNotDetonate()
    {
        PlayerDetonationMark skill = CreatePlayer(out _);
        EnemyHealth enemy = CreateEnemy(new Vector3(0f, 0f, 10f));
        yield return null;
        skill.TryActivate();
        yield return null;

        DetonationMark mark = enemy.GetComponent<DetonationMark>();
        enemy.TakeDamage(enemy.MaxHealth);
        Assert.IsFalse(mark.IsActive, "dead enemy drops the mark");
        Assert.IsFalse(mark.Smoke.activeInHierarchy);

        yield return new WaitForSeconds(MarkDuration + 0.1f);
        Assert.AreEqual(0, mark.Detonations);
    }

    [UnityTest]
    public IEnumerator Q_HealsFive_AndSpendsACharge()
    {
        PlayerDetonationMark skill = CreatePlayer(out PlayerHealth health);
        CreateEnemy(new Vector3(0f, 0f, 10f));
        health.TakeDamage(1);
        yield return null;
        int before = health.CurrentHealth;

        Assert.IsTrue(skill.TryActivate());
        Assert.AreEqual(before + 5, health.CurrentHealth);
        Assert.AreEqual(skill.MaxCharges - 1, skill.Charges);
    }

    [UnityTest]
    public IEnumerator Q_WithNoEnemies_KeepsTheCharge()
    {
        PlayerDetonationMark skill = CreatePlayer(out _);
        yield return null;

        Assert.IsFalse(skill.TryActivate());
        Assert.AreEqual(skill.MaxCharges, skill.Charges);
    }

    [UnityTest]
    public IEnumerator Q_ShowsTheTimeUntilTheBlastOnTheSkillCard()
    {
        PlayerDetonationMark skill = CreatePlayer(out _);
        CreateEnemy(new Vector3(0f, 0f, 10f));
        yield return null;
        skill.TryActivate();
        yield return null;

        Assert.Greater(skill.ActiveTimeRemaining, 0f);
        Assert.AreEqual(MarkDuration, skill.ActiveDuration, 0.001f);
        yield return new WaitForSeconds(MarkDuration + 0.1f);
        Assert.AreEqual(0f, skill.ActiveTimeRemaining);
    }
}
#endif
