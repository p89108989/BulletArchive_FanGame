using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 溢傷機制的 HUD：進行中顯示炸彈倒數、Wakamo 疊層 x/3、已撿 buff 數；之後顯示目前的 buff / debuff；都沒有時隱藏
public class HoverMechanicHudTests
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

    [UnityTest]
    public IEnumerator Hud_ShowsTheCountdown_WhileRunning_ThenTheEffects()
    {
        GameObject player = new GameObject("Player");
        created.Add(player);
        PlayerHealth playerHealth = player.AddComponent<PlayerHealth>();
        PlayerStatModifiers stats = player.AddComponent<PlayerStatModifiers>();

        GameObject boss = new GameObject("Boss");
        created.Add(boss);
        boss.SetActive(false);
        EnemyHealth health = boss.AddComponent<EnemyHealth>();
        HoverOverflowMechanic mechanic = boss.AddComponent<HoverOverflowMechanic>();
        TestUtil.SetField(mechanic, "bombDuration", 20f);
        Text label = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
        label.transform.SetParent(boss.transform);
        HoverMechanicHud hud = boss.AddComponent<HoverMechanicHud>();
        TestUtil.SetField(hud, "label", label);
        boss.SetActive(true);
        mechanic.Initialize(health, playerHealth, stats, new Vector2(-50f, -50f), new Vector2(50f, 50f));
        hud.Initialize(stats);
        yield return null;
        Assert.IsFalse(label.gameObject.activeSelf, "hidden with nothing going on");

        mechanic.Begin();
        yield return null;
        Assert.IsTrue(label.gameObject.activeSelf);
        Assert.AreEqual("20.00", label.text, "only the countdown, two decimals");

        mechanic.EndPhase();
        stats.Apply(PlayerStatKind.MoveSpeed, false);
        yield return null;
        Assert.IsFalse(label.gameObject.activeSelf, "no other text once the bomb is over");
    }

    [UnityTest]
    public IEnumerator Hud_SitsCentredUnderTheBossHealthBar()
    {
        GameObject boss = new GameObject("Boss");
        created.Add(boss);
        boss.SetActive(false);
        EnemyHealth health = boss.AddComponent<EnemyHealth>();
        HoverOverflowMechanic mechanic = boss.AddComponent<HoverOverflowMechanic>();
        GameObject canvas = new GameObject("Canvas", typeof(RectTransform));
        created.Add(canvas);
        canvas.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        Text label = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
        label.transform.SetParent(canvas.transform, false);
        RectTransform bar = new GameObject("BossBar", typeof(RectTransform)).GetComponent<RectTransform>();
        bar.SetParent(canvas.transform, false);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 1f);
        bar.pivot = new Vector2(0.5f, 0.5f);
        bar.sizeDelta = new Vector2(400f, 30f);
        bar.anchoredPosition = new Vector2(120f, -80f);
        HoverMechanicHud hud = boss.AddComponent<HoverMechanicHud>();
        TestUtil.SetField(hud, "label", label);
        boss.SetActive(true);
        GameObject player = new GameObject("Player");
        created.Add(player);
        mechanic.Initialize(health, player.AddComponent<PlayerHealth>(), null, new Vector2(-50f, -50f), new Vector2(50f, 50f));
        hud.Initialize(null, bar);
        mechanic.Begin();
        yield return null;
        yield return null;

        Vector3[] corners = new Vector3[4];
        bar.GetWorldCorners(corners);
        Vector3 bottomCentre = (corners[0] + corners[3]) * 0.5f;
        Assert.AreEqual(bottomCentre.x, label.rectTransform.position.x, 0.5f, "centred on the bar");
        Assert.Less(label.rectTransform.position.y, bottomCentre.y, "under the bar");
        Assert.Greater(label.rectTransform.position.y, bottomCentre.y - 150f);
    }
}
