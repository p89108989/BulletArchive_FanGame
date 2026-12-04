using UnityEngine;

// Toki 從外骨骼裝甲變回時留在原地的空殼 (原作 FX_CH0187_FormRelease_Machine)：
// 照原作動作滑開 (Toki 從裡面跳下來)，fadeStart 起淡出 (原作在這時開始 dither 消失)，lifetime 後移除。
// 生成後不跟著角色，掛在 PlayerArmorForm 的 releaseShellPrefab
public class ReleasedArmorShell : MonoBehaviour
{
    [SerializeField, Tooltip("動作作用的物件 (網格那層)")] private Transform shell;
    [SerializeField, Tooltip("空殼的動作 (BA 的 CH0187_FormRelease_Machine，只動 shell 本身)")] private AnimationClip motion;
    [SerializeField, Tooltip("淡出的網格 (材質要是透明模式)")] private Renderer[] renderers = System.Array.Empty<Renderer>();
    [SerializeField, Tooltip("材質的顏色屬性 (glTF 材質 = baseColorFactor，URP Lit = _BaseColor)")] private string colorProperty = "baseColorFactor";
    [SerializeField, Min(0f), Tooltip("幾秒後開始淡出 (原作 0.57 秒)")] private float fadeStart = 0.57f;
    [SerializeField, Min(0.01f), Tooltip("幾秒後完全消失並移除 (原作 1.5 秒)")] private float lifetime = 1.5f;

    private MaterialPropertyBlock block;
    private Color[] baseColors;
    private int colorId;
    private float elapsed;

    // 目前的不透明度 (1 = 實體)
    public float Alpha { get; private set; } = 1f;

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

    private void OnEnable()
    {
        elapsed = 0f;
        Apply();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        Apply();
    }

    private void Apply()
    {
        if (shell != null && motion != null) motion.SampleAnimation(shell.gameObject, Mathf.Min(elapsed, motion.length));

        float alpha = 1f - Mathf.Clamp01((elapsed - fadeStart) / Mathf.Max(0.01f, lifetime - fadeStart));
        if (Mathf.Approximately(alpha, Alpha) && elapsed > 0f) return;

        Alpha = alpha;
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
