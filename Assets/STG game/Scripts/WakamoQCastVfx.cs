using UnityEngine;

// Wakamo Q 技能「亂れ散る花吹雪」施放專屬演出控制器 (掛載於 Wakamo_QCastFx.prefab)：
// 還原參考影片 5 段和風水墨櫻花施放節奏：
// 1. 0.00~0.28s：純白粉光爆發球閃現
// 2. 0.04~1.85s：腳下漆黑水墨影池擴開 + 背後扭曲水墨金邊櫻花樹枝迅速向上伸展
// 3. 0.20~2.00s：枝梢綻放發光五瓣粉白櫻花與飄散櫻瓣
// 4. 0.36~0.85s：前方緋紅彎月斬弧閃現 + 濃墨賽璐珞煙團散開
public class WakamoQCastVfx : MonoBehaviour
{
    [SerializeField] private Transform flashSphere;
    [SerializeField] private Renderer flashRenderer;
    [SerializeField] private Transform shadowPool;
    [SerializeField] private Renderer shadowRenderer;
    [SerializeField] private Renderer[] branchRenderers = System.Array.Empty<Renderer>();
    [SerializeField] private Transform crescentArc;
    [SerializeField] private Renderer crescentRenderer;
    [SerializeField, Min(0.5f)] private float totalDuration = 2.1f;

    private static readonly int GrowId = Shader.PropertyToID("_Grow");
    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    private static readonly int ProgressId = Shader.PropertyToID("_Progress");

    private MaterialPropertyBlock block;
    private float elapsed;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        elapsed = 0f;
        Apply(0f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        Apply(elapsed);
    }

    public void SampleForPreview(float timeSeconds)
    {
        if (block == null) block = new MaterialPropertyBlock();
        elapsed = timeSeconds;
        Apply(timeSeconds);
    }

    private void Apply(float t)
    {
        // 1) 初瞬純白粉光爆發球 (0.00 ~ 0.28s)
        if (flashSphere != null)
        {
            float p = Mathf.Clamp01(t / 0.28f);
            bool vis = p < 1f;
            if (flashSphere.gameObject.activeSelf != vis) flashSphere.gameObject.SetActive(vis);
            if (vis)
            {
                float sc = Mathf.Lerp(2.0f, 11.5f, 1f - (1f - p) * (1f - p));
                flashSphere.localScale = Vector3.one * sc;
                float a = p < 0.25f ? p / 0.25f : 1f - Mathf.SmoothStep(0f, 1f, (p - 0.25f) / 0.75f);
                SetAlpha(flashRenderer, a, p);
            }
        }

        // 2) 腳下濃黑水墨影池 (0.04 ~ 1.85s)
        if (shadowPool != null)
        {
            float p = Mathf.Clamp01((t - 0.04f) / 1.80f);
            bool vis = t >= 0.04f && p < 1f;
            if (shadowPool.gameObject.activeSelf != vis) shadowPool.gameObject.SetActive(vis);
            if (vis)
            {
                float grow = Mathf.Clamp01(t / 0.24f);
                float sc = Mathf.Lerp(2.0f, 9.5f, 1f - (1f - grow) * (1f - grow));
                shadowPool.localScale = new Vector3(sc, 1f, sc);
                float a = p > 0.72f ? 1f - Mathf.SmoothStep(0f, 1f, (p - 0.72f) / 0.28f) : 0.92f;
                SetAlpha(shadowRenderer, a, p * 0.45f);
            }
        }

        // 3) 背後漆黑金邊水墨櫻花樹枝 (0.06s 起迅速向上長出，1.45~2.0s 淡出)
        float branchGrow = Mathf.Clamp01((t - 0.06f) / 0.28f);
        branchGrow = 1f - (1f - branchGrow) * (1f - branchGrow);
        float branchAlpha = t < 0.06f ? 0f : (t < 1.40f ? 1f : 1f - Mathf.Clamp01((t - 1.40f) / 0.55f));
        for (int i = 0; i < branchRenderers.Length; i++)
        {
            Renderer r = branchRenderers[i];
            if (r == null) continue;
            bool vis = branchAlpha > 0.005f;
            if (r.gameObject.activeSelf != vis) r.gameObject.SetActive(vis);
            if (vis)
            {
                r.GetPropertyBlock(block);
                block.SetFloat(GrowId, branchGrow);
                block.SetFloat(AlphaId, branchAlpha);
                r.SetPropertyBlock(block);
            }
        }

        // 4) 前方緋紅彎月斬弧 (0.34 ~ 0.88s)
        if (crescentArc != null)
        {
            float p = Mathf.Clamp01((t - 0.34f) / 0.54f);
            bool vis = t >= 0.34f && p < 1f;
            if (crescentArc.gameObject.activeSelf != vis) crescentArc.gameObject.SetActive(vis);
            if (vis)
            {
                float ease = 1f - (1f - p) * (1f - p);
                float sc = Mathf.Lerp(2.8f, 8.2f, ease);
                crescentArc.localScale = Vector3.one * sc;
                crescentArc.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-35f, 45f, ease));
                float a = p < 0.18f ? p / 0.18f : 1f - Mathf.SmoothStep(0f, 1f, (p - 0.18f) / 0.82f);
                SetAlpha(crescentRenderer, a, p);
            }
        }
    }

    private void SetAlpha(Renderer r, float alpha, float progress)
    {
        if (r == null) return;
        r.GetPropertyBlock(block);
        block.SetFloat(AlphaId, alpha);
        block.SetFloat(ProgressId, progress);
        r.SetPropertyBlock(block);
    }
}
