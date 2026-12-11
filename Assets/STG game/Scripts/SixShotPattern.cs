using UnityEngine;

// Wakamo 六連射 (Exs) 的方向與動畫時鐘 (使用者 2026-12-10)：
// 前五發在面向玩家的 arc 度內逆時針 (由上往下看) 掃過去，從右手邊開始；第六發是以玩家為中心的扇形。
// Unity 的 yaw 正值 = 由上往下看順時針，所以右手邊 = +arc/2，往左一路減少
public static class SixShotPattern
{
    public static Vector3 SweepDirection(Vector3 toPlayer, int index, int count, float arc)
    {
        float step = count > 1 ? arc / (count - 1) : 0f;
        return Rotate(toPlayer, arc * 0.5f - step * index);
    }

    public static Vector3 FanDirection(Vector3 toPlayer, int index, int count, float angle)
    {
        float step = count > 1 ? angle / (count - 1) : 0f;
        return Rotate(toPlayer, -angle * 0.5f + step * index);
    }

    // 動畫播放速度：連射段 (slowFrom ~ slowUntil，動畫時間) 用 slowSpeed，其他一倍速
    public static float SpeedAt(float animTime, float slowFrom, float slowUntil, float slowSpeed)
    {
        return animTime >= slowFrom && animTime < slowUntil ? slowSpeed : 1f;
    }

    // 動畫時間 animTime 對應到實際經過的秒數
    public static float RealTimeAt(float animTime, float slowFrom, float slowUntil, float slowSpeed)
    {
        float before = Mathf.Min(animTime, slowFrom);
        float slow = Mathf.Clamp(animTime, slowFrom, slowUntil) - slowFrom;
        float after = Mathf.Max(0f, animTime - slowUntil);
        return before + slow / Mathf.Max(0.01f, slowSpeed) + after;
    }

    private static Vector3 Rotate(Vector3 toPlayer, float yaw)
    {
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.0001f) toPlayer = Vector3.forward;
        return Quaternion.Euler(0f, yaw, 0f) * toPlayer.normalized;
    }
}
