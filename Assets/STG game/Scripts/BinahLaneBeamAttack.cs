using System;
using System.Collections;
using UnityEngine;

// Binah 的長條光炮：每 interval 秒一次 (等其他攻擊讓出使用權才開始；Binah 換位期間不計時)。
// 從 Binah 腳下朝玩家當下的方向拉 beamCount 條長條警示 (中間那條瞄準玩家，左右各間隔 beamSpread 度；方向在警示開始時鎖定，
// 警示從 Binah 這端漸漸塗滿)，warningDuration 秒後光炮從 Binah 腳下沿長條往遠處掃 (頭跟著中間那條抬起)：
// 被任何一條掃到的玩家扣 damage 血 (整次攻擊只扣一次；紅色攻擊，只能靠衝刺無敵閃)，
// 打過的地面留下火焰 (GroundFireZone，持續期間站在上面會持續扣血)；火焰只留在場地內 (超出場地的部分不顯示)
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(BossAttackGate))]
public class BinahLaneBeamAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("攻擊時把頭轉向玩家，可留空")] private BinahHeadAim headAim;
    [SerializeField, Tooltip("光炮發射點 (嘴裡的 Fire_01)，可留空")] private Transform muzzle;
    [SerializeField, Tooltip("瞄準目標，留空時自動抓 Tag 為 Player 的角色")] private Transform target;
    [SerializeField, Tooltip("受傷對象，留空時從目標身上找")] private PlayerHealth playerHealth;
    [SerializeField, Tooltip("每條長條的警示 (依長條的寬與長縮放的根物件)，依序對應每一條，可留空")] private Transform[] laneWarnings = Array.Empty<Transform>();
    [SerializeField, Tooltip("每條長條警示裡漸漸塗滿的部分，依序對應每一條，可留空")] private WarningFill[] laneWarningFills = Array.Empty<WarningFill>();
    [SerializeField, Tooltip("每條光炮的外觀 (Y 軸為長度、高 2 單位的圓柱)，依序對應每一條，可留空")] private GameObject[] beamEffects = Array.Empty<GameObject>();
    [SerializeField, Tooltip("地面殘留的火焰 Prefab，可留空")] private GroundFireZone fireZonePrefab;
    [SerializeField, Tooltip("Binah 換位 (潛入 → 龍車 → 竄出) 期間暫停計時，避免一竄出就馬上再打；可留空")] private BinahReposition reposition;

    [Header("Schedule")]
    [SerializeField, Min(0f), Tooltip("Boss 出場後第一次長條光炮的延遲 (秒)")] private float firstDelay = 6f;
    [SerializeField, Min(0.1f), Tooltip("每次長條光炮的間隔 (秒，從上一次結束起算；換位期間不算)")] private float interval = 12f;

    [Header("Lane")]
    [SerializeField, Range(1, 5), Tooltip("一次打幾條 (中間那條瞄準玩家)")] private int beamCount = 3;
    [SerializeField, Range(0f, 90f), Tooltip("相鄰兩條的夾角 (度)")] private float beamSpread = 30f;
    [SerializeField, Min(0.1f), Tooltip("長條寬度 (m)")] private float laneWidth = 12f;
    [SerializeField, Min(1f), Tooltip("長條長度 (m)，要貫穿整個場地")] private float laneLength = 200f;
    [SerializeField, Tooltip("地板高度")] private float groundHeight = 0.35f;
    [SerializeField, Tooltip("場地 (地板) 的最小 X / Z：火焰只留在場地內")] private Vector2 fieldMin = new Vector2(-109f, -9f);
    [SerializeField, Tooltip("場地 (地板) 的最大 X / Z")] private Vector2 fieldMax = new Vector2(7.3f, 88.5f);

    [Header("Timing")]
    [SerializeField, Min(0.05f), Tooltip("警示時間 (秒)")] private float warningDuration = 1f;
    [SerializeField, Min(0.05f), Tooltip("光炮從 Binah 腳下掃到長條另一端的時間 (秒)")] private float fireDuration = 0.8f;
    [SerializeField, Range(0f, 1f), Tooltip("掃射開始時光炮已經打到長條的多少比例 (從 Binah 腳下附近開始)")] private float sweepStart = 0.05f;

    [Header("Damage")]
    [SerializeField, Min(0), Tooltip("被光炮打中扣的血 (整次攻擊只扣一次)")] private int damage = 2;
    [SerializeField, Min(0.1f), Tooltip("光炮外觀的粗細 (m)")] private float beamWidth = 12f;

    [Header("Sound")]
    [SerializeField, Tooltip("警示 (蓄力) 開始的聲音")] private SoundEffect chargeSound = new SoundEffect();
    [SerializeField, Tooltip("光炮發射的聲音")] private SoundEffect fireSound = new SoundEffect();

    // 一次長條光炮打完 (換位用來計算打了幾次)
    public event Action OnAttackFinished;

    public bool IsWarning { get; private set; }
    public bool IsAttacking { get; private set; }
    // 光炮正在掃射中
    public bool IsFiring { get; private set; }
    // 掃射進度 (0 = 剛從 Binah 腳下打出，1 = 掃到長條的另一端)
    public float SweepProgress { get; private set; }

    private EnemyHealth health;
    private BossAttackGate gate;
    private Vector3[] directions;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        gate = GetComponent<BossAttackGate>();
        HideVisuals();
    }

    private void OnEnable()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (playerHealth == null && target != null) playerHealth = target.GetComponentInParent<PlayerHealth>();
        StartCoroutine(AttackLoop());
    }

    // 停用時若正在攻擊要讓出攻擊權，否則其他攻擊會永遠等不到
    private void OnDisable()
    {
        StopAllCoroutines();
        HideVisuals();
        IsWarning = false;
        IsFiring = false;
        IsAttacking = false;
        if (headAim != null) headAim.StopAiming();
        if (gate != null) gate.Release(this);
    }

    private IEnumerator AttackLoop()
    {
        if (firstDelay > 0f) yield return new WaitForSeconds(firstDelay);

        while (true)
        {
            while (health.IsDead || target == null || !gate.TryAcquire(this)) yield return null;
            yield return Attack();

            float elapsed = 0f;
            while (elapsed < BossPower.Scale(null, interval))
            {
                if (reposition == null || !reposition.IsMoving) elapsed += Time.deltaTime;
                yield return null;
            }
        }
    }

    private IEnumerator Attack()
    {
        IsAttacking = true;
        Vector3 start = new Vector3(transform.position.x, groundHeight, transform.position.z);
        Vector3 aimPoint = new Vector3(target.position.x, groundHeight, target.position.z);
        Vector3 aim = aimPoint - start;
        if (aim.sqrMagnitude < 1e-4f) aim = new Vector3(transform.forward.x, 0f, transform.forward.z);
        aim.Normalize();
        if (directions == null || directions.Length != beamCount) directions = new Vector3[beamCount];
        for (int i = 0; i < beamCount; i++) directions[i] = BulletPattern.FanDirection(aim, i, beamCount, beamSpread);
        if (headAim != null) headAim.AimAt(aimPoint);

        // 警示：每條從 Binah 這端漸漸塗滿到另一端
        IsWarning = true;
        chargeSound.Play();
        for (int i = 0; i < beamCount; i++) ShowWarning(i, start);
        for (float elapsed = 0f; elapsed < warningDuration; elapsed += Time.deltaTime)
        {
            for (int i = 0; i < beamCount && i < laneWarningFills.Length; i++)
            {
                if (laneWarningFills[i] != null) laneWarningFills[i].SetProgress(elapsed / warningDuration);
            }

            yield return null;
        }

        IsWarning = false;
        SetWarningsActive(false);

        // 光炮：落點從 Binah 腳下附近沿長條掃到另一端 (頭跟著中間那條的落點轉，由低頭慢慢抬起)；
        // 任一條掃過的部分內有玩家就扣一次血 (衝刺無敵、受傷無敵照常生效)
        SetBeamsActive(true);
        fireSound.Play();
        IsFiring = true;
        bool hit = false;
        for (float elapsed = 0f; elapsed < fireDuration; elapsed += Time.deltaTime)
        {
            SweepProgress = Mathf.Lerp(sweepStart, 1f, elapsed / fireDuration);
            float reach = laneLength * SweepProgress;
            for (int i = 0; i < beamCount; i++) PlaceBeam(i, start + directions[i] * reach);
            if (headAim != null) headAim.AimAt(start + aim * reach);
            if (!hit) hit = TryHit(start, reach);
            yield return null;
        }

        // 最後一幀補檢查整條 (幀率低時最後一段可能沒掃到)
        if (!hit) TryHit(start, laneLength);
        SweepProgress = 1f;
        IsFiring = false;
        SetBeamsActive(false);
        for (int i = 0; i < beamCount; i++) LeaveFire(start, directions[i]);
        if (headAim != null) headAim.StopAiming();

        IsAttacking = false;
        gate.Release(this);
        OnAttackFinished?.Invoke();
    }

    // 玩家在任一條已掃過的範圍內就扣血；回傳是否真的扣到 (受傷無敵中不算)
    private bool TryHit(Vector3 start, float reach)
    {
        if (playerHealth == null) return false;

        Vector3 point = playerHealth.transform.position;
        for (int i = 0; i < beamCount; i++)
        {
            if (!LaneGeometry.Contains(start, directions[i], reach, laneWidth, point)) continue;

            int before = playerHealth.CurrentHealth;
            playerHealth.TakeDamage(damage);
            return playerHealth.CurrentHealth < before;
        }

        return false;
    }

    // 火焰只留在場地內：Binah 在場地外，起點到場地邊緣、以及超出另一側的部分都不留
    private void LeaveFire(Vector3 start, Vector3 direction)
    {
        if (fireZonePrefab == null) return;
        if (!LaneGeometry.ClipToRect(start, direction, laneLength, fieldMin, fieldMax, out float enter, out float exit)) return;

        Instantiate(fireZonePrefab).Begin(start + direction * enter, direction, exit - enter, laneWidth, playerHealth);
    }

    // 長條警示：根物件放在起點、朝長條方向，依寬與長縮放 (子物件以大小 1 製作)
    private void ShowWarning(int index, Vector3 start)
    {
        if (index >= laneWarnings.Length || laneWarnings[index] == null) return;

        Transform warning = laneWarnings[index];
        warning.SetPositionAndRotation(start, Quaternion.LookRotation(directions[index], Vector3.up));
        warning.localScale = new Vector3(laneWidth, 1f, laneLength);
        if (index < laneWarningFills.Length && laneWarningFills[index] != null) laneWarningFills[index].SetProgress(0f);
        warning.gameObject.SetActive(true);
    }

    // 光炮外觀：從嘴 (沒有嘴就從起點上方) 拉一條圓柱到長條的另一端
    private void PlaceBeam(int index, Vector3 end)
    {
        if (index >= beamEffects.Length || beamEffects[index] == null) return;

        Vector3 from = muzzle != null ? muzzle.position : transform.position + Vector3.up * 20f;
        Vector3 span = end - from;
        Transform beam = beamEffects[index].transform;
        beam.SetPositionAndRotation((from + end) * 0.5f, Quaternion.FromToRotation(Vector3.up, span));
        beam.localScale = new Vector3(beamWidth, span.magnitude * 0.5f, beamWidth);
    }

    private void SetWarningsActive(bool active)
    {
        for (int i = 0; i < laneWarnings.Length; i++)
        {
            if (laneWarnings[i] != null) laneWarnings[i].gameObject.SetActive(active);
        }
    }

    private void SetBeamsActive(bool active)
    {
        for (int i = 0; i < beamEffects.Length && i < beamCount; i++)
        {
            if (beamEffects[i] != null) beamEffects[i].SetActive(active);
        }
    }

    private void HideVisuals()
    {
        SetWarningsActive(false);
        for (int i = 0; i < beamEffects.Length; i++)
        {
            if (beamEffects[i] != null) beamEffects[i].SetActive(false);
        }
    }
}
