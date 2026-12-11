using UnityEngine;

// 會被 Boss 線條子彈 (BossLineShooter) 打到的東西 (HoverCraft 第一階段的紅色符文)；子彈穿過去，只通知一次
public interface IBossShotTarget
{
    // 子彈這一幀從 from 飛到 to (radius = 子彈判定半徑)，有沒有碰到
    bool IsHitBy(Vector3 from, Vector3 to, float radius);
    void OnBossShotHit();
}
