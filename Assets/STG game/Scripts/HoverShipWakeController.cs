using UnityEngine;

// 氣墊船動態破浪控制器 (掛在 Boss_HoverShip 上)：
// 偵測船身實際移動速度 (包含進場開船、Ex03 往下衝出場地與回場)，
// 航行加速時大幅提升船頭破浪水花、船身氣墊白浪與尾波的噴發量與速度，呈現氣墊船破浪前行的動態魄力。
public class HoverShipWakeController : MonoBehaviour
{
    [SerializeField, Tooltip("隨航速加強噴發的浪花粒子 (WaterSpray / Wake / BowSplash / WakeRipples)")]
    private ParticleSystem[] wakeSystems = System.Array.Empty<ParticleSystem>();
    [SerializeField, Min(1f), Tooltip("達到滿載破浪倍率的速度門檻 (m/s)")]
    private float fullSpeed = 28f;
    [SerializeField, Min(1f), Tooltip("高速航行時的發射率倍率")]
    private float maxRateMultiplier = 2.6f;
    [SerializeField, Min(1f), Tooltip("高速航行時的水花噴射速度倍率")]
    private float maxSpeedMultiplier = 1.75f;

    private float[] baseRates;
    private float[] baseSpeeds;
    private Vector3 lastPosition;
    private bool initialized;
    private float smoothFactor;

    private void Awake()
    {
        CacheBases();
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        initialized = true;
        smoothFactor = 0f;
    }

    private void CacheBases()
    {
        int n = wakeSystems != null ? wakeSystems.Length : 0;
        baseRates = new float[n];
        baseSpeeds = new float[n];
        for (int i = 0; i < n; i++)
        {
            if (wakeSystems[i] == null) continue;
            baseRates[i] = wakeSystems[i].emission.rateOverTimeMultiplier;
            baseSpeeds[i] = wakeSystems[i].main.startSpeedMultiplier;
        }
    }

    private void LateUpdate()
    {
        if (wakeSystems == null || wakeSystems.Length == 0 || Time.deltaTime <= 1e-5f) return;
        if (!initialized)
        {
            lastPosition = transform.position;
            initialized = true;
            return;
        }

        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        delta.y = 0f;
        float dist = delta.magnitude;

        // 忽略 Ex03 回場前的單幀瞬移 (dist > 25m)
        float speed = dist > 25f ? 0f : dist / Time.deltaTime;
        float targetFactor = Mathf.Clamp01(speed / Mathf.Max(1f, fullSpeed));
        smoothFactor = Mathf.Lerp(smoothFactor, targetFactor, 1f - Mathf.Exp(-8f * Time.deltaTime));

        float rateMul = Mathf.Lerp(1f, maxRateMultiplier, smoothFactor);
        float speedMul = Mathf.Lerp(1f, maxSpeedMultiplier, smoothFactor);

        for (int i = 0; i < wakeSystems.Length; i++)
        {
            ParticleSystem ps = wakeSystems[i];
            if (ps == null) continue;
            var em = ps.emission;
            em.rateOverTimeMultiplier = baseRates[i] * rateMul;
            var main = ps.main;
            main.startSpeedMultiplier = baseSpeeds[i] * speedMul;
        }
    }
}
