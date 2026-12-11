using System.Collections;
using UnityEngine;

// HoverCraft 第二階段 (氣墊船) 的大腦：停在場地上方不動，依冷卻輪流出招。
// 普通攻擊 (迫擊砲) 和 ex01 (電磁球) 共用砲塔，兩個同時好了先放 ex01；ex02 (同心圓飛彈) 由 Wakamo 的飛彈艙發射。
// 招式會串連：ex01 時 Wakamo 同時開槍、ex02 時迫擊砲同時朝玩家打 (各自用不同的砲台 / 人，動作不衝突)。
// 冷卻從招式做完開始算。ex03 (開出場地 + 誘導裝置) 不看冷卻，看血量門檻 (一場約 2~3 次)，到了就最優先
[RequireComponent(typeof(EnemyHealth))]
public class HoverShipBrain : MonoBehaviour
{
    public enum Move
    {
        None,
        Normal,
        Ex01,
        Ex02,
        Ex03,
    }

    [Header("Attacks")]
    [SerializeField, Tooltip("普通攻擊：迫擊砲")] private HoverShipMortar mortar;
    [SerializeField, Tooltip("普通攻擊時 Wakamo 同時用六連射朝玩家開槍，可留空")] private HoverShipWakamoGunner gunner;
    [SerializeField, Tooltip("ex01：電磁球")] private HoverShipEmpOrbs empOrbs;
    [SerializeField, Tooltip("ex02：同心圓飛彈")] private HoverShipRingMissiles ringMissiles;
    [SerializeField, Tooltip("ex03：開出場地 + 導彈誘導裝置")] private HoverShipGuidedAttack guidedAttack;
    [SerializeField, Tooltip("ex02 時 Wakamo 兩側飛彈艙升起、射出飛彈的演出，可留空")] private HoverShipMissileBay missileBay;

    [Header("Cooldowns")]
    [SerializeField, Min(0f), Tooltip("普通攻擊冷卻 (秒)")] private float normalCooldown = 3f;
    [SerializeField, Min(0f), Tooltip("ex01 冷卻 (秒)")] private float ex01Cooldown = 15f;
    [SerializeField, Min(0f), Tooltip("ex02 冷卻 (秒)")] private float ex02Cooldown = 20f;
    [SerializeField, Min(0f), Tooltip("開打後多久第一次放 ex01 (秒)")] private float firstEx01 = 8f;
    [SerializeField, Min(0f), Tooltip("開打後多久第一次放 ex02 (秒)")] private float firstEx02 = 14f;
    [SerializeField, Tooltip("血量比例降到這些值 (含) 以下時放 ex03；一次越過好幾個只放一次")] private float[] ex03HealthThresholds = { 0.75f, 0.5f, 0.25f };

    [Header("Animation")]
    [SerializeField, Tooltip("氣墊船的 Animator，可留空")] private Animator animator;
    [SerializeField, Min(0f), Tooltip("切換動作的混合時間 (秒)")] private float crossFade = 0.15f;
    [SerializeField, Tooltip("待機")] private string idleState = "Normal_Idle";
    [SerializeField, Tooltip("普通攻擊：舉砲")] private string normalStartState = "Normal_Attack_Start";
    [SerializeField, Tooltip("普通攻擊：射擊中")] private string normalFiringState = "Normal_Attack_Ing";
    [SerializeField, Tooltip("普通攻擊：收砲")] private string normalEndState = "Normal_Attack_End";
    [SerializeField, Min(0f), Tooltip("舉砲動作多久 (秒)，之後開始射")] private float normalStartTime = 1.33f;
    [SerializeField, Min(0f), Tooltip("收砲動作多久 (秒)")] private float normalEndTime = 1f;
    [SerializeField, Tooltip("ex01 動作")] private string ex01State = "Exs_01";
    [SerializeField, Min(0f), Tooltip("ex01 動作開始後多久開始集氣 (秒)")] private float ex01FireDelay = 1.5f;
    [SerializeField, Min(0f), Tooltip("ex01 動作長度 (秒)，射完後等動作播完")] private float ex01Duration = 9.33f;
    [SerializeField, Tooltip("ex02 動作")] private string ex02State = "Exs_02";
    [SerializeField, Min(0f), Tooltip("ex02 動作開始後多久發射 (秒)")] private float ex02FireDelay = 2f;
    [SerializeField, Min(0f), Tooltip("ex02 動作長度 (秒)")] private float ex02Duration = 7.57f;

