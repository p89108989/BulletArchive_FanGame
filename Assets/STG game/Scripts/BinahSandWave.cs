using UnityEngine;

// Binah 尾巴拍地掀起的扇形波沙：duration 秒內波前從頂點往外推到 range，
// 波前掃過、且在扇形角度內的玩家扣一次血。外觀 = 一排排卡通煙團 (STG/ToonDust) 沿著波前排成弧線，
// 越往外越大、最後從內部被「吃掉」消失。面片在 Awake 一次建好，播放中只改位置與 MaterialPropertyBlock
public class BinahSandWave : MonoBehaviour
{
    [Header("Look")]
    [SerializeField, Tooltip("煙團材質 (STG/ToonDust)，留空時沒有外觀 (只有傷害判定)")] private Material puffMaterial;
    [SerializeField, Min(1), Tooltip("弧線上每排幾團")] private int puffsPerRow = 9;
    [SerializeField, Min(1), Tooltip("幾排 (第二排在波前後方)")] private int rows = 2;
    [SerializeField, Min(0f), Tooltip("排與排的間距 (m)")] private float rowSpacing = 5f;
    [SerializeField, Tooltip("煙團大小 (m)：剛掀起 → 推到最遠")] private Vector2 puffSize = new Vector2(5f, 11f);
    [SerializeField, Range(0f, 1f), Tooltip("進度過了多少後開始被吃掉")] private float erodeStart = 0.55f;

    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    private static readonly int ErodeId = Shader.PropertyToID("_Erode");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");
    private static Mesh quadMesh;

    private Transform[] puffs = System.Array.Empty<Transform>();
    private Renderer[] puffRenderers = System.Array.Empty<Renderer>();
    private MaterialPropertyBlock block;
    private Vector3 origin;
    private Vector3 forward;
    private float halfAngle;
    private float range;
    private float duration;
    private int damage;
    private PlayerHealth target;
    private float elapsed;
    private bool hit;

    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        if (puffMaterial == null) return;

        int total = puffsPerRow * rows;
        puffs = new Transform[total];
        puffRenderers = new Renderer[total];
        for (int i = 0; i < total; i++)
        {
            GameObject puff = new GameObject("Puff");
            puff.transform.SetParent(transform, false);
            puff.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            MeshRenderer renderer = puff.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = puffMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            puffs[i] = puff.transform;
            puffRenderers[i] = renderer;
        }
    }

    // waveOrigin = 扇形頂點 (尾巴根部)；waveForward = 扇形中線方向 (只取水平)；angle = 扇形全角 (度)
    public void Begin(Vector3 waveOrigin, Vector3 waveForward, float angle, float waveRange, float waveDuration, int waveDamage, PlayerHealth player)
    {
        Vector3 flat = new Vector3(waveForward.x, 0f, waveForward.z);
        forward = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.forward;
        origin = waveOrigin;
        halfAngle = angle * 0.5f;
        range = Mathf.Max(0.1f, waveRange);
        duration = Mathf.Max(0.01f, waveDuration);
        damage = waveDamage;
        target = player;
        elapsed = 0f;
        hit = false;
        IsPlaying = true;
        for (int i = 0; i < puffs.Length; i++)
        {
            block.Clear();
            block.SetFloat(SeedId, i * 1.37f);
            puffRenderers[i].SetPropertyBlock(block);
        }

        Apply(0f);
    }

    private void Update()
    {
        if (!IsPlaying) return;

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        Apply(progress);
        if (progress < 1f) return;

        IsPlaying = false;
        for (int i = 0; i < puffRenderers.Length; i++) puffRenderers[i].enabled = false;
    }

    private void Apply(float progress)
    {
        // 先快後慢地往外推
        float radius = range * (1f - (1f - progress) * (1f - progress));
        if (!hit) hit = TryHit(radius);

        float size = Mathf.Lerp(puffSize.x, puffSize.y, progress);
        float erode = erodeStart < 1f ? Mathf.Clamp01((progress - erodeStart) / (1f - erodeStart)) : 0f;
        for (int row = 0; row < rows; row++)
        {
            float rowRadius = Mathf.Max(0f, radius - row * rowSpacing);
            for (int i = 0; i < puffsPerRow; i++)
            {
                int index = row * puffsPerRow + i;
                if (index >= puffs.Length) return;

                float t = puffsPerRow > 1 ? (float)i / (puffsPerRow - 1) : 0.5f;
                Vector3 direction = Quaternion.Euler(0f, Mathf.Lerp(-halfAngle, halfAngle, t), 0f) * forward;
                float rowSize = size * (row == 0 ? 1f : 0.8f);
                puffs[index].position = origin + direction * rowRadius + Vector3.up * (rowSize * 0.35f);
                puffs[index].localScale = Vector3.one * rowSize;
                puffRenderers[index].enabled = rowRadius > 0.5f;
                puffRenderers[index].GetPropertyBlock(block);
                block.SetFloat(AlphaId, 1f);
                block.SetFloat(ErodeId, erode);
                puffRenderers[index].SetPropertyBlock(block);
            }
        }
    }

    // 玩家在波前以內、扇形角度內就扣一次血 (衝刺無敵、受傷無敵照常生效)
    private bool TryHit(float radius)
    {
        if (target == null) return false;

        Vector3 offset = target.transform.position - origin;
        offset.y = 0f;
        if (offset.sqrMagnitude > radius * radius) return false;
        if (offset.sqrMagnitude > 0.01f && Vector3.Angle(forward, offset) > halfAngle) return false;

        int before = target.CurrentHealth;
        target.TakeDamage(damage);
        return target.CurrentHealth < before;
    }

    private static Mesh QuadMesh()
    {
        if (quadMesh != null) return quadMesh;

        quadMesh = new Mesh { name = "SandWaveQuad" };
        quadMesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
        quadMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        quadMesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        // 面片在 shader 裡會面向鏡頭，包圍盒給大一點避免被誤判在畫面外
        quadMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
        return quadMesh;
    }
}
