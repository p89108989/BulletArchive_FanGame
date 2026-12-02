using NUnit.Framework;
using UnityEngine;

// 盾兵的純計算：
// 出生點 — 場地邊界上的一點，另一隻在「對面」(對場地中心點對稱，也在邊界上)；
// 扇形攻擊 — 目標在面前 angle 度、range 公尺內才算打中 (只看水平面)
public class ShieldTrooperMathTests
{
    private static readonly Vector2 Min = new Vector2(-100f, 0f);
    private static readonly Vector2 Max = new Vector2(0f, 80f);

    private static bool OnBorder(Vector3 p)
    {
        bool onX = Mathf.Abs(p.x - Min.x) < 0.01f || Mathf.Abs(p.x - Max.x) < 0.01f;
        bool onZ = Mathf.Abs(p.z - Min.y) < 0.01f || Mathf.Abs(p.z - Max.y) < 0.01f;
        bool inside = p.x >= Min.x - 0.01f && p.x <= Max.x + 0.01f && p.z >= Min.y - 0.01f && p.z <= Max.y + 0.01f;
        return inside && (onX || onZ);
    }

    [Test]
    public void SpawnPair_BothOnTheBorder_OppositeThroughTheCenter()
    {
        for (int i = 0; i <= 20; i++)
        {
            float t = i / 20f;
            ShieldTrooperSpawner.BorderPair(t, Min, Max, out Vector3 a, out Vector3 b);

            Assert.IsTrue(OnBorder(a), "a " + a);
            Assert.IsTrue(OnBorder(b), "b " + b);
            Vector3 center = new Vector3(-50f, 0f, 40f);
            Assert.That(Vector3.Distance(a + b, center * 2f), Is.LessThan(0.01f), "mirrored through the center");
        }
    }

    [Test]
    public void Cone_HitsOnlyInsideTheAngleAndRange()
    {
        Vector3 origin = Vector3.zero;
        Vector3 forward = Vector3.forward;

        Assert.IsTrue(ShieldTrooper.InCone(origin, forward, new Vector3(0f, 3f, 20f), 30f, 30f), "straight ahead (height ignored)");
        Assert.IsTrue(ShieldTrooper.InCone(origin, forward, Quaternion.Euler(0f, 14f, 0f) * Vector3.forward * 20f, 30f, 30f), "14 of 15 half-angle");
        Assert.IsFalse(ShieldTrooper.InCone(origin, forward, Quaternion.Euler(0f, 16f, 0f) * Vector3.forward * 20f, 30f, 30f), "just outside");
        Assert.IsFalse(ShieldTrooper.InCone(origin, forward, new Vector3(0f, 0f, 31f), 30f, 30f), "too far");
        Assert.IsFalse(ShieldTrooper.InCone(origin, forward, new Vector3(0f, 0f, -5f), 30f, 30f), "behind");
    }
}
