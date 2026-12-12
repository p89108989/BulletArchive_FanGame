using UnityEngine;

// Boss Wakamo 召喚符文 3D 爆發演出控制器 (掛載於 Wakamo_FootLightning.prefab)：
// 還原 BA 泳裝若藻 4 幀爆氣演出：
// 1. 0.0~0.55s：3D 透亮紅白衝擊球罩急速膨脹消散 + 中心純白四角星芒閃光
// 2. 0.05~0.90s：地面柔白半透明氣壓波橫掃擴張
// 3. 0.05~1.45s：地面非對稱濃黑水墨潑濺環 + 8 道 3D 緋紅/濃黑狐火鞭帶向外向上捲騰爆發
// 4. 演出結束後保留柔和循環的緋紅狐火氣焰與飄舞櫻瓣，直到機制結束！
public class WakamoSummonBurst : MonoBehaviour
{
    [SerializeField] private Transform burstDome;
    [SerializeField] private Renderer domeRenderer;
    [SerializeField] private Transform centerStar;
    [SerializeField] private Renderer starRenderer;
    [SerializeField] private Transform windWave;
    [SerializeField] private Renderer windRenderer;
    [SerializeField] private Transform inkSplash;
    [SerializeField] private Renderer inkRenderer;
    [SerializeField] private Transform whipsRoot;
    [SerializeField] private Renderer[] whipRenderers = System.Array.Empty<Renderer>();
    [SerializeField, Min(0.2f)] private float burstDuration = 1.45f;

    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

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

    // 也供編輯器預覽截圖直接指定任意秒數呈現關鍵幀 (0.22s = 球罩＋黑紅鞭、0.48s = 氣壓波＋墨跡＋狐火衝天)
    public void SampleForPreview(float timeSeconds)
    {
        if (block == null) block = new MaterialPropertyBlock();
        elapsed = timeSeconds;
        Apply(timeSeconds);
    }

    private void Apply(float t)
    {
        // 1) 3D 爆發球罩 (0.00 ~ 0.56s)
        if (burstDome != null)
        {
            float p = Mathf.Clamp01(t / 0.56f);
            bool vis = p < 1f;
            if (burstDome.gameObject.activeSelf != vis) burstDome.gameObject.SetActive(vis);
            if (vis)
            {
                float ease = 1f - (1f - p) * (1f - p);
                float sc = Mathf.Lerp(1.6f, 9.6f, ease);
                burstDome.localScale = new Vector3(sc, sc * 0.92f, sc);
                float a = p < 0.35f ? Mathf.SmoothStep(0f, 1f, p / 0.35f) : 1f - Mathf.SmoothStep(0f, 1f, (p - 0.35f) / 0.65f);
                SetShaderParams(domeRenderer, p, a);
            }
        }

        // 2) 中心純白四角星芒閃光 (0.00 ~ 0.38s)
        if (centerStar != null)
        {
            float p = Mathf.Clamp01(t / 0.38f);
            bool vis = p < 1f;
            if (centerStar.gameObject.activeSelf != vis) centerStar.gameObject.SetActive(vis);
            if (vis)
            {
                float sc = p < 0.22f ? Mathf.Lerp(0.5f, 6.2f, p / 0.22f) : Mathf.Lerp(6.2f, 1.2f, (p - 0.22f) / 0.78f);
                centerStar.localScale = Vector3.one * sc;
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, p - 0.30f) / 0.70f);
                SetShaderParams(starRenderer, p, a);
            }
        }

        // 3) 地面柔白氣壓衝擊波 (0.04 ~ 0.92s)
        if (windWave != null)
        {
            float p = Mathf.Clamp01((t - 0.04f) / 0.88f);
            bool vis = t >= 0.04f && p < 1f;
            if (windWave.gameObject.activeSelf != vis) windWave.gameObject.SetActive(vis);
            if (vis)
            {
                float ease = 1f - (1f - p) * (1f - p);
                float sc = Mathf.Lerp(4.5f, 20.5f, ease);
                windWave.localScale = new Vector3(sc, 1f, sc);
                float a = p < 0.2f ? p / 0.2f : 1f - (p - 0.2f) / 0.8f;
                SetShaderParams(windRenderer, p, a);
            }
        }

        // 4) 地面非對稱濃黑水墨潑濺環 (0.04 ~ 1.45s，XZ 平面等比擴張!)
        if (inkSplash != null)
        {
            float p = Mathf.Clamp01((t - 0.04f) / (burstDuration - 0.04f));
            bool vis = t >= 0.04f && p < 1f;
            if (inkSplash.gameObject.activeSelf != vis) inkSplash.gameObject.SetActive(vis);
            if (vis)
            {
                float ease = 1f - Mathf.Pow(1f - p, 2.6f);
                float sc = Mathf.Lerp(6.2f, 16.5f, ease);
                inkSplash.localScale = new Vector3(sc, 1f, sc);
                float a = p < 0.15f ? p / 0.15f : 1f - Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, p - 0.55f) / 0.45f);
                SetShaderParams(inkRenderer, p, a);
            }
        }

        // 5) 3D 緋紅／濃黑捲曲狐火鞭帶 (0.02 ~ 1.45s，每條微幅錯開相位更具張力)
        if (whipsRoot != null)
        {
            float p = Mathf.Clamp01((t - 0.02f) / (burstDuration - 0.02f));
            bool vis = t >= 0.02f && p < 1f;
            if (whipsRoot.gameObject.activeSelf != vis) whipsRoot.gameObject.SetActive(vis);
            if (vis)
            {
                float ease = 1f - (1f - p) * (1f - p);
                float sc = Mathf.Lerp(0.55f, 1.25f, ease);
                whipsRoot.localScale = Vector3.one * sc;
                for (int i = 0; i < whipRenderers.Length; i++)
                {
                    if (whipRenderers[i] == null) continue;
                    float localP = Mathf.Clamp01((p - i * 0.025f) / Mathf.Max(0.1f, 1f - i * 0.025f));
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, localP - 0.65f) / 0.35f);
                    SetShaderParams(whipRenderers[i], localP, a);
                }
            }
        }
    }

    private void SetShaderParams(Renderer r, float progress, float alpha)
    {
        if (r == null) return;
        r.GetPropertyBlock(block);
        block.SetFloat(ProgressId, progress);
        block.SetFloat(AlphaId, alpha);
        r.SetPropertyBlock(block);
    }
}