    [Header("Combos")]
    [SerializeField, Tooltip("ex01 電磁球時 Wakamo 也用六連射開槍")] private bool gunnerDuringEx01 = true;
    [SerializeField, Min(0), Tooltip("ex02 同心圓時迫擊砲同時射幾輪 (0 = 不射)")] private int ex02MortarVolleys = 2;
    [SerializeField, Min(0f), Tooltip("ex02 時每輪迫擊砲之間隔多久 (秒)")] private float ex02MortarInterval = 2.5f;

    [Header("Status")]
    [SerializeField, Tooltip("玩家身上的狀態箭頭 (ex02 減速時往下掉)，可留空")] private StatusArrows statusArrowsPrefab;
    [SerializeField, Min(0.01f), Tooltip("玩家身上狀態箭頭的大小 (場上玩家約 10 m 高)")] private float statusArrowsScale = 6f;

    private EnemyHealth health;
    private PlayerHealth player;
    private PlayerStatModifiers stats;
    private StatusArrows playerArrows;
    private Coroutine loop;
    private float normalReadyAt;
    private float ex01ReadyAt;
    private float ex02ReadyAt;
    private int ex03Used;

    public bool IsFighting => loop != null;

    // 冷卻都好的時候的優先順序：ex03 > ex01 > ex02 > 普通攻擊
    public static Move Choose(bool ex03Ready, bool ex01Ready, bool ex02Ready, bool normalReady)
    {
        if (ex03Ready) return Move.Ex03;
        if (ex01Ready) return Move.Ex01;
        if (ex02Ready) return Move.Ex02;
        if (normalReady) return Move.Normal;
        return Move.None;
    }

