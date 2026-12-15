using NUnit.Framework;
using UnityEngine;

// 能量條 (蔚藍檔案 COST 條風格)：10 格、每格 10%，正在累積的那一格依比例填一部分；
// 前面的數字 = 已經填滿的格數
public class EnergyGaugeTests
{
    [Test]
    public void SegmentFill_FullPartialAndEmpty()
    {
        // 73% → 前 7 格滿、第 8 格 30%、之後空
        Assert.AreEqual(1f, EnergyGauge.SegmentFill(73f, 100f, 6, 10), 0.001f);
        Assert.AreEqual(0.3f, EnergyGauge.SegmentFill(73f, 100f, 7, 10), 0.001f);
        Assert.AreEqual(0f, EnergyGauge.SegmentFill(73f, 100f, 8, 10), 0.001f);
    }

    [Test]
    public void FullSegments_CountsOnlyCompleteSegments()
    {
        Assert.AreEqual(7, EnergyGauge.FullSegments(73f, 100f, 10));
        Assert.AreEqual(10, EnergyGauge.FullSegments(100f, 100f, 10));
        Assert.AreEqual(0, EnergyGauge.FullSegments(9.9f, 100f, 10));
    }

    [Test]
    public void ZeroCapacity_IsEmpty()
    {
        Assert.AreEqual(0f, EnergyGauge.SegmentFill(50f, 0f, 0, 10));
        Assert.AreEqual(0, EnergyGauge.FullSegments(50f, 0f, 10));
    }
}
