using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 使用者 2026-12-10：所有角色被動回復能量，每秒藍、黃各 0.1 格 (一格 10%)；能量條在滿的時候、技能可以用的時候閃一下
public class PassiveEnergyRegenTests
{
    private GameObject player;
    private GameObject gauge;

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(player);
        Object.Destroy(gauge);
    }

    private PlayerEnergy CreateEnergy(float starting)
    {
        player = new GameObject("Player");
        player.SetActive(false);
        PlayerEnergy energy = player.AddComponent<PlayerEnergy>();
        TestUtil.SetField(energy, "startingEnergy", starting);
        player.SetActive(true);
        return energy;
    }

    private Image[] CreateGauge(PlayerEnergy energy, BulletPolarity polarity, PlayerLaser laser = null)
    {
        gauge = new GameObject("Gauge");
        gauge.SetActive(false);
        Image[] segments = new Image[10];
        for (int i = 0; i < segments.Length; i++)
        {
            segments[i] = new GameObject("Segment" + i).AddComponent<Image>();
            segments[i].transform.SetParent(gauge.transform);
            segments[i].type = Image.Type.Filled;
            segments[i].color = Color.blue;
        }

        EnergyGaugeUI ui = gauge.AddComponent<EnergyGaugeUI>();
        TestUtil.SetField(ui, "playerEnergy", energy);
        TestUtil.SetField(ui, "polarity", polarity);
        TestUtil.SetField(ui, "segmentFills", segments);
        if (laser != null) TestUtil.SetField(ui, "playerLaser", laser);
        gauge.SetActive(true);
        return segments;
    }

    // 使用者 2026-12-11：20 秒回一格 (一格 = 10%) = 每秒 0.5%
    [UnityTest]
    public IEnumerator Energy_RegeneratesOneSegmentEveryTwentySeconds_InBothColours()
    {
        PlayerEnergy energy = CreateEnergy(0f);
        yield return new WaitForSeconds(1f);

        Assert.AreEqual(0.5f, energy.GetEnergy(BulletPolarity.Blue), 0.08f, "1 segment / 20 s = 0.5% per second");
        Assert.AreEqual(0.5f, energy.GetEnergy(BulletPolarity.Yellow), 0.08f);
    }

    [UnityTest]
    public IEnumerator Regen_StopsAtTheCap()
    {
        PlayerEnergy energy = CreateEnergy(100f);
        yield return new WaitForSeconds(0.2f);

        Assert.AreEqual(100f, energy.GetEnergy(BulletPolarity.Blue));
    }

    [UnityTest]
    public IEnumerator Gauge_FlashesOnce_WhenItBecomesFull()
    {
        PlayerEnergy energy = CreateEnergy(99.5f);
        Image[] segments = CreateGauge(energy, BulletPolarity.Blue);
        yield return null;
        Assert.AreEqual(Color.blue, segments[0].color, "no flash before it is full");

        energy.Add(BulletPolarity.Blue, 5f);
        yield return null;
        Assert.AreNotEqual(Color.blue, segments[0].color, "flashes when it fills up");

        yield return new WaitForSeconds(0.8f);
        Assert.AreEqual(Color.blue, segments[0].color, "the flash fades back to the bar colour");
    }

    [UnityTest]
    public IEnumerator Gauge_Flashes_WhenItsColourReachesTheBurstCost()
    {
        PlayerEnergy energy = CreateEnergy(29.5f);
        // 大招設定 (消耗 30%) 只拿來讀門檻：停用的物件不跑 Awake
        GameObject laserObject = new GameObject("Laser");
        laserObject.SetActive(false);
        PlayerLaser laser = laserObject.AddComponent<PlayerLaser>();
        Image[] segments = CreateGauge(energy, BulletPolarity.Blue, laser);
        try
        {
            yield return null;
            Assert.AreEqual(Color.blue, segments[0].color);

            energy.Add(BulletPolarity.Blue, 1f);
            yield return null;
            Assert.AreNotEqual(Color.blue, segments[0].color, "flashes when the skill becomes usable");
        }
        finally
        {
            Object.Destroy(laserObject);
        }
    }
}
