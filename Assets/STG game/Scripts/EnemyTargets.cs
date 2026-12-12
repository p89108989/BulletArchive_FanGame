using System.Collections.Generic;
using UnityEngine;

// 玩家技能找目標用：場上活著、現在打得到的敵方單位，以及要瞄準的點
public static class EnemyTargets
{
    // 發動時找一次 (不是每幀)。盾兵能量盾這類附屬物 (CountsAsKill = false)、設成不能被技能指定的 (Apache)、
    // 還沒出場 / 已退場 (碰撞體關掉) 的敵人不算
    public static void CollectTargetable(List<EnemyHealth> result)
    {
        result.Clear();
        EnemyHealth[] all = Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            EnemyHealth enemy = all[i];
            if (!enemy.IsDead && enemy.CountsAsKill && enemy.IsSkillTargetable && enemy.isActiveAndEnabled && HasActiveCollider(enemy)) result.Add(enemy);
        }
    }

    // 瞄準敵人身體中心：優先使用 SkillTargetAnchor (修正 Boss 碰撞體偏在頭頂或過大的問題)，否則退回碰撞體中心
    public static Vector3 AimPoint(EnemyHealth enemy)
    {
        if (enemy == null) return Vector3.zero;
        if (enemy.TryGetComponent(out SkillTargetAnchor anchor)) return anchor.WorldCenter;

        Collider collider = enemy.GetComponentInChildren<Collider>();
        return collider != null && collider.enabled ? collider.bounds.center : enemy.transform.position;
    }

    // 敵人承受環繞型特效的視覺水平半徑
    public static float EffectRadius(EnemyHealth enemy)
    {
        if (enemy == null) return 1f;
        if (enemy.TryGetComponent(out SkillTargetAnchor anchor)) return anchor.BodyRadius;

        Collider collider = enemy.GetComponentInChildren<Collider>();
        if (collider == null || !collider.enabled) return 1f;

        Vector3 extents = collider.bounds.extents;
        return Mathf.Max(extents.x, extents.z);
    }

    public static bool IsBoss(EnemyHealth enemy)
    {
        return enemy.GetComponentInParent<BossDeathPerformance>() != null;
    }

    private static bool HasActiveCollider(EnemyHealth enemy)
    {
        Collider[] colliders = enemy.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].enabled) return true;
        }

        return false;
    }
}
