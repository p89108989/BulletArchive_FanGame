using System;
using UnityEngine;

// 全體敵人停火 (拍技能影片用的展示模式，數字鍵 6)：開著時所有敵人不會開始新的攻擊，玩家也不會受傷。
// 用一個全域開關而不是一個個關掉敵人元件：Boss、小怪會在戰鬥中途才生成，攻擊多半是協程，關元件也停不了
public static class EnemyCeasefire
{
    public static bool Active { get; private set; }

    public static event Action<bool> OnChanged;

    public static void Set(bool active)
    {
        if (Active == active) return;

        Active = active;
        OnChanged?.Invoke(active);
    }

    // 專案關掉了 Domain Reload，每次進 Play 要重設
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active = false;
        OnChanged = null;
    }
}
