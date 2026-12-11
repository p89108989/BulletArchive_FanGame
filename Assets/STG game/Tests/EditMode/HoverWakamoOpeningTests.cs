using NUnit.Framework;
using UnityEngine;

// 開場飛彈打進場中，煙塵把玩家沿「中心 → 玩家」的方向推到活動範圍邊緣 (使用者 2026-12-10)
public class HoverWakamoOpeningTests
{
    private static readonly Vector2 Min = new Vector2(-100f, 0f);
    private static readonly Vector2 Max = new Vector2(0f, 80f);

    [Test]
    public void PushedStraightAwayFromTheCentre_UntilTheWall()
    {
        Vector3 center = new Vector3(-50f, 0f, 40f);

        Vector3 east = HoverWakamoOpening.PushDestination(new Vector3(-40f, 1f, 40f), center, Min, Max, 2f);
        Assert.AreEqual(-2f, east.x, 0.01f);
        Assert.AreEqual(40f, east.z, 0.01f);
        Assert.AreEqual(1f, east.y, 0.01f, "keeps its height");

        Vector3 diagonal = HoverWakamoOpening.PushDestination(new Vector3(-45f, 0f, 45f), center, Min, Max, 2f);
        Assert.AreEqual(78f, diagonal.z, 0.01f, "hits the nearer wall first");
        Assert.AreEqual(diagonal.x - center.x, diagonal.z - center.z, 0.01f, "stays on the same line");
    }

    [Test]
    public void PlayerStandingOnTheCentre_IsPushedTowardsTheCamera()
    {
        Vector3 center = new Vector3(-50f, 0f, 40f);

        Vector3 pushed = HoverWakamoOpening.PushDestination(center, center, Min, Max, 2f);

        Assert.AreEqual(-50f, pushed.x, 0.01f);
        Assert.AreEqual(78f, pushed.z, 0.01f, "+Z is the near (camera) side");
    }
}
