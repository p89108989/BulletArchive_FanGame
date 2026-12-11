using System.Collections;
using UnityEngine;

// Boss Wakamo 的六連射 (Exs 動畫，使用者 2026-12-10)：子彈射出的時間跟著動畫 —
// 丟傘的部分一倍速、連射段 (slowFrom ~ slowUntil) 半速；前五發在面向玩家的 180° 內逆時針掃射，
// 第六發 (動畫轉槍後那一下) 是對準玩家當下位置的扇形爆裂射擊。
// 每一發都轉身面向射擊方向 (第一輪回饋)：兩發之間朝下一發的方向轉，射出那一刻對準
// 射擊時間點是取樣 CH0175_Exs 槍口骨骼 (fire_01) 的後座力峰值得來的，可在 Inspector 微調
[RequireComponent(typeof(BossLineShooter))]
public class HoverWakamoSixShot : MonoBehaviour
{
    [Header("Timing (animation time, seconds)")]
    [SerializeField, Tooltip("前五發在動畫裡的時間點 (秒)")] private float[] shotTimes = { 1.5f, 1.72f, 1.94f, 2.17f, 2.39f };
    [SerializeField, Min(0f), Tooltip("第六發 (扇形) 在動畫裡的時間點 (秒)")] private float burstTime = 3.84f;
    [SerializeField, Min(0f), Tooltip("連射段開始 (動畫時間)，從這裡開始放慢")] private float slowFrom = 1.45f;
    [SerializeField, Min(0f), Tooltip("連射段結束 (動畫時間)，之後回到一倍速")] private float slowUntil = 2.5f;
    [SerializeField, Range(0.1f, 1f), Tooltip("連射段的播放速度")] private float slowSpeed = 0.5f;
    [SerializeField, Min(0.1f), Tooltip("Exs 動畫長度 (秒)")] private float clipLength = 5.333f;

    [Header("Pattern")]
    [SerializeField, Range(0f, 360f), Tooltip("前五發掃過的角度 (面向玩家為中心)")] private float sweepArc = 180f;
    [SerializeField, Min(1), Tooltip("扇形爆裂射擊的發數")] private int fanCount = 7;
    [SerializeField, Range(0f, 180f), Tooltip("扇形的角度")] private float fanAngle = 60f;
    [SerializeField, Min(0f), Tooltip("兩發之間轉向下一發方向的速度 (度/秒)；射出那一刻會直接對準")] private float turnSpeed = 720f;
    [SerializeField, Min(0f), Tooltip("射出後維持朝向多久才轉向下一發 (秒，實際時間)，看得出每發朝哪裡射")] private float holdAfterShot = 0.12f;

    [Header("Cooldown")]
    [SerializeField, Min(0f), Tooltip("冷卻 (秒，從六連射結束算)")] private float cooldown = 12f;
    [SerializeField, Min(0f), Tooltip("開戰後多久才第一次使用 (秒)")] private float firstDelay = 6f;

    [Header("Muzzle")]
    [SerializeField, Tooltip("槍口 (子彈從這裡射出)，留空用下面的高度")] private Transform muzzle;
    [SerializeField, Tooltip("沒有槍口時，子彈從腳底往上多高射出 (m)")] private float muzzleHeight = 3f;

    [Header("Animation")]
    [SerializeField, Tooltip("播放 Exs 的 Animator，可留空")] private Animator animator;
    [SerializeField, Tooltip("Exs 的狀態名稱")] private string exsState = "Exs";
    [SerializeField, Tooltip("只在 Exs 時出現的傘，可留空")] private GameObject umbrella;

    [Header("Voice")]
    [SerializeField, Tooltip("六連射開始時喊的 EX 語音")] private SoundEffect voice = new SoundEffect();

    private BossLineShooter shooter;
    private float readyAt = float.MaxValue;
    private int exsHash;

    public bool IsReady => Time.time >= readyAt;
    public bool IsRunning { get; private set; }

    private void Awake()
    {
        shooter = GetComponent<BossLineShooter>();
        exsHash = Animator.StringToHash(exsState);
        if (umbrella != null) umbrella.SetActive(false);
    }

    // 開戰時呼叫：firstDelay 秒後可以用
    public void Arm()
    {
        readyAt = Time.time + firstDelay;
    }

    public IEnumerator Attack(Transform target)
    {
        IsRunning = true;
        readyAt = float.MaxValue;
        voice.PlayAsVoice();
        // 掃射的中心 = 開始時玩家的方向 (整段鎖住，玩家看得出掃過去的路線)
        Vector3 sweepCenter = target != null ? target.position - transform.position : transform.forward;
        if (umbrella != null) umbrella.SetActive(true);
        bool hasState = animator != null && animator.HasState(0, exsHash);
        if (hasState) animator.CrossFadeInFixedTime(exsHash, 0.1f, 0, 0f);

        float animTime = 0f;
        int next = 0;
        bool burstFired = false;
        float holdUntil = 0f;
        while (animTime < clipLength)
        {
            float speed = SixShotPattern.SpeedAt(animTime, slowFrom, slowUntil, slowSpeed);
            if (hasState) animator.speed = speed;
            animTime += Time.deltaTime * speed;

            while (next < shotTimes.Length && animTime >= shotTimes[next])
            {
                Vector3 direction = SixShotPattern.SweepDirection(sweepCenter, next, shotTimes.Length, sweepArc);
                Face(direction, true);
                shooter.Fire(MuzzlePosition, direction);
                holdUntil = Time.time + holdAfterShot;
                next++;
            }

            if (!burstFired && animTime >= burstTime)
            {
                burstFired = true;
                FireFan(target);
            }
            else if (!burstFired && Time.time >= holdUntil)
            {
                Vector3 upcoming = next < shotTimes.Length
                    ? SixShotPattern.SweepDirection(sweepCenter, next, shotTimes.Length, sweepArc)
                    : ToTarget(target);
                Face(upcoming, false);
            }
            yield return null;
        }

        Finish();
    }

    // 被打斷 (暈眩、死亡)：恢復動畫速度、收傘，照樣進冷卻
    public void Cancel()
    {
        if (IsRunning) Finish();
    }

    private void Finish()
    {
        IsRunning = false;
        if (animator != null) animator.speed = 1f;
        if (umbrella != null) umbrella.SetActive(false);
        readyAt = Time.time + BossPower.Scale(null, cooldown);
    }

    private void FireFan(Transform target)
    {
        Face(ToTarget(target), true);
        Vector3 origin = MuzzlePosition;
        Vector3 toPlayer = target != null ? target.position - origin : transform.forward;
        for (int i = 0; i < fanCount; i++) shooter.Fire(origin, SixShotPattern.FanDirection(toPlayer, i, fanCount, fanAngle));
    }

    private Vector3 ToTarget(Transform target)
    {
        return target != null ? target.position - transform.position : transform.forward;
    }

    // 水平轉向 (instant = 直接對準，否則依 turnSpeed 慢慢轉)
    private void Face(Vector3 direction, bool instant)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        Quaternion facing = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = instant ? facing : Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
    }

    private Vector3 MuzzlePosition => muzzle != null ? muzzle.position : transform.position + Vector3.up * muzzleHeight;
}
