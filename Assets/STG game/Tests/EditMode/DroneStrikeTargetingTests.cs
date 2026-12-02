using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 無人機轟炸選目標：Boss 優先，再依離玩家的距離由近到遠；
// 目標不足無人機數量時，多出來的無人機打 Boss (沒有 Boss 就打最近的敵人)
public class DroneStrikeTargetingTests
{
    private struct Unit
    {
        public string name;
        public Vector3 position;
        public bool boss;
    }

    private static Unit U(string name, float x, bool boss = false) => new Unit { name = name, position = new Vector3(x, 0f, 0f), boss = boss };

    private static List<string> Assign(Unit[] units, int drones)
    {
        List<Unit> result = new List<Unit>();
        DroneStrikeTargeting.Assign(units, u => u.position, u => u.boss, Vector3.zero, drones, result);
        return result.ConvertAll(u => u.name);
    }

    [Test]
    public void MoreEnemiesThanDrones_PicksTheNearest()
    {
        Unit[] units = { U("far", 50f), U("a", 1f), U("b", 2f), U("c", -3f), U("d", 4f), U("e", -5f), U("g", 30f) };

        CollectionAssert.AreEqual(new[] { "a", "b", "c", "d", "e" }, Assign(units, 5));
    }

    [Test]
    public void Boss_IsTargetedFirst_EvenWhenFarAway()
    {
        Unit[] units = { U("a", 1f), U("b", 2f), U("boss", 90f, true), U("c", 3f), U("d", 4f), U("e", 5f) };

        CollectionAssert.AreEqual(new[] { "boss", "a", "b", "c", "d" }, Assign(units, 5));
    }

    [Test]
    public void FewerEnemiesThanDrones_ExtraDronesHitTheBoss()
    {
        Unit[] units = { U("a", 1f), U("boss", 40f, true) };

        CollectionAssert.AreEqual(new[] { "boss", "a", "boss", "boss", "boss" }, Assign(units, 5));
    }

    [Test]
    public void FewerEnemiesThanDrones_NoBoss_ExtraDronesHitTheNearest()
    {
        Unit[] units = { U("b", 8f), U("a", -2f) };

        CollectionAssert.AreEqual(new[] { "a", "b", "a", "a", "a" }, Assign(units, 5));
    }

    [Test]
    public void NoEnemies_NoTargets()
    {
        CollectionAssert.IsEmpty(Assign(new Unit[0], 5));
    }
}
