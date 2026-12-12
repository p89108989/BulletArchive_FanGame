using System.Collections;
using UnityEngine;

// 氣墊船上的 Wakamo 自己開槍 (使用者 2026-12-11)：迫擊砲普攻時，用第一階段的六連射模組朝玩家開槍 ——
// 前五發在面向玩家的 180° 內掃射、第六發對準玩家的扇形 (SixShotPattern)，不丟傘。
// 動作是第一階段 CH0175_Exs 丟傘之後那段，重定向到船上 Wakamo 的骨架，放在只動她骨頭的遮罩層 (layerName)，
// 船本身的動作 (迫擊砲) 照播；連射段放慢用狀態的速度參數，不能動 animator.speed (會連船一起慢)。
// 她站在約 20 m 高的甲板上：子彈朝玩家身上往下打 (BossLineShooter.keepVertical)。
// 轉向只轉她的 Bip001 (LateUpdate，動畫算完之後)，船不轉
[RequireComponent(typeof(BossLineShooter))]
public class HoverShipWakamoGunner : MonoBehaviour
{
    [Header("Timing (animation time, seconds)")]
    [SerializeField, Tooltip("前五發在動作裡的時間點 (秒；= 第一階段 Exs 的時間減掉剪掉的丟傘段)")] private float[] shotTimes = { 0.2f, 0.42f, 0.64f, 0.87f, 1.09f };
    [SerializeField, Min(0f), Tooltip("第六發 (扇形) 在動作裡的時間點 (秒)")] private float burstTime = 2.54f;
    [SerializeField, Min(0f), Tooltip("連射段開始 (動作時間)，從這裡開始放慢")] private float slowFrom = 0.15f;
    [SerializeField, Min(0f), Tooltip("連射段結束 (動作時間)，之後回到一倍速")] private float slowUntil = 1.2f;
    [SerializeField, Range(0.1f, 1f), Tooltip("連射段的播放速度")] private float slowSpeed = 0.5f;
    [SerializeField, Min(0.1f), Tooltip("動作長度 (秒)")] private float clipLength = 4.03f;

    [Header("Pattern")]
    [SerializeField, Range(0f, 170f), Tooltip("前五發固定在下半場地掃過的角度 (以船正前方為中心)")] private float sweepArc = 140f;
    [SerializeField, Range(10f, 85f), Tooltip("第六發扇形對準玩家時，距離船正前方的最大偏角 (度)，確保固定射向下半場地")] private float maxLowerHalfYaw = 72f;
    [SerializeField, Min(1), Tooltip("扇形爆裂射擊的發數")] private int fanCount = 7;
    [SerializeField, Range(0f, 180f), Tooltip("扇形的角度")] private float fanAngle = 60f;
    [SerializeField, Min(0f), Tooltip("兩發之間轉向下一發方向的速度 (度/秒)；射出那一刻直接對準")] private float turnSpeed = 720f;
    [SerializeField, Min(0f), Tooltip("射出後維持朝向多久才轉向下一發 (秒)")] private float holdAfterShot = 0.12f;
    [SerializeField, Tooltip("子彈瞄準玩家腳底往上多高 (m，場上玩家約 10 m 高)")] private float aimHeight = 3f;

    [Header("Body")]
    [SerializeField, Tooltip("槍口 (子彈從這裡射出)，留空用自己的位置")] private Transform muzzle;
    [SerializeField, Tooltip("轉向時轉的骨頭 (Wakamo 的 Bip001)，可留空")] private Transform aimBone;
    [SerializeField, Range(-180f, 180f), Tooltip("動作本身的槍口朝向和船正前方差幾度 (順時針為正)")] private float yawOffset;

    [Header("Animation")]
    [SerializeField, Tooltip("船的 Animator，可留空")] private Animator animator;
    [SerializeField, Tooltip("只動 Wakamo 的遮罩層名稱")] private string layerName = "WakamoGun";
    [SerializeField, Tooltip("開槍動作的狀態名稱")] private string stateName = "Wakamo_SixShot";
    [SerializeField, Tooltip("開槍動作的速度參數 (連射段放慢)")] private string speedParameter = "WakamoGunSpeed";
    [SerializeField, Min(0.01f), Tooltip("遮罩層淡入淡出時間 (秒)")] private float blendTime = 0.2f;

    private BossLineShooter shooter;
    private Coroutine routine;
    private int layerIndex = -1;
    private int stateHash;
    private int speedHash;
    private bool hasSpeedParameter;
    private float weight;
    private float yaw;

    public bool IsRunning { get; private set; }

