using UnityEngine;

// 「任意顏色的能量合計扣 cost」(Wakamo 的 F) 怎麼分給藍、黃兩色：
// 先扣比較多的那一色，扣到兩色一樣多後兩色平分 (例如藍 5 格、黃 3 格扣 4 格 → 藍 2 黃 2)，盡量保留兩色都有能量
public static class EnergySplit
{
    // 兩色合計不足 cost 時回傳 false (兩個扣除量都是 0)
    public static bool SpendFromFuller(float blue, float yellow, float cost, out float spendBlue, out float spendYellow)
    {
        spendBlue = 0f;
        spendYellow = 0f;
        if (cost <= 0f || blue + yellow < cost - 0.0001f) return false;

        float gap = Mathf.Abs(blue - yellow);
        float fromFuller = Mathf.Min(cost, gap);
        float shared = (cost - fromFuller) * 0.5f;
        bool blueFuller = blue >= yellow;
        spendBlue = (blueFuller ? fromFuller : 0f) + shared;
        spendYellow = (blueFuller ? 0f : fromFuller) + shared;
        // 浮點誤差不讓扣除量超過現有能量
        spendBlue = Mathf.Min(spendBlue, blue);
        spendYellow = Mathf.Min(spendYellow, yellow);
        return true;
    }
}
