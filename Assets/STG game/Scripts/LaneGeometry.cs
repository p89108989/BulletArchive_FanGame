using UnityEngine;

// 長條範圍 (Binah 的長條光炮與地面火焰)：從 start 沿 direction 延伸 length、寬 width (中線左右各一半)。只看水平位置
public static class LaneGeometry
{
    public static bool Contains(Vector3 start, Vector3 direction, float length, float width, Vector3 point)
    {
        Vector3 forward = new Vector3(direction.x, 0f, direction.z);
        if (forward.sqrMagnitude < 1e-6f) return false;
        forward.Normalize();

        Vector3 offset = new Vector3(point.x - start.x, 0f, point.z - start.z);
        float along = Vector3.Dot(offset, forward);
        if (along < 0f || along > length) return false;

        float across = Vector3.Cross(forward, offset).y;
        return Mathf.Abs(across) <= width * 0.5f;
    }

    // 從 start 沿 direction 長 length 的中線，落在矩形 (水平 X/Z 的 min ~ max) 內的那一段：
    // 回傳離起點的距離 enter ~ exit；完全不經過矩形時回傳 false (例如把光炮的火焰裁到場地內)
    public static bool ClipToRect(Vector3 start, Vector3 direction, float length, Vector2 min, Vector2 max, out float enter, out float exit)
    {
        Vector3 forward = new Vector3(direction.x, 0f, direction.z);
        enter = 0f;
        exit = length;
        if (forward.sqrMagnitude < 1e-6f) return false;
        forward.Normalize();

        return ClipAxis(start.x, forward.x, min.x, max.x, ref enter, ref exit)
            && ClipAxis(start.z, forward.z, min.y, max.y, ref enter, ref exit)
            && exit > enter;
    }

    // 單一軸的 slab 裁切
    private static bool ClipAxis(float origin, float step, float min, float max, ref float enter, ref float exit)
    {
        if (Mathf.Abs(step) < 1e-6f) return origin >= min && origin <= max;

        float t0 = (min - origin) / step;
        float t1 = (max - origin) / step;
        if (t0 > t1) (t0, t1) = (t1, t0);
        enter = Mathf.Max(enter, t0);
        exit = Mathf.Min(exit, t1);
        return exit >= enter;
    }
}
