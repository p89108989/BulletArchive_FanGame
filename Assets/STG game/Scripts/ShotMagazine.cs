using UnityEngine;

// 彈匣 (Wakamo 的一般射擊，純邏輯)：子彈像 stack 一樣後進先出，每發只記「是不是強化子彈」。
// 一次裝填把強化子彈放在下面、一般子彈疊在上面，所以強化的最後射；F 溢補時新的一批疊在最上面先射，
// 超過上限就擠掉最下面 (最早裝的) 的子彈
public class ShotMagazine
{
    // [0] = 最下面 (最後才射)，[Count - 1] = 最上面 (下一發)
    private readonly bool[] rounds;

    public int Count { get; private set; }
    public int Capacity => rounds.Length;

    public ShotMagazine(int capacity)
    {
        rounds = new bool[Mathf.Max(1, capacity)];
    }

    // 裝填一批：先放 empowered 發強化子彈，再疊 normal 發一般子彈
    public void Load(int normal, int empowered)
    {
        for (int i = 0; i < empowered; i++) Push(true);
        for (int i = 0; i < normal; i++) Push(false);
    }

    // 取出最上面的一發；空了回傳 false
    public bool TryTake(out bool empowered)
    {
        empowered = false;
        if (Count == 0) return false;

        Count--;
        empowered = rounds[Count];
        return true;
    }

    public void Clear()
    {
        Count = 0;
    }

    // 從最上面 (下一發 = 0) 數第 index 發是不是強化子彈 (HUD 子彈條用)
    public bool IsEmpoweredFromTop(int index)
    {
        return index >= 0 && index < Count && rounds[Count - 1 - index];
    }

    // 強化子彈的傷害：倍率後四捨五入 (Mathf.RoundToInt 是銀行家捨入，x.5 不一定進位)
    public static int EmpoweredDamage(int baseDamage, float multiplier)
    {
        return Mathf.FloorToInt(baseDamage * multiplier + 0.5f);
    }

    private void Push(bool empowered)
    {
        if (Count == rounds.Length)
        {
            System.Array.Copy(rounds, 1, rounds, 0, rounds.Length - 1);
            Count--;
        }

        rounds[Count] = empowered;
        Count++;
    }
}
