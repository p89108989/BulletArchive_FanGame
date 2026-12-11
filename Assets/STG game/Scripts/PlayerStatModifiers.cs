using System;
using UnityEngine;

// 玩家身上的 buff / debuff 倍率 (HoverCraft 第一階段的溢傷機制給的)：射速、移速、傷害。
// 射擊 (PlayerLaser)、彈匣 (PlayerMagazine)、移動 (PlayerMovement) 讀這裡的倍率；沒有這個元件就是 1 倍。
// 每種數值只有「無 / buff / debuff」三種狀態，同一種同方向重複給不會越疊越強
public class PlayerStatModifiers : MonoBehaviour
{
    [Header("Buff")]
    [SerializeField, Range(0f, 2f), Tooltip("射速提升多少 (0.3 = +30%)")] private float buffFireRate = 0.3f;
    [SerializeField, Range(0f, 2f), Tooltip("射速 buff 時換彈加快多少 (Wakamo 的彈匣)")] private float buffReload = 0.3f;
    [SerializeField, Range(0f, 2f), Tooltip("移速提升多少")] private float buffMoveSpeed = 0.25f;
    [SerializeField, Range(0f, 2f), Tooltip("傷害提升多少")] private float buffDamage = 0.3f;

    [Header("Debuff")]
    [SerializeField, Range(0f, 0.9f), Tooltip("debuff 時該項數值降低多少 (0.25 = -25%)；射速 debuff 換彈也一起變慢")] private float debuffAmount = 0.25f;

    // 依 PlayerStatKind 順序：+1 = buff、-1 = debuff、0 = 沒有
    private readonly int[] states = new int[3];
    // 有時效的效果在什麼時間點結束 (0 = 永久，直到 ClearAll)
    private readonly float[] expiresAt = new float[3];

    public float FireRate => Multiplier(PlayerStatKind.FireRate, buffFireRate);
    public float ReloadSpeed => Multiplier(PlayerStatKind.FireRate, buffReload);
    public float MoveSpeed => Multiplier(PlayerStatKind.MoveSpeed, buffMoveSpeed);
    public float Damage => Multiplier(PlayerStatKind.Damage, buffDamage);

    // 任何倍率改變時觸發 (HUD 顯示目前效果)
    public event Action OnChanged;

    public bool Has(PlayerStatKind kind, bool buff) => states[(int)kind] == (buff ? 1 : -1);

    // 任何一種數值有 buff (true) / debuff (false)，角色身上的狀態箭頭用
    public bool HasAny(bool buff)
    {
        int state = buff ? 1 : -1;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i] == state) return true;
        }
        return false;
    }

    // 給一個 buff / debuff；已經是同樣的狀態就不動
    public void Apply(PlayerStatKind kind, bool buff)
    {
        int state = buff ? 1 : -1;
        // 永久的效果蓋掉計時
        expiresAt[(int)kind] = 0f;
        if (states[(int)kind] == state) return;

        states[(int)kind] = state;
        OnChanged?.Invoke();
    }

    // 給一個 seconds 秒後自己消失的 buff / debuff (氣墊船 ex02 的減速)；重複給會重新計時
    public void ApplyFor(PlayerStatKind kind, bool buff, float seconds)
    {
        Apply(kind, buff);
        expiresAt[(int)kind] = Time.time + Mathf.Max(0.01f, seconds);
    }

    private void Update()
    {
        for (int i = 0; i < expiresAt.Length; i++)
        {
            if (expiresAt[i] <= 0f || Time.time < expiresAt[i]) continue;

            expiresAt[i] = 0f;
            states[i] = 0;
            OnChanged?.Invoke();
        }
    }

    // 全部回到 1 倍 (下一次溢傷機制開始、第一階段結束)
    public void ClearAll()
    {
        Array.Clear(states, 0, states.Length);
        Array.Clear(expiresAt, 0, expiresAt.Length);
        OnChanged?.Invoke();
    }

    // 傷害乘上倍率後四捨五入，至少 1 (debuff 不能把攻擊變成 0)
    public static int ScaleDamage(int damage, float multiplier)
    {
        return Mathf.Max(1, Mathf.RoundToInt(damage * multiplier));
    }

    private float Multiplier(PlayerStatKind kind, float buffAmount)
    {
        switch (states[(int)kind])
        {
            case 1: return 1f + buffAmount;
            case -1: return 1f - debuffAmount;
            default: return 1f;
        }
    }
}
