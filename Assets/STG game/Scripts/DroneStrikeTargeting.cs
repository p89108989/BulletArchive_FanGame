using System;
using System.Collections.Generic;
using UnityEngine;

// 無人機轟炸的選目標規則 (純邏輯，不依賴場景)：
// Boss 優先，其餘依離 origin 的水平距離由近到遠，每架無人機一個目標；
// 目標比無人機少時，多出來的無人機全部打 Boss (沒有 Boss 就打最近的敵人)
public static class DroneStrikeTargeting
{
    public static void Assign<T>(IList<T> candidates, Func<T, Vector3> position, Func<T, bool> isBoss, Vector3 origin, int droneCount, List<T> result)
    {
        result.Clear();
        if (candidates.Count == 0 || droneCount <= 0) return;

        List<T> ordered = new List<T>(candidates);
        ordered.Sort((a, b) =>
        {
            bool bossA = isBoss(a);
            bool bossB = isBoss(b);
            if (bossA != bossB) return bossA ? -1 : 1;

            return FlatDistance(position(a), origin).CompareTo(FlatDistance(position(b), origin));
        });

        int distinct = Mathf.Min(droneCount, ordered.Count);
        for (int i = 0; i < distinct; i++) result.Add(ordered[i]);

        // 排序後第一個就是 Boss (有的話) 或最近的敵人
        for (int i = distinct; i < droneCount; i++) result.Add(ordered[0]);
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return (a - b).sqrMagnitude;
    }
}
