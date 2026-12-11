using UnityEngine;

// Boss 的永久強化層數 (Perorozilla 每次吸收到小雞 +1 層，整場不會消失)：
// 每層讓攻擊間隔乘上 intervalScalePerStack (越來越頻繁)、傷害加 damageBonusPerStack。
// 各攻擊自己讀 IntervalScale / DamageBonus，沒有這個元件時視為 0 層
public class BossPower : MonoBehaviour
{
    [SerializeField, Range(0.3f, 1f), Tooltip("每層的攻擊間隔倍率 (0.85 = 每層快 15%)")] private float intervalScalePerStack = 0.85f;
    [SerializeField, Min(0), Tooltip("每層增加的傷害")] private int damageBonusPerStack = 1;
    [SerializeField, Range(0.1f, 1f), Tooltip("攻擊間隔最多縮短到原本的幾倍")] private float minIntervalScale = 0.4f;

    public int Stacks { get; private set; }
    public float IntervalScale => Mathf.Max(minIntervalScale, Mathf.Pow(intervalScalePerStack, Stacks));
    public int DamageBonus => damageBonusPerStack * Stacks;

    // 強化層數改變時觸發 (新的層數)，供特效、UI 訂閱
    public event System.Action<int> OnPowerUp;

    public void AddStack()
    {
        Stacks++;
        OnPowerUp?.Invoke(Stacks);
    }

    // 套用強化後的間隔 (沒有元件 = 原值)；再乘上 Endless Nightmare 的回合加強 (非無盡模式 = 1)
    public static float Scale(BossPower power, float seconds)
    {
        float scaled = power != null ? seconds * power.IntervalScale : seconds;
        return scaled * EndlessNightmare.BossIntervalScale;
    }

    public static int Damage(BossPower power, int baseDamage)
    {
        return power != null ? baseDamage + power.DamageBonus : baseDamage;
    }
}
