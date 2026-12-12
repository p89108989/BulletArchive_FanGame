using System;
using System.Collections.Generic;
using UnityEngine;

// 地面擴散的環形光波 (Arisu F 能量球落地)：duration 秒內半徑由 0 長到 radius，
// 波前掃過的敵人各受一次傷害、藍黃子彈被消除 (紅色攻擊只能閃避)。外觀 = ring 依半徑縮放、後半段淡出。
// 由 PlayerOrbLauncher 從物件池取出後 Begin，結束時呼叫回呼歸還
public class ShockwaveRing : MonoBehaviour
{
    private const int HitBufferSize = 128;

    [Header("Visual")]
    [SerializeField, Tooltip("光環外觀 (直徑 1 的平面環，依半徑縮放)，可留空")] private Transform ring;
    [SerializeField, Tooltip("要淡出的外觀")] private Renderer[] renderers = Array.Empty<Renderer>();
    [SerializeField, Tooltip("材質的顏色屬性 (淡出改它的透明度)")] private string colorProperty = "_BaseColor";
    [SerializeField, Range(0f, 1f), Tooltip("擴散到這個進度後開始淡出")] private float fadeStart = 0.5f;

    private readonly Collider[] hits = new Collider[HitBufferSize];
    private readonly HashSet<EnemyHealth> damaged = new HashSet<EnemyHealth>();
    private MaterialPropertyBlock block;
    private Color[] baseColors = Array.Empty<Color>();
    private int colorId;
    private Vector3 center;
    private float radius;
    private float duration;
    private int damage;
    private LayerMask enemyLayers;
    private LayerMask bulletLayers;
    private float elapsed;
    private Action<ShockwaveRing> finished;

    public bool IsExpanding { get; private set; }
    public float CurrentRadius { get; private set; }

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

    public void Begin(Vector3 waveCenter, float waveRadius, float waveDuration, int waveDamage, LayerMask enemies, LayerMask bullets, Action<ShockwaveRing> onFinished)
    {
        center = waveCenter;
        radius = Mathf.Max(0.1f, waveRadius);
        duration = Mathf.Max(0.01f, waveDuration);
        damage = waveDamage;
        enemyLayers = enemies;
        bulletLayers = bullets;
        finished = onFinished;
        elapsed = 0f;
        damaged.Clear();
        transform.position = waveCenter;
        IsExpanding = true;
        Apply(0f);
    }

    private void Update()
    {
        if (!IsExpanding) return;

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        Apply(progress);
        if (progress < 1f) return;

        IsExpanding = false;
        finished?.Invoke(this);
    }

    // 先快後慢地擴散 (衝擊波的感覺)
    private void Apply(float progress)
    {
        float eased = 1f - (1f - progress) * (1f - progress);
        CurrentRadius = radius * eased;
        if (ring != null) ring.localScale = new Vector3(CurrentRadius * 2f, 1f, CurrentRadius * 2f);
        float alpha = progress <= fadeStart ? 1f : 1f - (progress - fadeStart) / (1f - fadeStart);
        SetAlpha(alpha);
        if (CurrentRadius <= 0f) return;

        HitEnemies();
        CancelBullets();
    }

    private void HitEnemies()
    {
        // 用垂直膠囊覆蓋整個高度 (-4m ~ +45m)，避免浮空小怪或大型 Boss 碰撞體中心較高時球形判定漏打！
        int count = Physics.OverlapCapsuleNonAlloc(
            center + Vector3.down * 4f,
            center + Vector3.up * 45f,
            CurrentRadius,
            hits,
            enemyLayers,
            QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            EnemyHealth enemy = hits[i].GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.IsDead || !damaged.Add(enemy)) continue;

            enemy.TakeDamage(damage);
        }
    }

    private void CancelBullets()
    {
        if (bulletLayers.value == 0) return;

        int count = Physics.OverlapCapsuleNonAlloc(
            center + Vector3.down * 2f,
            center + Vector3.up * 20f,
            CurrentRadius,
            hits,
            bulletLayers,
            QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            EnemyBullet bullet = hits[i].GetComponent<EnemyBullet>();
            if (bullet != null && bullet.isActiveAndEnabled && bullet.Polarity != BulletPolarity.None) bullet.Intercept();
        }
    }

    private void SetAlpha(float alpha)
    {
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
