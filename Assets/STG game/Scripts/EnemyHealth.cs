using System;
using UnityEngine;

// 敵方單位 (直升機等) 的血量；之後玩家的攻擊命中時透過 IDamageable 扣血
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField, Min(1), Tooltip("最大血量")] private int maxHealth = 100;
    [SerializeField, Tooltip("被打倒時算不算玩家的擊殺 (結算擊殺數、掉落)；例如盾兵的能量盾不算")] private bool countsAsKill = true;
    [SerializeField, Tooltip("能不能被玩家的技能指定為目標 (無人機轟炸、飛彈、印記…)；關掉 = 技能不會選它，一般射擊照樣打得到 (例如 Apache)")] private bool skillTargetable = true;

    [Header("Sound")]
    [SerializeField, Tooltip("受到傷害的聲音 (連射時用最短間隔避免太吵)")] private SoundEffect hurtSound = new SoundEffect();
    [SerializeField, Tooltip("被擊毀的聲音")] private SoundEffect deathSound = new SoundEffect();

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead { get; private set; }
    // 是不是「敵方單位」本身 (盾兵的能量盾這類附屬物是 false)
    public bool CountsAsKill => countsAsKill;
    public bool IsSkillTargetable => skillTargetable;
    // 受到傷害的倍率 (例如 Boss 暈眩時 ×1.5)；小數部分累積到下一次，每發 1 點也能正確得到 1.5 倍
    public float DamageMultiplier { get; set; } = 1f;

    private float damageCarry;
    // 屬性盾這類傷害過濾 (同物件上，可為 null)
    private IDamageGate damageGate;
    // 依攻擊顏色調整傷害 (同物件上，可為 null)
    private IDamageScale damageScale;

    // 血量變化時觸發 (currentHealth, maxHealth)，供血條 UI 等外部系統訂閱
    public event Action<int, int> OnHealthChanged;
    // 實際受到傷害時觸發一次，供受擊特效等外部系統訂閱
    public event Action OnDamaged;
    // 實際受到傷害時觸發一次並帶上扣掉的血量 (Wakamo 的 Q 印記記錄傷害用)
    public event Action<int> OnDamageTaken;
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
        damageGate = GetComponent<IDamageGate>();
        damageScale = GetComponent<IDamageScale>();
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

    // 沒有指明顏色的傷害 (技能、飛彈、光束…) 一律算綠色攻擊
    public void TakeDamage(int amount)
    {
        TakeDamage(amount, AttackColor.Green);
    }

    // 帶顏色的傷害：有屬性盾時先交給盾判斷 (對的顏色才削盾，盾在時本體不受傷)
    public void TakeDamage(int amount, AttackColor color)
    {
        if (IsDead || amount <= 0) return;
        if (damageGate != null && damageGate.Absorbs(amount, color)) return;

        float colorScale = damageScale != null ? damageScale.DamageScale(color) : 1f;
        float scaled = amount * DamageMultiplier * colorScale + damageCarry;
        int applied = Mathf.FloorToInt(scaled);
        damageCarry = scaled - applied;
        if (applied <= 0) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - applied);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke();
        OnDamageTaken?.Invoke(applied);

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

    // 回血 (例如 Boss 吸收小雞)，不超過最大血量；死亡後無效
    public void Heal(int amount)
    {
        if (IsDead || amount <= 0 || CurrentHealth >= maxHealth) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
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
