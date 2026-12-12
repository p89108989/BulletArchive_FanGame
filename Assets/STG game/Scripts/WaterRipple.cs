using System;
using UnityEngine;

// Perorozilla 水球落地後往外擴散的水波 (像 Arisu F 的光波，反過來打玩家)：duration 秒內半徑由 0 長到 radius，
// 波前 (寬 frontWidth 的一圈) 掃過目標時回呼一次 —— 站在圈內的人早被掃過，波前過去後就安全，可以用衝刺穿過去。
// 判定只看水平距離 (不靠碰撞體)；外觀 = ring 依半徑縮放、後半段淡出。由物件池取出後 Begin，結束時回呼歸還
public class WaterRipple : MonoBehaviour
{
    [Header("Front")]
    [SerializeField, Min(0.1f), Tooltip("波前的寬度 (m)：目標離中心的距離落在「波前內緣 ~ 外緣」之間才算被打到")] private float frontWidth = 3f;

    [Header("Visual")]
    [SerializeField, Tooltip("水波外觀 (直徑 1 的平面環，依半徑縮放)，可留空")] private Transform ring;
    [SerializeField, Tooltip("要淡出的外觀")] private Renderer[] renderers = Array.Empty<Renderer>();
    [SerializeField, Tooltip("材質的顏色屬性 (淡出改它的透明度)")] private string colorProperty = "_BaseColor";
    [SerializeField, Range(0f, 1f), Tooltip("擴散到這個進度後開始淡出")] private float fadeStart = 0.6f;
    [SerializeField, Tooltip("落地瞬間噴濺的粉色水花粒子，可留空")] private ParticleSystem splashParticles;
    [SerializeField, Tooltip("水波縮放時保持 Y=1 (供 3D 粉色立體水牆使用，不隨半徑拉高)")] private bool keepUniformHeight = true;

    private MaterialPropertyBlock block;
    private Color[] baseColors = Array.Empty<Color>();
    private int colorId;
    private Vector3 center;
    private float radius;
    private float duration;
    private float elapsed;
    private float previousRadius;
    private bool hasHit;
    private Transform target;
    private Action<Transform> hit;
    private Action<WaterRipple> finished;

    public bool IsExpanding { get; private set; }

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        colorId = Shader.PropertyToID(colorProperty);
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material material = renderers[i] != null ? renderers[i].sharedMaterial : null;
            baseColors[i] = material != null && material.HasProperty(colorId) ? material.GetColor(colorId) : Color.white;
        }
    }

    // onHit：波前掃過 hitTarget 時呼叫一次；onFinished：擴散結束 (歸還物件池)
    public void Begin(Vector3 rippleCenter, float maxRadius, float rippleDuration, Transform hitTarget, Action<Transform> onHit, Action<WaterRipple> onFinished)
    {
        center = rippleCenter;
        radius = Mathf.Max(0.1f, maxRadius);
        duration = Mathf.Max(0.01f, rippleDuration);
        target = hitTarget;
        hit = onHit;
        finished = onFinished;
        elapsed = 0f;
        previousRadius = 0f;
        hasHit = false;
        transform.position = rippleCenter;
        IsExpanding = true;
        if (splashParticles != null)
        {
            splashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            splashParticles.Play(true);
        }
        Apply(0f);
    }

    private void Update()
    {
        if (!IsExpanding) return;

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        float current = radius * progress;
        CheckHit(current);
        previousRadius = current;
        Apply(progress);

        if (progress < 1f) return;

        IsExpanding = false;
        finished?.Invoke(this);
    }

    // 這一幀波前掃過的範圍 = 上一幀內緣 ~ 這一幀外緣 (幀率低時波前跳一大步也不會漏掉)
    private void CheckHit(float current)
    {
        if (hasHit || target == null) return;

        Vector3 offset = target.position - center;
        offset.y = 0f;
        float distance = offset.magnitude;
        if (distance > current || distance < previousRadius - frontWidth) return;

        hasHit = true;
        hit?.Invoke(target);
    }

    private void Apply(float progress)
    {
        if (ring != null)
        {
            float diameter = Mathf.Max(0.01f, radius * 2f * progress);
            ring.localScale = keepUniformHeight ? new Vector3(diameter, 1f, diameter) : Vector3.one * diameter;
        }

        float alpha = progress <= fadeStart ? 1f : 1f - Mathf.InverseLerp(fadeStart, 1f, progress);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;

            Color color = baseColors[i];
            color.a *= alpha;
            renderers[i].GetPropertyBlock(block);
            block.SetColor(colorId, color);
            renderers[i].SetPropertyBlock(block);
        }
    }
}