    // 血量比例已經降到幾個門檻 (含) 以下
    public static int ThresholdsPassed(float healthFraction, float[] thresholds)
    {
        int passed = 0;
        foreach (float threshold in thresholds)
        {
            if (healthFraction <= threshold) passed++;
        }
        return passed;
    }

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
        if (stats != null) stats.OnChanged += RefreshArrows;
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
        if (stats != null) stats.OnChanged -= RefreshArrows;
        if (playerArrows != null) Destroy(playerArrows.gameObject);
        playerArrows = null;
    }

    // 轉場結束、氣墊船停好後呼叫：開始出招
    public void StartFighting(PlayerHealth target, PlayerStatModifiers targetStats)
    {
        if (loop != null || health.IsDead) return;

        player = target;
        if (stats != null) stats.OnChanged -= RefreshArrows;
        stats = targetStats;
        if (stats != null) stats.OnChanged += RefreshArrows;
        SpawnArrows();

        normalReadyAt = Time.time + BossPower.Scale(null, normalCooldown);
        ex01ReadyAt = Time.time + firstEx01;
        ex02ReadyAt = Time.time + firstEx02;
        ex03Used = ThresholdsPassed(HealthFraction, ex03HealthThresholds);
        loop = StartCoroutine(Loop());
    }

    private IEnumerator Loop()
    {
        Play(idleState);
        while (true)
        {
            if (EnemyCeasefire.Active)
            {
                yield return null;
                continue;
            }

            float now = Time.time;
            bool ex03Ready = guidedAttack != null && ThresholdsPassed(HealthFraction, ex03HealthThresholds) > ex03Used;
            switch (Choose(ex03Ready, now >= ex01ReadyAt, now >= ex02ReadyAt, now >= normalReadyAt))
            {
                case Move.Ex03:
                    yield return Ex03();
                    // 打掉裝置回場扣的血可能又越過下一個門檻：當作這次已經放過，不連放
                    ex03Used = ThresholdsPassed(HealthFraction, ex03HealthThresholds);
                    normalReadyAt = Mathf.Max(normalReadyAt, Time.time + BossPower.Scale(null, normalCooldown));
                    break;
                case Move.Ex01:
                    yield return Ex01();
                    ex01ReadyAt = Time.time + BossPower.Scale(null, ex01Cooldown);
                    // 共用砲塔：剛放完 ex01 普通攻擊也要重新冷卻
                    normalReadyAt = Mathf.Max(normalReadyAt, Time.time + BossPower.Scale(null, normalCooldown));
                    break;
                case Move.Ex02:
                    yield return Ex02();
                    ex02ReadyAt = Time.time + BossPower.Scale(null, ex02Cooldown);
                    break;
                case Move.Normal:
                    yield return Normal();
                    normalReadyAt = Time.time + BossPower.Scale(null, normalCooldown);
                    break;
                default:
                    yield return null;
                    break;
            }
        }
    }

    private IEnumerator Normal()
    {
        Play(normalStartState);
        if (normalStartTime > 0f) yield return new WaitForSeconds(normalStartTime);
        Play(normalFiringState);
        if (gunner != null) gunner.Begin(player);
        if (mortar != null) yield return mortar.Fire(player);
        // 她開完槍才收砲，下一招的動作不會蓋掉開槍動作
        while (gunner != null && gunner.IsRunning) yield return null;
        Play(normalEndState);
        if (normalEndTime > 0f) yield return new WaitForSeconds(normalEndTime);
        Play(idleState);
    }

    // 動作 (Exs_03 改成往前開的版本) 與船的位移都由 ex03 元件自己控制
    private IEnumerator Ex03()
    {
        yield return guidedAttack.Fire(player, stats);
    }

    private IEnumerator Ex01()
    {
        // 砲塔放電磁球時 Wakamo 在甲板上開槍：電場逼玩家走位，同時還要躲子彈
        IEnumerator orbs = empOrbs != null ? empOrbs.Fire(player) : null;
        Coroutine combo = gunnerDuringEx01 && gunner != null ? StartCoroutine(BeginGunnerAfter(ex01FireDelay)) : null;
        yield return PlayAndFire(ex01State, ex01FireDelay, ex01Duration, orbs);
        if (combo != null) yield return combo;
        while (gunner != null && gunner.IsRunning) yield return null;
    }

    private IEnumerator BeginGunnerAfter(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        gunner.Begin(player);
    }

    private IEnumerator Ex02()
    {
        // 艙門打開的時間跟著動作，和同心圓攻擊同時開始
        if (missileBay != null) StartCoroutine(missileBay.Play());
        // 同心圓是 Wakamo 的飛彈艙，砲塔空著：同時用迫擊砲追著玩家打，玩家躲圓圈時也不能停
        Coroutine combo = mortar != null && ex02MortarVolleys > 0 ? StartCoroutine(MortarVolleys(ex02FireDelay)) : null;
        yield return PlayAndFire(ex02State, ex02FireDelay, ex02Duration, ringMissiles != null ? ringMissiles.Fire(player, stats) : null);
        if (combo != null) yield return combo;
    }

    private IEnumerator MortarVolleys(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        for (int i = 0; i < ex02MortarVolleys; i++)
        {
            if (i > 0 && ex02MortarInterval > 0f) yield return new WaitForSeconds(ex02MortarInterval);
            yield return mortar.Fire(player);
        }
    }

    // 播招式動作，到發射點時開始攻擊；攻擊比動作短就等動作播完再回待機
    private IEnumerator PlayAndFire(string state, float fireDelay, float duration, IEnumerator attack)
    {
        float start = Time.time;
        Play(state);
        if (fireDelay > 0f) yield return new WaitForSeconds(fireDelay);
        if (attack != null) yield return attack;

        float remaining = duration - (Time.time - start);
        if (remaining > 0f) yield return new WaitForSeconds(remaining);
        Play(idleState);
    }

    private float HealthFraction => health.MaxHealth > 0 ? (float)health.CurrentHealth / health.MaxHealth : 0f;

    private void HandleDied()
    {
        if (loop != null) StopCoroutine(loop);
        loop = null;
        // 串連的子協程 (延後開槍、迫擊砲輪) 也要一起停
        StopAllCoroutines();
        if (gunner != null) gunner.Cancel();
        if (playerArrows != null) playerArrows.SetState(false, false);
    }

    private void SpawnArrows()
    {
        if (statusArrowsPrefab == null || player == null || playerArrows != null) return;

        Transform owner = player.transform;
        playerArrows = Instantiate(statusArrowsPrefab, owner);
        playerArrows.name = statusArrowsPrefab.name;
        playerArrows.transform.localPosition = Vector3.zero;
        playerArrows.transform.localRotation = Quaternion.identity;
        // 換算掉角色本身的縮放，箭頭才是想要的世界大小
        float ownerScale = Mathf.Max(0.0001f, owner.lossyScale.y);
        playerArrows.transform.localScale = statusArrowsPrefab.transform.localScale * (statusArrowsScale / ownerScale);
        RefreshArrows();
    }

    private void RefreshArrows()
    {
        if (playerArrows == null) return;

        playerArrows.SetState(stats != null && stats.HasAny(true), stats != null && stats.HasAny(false));
    }

    private void Play(string state)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        int hash = Animator.StringToHash(state);
        if (animator.HasState(0, hash)) animator.CrossFadeInFixedTime(hash, crossFade, 0);
    }
}
