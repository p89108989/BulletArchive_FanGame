using System.Collections;
using UnityEngine;

// Perorozilla 的吸收：由波次事件 (BossWaveCycle) 在每波小雞的最後觸發，Boss 張嘴把場上所有還活著的小雞吸進去。
// 吸到小雞 → Boss 回復小雞剩下的血量，並永久強化一層 (BossPower：攻擊更頻繁、傷害更高)；
// 玩家正好是雞 → 也會被吸到：扣 playerAbsorbDamage 血並直接變回人形 (也算吸到東西，不會暈眩)；
// 什麼都沒吸到 → 暈眩 stunDuration 秒，期間受到的傷害 ×stunDamageMultiplier，也不會進行其他攻擊。
// 玩家要在吸收前把小雞的屬性盾破掉、打倒小雞，才換得到輸出時間
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(BossAttackGate))]
public class BossAbsorbAttack : MonoBehaviour, IBossWaveStep
{
    [Header("References")]
    [SerializeField, Tooltip("Boss 模型上的 Animator (參數：Absorb 觸發、Groggy 布林)，可留空")] private Animator animator;
    [SerializeField, Tooltip("小雞被拉過去的位置 (嘴巴)；留空時用 Boss 上方")] private Transform mouth;
    [SerializeField, Tooltip("玩家，留空時自動抓 Tag 為 Player 的角色")] private Transform target;
    [SerializeField, Tooltip("吸收蓄力時顯示的特效 (吸氣的氣流)，可留空")] private GameObject suctionEffect;
    [SerializeField, Tooltip("暈眩時顯示的特效 (頭上轉圈的星星)，可留空")] private GameObject stunEffect;

    [Header("Timing")]
    [SerializeField, Min(0f), Tooltip("觸發吸收動畫後幾秒真正吸進去 (之前是最後的機會)")] private float windup = 3f;
    [SerializeField, Min(0.05f), Tooltip("小雞被拉進嘴裡的時間 (秒)")] private float pullDuration = 0.8f;
    [SerializeField, Min(0f), Tooltip("吸到東西後收招的時間 (秒)，之後才讓出攻擊權")] private float recoverDuration = 3f;

    [Header("Result")]
    [SerializeField, Min(0), Tooltip("玩家變成雞時被吸到扣的血")] private int playerAbsorbDamage = 15;
    [SerializeField, Min(0f), Tooltip("什麼都沒吸到時暈眩幾秒")] private float stunDuration = 8f;
    [SerializeField, Min(1f), Tooltip("暈眩期間受到的傷害倍率")] private float stunDamageMultiplier = 1.5f;

    [Header("Sound")]
    [SerializeField, Tooltip("開始吸氣的聲音")] private SoundEffect absorbSound = new SoundEffect();
    [SerializeField, Tooltip("吸到小雞、變強的聲音")] private SoundEffect powerUpSound = new SoundEffect();
    [SerializeField, Tooltip("暈眩的聲音")] private SoundEffect stunSound = new SoundEffect();

    private static readonly int AbsorbHash = Animator.StringToHash("Absorb");
    private static readonly int GroggyHash = Animator.StringToHash("Groggy");

    private EnemyHealth health;
    private BossAttackGate gate;
    private BossPower power;
    private PlayerChickenForm playerChicken;
    private PlayerHealth playerHealth;
    private Coroutine stunRoutine;

    public bool IsStunned { get; private set; }

    // 吸收的結果 (吸到幾隻小雞、有沒有吸到玩家)，供演出、UI 訂閱
    public event System.Action<int, bool> OnAbsorbed;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        gate = GetComponent<BossAttackGate>();
        power = GetComponent<BossPower>();
        SetActive(suctionEffect, false);
        SetActive(stunEffect, false);
    }

    private void OnEnable()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        playerChicken = target != null ? target.GetComponent<PlayerChickenForm>() : null;
        playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        stunRoutine = null;
        if (IsStunned) EndStun();
        SetActive(suctionEffect, false);
        if (gate != null) gate.Release(this);
    }

    // 波次事件呼叫：吸氣 → 吸收 → (暈眩到結束，或收招)；攻擊權由事件管理 (暈眩時另外強制接管)
    public IEnumerator Perform()
    {
        if (animator != null) animator.SetTrigger(AbsorbHash);
        absorbSound.Play();
        SetActive(suctionEffect, true);
        for (float elapsed = 0f; elapsed < windup && !health.IsDead; elapsed += Time.deltaTime) yield return null;
        SetActive(suctionEffect, false);

        if (!health.IsDead) ResolveAbsorb();
        if (IsStunned)
        {
            while (IsStunned) yield return null;
        }
        else
        {
            for (float elapsed = 0f; elapsed < recoverDuration; elapsed += Time.deltaTime) yield return null;
        }
    }

    // 吸收的瞬間：吸走場上所有活著的小雞與變成雞的玩家，依結果回血強化或暈眩
    public void ResolveAbsorb()
    {
        Vector3 into = mouth != null ? mouth.position : transform.position + Vector3.up * 20f;
        int eaten = 0;
        int heal = 0;
        for (int i = 0; i < PeroroMinion.All.Count; i++)
        {
            PeroroMinion minion = PeroroMinion.All[i];
            if (minion == null || minion.IsGone) continue;

            heal += minion.Absorb(into, pullDuration);
            eaten++;
        }

        bool playerEaten = playerChicken != null && playerChicken.IsChicken;
        if (playerEaten)
        {
            if (playerHealth != null) playerHealth.TakeDamage(playerAbsorbDamage);
            playerChicken.Revert();
        }

        if (eaten > 0)
        {
            health.Heal(heal);
            if (power != null) power.AddStack();
            powerUpSound.Play();
        }
        else if (!playerEaten)
        {
            BeginStun();
        }

        OnAbsorbed?.Invoke(eaten, playerEaten);
    }

    private void BeginStun()
    {
        IsStunned = true;
        health.DamageMultiplier = stunDamageMultiplier;
        gate.ForceAcquire(this);
        if (animator != null) animator.SetBool(GroggyHash, true);
        SetActive(stunEffect, true);
        stunSound.Play();
        if (stunRoutine != null) StopCoroutine(stunRoutine);
        stunRoutine = StartCoroutine(StunTimer());
    }

    private IEnumerator StunTimer()
    {
        for (float elapsed = 0f; elapsed < stunDuration && !health.IsDead; elapsed += Time.deltaTime) yield return null;
        stunRoutine = null;
        EndStun();
    }

    private void EndStun()
    {
        IsStunned = false;
        health.DamageMultiplier = 1f;
        if (animator != null) animator.SetBool(GroggyHash, false);
        SetActive(stunEffect, false);
        gate.Release(this);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active) target.SetActive(active);
    }
}
