using System.Collections.Generic;
using UnityEngine;

// 玩家「不能攻擊」的狀態 (例如被水波變成雞)：鎖住時一般射擊、F、Q 技能都不會發動。
// 用持有者集合而不是單一開關：多個來源同時鎖住時，要全部放開才解鎖
public class PlayerActionLock : MonoBehaviour
{
    private readonly HashSet<Object> owners = new HashSet<Object>();

    public bool IsLocked => owners.Count > 0;

    public void Lock(Object owner)
    {
        if (owner != null) owners.Add(owner);
    }

    public void Unlock(Object owner)
    {
        owners.Remove(owner);
    }
}
