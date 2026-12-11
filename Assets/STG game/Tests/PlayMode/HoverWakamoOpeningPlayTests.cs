using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 開場：Wakamo 先隱藏 → 飛彈落地爆炸冒煙 → 趁煙還濃時 Wakamo 已經站在裡面 (煙散開就看得到她) → 煙散完才開始打
public class HoverWakamoOpeningPlayTests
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
    }

    // 音效 (2026-12-11)：Wakamo 出現時講 wakamo_battle_entrance_3
    [UnityTest]
    public IEnumerator Opening_SheSpeaksWhenSheAppears()
    {
        GameObject player = new GameObject("Player");
        created.Add(player);
        PlayerHealth playerHealth = player.AddComponent<PlayerHealth>();
        GameObject boss = new GameObject("Wakamo");
        created.Add(boss);
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        boss.AddComponent<BossLineShooter>();
        boss.AddComponent<HoverWakamoNormalAttack>();
        HoverWakamoBrain brain = boss.AddComponent<HoverWakamoBrain>();
        GameObject model = new GameObject("Model");
        model.transform.SetParent(boss.transform);
        HoverWakamoOpening opening = boss.AddComponent<HoverWakamoOpening>();
        TestUtil.SetField(opening, "model", model);
        TestUtil.SetField(opening, "missileFlightTime", 0.2f);
        TestUtil.SetField(opening, "smokeDuration", 0.5f);
        TestUtil.SetField(opening, "revealDelay", 0.1f);
        AudioClip line = AudioClip.Create("Entrance", 441, 1, 44100, false);
        TestUtil.SetField(opening, "entranceVoice", new SoundEffect(line, 1f));
        boss.SetActive(true);
        brain.Initialize(playerHealth, null, new Vector2(-50f, -50f), new Vector2(50f, 50f));
        bool spoke = false;
        System.Action<AudioClip> record = clip => spoke |= clip == line;
        GameAudio.OnSfxPlayed += record;
        try
        {
            opening.Play(playerHealth, new Vector2(-50f, -50f), new Vector2(50f, 50f));
            yield return new WaitForSeconds(0.15f);
            Assert.IsFalse(spoke, "still hidden");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(model.activeSelf);
            Assert.IsTrue(spoke, "she speaks as she appears");
        }
        finally
        {
            GameAudio.OnSfxPlayed -= record;
        }
        yield return new WaitForSeconds(0.5f);
    }

    [UnityTest]
    public IEnumerator Opening_HidesWakamo_UntilTheSmokeClears_ThenStartsTheFight()
    {
        GameObject player = new GameObject("Player");
        created.Add(player);
        PlayerHealth playerHealth = player.AddComponent<PlayerHealth>();
        player.transform.position = new Vector3(0f, 0f, 20f);

        GameObject boss = new GameObject("Wakamo");
        created.Add(boss);
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        BossLineShooter shooter = boss.AddComponent<BossLineShooter>();
        boss.AddComponent<HoverWakamoNormalAttack>();
        HoverWakamoBrain brain = boss.AddComponent<HoverWakamoBrain>();
        GameObject model = new GameObject("Model");
        model.transform.SetParent(boss.transform);
        HoverWakamoOpening opening = boss.AddComponent<HoverWakamoOpening>();
        TestUtil.SetField(opening, "model", model);
        TestUtil.SetField(opening, "missileFlightTime", 0.2f);
        TestUtil.SetField(opening, "smokeDuration", 0.5f);
        TestUtil.SetField(opening, "revealDelay", 0.1f);
        boss.SetActive(true);
        brain.Initialize(playerHealth, null, new Vector2(-50f, -50f), new Vector2(50f, 50f));

        opening.Play(playerHealth, new Vector2(-50f, -50f), new Vector2(50f, 50f));
        yield return null;
        Assert.IsFalse(model.activeSelf, "hidden while the missile flies in");
        Assert.IsFalse(brain.IsFighting);

        yield return new WaitForSeconds(0.4f);
        Assert.IsTrue(model.activeSelf, "already standing there while the smoke is still thick");
        Assert.IsFalse(brain.IsFighting, "the fight starts once the smoke clears");

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(model.activeSelf);
        Assert.IsTrue(brain.IsFighting);
        Assert.IsTrue(opening.IsFinished);
    }
}
