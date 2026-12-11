using NUnit.Framework;
using UnityEngine;

// Wakamo 六連射的方向 (使用者 2026-12-10)：前五發在面向玩家的 180° 內逆時針 (由上往下看) 掃過去，
// 第六發是對準玩家的扇形爆裂射擊
public class SixShotPatternTests
{
    private static float SignedYaw(Vector3 from, Vector3 to) => Vector3.SignedAngle(from, to, Vector3.up);

    [Test]
    public void Sweep_StartsOnTheRight_AndTurnsCounterClockwiseToTheLeft()
    {
        Vector3 toPlayer = new Vector3(0f, 0f, -1f);

        Vector3 first = SixShotPattern.SweepDirection(toPlayer, 0, 5, 180f);
        Vector3 middle = SixShotPattern.SweepDirection(toPlayer, 2, 5, 180f);
        Vector3 last = SixShotPattern.SweepDirection(toPlayer, 4, 5, 180f);

        Assert.AreEqual(90f, SignedYaw(toPlayer, first), 0.01f, "Unity yaw +90 = clockwise from above = the right side");
        Assert.AreEqual(0f, SignedYaw(toPlayer, middle), 0.01f, "the middle shot goes straight at the player");
        Assert.AreEqual(-90f, SignedYaw(toPlayer, last), 0.01f);
        for (int i = 1; i < 5; i++)
        {
            float step = SignedYaw(SixShotPattern.SweepDirection(toPlayer, i - 1, 5, 180f), SixShotPattern.SweepDirection(toPlayer, i, 5, 180f));
            Assert.AreEqual(-45f, step, 0.01f, "each shot turns 45° counter-clockwise");
        }
    }

    [Test]
    public void Fan_IsCentredOnThePlayer_WithEndsAtHalfTheAngle()
    {
        Vector3 toPlayer = new Vector3(1f, 0f, 1f).normalized;

        Assert.AreEqual(-30f, SignedYaw(toPlayer, SixShotPattern.FanDirection(toPlayer, 0, 7, 60f)), 0.01f);
        Assert.AreEqual(0f, SignedYaw(toPlayer, SixShotPattern.FanDirection(toPlayer, 3, 7, 60f)), 0.01f);
        Assert.AreEqual(30f, SignedYaw(toPlayer, SixShotPattern.FanDirection(toPlayer, 6, 7, 60f)), 0.01f);
    }

    [Test]
    public void Directions_StayFlat_EvenWhenThePlayerIsBelow()
    {
        Vector3 toPlayer = new Vector3(0f, -3f, 5f);

        Assert.AreEqual(0f, SixShotPattern.SweepDirection(toPlayer, 1, 5, 180f).y, 0.0001f);
        Assert.AreEqual(1f, SixShotPattern.FanDirection(toPlayer, 2, 7, 60f).magnitude, 0.0001f);
    }

    [Test]
    public void AnimationClock_RunsHalfSpeedOnlyThroughTheVolley()
    {
        // 0 ~ 1.45 一倍速，1.45 ~ 2.5 半速，之後一倍速
        Assert.AreEqual(1.45f, SixShotPattern.RealTimeAt(1.45f, 1.45f, 2.5f, 0.5f), 0.0001f);
        Assert.AreEqual(1.45f + 2.1f, SixShotPattern.RealTimeAt(2.5f, 1.45f, 2.5f, 0.5f), 0.0001f);
        Assert.AreEqual(1.45f + 2.1f + 1.34f, SixShotPattern.RealTimeAt(3.84f, 1.45f, 2.5f, 0.5f), 0.0001f);
        Assert.AreEqual(1f, SixShotPattern.SpeedAt(1f, 1.45f, 2.5f, 0.5f));
        Assert.AreEqual(0.5f, SixShotPattern.SpeedAt(2f, 1.45f, 2.5f, 0.5f));
    }
}
