using UnityEngine;

// 提供「現在是否在開槍、往哪個方向開」的來源 (例如 PlayerLaser)，給 WeaponAim 對準槍管用
public interface IAimSource
{
    bool IsAiming { get; }
    Vector3 AimDirection { get; }
}
