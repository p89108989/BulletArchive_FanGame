using System.Collections;
using UnityEngine;

// 盾兵：舉著能量盾 (EnergyShield) 永遠面向玩家，往玩家靠近、保持 keepDistance 距離並繞著玩家走；
// 每隔 attackInterval 秒用散彈攻擊：停下、方向鎖定，面前顯示扇形警示 warningTime 秒 → 開火 (只有火光，沒有實體子彈)，
// 此時在扇形內 (coneAngle 度、coneRange 公尺) 的玩家扣 damage 血 (紅色攻擊，護盾擋不住，衝刺無敵可以躲)。
// 本體被打倒後播死亡動作並在一段時間後移除
[RequireComponent(typeof(EnemyHealth))]
public class ShieldTrooper : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("前方的能量盾")] private EnergyShield shield;
    [SerializeField, Tooltip("模型的 Animator (參數 IsMoving / Attack / IsDead)，可留空")] private Animator animator;
    [SerializeField, Min(0), Tooltip("上半身「舉盾」動畫層的編號：移動時權重漸漸變 1 (腳在走、盾穩穩舉在面前)，停下 / 攻擊 / 倒下時變回 0")] private int holdShieldLayer = 1;
    [SerializeField, Min(0.1f), Tooltip("舉盾層權重切換的速度 (每秒)")] private float holdShieldBlendSpeed = 4f;
    [SerializeField, Tooltip("地面扇形警示，可留空")] private ConeWarning coneWarning;
    [SerializeField, Tooltip("槍口位置 (火光生成的地方)，留空用身體前方")] private Transform muzzle;
    [SerializeField, Tooltip("開火的火光特效 Prefab，可留空")] private GameObject muzzleFlashPrefab;

    [Header("Movement")]
    [SerializeField, Min(0f), Tooltip("靠近 / 後退的速度 (m/s)；慢慢舉盾推進，壓縮玩家的活動空間")] private float moveSpeed = 4f;
    [SerializeField, Min(0f), Tooltip("和玩家保持的距離 (m)")] private float keepDistance = 22f;
    [SerializeField, Min(0f), Tooltip("距離誤差在這範圍內就不前進也不後退，只繞圈 (m)")] private float distanceTolerance = 2f;
    [SerializeField, Min(0f), Tooltip("繞著玩家走的速度 (m/s)")] private float orbitSpeed = 2.5f;
    [SerializeField, Min(1f), Tooltip("轉向速度 (度/秒)")] private float turnSpeed = 240f;
    [SerializeField, Tooltip("地板高度")] private float groundHeight = 0.31f;

    [Header("Attack")]
    [SerializeField, Min(0.1f), Tooltip("每隔幾秒攻擊一次")] private float attackInterval = 3f;
    [SerializeField, Min(0f), Tooltip("扇形警示時間 (秒)，警示開始時方向就鎖定")] private float warningTime = 0.3f;
    [SerializeField, Range(1f, 180f), Tooltip("散彈的扇形角度 (度)")] private float coneAngle = 30f;
    [SerializeField, Min(1f), Tooltip("散彈的射程 (m)")] private float coneRange = 30f;
    [SerializeField, Min(0), Tooltip("扇形內的玩家扣多少血")] private int damage = 2;
    [SerializeField, Tooltip("開火的聲音")] private SoundEffect fireSound = new SoundEffect();

    [Header("Appear")]
    [SerializeField, Min(0f), Tooltip("空降英雄式落地演出時間 (秒)，期間暫停移動與攻擊")] private float appearDuration = 1.65f;
    [SerializeField, Min(0f), Tooltip("落地瞬間揚塵衝擊波的時間點 (秒)")] private float landingDustTime = 0.24f;
    [SerializeField, Min(0f), Tooltip("起身舉盾時啟動六邊形能量盾組裝的時間點 (秒)")] private float shieldAssembleTime = 0.55f;
    [SerializeField, Min(0.05f), Tooltip("六邊形能量盾組裝展開秒數")] private float shieldAssembleDuration = 0.72f;
    [SerializeField, Tooltip("英雄落地瞬間生成的揚塵衝擊波特效，可留空")] private GameObject landingDustPrefab;

    [Header("Death")]
    [SerializeField, Min(0f), Tooltip("倒下後幾秒移除")] private float removeDelay = 2f;
    [SerializeField, Tooltip("倒下時的爆炸特效 Prefab，可留空")] private GameObject deathEffectPrefab;
    [SerializeField, Tooltip("爆炸特效的縮放")] private float deathEffectScale = 0.6f;
    [SerializeField, Tooltip("爆炸特效相對腳下的偏移")] private Vector3 deathEffectOffset = new Vector3(0f, 3.5f, 0f);

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    private static readonly int AppearHash = Animator.StringToHash("Appear");

    private EnemyHealth health;
    private Transform player;
    private PlayerHealth playerHealth;
    private float orbitSign = 1f;
    private Vector2 areaMin = new Vector2(-1000f, -1000f);
    private Vector2 areaMax = new Vector2(1000f, 1000f);

    public EnergyShield Shield => shield;
    // 繞圈方向 (+1 逆時針 / -1 順時針，由上往下看)
    public float OrbitSign => orbitSign;
    public bool IsWarning { get; private set; }
    public bool IsAppearing { get; private set; }

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    // 生成時設定：追的玩家、盾的顏色、繞圈方向 (+1 逆時針 / -1 順時針)、活動範圍 (場地)
    public void Initialize(Transform target, BulletPolarity polarity, float orbitDirection, Vector2 min, Vector2 max)
    {
        player = target;
        playerHealth = target != null ? target.GetComponentInParent<PlayerHealth>() : null;
        orbitSign = orbitDirection >= 0f ? 1f : -1f;
        areaMin = min;
        areaMax = max;
        if (shield != null) shield.Setup(polarity, target);
        FacePlayerImmediately();
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
        FacePlayerImmediately();
        StartCoroutine(AttackLoop());
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
        StopAllCoroutines();
        IsWarning = false;
        IsAppearing = false;
        if (coneWarning != null) coneWarning.Hide();
    }

    // 場上正式生成時呼叫：播放「空中急墜 → 落地緩衝 → 起身組裝六邊形能量盾」英雄式登場演出
    public void PlayAppear()
    {
        if (!isActiveAndEnabled || appearDuration <= 0f) return;
        StartCoroutine(AppearRoutine());
    }

    private IEnumerator AppearRoutine()
    {
        IsAppearing = true;
        SetMoving(false);
        if (animator != null && animator.isActiveAndEnabled)
        {
            if (holdShieldLayer > 0 && holdShieldLayer < animator.layerCount) animator.SetLayerWeight(holdShieldLayer, 0f);
            animator.SetTrigger(AppearHash);
        }
        if (shield != null) shield.SetHiddenForAppear();

        float elapsed = 0f;
        bool dustSpawned = false;
        bool assembled = false;
        while (elapsed < appearDuration && !health.IsDead)
        {
            elapsed += Time.deltaTime;
            if (!dustSpawned && elapsed >= landingDustTime)
            {
                dustSpawned = true;
                if (landingDustPrefab != null)
                {
                    GameObject fx = Instantiate(landingDustPrefab, transform.position, Quaternion.identity);
                    fx.SetActive(true);
                    Destroy(fx, 3f);
                }
            }
            if (!assembled && elapsed >= shieldAssembleTime)
            {
                assembled = true;
                if (shield != null && !shield.IsBroken) shield.PlayAssemble(shieldAssembleDuration);
            }
            yield return null;
        }

        if (!assembled && shield != null && !shield.IsBroken) shield.PlayAssemble(shieldAssembleDuration);
        IsAppearing = false;
    }

    private void Update()
    {
        if (health.IsDead || player == null || IsWarning || IsAppearing)
        {
            SetMoving(false);
            return;
        }

        Vector3 offset = Flatten(player.position - transform.position);
        float distance = offset.magnitude;
        if (distance < 0.01f) return;

        Vector3 toPlayer = offset / distance;
        float radial = distance > keepDistance + distanceTolerance ? 1f : distance < keepDistance - distanceTolerance ? -1f : 0f;
        Vector3 tangent = Vector3.Cross(Vector3.up, toPlayer) * orbitSign;
        Vector3 velocity = SlideAlongWalls(toPlayer * (radial * moveSpeed) + tangent * orbitSpeed, tangent);
        Vector3 position = transform.position + velocity * Time.deltaTime;
        position.x = Mathf.Clamp(position.x, areaMin.x, areaMax.x);
        position.z = Mathf.Clamp(position.z, areaMin.y, areaMax.y);
        position.y = groundHeight;
        transform.position = position;
        SetMoving(velocity.sqrMagnitude > 0.01f);

        Quaternion facing = Quaternion.LookRotation(toPlayer, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
    }

    // 貼著場地邊界 (空氣牆) 時，拿掉往牆外的分量；剩下的太小 (幾乎正面撞牆) 就改成沿牆走，
    // 方向取跟繞圈方向一致的那一邊，速度維持原本的大小 —— 這樣撞牆後會貼著牆繼續繞，不會卡住
    private Vector3 SlideAlongWalls(Vector3 velocity, Vector3 orbitTangent)
    {
        const float Edge = 0.05f;
        Vector3 position = transform.position;
        Vector3 wallTangent = Vector3.zero;
        if ((position.x <= areaMin.x + Edge && velocity.x < 0f) || (position.x >= areaMax.x - Edge && velocity.x > 0f))
        {
            velocity.x = 0f;
            wallTangent = Vector3.forward;
        }

        if ((position.z <= areaMin.y + Edge && velocity.z < 0f) || (position.z >= areaMax.y - Edge && velocity.z > 0f))
        {
            velocity.z = 0f;
            wallTangent = Vector3.right;
        }

        float speed = Mathf.Max(orbitSpeed, velocity.magnitude);
        if (wallTangent == Vector3.zero || velocity.magnitude >= speed * 0.5f) return velocity;

        // 牆的兩個方向中，挑跟繞圈切線同向的那邊；正好垂直時依繞圈方向決定
        float alignment = Vector3.Dot(wallTangent, orbitTangent);
        if (Mathf.Abs(alignment) < 0.01f) alignment = orbitSign;
        return wallTangent * (Mathf.Sign(alignment) * speed);
    }

    private IEnumerator AttackLoop()
    {
        WaitForSeconds interval = new WaitForSeconds(attackInterval);
        while (true)
        {
            yield return interval;
            if (health.IsDead || player == null || IsAppearing || EnemyCeasefire.Active) continue;

            yield return Attack();
        }
    }

    private IEnumerator Attack()
    {
        IsWarning = true;
        Vector3 origin = transform.position;
        Vector3 forward = Flatten(transform.forward).normalized;
        if (coneWarning != null) coneWarning.Show(origin, forward, coneRange);
        for (float elapsed = 0f; elapsed < warningTime; elapsed += Time.deltaTime)
        {
            if (coneWarning != null) coneWarning.SetProgress(elapsed / warningTime);
            yield return null;
        }

        if (coneWarning != null) coneWarning.Hide();
        IsWarning = false;
        if (health.IsDead) yield break;

        Fire(origin, forward);
    }

    private void Fire(Vector3 origin, Vector3 forward)
    {
        fireSound.Play();
        if (animator != null) animator.SetTrigger(AttackHash);
        if (muzzleFlashPrefab != null)
        {
            Vector3 flashAt = muzzle != null ? muzzle.position : origin + forward * 3f + Vector3.up * 4f;
            Instantiate(muzzleFlashPrefab, flashAt, Quaternion.LookRotation(forward, Vector3.up)).SetActive(true);
        }

        if (playerHealth != null && InCone(origin, forward, player.position, coneAngle, coneRange)) playerHealth.TakeDamage(damage);
    }

    // 目標是否在 origin 面前的扇形內 (只看水平面)
    public static bool InCone(Vector3 origin, Vector3 forward, Vector3 target, float angle, float range)
    {
        Vector3 offset = Flatten(target - origin);
        float distance = offset.magnitude;
        if (distance > range || distance < 0.001f) return false;

        return Vector3.Angle(Flatten(forward), offset) <= angle * 0.5f;
    }

    private void HandleDied()
    {
        StopAllCoroutines();
        IsWarning = false;
        if (coneWarning != null) coneWarning.Hide();
        SetMoving(false);
        if (animator != null && animator.isActiveAndEnabled) animator.SetBool(IsDeadHash, true);
        // 本體倒下時盾一起消失
        if (shield != null && !shield.IsBroken) shield.Health.Demolish();
        if (deathEffectPrefab != null)
        {
            GameObject effect = Instantiate(deathEffectPrefab, transform.position + deathEffectOffset, Quaternion.identity);
            effect.transform.localScale = Vector3.one * deathEffectScale;
            Destroy(effect, 3f);
        }

        Destroy(gameObject, removeDelay);
    }

    private void FacePlayerImmediately()
    {
        if (player == null) return;

        Vector3 offset = Flatten(player.position - transform.position);
        if (offset.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(offset, Vector3.up);
    }

    private void SetMoving(bool moving)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;

        animator.SetBool(IsMovingHash, moving);
        if (holdShieldLayer <= 0 || holdShieldLayer >= animator.layerCount) return;

        float weight = animator.GetLayerWeight(holdShieldLayer);
        animator.SetLayerWeight(holdShieldLayer, Mathf.MoveTowards(weight, moving ? 1f : 0f, holdShieldBlendSpeed * Time.deltaTime));
    }

    private static Vector3 Flatten(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
