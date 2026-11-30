using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 砲台重生演出：重生時先在原地播光柱落下的特效，等 revealDelay 秒 (光柱打到地面) 才讓砲台出現、回滿血；
// 沒有設定特效時跟以前一樣直接出現
public class TurretRespawnFxTests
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
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go.name.StartsWith("RespawnFx")) Object.Destroy(go);
        }
    }

    private T Track<T>(T o) where T : Object
    {
        spawned.Add(o);
        return o;
    }

    private EnemyHealth CreateTurret(GameObject effect, float revealDelay, out GameObject pivot)
    {
        GameObject go = Track(new GameObject("Turret"));
        go.SetActive(false);
        pivot = new GameObject("Pivot");
        pivot.transform.SetParent(go.transform, false);
        EnemyHealth health = go.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 1);
        DisableOnDeath death = go.AddComponent<DisableOnDeath>();
        TestUtil.SetField(death, "disableTarget", pivot);
        TestUtil.SetField(death, "respawnDelay", 0.1f);
        TestUtil.SetField(death, "respawnEffectPrefab", effect);
        TestUtil.SetField(death, "respawnRevealDelay", revealDelay);
        go.SetActive(true);
        return health;
    }

    [UnityTest]
    public IEnumerator Respawn_PlaysTheBeam_ThenTheTurretAppears()
    {
        GameObject effect = Track(new GameObject("RespawnFxTemplate"));
        EnemyHealth health = CreateTurret(effect, 0.2f, out GameObject pivot);
        yield return null;

        health.TakeDamage(1);
        yield return new WaitForSeconds(0.2f);

        Assert.IsFalse(pivot.activeSelf, "beam still falling");
        Assert.IsTrue(health.IsDead);
        int effects = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go.name.StartsWith("RespawnFxTemplate(Clone)")) effects++;
        }

        Assert.AreEqual(1, effects, "effect spawned at the turret");

        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(pivot.activeSelf);
        Assert.IsFalse(health.IsDead);
    }

    [UnityTest]
    public IEnumerator Respawn_WithoutEffect_IsImmediate()
    {
        EnemyHealth health = CreateTurret(null, 0.2f, out GameObject pivot);
        yield return null;

        health.TakeDamage(1);
        yield return new WaitForSeconds(0.15f);

        Assert.IsTrue(pivot.activeSelf);
    }
}
