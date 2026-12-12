using System;
using System.Collections;
using UnityEngine;

// Binah 從場中冒出的尾巴 (由 BinahTailSpawner 生成)：捲著冒出地面後伸直 (Appear) → 末端左右輕晃 (Idle)；
// 出現 attackDelay 秒後第一次往玩家方向拍地 (Attack，由上往下拍)：拍下前 warningDuration 秒顯示扇形警示 (方向此時鎖定)，
// 拍下的瞬間掀起扇形波沙 (BinahSandWave，掃到扣 damage 血)，之後每 cooldown 秒再拍一次。
// 受到的傷害同步扣在 Binah 身上 (溢傷，像小雞；但打死沒有額外獎勵)。
// 被打死 → 捲起來縮回地底 (Death)，deathDuration 秒後揚起煙塵、通知生成者 (等煙塵散掉後在原地堆沙堆) 並移除。
// 尾巴模型在本地 +X 方向拍下 (彎曲平面 = 本地 XY)，所以拍之前把本地 +X 轉向玩家
[RequireComponent(typeof(EnemyHealth))]
public class BinahTail : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("尾巴的 Animator (預設狀態 Appear → Idle；需有 Attack / Death 觸發參數)，可留空")] private Animator animator;
    [SerializeField, Tooltip("拍地前的扇形警示，可留空")] private ConeWarning coneWarning;
    [SerializeField, Tooltip("拍地掀起的扇形波沙")] private BinahSandWave sandWave;
    [SerializeField, Tooltip("縮回地底時揚起的煙塵 (子物件；尾巴移除後留在原地播完並自行清掉)，可留空")] private ParticleSystem deathDust;

    [Header("Timing")]
    [SerializeField, Min(0f), Tooltip("冒出地面並伸直的時間 (秒) = Appear 動畫長度")] private float appearDuration = 1.3f;
    [SerializeField, Min(0f), Tooltip("出現後幾秒第一次拍下來 (秒)")] private float attackDelay = 2f;
    [SerializeField, Min(0.1f), Tooltip("之後每隔幾秒拍一次 (秒，從上一次拍下起算)")] private float cooldown = 5f;
    [SerializeField, Min(0f), Tooltip("拍下前顯示扇形警示多久 (秒)")] private float warningDuration = 1f;
    [SerializeField, Min(0f), Tooltip("Attack 動畫從觸發到拍到地面的時間 (秒)")] private float slamTime = 0.55f;
    [SerializeField, Min(0f), Tooltip("被打死後捲起縮回地底的時間 (秒) = Death 動畫長度")] private float deathDuration = 1.6f;

    [Header("Sand Wave")]
    [SerializeField, Range(1f, 180f), Tooltip("扇形全角 (度)")] private float waveAngle = 60f;
    [SerializeField, Min(1f), Tooltip("扇形半徑 (m)")] private float waveRange = 45f;
    [SerializeField, Min(0.05f), Tooltip("波沙推到最遠的時間 (秒)")] private float waveDuration = 0.6f;
    [SerializeField, Min(0), Tooltip("被波沙掃到扣的血")] private int damage = 2;

    [Header("Boss Damage")]
    [SerializeField, Min(0f), Tooltip("溢傷：尾巴實際被扣掉的血，乘上這個比例同步扣在 Binah 身上 (像小雞；但打死尾巴沒有額外獎勵)")] private float bossDamageRatio = 1f;

    [Header("Sound")]
    [SerializeField, Tooltip("拍地的聲音")] private SoundEffect slamSound = new SoundEffect();

    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int DeathHash = Animator.StringToHash("Death");

    private EnemyHealth health;
    private Collider[] colliders;
    private PlayerHealth player;
    private Action<BinahTail> buried;
    private EnemyHealth boss;
    private int lastHealth;
    private float bossDamageCarry;

    public bool IsAppearing { get; private set; }
    public bool IsWarning { get; private set; }
    public int AttackCount { get; private set; }

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        colliders = GetComponentsInChildren<Collider>(true);
    }

    // 生成者在啟用前呼叫：攻擊目標、縮回地底後的通知 (堆沙堆)、溢傷的對象 (Binah，可為 null)
    public void Initialize(PlayerHealth target, Action<BinahTail> onBuried, EnemyHealth damageOwner = null)
    {
        if (boss != null) boss.OnDied -= HandleBossDied;
        player = target;
        buried = onBuried;
        boss = damageOwner;
        if (boss != null && isActiveAndEnabled)
        {
            boss.OnDied += HandleBossDied;
            if (boss.IsDead) HandleBossDied();
        }
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
        health.OnDamageTaken += HandleDamageTaken;
        if (boss != null)
        {
            boss.OnDied += HandleBossDied;
            if (boss.IsDead)
            {
                HandleBossDied();
                return;
            }
        }
        lastHealth = health.CurrentHealth;
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) player = found.GetComponentInParent<PlayerHealth>();
        }

        if (!health.IsDead) StartCoroutine(Life());
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
        health.OnDamageTaken -= HandleDamageTaken;
        if (boss != null) boss.OnDied -= HandleBossDied;
        StopAllCoroutines();
        IsWarning = false;
        if (coneWarning != null) coneWarning.Hide();
    }

    // Binah 死亡時尾巴強制消滅並取消堆沙堆回呼，確保不會殘留在場上
    public void KillIfOwnedBy(EnemyHealth owner)
    {
        if (owner == null || boss != owner) return;
        HandleBossDied();
    }

    private void HandleBossDied()
    {
        buried = null;
        if (TryGetComponent(out ColorShield shield)) shield.Remove();
        if (health != null && !health.IsDead) health.Demolish();
    }

    private IEnumerator Life()
    {
        IsAppearing = true;
        if (appearDuration > 0f) yield return new WaitForSeconds(appearDuration);
        IsAppearing = false;

        float impactTime = Time.time + attackDelay;
        while (true)
        {
            float warnAt = impactTime - warningDuration;
            while (Time.time < warnAt) yield return null;
            yield return Attack(impactTime);
            impactTime = Time.time + BossPower.Scale(null, cooldown);
        }
    }

    // 警示期間方向鎖定；Attack 動畫在拍到地面前 slamTime 秒觸發，拍下的瞬間掀起波沙
    private IEnumerator Attack(float impactTime)
    {
        Vector3 direction = AimDirection();
        // 本地 +X 朝玩家 (尾巴往本地 +X 拍下)
        transform.rotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);
        IsWarning = true;
        float start = Time.time;
        float span = Mathf.Max(0.01f, impactTime - start);
        if (coneWarning != null) coneWarning.Show(transform.position, direction, waveRange);

        bool swung = false;
        while (Time.time < impactTime)
        {
            if (!swung && Time.time >= impactTime - slamTime) swung = TriggerSwing();
            if (coneWarning != null) coneWarning.SetProgress((Time.time - start) / span);
            yield return null;
        }

        if (!swung) TriggerSwing();
        IsWarning = false;
        if (coneWarning != null) coneWarning.Hide();
        slamSound.Play();
        if (sandWave != null) sandWave.Begin(transform.position, direction, waveAngle, waveRange, waveDuration, damage, player);
        AttackCount++;
    }

    private bool TriggerSwing()
    {
        if (animator != null) animator.SetTrigger(AttackHash);
        return true;
    }

    private Vector3 AimDirection()
    {
        if (player != null)
        {
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > 0.01f) return offset.normalized;
        }

        // 沒有目標：沿用目前本地 +X 的方向
        Vector3 right = transform.right;
        right.y = 0f;
        return right.sqrMagnitude > 0.01f ? right.normalized : Vector3.forward;
    }

    // 只轉實際扣掉的血 (打死那一下溢出的不算)；被護盾擋掉的傷害不會觸發。比例不是整數時零頭累積到下次
    private void HandleDamageTaken(int applied)
    {
        int lost = lastHealth - health.CurrentHealth;
        lastHealth = health.CurrentHealth;
        if (boss == null || lost <= 0) return;

        float scaled = lost * bossDamageRatio + bossDamageCarry;
        int carried = Mathf.FloorToInt(scaled);
        bossDamageCarry = scaled - carried;
        if (carried > 0) boss.TakeDamage(carried);
    }

    private void HandleDied()
    {
        StopAllCoroutines();
        IsWarning = false;
        if (coneWarning != null) coneWarning.Hide();
        if (TryGetComponent(out ColorShield shield)) shield.Remove();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null) colliders[i].enabled = false;
        }

        if (animator != null) animator.SetTrigger(DeathHash);
        StartCoroutine(Bury());
    }

    // 煙塵脫離尾巴留在原地 (尾巴馬上被移除)，播完由粒子的 stopAction 自行刪除
    private void PlayDeathDust()
    {
        if (deathDust == null) return;

        deathDust.transform.SetParent(null, true);
        deathDust.gameObject.SetActive(true);
        deathDust.Play(true);
    }

    private IEnumerator Bury()
    {
        if (deathDuration > 0f) yield return new WaitForSeconds(deathDuration);
        PlayDeathDust();
        buried?.Invoke(this);
        Destroy(gameObject);
    }
}
