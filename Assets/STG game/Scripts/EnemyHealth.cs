using System;
using UnityEngine;

// 敵方單位 (直升機等) 的血量；之後玩家的攻擊命中時透過 IDamageable 扣血
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField, Min(1), Tooltip("最大血量")] private int maxHealth = 100;
    [SerializeField, Tooltip("被打倒時算不算玩家的擊殺 (結算擊殺數、掉落)；例如盾兵的能量盾不算")] private bool countsAsKill = true;

    [Header("Sound")]
    [SerializeField, Tooltip("受到傷害的聲音 (連射時用最短間隔避免太吵)")] private SoundEffect hurtSound = new SoundEffect();
    [SerializeField, Tooltip("被擊毀的聲音")] private SoundEffect deathSound = new SoundEffect();

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead { get; private set; }
    // 是不是「敵方單位」本身 (盾兵的能量盾這類附屬物是 false)
    public bool CountsAsKill => countsAsKill;
    // 受到傷害的倍率 (例如 Boss 暈眩時 ×1.5)；小數部分累積到下一次，每發 1 點也能正確得到 1.5 倍
    public float DamageMultiplier { get; set; } = 1f;

    private float damageCarry;

    // 血量變化時觸發 (currentHealth, maxHealth)，供血條 UI 等外部系統訂閱
    public event Action<int, int> OnHealthChanged;
    // 實際受到傷害時觸發一次，供受擊特效等外部系統訂閱
    public event Action OnDamaged;
    // 血量歸零時觸發一次
    public event Action OnDied;
    // 這個敵人被玩家打倒時觸發 (掉落補血包等)；用 Demolish 直接清掉的不算
    public event Action OnKilled;
    // 任何敵人被打倒時觸發 (結算的擊殺數)；用 Demolish 直接清掉的不算
    public static event Action<EnemyHealth> OnAnyKilled;

    // 專案關掉了 Domain Reload (加快進 Play)，靜態事件不會自動清空；每次進 Play 時清掉上一次留下的訂閱
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetStatics()
    {
        OnAnyKilled = null;
    }

    private void Awake()
    {
        ResetHealth();
    }

    // 回復滿血並解除死亡狀態 (例如重新出場時)
    public void ResetHealth()
    {
        CurrentHealth = maxHealth;
        IsDead = false;
        damageCarry = 0f;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0) return;

        float scaled = amount * DamageMultiplier + damageCarry;
        int applied = Mathf.FloorToInt(scaled);
        damageCarry = scaled - applied;
        if (applied <= 0) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - applied);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke();

        if (CurrentHealth > 0)
        {
            hurtSound.Play();
            return;
        }

        Die();
        if (!countsAsKill) return;

        OnKilled?.Invoke();
        OnAnyKilled?.Invoke(this);
    }

    // 系統直接清掉 (例如進入 Boss 戰時摧毀砲台)：照樣走死亡流程 (爆炸、重生)，但不算玩家的擊殺
    public void Demolish()
    {
        if (IsDead) return;

        CurrentHealth = 0;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        Die();
    }

    private void Die()
    {
        IsDead = true;
        deathSound.Play();
        OnDied?.Invoke();
    }
}