    private void Awake()
    {
        shooter = GetComponent<BossLineShooter>();
        stateHash = Animator.StringToHash(stateName);
        speedHash = Animator.StringToHash(speedParameter);
        if (animator == null) return;

        layerIndex = animator.GetLayerIndex(layerName);
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == speedHash) hasSpeedParameter = true;
        }
    }

    private void OnDisable()
    {
        Cancel();
        weight = 0f;
        yaw = 0f;
        if (layerIndex >= 0 && animator != null) animator.SetLayerWeight(layerIndex, 0f);
    }

    // 大腦用：自己跑，被打斷 (死亡) 時可以 Cancel
    public void Begin(PlayerHealth target)
    {
        Cancel();
        routine = StartCoroutine(Attack(target));
    }

    public void Cancel()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (IsRunning) Finish();
    }

    public IEnumerator Attack(PlayerHealth target)
    {
        IsRunning = true;
        shooter.SetTarget(target);
        Transform aimAt = target != null ? target.transform : null;
        // 掃射中心固定朝向船正前方 (下半場地)，避免依玩家偏側位置掃到上半場地或船身後方
        Vector3 sweepCenter = LowerHalfForward();
        bool hasState = layerIndex >= 0 && animator.HasState(layerIndex, stateHash);
        if (hasState) animator.CrossFadeInFixedTime(stateHash, blendTime, layerIndex, 0f);

        float animTime = 0f;
        int next = 0;
        bool burstFired = false;
        float holdUntil = 0f;
        while (animTime < clipLength)
        {
            float speed = SixShotPattern.SpeedAt(animTime, slowFrom, slowUntil, slowSpeed);
            if (hasState && hasSpeedParameter) animator.SetFloat(speedHash, speed);
            animTime += Time.deltaTime * speed;

            while (next < shotTimes.Length && animTime >= shotTimes[next])
            {
                Vector3 direction = SixShotPattern.SweepDirection(sweepCenter, next, shotTimes.Length, sweepArc);
                Face(direction, true);
                Shoot(direction, aimAt);
                holdUntil = Time.time + holdAfterShot;
                next++;
            }

            if (!burstFired && animTime >= burstTime)
            {
                burstFired = true;
                FireFan(aimAt);
            }
            else if (!burstFired && Time.time >= holdUntil)
            {
                Vector3 upcoming = next < shotTimes.Length
                    ? SixShotPattern.SweepDirection(sweepCenter, next, shotTimes.Length, sweepArc)
                    : ToTarget(aimAt);
                Face(upcoming, false);
            }
            yield return null;
        }

        routine = null;
        Finish();
    }

    private void Finish()
    {
        IsRunning = false;
        if (animator != null && hasSpeedParameter) animator.SetFloat(speedHash, 1f);
    }

    // 遮罩層權重要在動畫計算前設定
    private void Update()
    {
        if (layerIndex < 0 || animator == null) return;

        float goal = IsRunning ? 1f : 0f;
        if (Mathf.Approximately(weight, goal)) return;

        weight = Mathf.MoveTowards(weight, goal, Time.deltaTime / blendTime);
        animator.SetLayerWeight(layerIndex, weight);
    }

    // 動畫算完之後再把她轉向射擊方向；結束時跟著遮罩層一起轉回來
    private void LateUpdate()
    {
        if (aimBone == null) return;
        if (!IsRunning) yaw = Mathf.MoveTowardsAngle(yaw, 0f, turnSpeed * Time.deltaTime);

        float strength = layerIndex >= 0 ? weight : 1f;
        float applied = (yaw - yawOffset) * strength;
        if (Mathf.Abs(applied) < 0.01f) return;

        aimBone.rotation = Quaternion.AngleAxis(applied, transform.up) * aimBone.rotation;
    }

    private void FireFan(Transform aimAt)
    {
        Vector3 toPlayer = ToTarget(aimAt);
        Face(toPlayer, true);
        for (int i = 0; i < fanCount; i++) Shoot(SixShotPattern.FanDirection(toPlayer, i, fanCount, fanAngle), aimAt);
    }

    // 水平方向 + 往下落到玩家的高度 (掃射的每一發都落在和玩家同樣的距離)
    private void Shoot(Vector3 horizontal, Transform aimAt)
    {
        Vector3 origin = MuzzlePosition;
        Vector3 direction = horizontal.normalized;
        if (aimAt != null)
        {
            Vector3 flat = aimAt.position - origin;
            flat.y = 0f;
            float distance = Mathf.Max(1f, flat.magnitude);
            direction = direction * distance + Vector3.up * (aimAt.position.y + aimHeight - origin.y);
        }
        shooter.Fire(origin, direction);
    }

    private Vector3 LowerHalfForward()
    {
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        return fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
    }

    private Vector3 ToTarget(Transform aimAt)
    {
        Vector3 fwd = LowerHalfForward();
        Vector3 toTarget = aimAt != null ? aimAt.position - MuzzlePosition : fwd;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude <= 0.0001f) return fwd;

        float yawFromForward = Vector3.SignedAngle(fwd, toTarget.normalized, Vector3.up);
        float clampedYaw = Mathf.Clamp(yawFromForward, -maxLowerHalfYaw, maxLowerHalfYaw);
        return Quaternion.Euler(0f, clampedYaw, 0f) * fwd;
    }

    // 目標朝向 = 相對船正前方的角度 (instant = 直接對準，否則依 turnSpeed 慢慢轉)
    private void Face(Vector3 direction, bool instant)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        float goal = Vector3.SignedAngle(forward, direction, Vector3.up);
        yaw = instant ? goal : Mathf.MoveTowardsAngle(yaw, goal, turnSpeed * Time.deltaTime);
    }

    private Vector3 MuzzlePosition => muzzle != null ? muzzle.position : transform.position;
}
