using System.Collections;
using UnityEngine;

// Boss Wakamo (HoverCraft 第一階段) 的大腦：開場結束 (StartFighting) 後才出手，
// 優先順序 溢傷機制 > 六連射 > 普通攻擊。機制一觸發就打斷手上的攻擊、播 Callsign 爆氣 (期間不出手)，
// 符文出來後照樣攻擊 (玩家要引導她打紅色符文)。
// 暈眩中停手 (播 Panic)，死亡時收掉機制 (EndPhase) 並停手。平常一直轉身面向玩家，六連射期間鎖住方向
[RequireComponent(typeof(EnemyHealth), typeof(BossLineShooter))]
public class HoverWakamoBrain : MonoBehaviour
{
    [Header("Turning")]
    [SerializeField, Min(0f), Tooltip("轉身面向玩家的速度 (度/秒)")] private float turnSpeed = 540f;

    [Header("Pacing")]
    [SerializeField, Min(0f), Tooltip("每次攻擊完到下一次攻擊至少隔多久 (秒)")] private float postAttackPause = 0.3f;

    [Header("Animation")]
    [SerializeField, Tooltip("Wakamo 的 Animator，可留空")] private Animator animator;
    [SerializeField, Tooltip("待機狀態名稱")] private string idleState = "Idle";
    [SerializeField, Tooltip("暈眩狀態名稱")] private string stunState = "Panic";
    [SerializeField, Tooltip("倒地狀態名稱")] private string deathState = "Death";
    [SerializeField, Min(0f), Tooltip("切換動作的混合時間 (秒)")] private float crossFade = 0.15f;

    private EnemyHealth health;
    private BossLineShooter shooter;
    private HoverWakamoNormalAttack normalAttack;
    private HoverWakamoSixShot sixShot;
    private HoverOverflowMechanic mechanic;
    private Transform target;
    private Coroutine loop;
    private bool fighting;
    private System.Action stunStarted;

    public bool IsAttacking { get; private set; }
    public bool IsFighting => fighting;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        shooter = GetComponent<BossLineShooter>();
        TryGetComponent(out normalAttack);
        TryGetComponent(out sixShot);
        TryGetComponent(out mechanic);
        stunStarted = HandleStunStarted;
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
        if (mechanic != null) mechanic.OnStunStarted += stunStarted;
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
        if (mechanic != null) mechanic.OnStunStarted -= stunStarted;
        StopLoop();
    }

    // 生成後馬上呼叫：玩家、buff 系統、玩家活動範圍 (符文要放在玩家到得了的地方)
    public void Initialize(PlayerHealth player, PlayerStatModifiers stats, Vector2 areaMin, Vector2 areaMax)
    {
        target = player != null ? player.transform : null;
        shooter.SetTarget(player);
        if (mechanic != null) mechanic.Initialize(health, player, stats, areaMin, areaMax);
    }

    // 開場演出結束：開始打
    public void StartFighting()
    {
        if (fighting || health.IsDead) return;

        fighting = true;
        if (sixShot != null) sixShot.Arm();
        loop = StartCoroutine(Loop());
    }

    private void Update()
    {
        // 一到就觸發，不用等手上的攻擊做完：打斷攻擊，迴圈重來時會先等爆氣演出結束
        if (fighting && !EnemyCeasefire.Active && mechanic != null && mechanic.ShouldTrigger)
        {
            StopLoop();
            mechanic.Begin();
            loop = StartCoroutine(Loop());
        }
        if (!fighting || target == null || (sixShot != null && sixShot.IsRunning) || (mechanic != null && mechanic.IsStunned)) return;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.01f) return;

        Quaternion facing = Quaternion.LookRotation(toTarget, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
    }

    private IEnumerator Loop()
    {
        while (fighting)
        {
            if (mechanic != null && mechanic.IsStunned)
            {
                Play(stunState);
                while (mechanic.IsStunned) yield return null;
                Play(idleState);
                continue;
            }

            // 爆氣演出由機制自己播動畫，這裡只負責不出手
            if (mechanic != null && mechanic.IsCasting)
            {
                while (mechanic.IsCasting) yield return null;
                continue;
            }

            if (EnemyCeasefire.Active)
            {
                yield return null;
                continue;
            }

            IEnumerator attack = NextAttack();
            if (attack == null)
            {
                yield return null;
                continue;
            }

            IsAttacking = true;
            yield return attack;
            IsAttacking = false;
            Play(idleState);
            if (postAttackPause > 0f) yield return new WaitForSeconds(BossPower.Scale(null, postAttackPause));
        }
    }

    private IEnumerator NextAttack()
    {
        if (sixShot != null && sixShot.IsReady) return sixShot.Attack(target);
        if (normalAttack != null && normalAttack.IsReady) return normalAttack.Attack(target);
        return null;
    }

    // 引爆失敗、暈眩開始：打斷正在做的攻擊，重新開始迴圈 (迴圈會先處理暈眩)
    private void HandleStunStarted()
    {
        if (!fighting) return;

        StopLoop();
        loop = StartCoroutine(Loop());
    }

    private void HandleDied()
    {
        fighting = false;
        StopLoop();
        if (mechanic != null) mechanic.EndPhase();
        Play(deathState);
    }

    private void StopLoop()
    {
        if (loop != null) StopCoroutine(loop);
        loop = null;
        IsAttacking = false;
        if (sixShot != null) sixShot.Cancel();
    }

    private void Play(string state)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        int hash = Animator.StringToHash(state);
        if (animator.HasState(0, hash)) animator.CrossFadeInFixedTime(hash, crossFade, 0);
    }
}
