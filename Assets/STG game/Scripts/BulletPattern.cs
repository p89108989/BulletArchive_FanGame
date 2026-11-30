using UnityEngine;

// 彈幕的方向計算
public static class BulletPattern
{
    // 扇形的第 index 發 (共 count 發)：以 aim 為中心左右對稱，相鄰相差 spreadAngle 度；
    // 只繞垂直軸轉，瞄準方向原本的俯角保持不變
    public static Vector3 FanDirection(Vector3 aim, int index, int count, float spreadAngle)
    {
        float offset = (index - (count - 1) * 0.5f) * spreadAngle;
        return Quaternion.AngleAxis(offset, Vector3.up) * aim.normalized;
    }

    // 來回掃射的第 shotIndex 發角度：從 min 每次加 step 掃到 max，到底再掃回來 (端點不重複)
    public static float SweepAngle(int shotIndex, float min, float max, float step)
    {
        int stops = step > 0f ? Mathf.FloorToInt((max - min) / step + 0.001f) + 1 : 1;
        if (stops <= 1) return min;

        int period = 2 * (stops - 1);
        int position = shotIndex % period;
        if (position >= stops) position = period - position;
        return min + position * step;
    }

    // 角落兩面牆之間的方向：從 firstWall 往 secondWall 轉 angle 度 (只取水平分量)
    public static Vector3 CornerDirection(Vector3 firstWall, Vector3 secondWall, float angle)
    {
        Vector3 from = Vector3.ProjectOnPlane(firstWall, Vector3.up).normalized;
        Vector3 to = Vector3.ProjectOnPlane(secondWall, Vector3.up).normalized;
        return Vector3.RotateTowards(from, to, angle * Mathf.Deg2Rad, 0f);
    }
}
