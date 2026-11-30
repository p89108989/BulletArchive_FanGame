using NUnit.Framework;
using UnityEngine;

// 扇形彈幕：count 發以瞄準方向為中心左右對稱展開，相鄰兩發相差 spreadAngle 度 (只在水平面旋轉)
public class BulletPatternTests
{
    [Test]
    public void SingleBullet_GoesStraightAtTheAim()
    {
        Vector3 direction = BulletPattern.FanDirection(Vector3.forward, 0, 1, 15f);

        Assert.That(Vector3.Angle(Vector3.forward, direction), Is.LessThan(0.01f));
    }

    [Test]
    public void ThreeBullets_AreCentered_15DegreesApart()
    {
        Vector3 left = BulletPattern.FanDirection(Vector3.forward, 0, 3, 15f);
        Vector3 middle = BulletPattern.FanDirection(Vector3.forward, 1, 3, 15f);
        Vector3 right = BulletPattern.FanDirection(Vector3.forward, 2, 3, 15f);

        Assert.That(Vector3.Angle(Vector3.forward, middle), Is.LessThan(0.01f));
        Assert.AreEqual(15f, Vector3.Angle(left, middle), 0.01f);
        Assert.AreEqual(15f, Vector3.Angle(middle, right), 0.01f);
        Assert.AreEqual(-15f, Vector3.SignedAngle(Vector3.forward, left, Vector3.up), 0.01f);
    }

    // 偶數發：中間沒有正對瞄準方向的那發，兩側各偏半格
    [Test]
    public void FourBullets_StraddleTheAim()
    {
        Vector3 second = BulletPattern.FanDirection(Vector3.forward, 1, 4, 15f);
        Vector3 third = BulletPattern.FanDirection(Vector3.forward, 2, 4, 15f);

        Assert.AreEqual(-7.5f, Vector3.SignedAngle(Vector3.forward, second, Vector3.up), 0.01f);
        Assert.AreEqual(7.5f, Vector3.SignedAngle(Vector3.forward, third, Vector3.up), 0.01f);
    }

    // 角落掃射：20 → 70 每 10 度一發，到底再掃回來 (10 發 = 20,30,...,70,60,...,30)
    [Test]
    public void Sweep_GoesUpThenBack()
    {
        float[] expected = { 20, 30, 40, 50, 60, 70, 60, 50, 40, 30, 20 };
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i], BulletPattern.SweepAngle(i, 20f, 70f, 10f), 0.001f, "shot " + i);
        }
    }

    [Test]
    public void Sweep_SingleStep_StaysPut()
    {
        Assert.AreEqual(45f, BulletPattern.SweepAngle(3, 45f, 45f, 10f), 0.001f);
    }

    // 角落的兩面牆之間：0 度 = 沿第一面牆，90 度 = 沿第二面牆；只在水平面
    [Test]
    public void CornerDirection_MeasuresFromTheFirstWall()
    {
        Vector3 alongX = Vector3.right;
        Vector3 alongZ = Vector3.forward;

        Vector3 at20 = BulletPattern.CornerDirection(alongX, alongZ, 20f);
        Vector3 at70 = BulletPattern.CornerDirection(alongX, alongZ, 70f);

        Assert.AreEqual(20f, Vector3.Angle(alongX, at20), 0.01f);
        Assert.AreEqual(70f, Vector3.Angle(alongX, at70), 0.01f);
        Assert.AreEqual(70f, Vector3.Angle(alongZ, at20), 0.01f, "rotates toward the second wall");
        Assert.AreEqual(0f, at70.y, 0.001f);
    }

    // 瞄準方向有俯角 (砲台比玩家胸口高) 時，俯角保持不變
    [Test]
    public void KeepsTheAimPitch()
    {
        Vector3 aim = new Vector3(0f, -0.3f, 1f).normalized;
        Vector3 side = BulletPattern.FanDirection(aim, 0, 3, 15f);

        Assert.AreEqual(aim.y, side.y, 0.001f);
        Assert.AreEqual(1f, side.magnitude, 0.001f);
    }
}
