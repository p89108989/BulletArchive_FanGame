using System;
using UnityEngine;

// 多階段 Boss 的交棒點：這一階段打完、下一階段 (另一個物件，例如 Wakamo → 氣墊船) 準備好時呼叫 HandOver，
// BossEncounter 就把血條、死亡演出改接到下一階段，Boss 戰繼續 (不回到一般戰鬥)
public class BossHandOver : MonoBehaviour
{
    // 交棒時觸發，參數是接手的下一階段 Boss
    public event Action<GameObject> OnHandedOver;

    public void HandOver(GameObject next)
    {
        if (next == null) return;

        OnHandedOver?.Invoke(next);
    }
}
