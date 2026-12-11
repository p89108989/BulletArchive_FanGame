using System.Collections.Generic;
using UnityEngine;

// Boss Wakamo (HoverCraft 第一階段) 的子彈：和玩家版 Wakamo 一樣的長線條，但是紅色 (玩家的護盾擋不住)。
// 自己管理物件池與飛行 (不用物理碰撞)：每幀從上一個位置掃到新位置，水平距離碰到玩家就扣血並消失；
// 路上的紅色符文 (IBossShotTarget，Register 進來的) 每發只通知一次，子彈穿過去繼續飛 —— 玩家要引導 Wakamo 打符文
public class BossLineShooter : MonoBehaviour
{
    [Header("Shot")]
    [SerializeField, Min(1f), Tooltip("子彈飛行速度 (m/s)，和玩家版相同")] private float speed = 150f;
    [SerializeField, Min(1f), Tooltip("射程 (m)")] private float range = 150f;
    [SerializeField, Min(0.1f), Tooltip("線條長度 (m)，和玩家版相同")] private float length = 7f;
    [SerializeField, Min(0.05f), Tooltip("命中判定半徑 (m，水平距離)")] private float hitRadius = 1.2f;
    [SerializeField, Min(1), Tooltip("打到玩家扣多少血")] private int damage = 3;
    [SerializeField, Tooltip("保留射擊方向的上下分量 (從高處往下打，例如氣墊船甲板上的 Wakamo)；命中判定一樣只看水平距離")] private bool keepVertical;

    [Header("Visual")]
    [SerializeField, Tooltip("子彈外觀 (帶 LineRenderer，頭在 +Z)，可留空 (只有判定)")] private GameObject shotPrefab;
    [SerializeField, Min(0.1f), Tooltip("線條粗細倍率 (玩家第 4 發 ×1.75)")] private float widthScale = 1f;
    [SerializeField, Tooltip("線條顏色")] private Color color = new Color(1f, 0.15f, 0.1f, 1f);
    [SerializeField, Tooltip("跟著子彈頭的紅光粒子 (玩家第 4 發的強化光)，可留空")] private GameObject trailPrefab;
    [SerializeField, Min(0.1f), Tooltip("紅光粒子的大小倍率")] private float trailScale = 1.75f;
    [SerializeField, Min(1), Tooltip("同時最多幾發 (物件池大小)")] private int poolSize = 16;

    [Header("Sound")]
    [SerializeField, Tooltip("射擊聲")] private SoundEffect fireSound = new SoundEffect();

    private const int MaxTargetsPerShot = 8;

    private struct Shot
    {
        public bool active;
        public Vector3 head;
        public Vector3 direction;
        public float traveled;
        public IBossShotTarget[] touched;
        public int touchedCount;
        public LineRenderer line;
        public ParticleSystem trail;
    }

    // 紅色符文；數量很少，直接線性找
    private static readonly List<IBossShotTarget> Targets = new List<IBossShotTarget>();

    private Shot[] shots;
    private PlayerHealth player;
    private Transform holder;

    public int ActiveCount { get; private set; }
    // 這場一共射了幾發 (測試 / 除錯)
    public int ShotsFired { get; private set; }
    // 最近一次同一幀一起射出的發數 (扇形爆裂射擊 = 7)
    public int LastVolleySize { get; private set; }
    public Vector3 LastDirection { get; private set; }

    private int lastFireFrame = -1;

    // 專案關掉了 Domain Reload，靜態清單每次進 Play 要清空
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Targets.Clear();
    }

    public static void Register(IBossShotTarget target)
    {
        if (target != null && !Targets.Contains(target)) Targets.Add(target);
    }

    public static void Unregister(IBossShotTarget target)
    {
        Targets.Remove(target);
    }

    // 點到線段的水平距離 ≤ radius (高度不管：子彈從槍口高度飛，符文與玩家在地面)
    public static bool SegmentHits(Vector3 from, Vector3 to, Vector3 point, float radius)
    {
        Vector2 a = new Vector2(from.x, from.z);
        Vector2 b = new Vector2(to.x, to.z);
        Vector2 p = new Vector2(point.x, point.z);
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return (a + ab * t - p).sqrMagnitude <= radius * radius;
    }

    public void SetTarget(PlayerHealth target)
    {
        player = target;
    }

    private void Awake()
    {
        shots = new Shot[poolSize];
        // 子彈不掛在 Boss 底下 (Boss 轉身時不能跟著甩)
        holder = new GameObject(name + "_Shots").transform;
        for (int i = 0; i < shots.Length; i++)
        {
            shots[i].touched = new IBossShotTarget[MaxTargetsPerShot];
            if (shotPrefab != null) shots[i].line = CreateLine();
            if (trailPrefab != null) shots[i].trail = CreateTrail();
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < shots.Length; i++) Deactivate(ref shots[i]);
    }

    private void OnDestroy()
    {
        if (holder != null) Destroy(holder.gameObject);
    }

    // 從 origin 往 direction 射一發 (keepVertical 關閉時只取水平)
    public void Fire(Vector3 origin, Vector3 direction)
    {
        if (!keepVertical) direction.y = 0f;
        if (direction.x * direction.x + direction.z * direction.z < 0.0001f) return;

        int index = FindSlot();
        if (index < 0) return;

        ShotsFired++;
        LastVolleySize = Time.frameCount == lastFireFrame ? LastVolleySize + 1 : 1;
        lastFireFrame = Time.frameCount;
        LastDirection = direction.normalized;

        ref Shot shot = ref shots[index];
        shot.active = true;
        shot.head = origin;
        shot.direction = direction.normalized;
        shot.traveled = 0f;
        shot.touchedCount = 0;
        ActiveCount++;
        if (shot.line != null) shot.line.gameObject.SetActive(true);
        if (shot.trail != null)
        {
            shot.trail.transform.position = origin;
            shot.trail.Play(true);
        }
        UpdateVisual(ref shot);
        fireSound.Play();
    }

    private void Update()
    {
        float step = speed * Time.deltaTime;
        for (int i = 0; i < shots.Length; i++)
        {
            if (!shots[i].active) continue;
            Advance(ref shots[i], step);
        }
    }

    private void Advance(ref Shot shot, float step)
    {
        Vector3 from = shot.head;
        shot.head += shot.direction * step;
        shot.traveled += step;

        NotifyTargets(ref shot, from);

        if (player != null && SegmentHits(from, shot.head, player.transform.position, hitRadius))
        {
            player.TakeDamage(damage);
            Deactivate(ref shot);
            return;
        }

        if (shot.traveled >= range)
        {
            Deactivate(ref shot);
            return;
        }

        UpdateVisual(ref shot);
    }

    private void NotifyTargets(ref Shot shot, Vector3 from)
    {
        for (int t = Targets.Count - 1; t >= 0; t--)
        {
            IBossShotTarget target = Targets[t];
            if (AlreadyTouched(ref shot, target) || !target.IsHitBy(from, shot.head, hitRadius)) continue;

            if (shot.touchedCount < MaxTargetsPerShot) shot.touched[shot.touchedCount++] = target;
            target.OnBossShotHit();
        }
    }

    private static bool AlreadyTouched(ref Shot shot, IBossShotTarget target)
    {
        for (int i = 0; i < shot.touchedCount; i++)
        {
            if (shot.touched[i] == target) return true;
        }
        return false;
    }

    private void UpdateVisual(ref Shot shot)
    {
        if (shot.line != null)
        {
            // 尾巴不超過槍口 (剛射出時線條從槍口長出來)
            float tail = Mathf.Min(length, shot.traveled);
            shot.line.SetPosition(0, shot.head - shot.direction * tail);
            shot.line.SetPosition(1, shot.head);
        }
        if (shot.trail != null) shot.trail.transform.position = shot.head;
    }

    private int FindSlot()
    {
        for (int i = 0; i < shots.Length; i++)
        {
            if (!shots[i].active) return i;
        }
        return -1;
    }

    private void Deactivate(ref Shot shot)
    {
        if (!shot.active) return;

        shot.active = false;
        ActiveCount--;
        if (shot.line != null) shot.line.gameObject.SetActive(false);
        if (shot.trail != null) shot.trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private LineRenderer CreateLine()
    {
        GameObject instance = Instantiate(shotPrefab, holder);
        instance.name = shotPrefab.name;
        LineRenderer line = instance.GetComponentInChildren<LineRenderer>();
        if (line == null) return null;

        line.useWorldSpace = true;
        line.positionCount = 2;
        line.widthMultiplier *= widthScale;
        line.startColor = color;
        line.endColor = color;
        instance.SetActive(false);
        return line;
    }

    private ParticleSystem CreateTrail()
    {
        GameObject instance = Instantiate(trailPrefab, holder);
        instance.name = trailPrefab.name;
        instance.transform.localScale = trailPrefab.transform.localScale * trailScale;
        ParticleSystem trail = instance.GetComponent<ParticleSystem>();
        if (trail != null) trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return trail;
    }
}
