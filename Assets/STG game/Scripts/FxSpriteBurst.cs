using UnityEngine;

// 一次性的小特效 (醫療箱落地的星星、火花、煙團、光環；撿起時的綠光…)：
// 啟用時從頭播放，每組 FxEmitter 依自己的延遲冒出、移動、變大變小、淡出 (煙團被吃掉)，
// 全部播完後停用或刪除自己。面片在 Awake 一次建好，播放中只改位置與 MaterialPropertyBlock，不產生 GC
public class FxSpriteBurst : MonoBehaviour
{
    public enum Finish
    {
        Disable,
        Destroy,
    }

    [SerializeField, Tooltip("各組面片")] private FxEmitter[] emitters = System.Array.Empty<FxEmitter>();
    [SerializeField, Tooltip("播完後：停用 (之後可再啟用重播) 或刪除整個物件")] private Finish finish = Finish.Disable;
    [SerializeField, Min(0.01f), Tooltip("播放速度 (0.5 = 整段慢一倍：延遲、壽命、移動都放慢)")] private float playbackSpeed = 1f;

    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    private static readonly int SpinId = Shader.PropertyToID("_Spin");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int ErodeId = Shader.PropertyToID("_Erode");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");
    private static Mesh quadMesh;

    private struct Part
    {
        public int emitter;
        public Transform transform;
        public Renderer renderer;
        public Vector3 direction;
        public float radius;
        public float outward;
        public float upward;
        public float size;
        public float spin;
        public float seed;
        public Color color;
    }

    private Part[] parts = System.Array.Empty<Part>();
    private MaterialPropertyBlock block;
    private float time;
    private float duration;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        int total = 0;
        for (int i = 0; i < emitters.Length; i++) total += emitters[i] != null ? emitters[i].Count : 0;

        parts = new Part[total];
        int index = 0;
        for (int e = 0; e < emitters.Length; e++)
        {
            FxEmitter emitter = emitters[e];
            if (emitter == null) continue;

            duration = Mathf.Max(duration, emitter.Delay + emitter.Lifetime);
            for (int i = 0; i < emitter.Count; i++) parts[index++] = CreatePart(e, emitter, i);
        }
    }

    private Part CreatePart(int emitterIndex, FxEmitter emitter, int index)
    {
        GameObject go = new GameObject("Fx_" + emitterIndex + "_" + index);
        go.transform.SetParent(transform, false);
        if (emitter.FlatOnGround) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = emitter.Material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        go.SetActive(false);
        return new Part { emitter = emitterIndex, transform = go.transform, renderer = renderer };
    }

    // 每次啟用都從頭播放 (方向、速度、大小重新隨機)
    private void OnEnable()
    {
        time = 0f;
        for (int i = 0; i < parts.Length; i++) Randomize(ref parts[i], emitters[parts[i].emitter], i);
    }

    private void Randomize(ref Part part, FxEmitter emitter, int index)
    {
        // 水平方向平均分佈再加一點隨機，避免擠在同一邊
        float angle = (index + Random.Range(-0.35f, 0.35f)) / Mathf.Max(1, emitter.Count) * Mathf.PI * 2f;
        part.direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        part.radius = Random.Range(emitter.StartRadius.x, emitter.StartRadius.y);
        part.outward = Random.Range(emitter.OutwardSpeed.x, emitter.OutwardSpeed.y);
        part.upward = Random.Range(emitter.UpwardSpeed.x, emitter.UpwardSpeed.y);
        part.size = Random.Range(emitter.StartSize.x, emitter.StartSize.y);
        part.spin = emitter.SpinSpeed * Mathf.Deg2Rad * (Random.value < 0.5f ? -1f : 1f);
        part.seed = Random.Range(0f, 100f);
        part.color = Color.Lerp(emitter.ColorA, emitter.ColorB, Random.value);
        part.transform.gameObject.SetActive(false);
    }

    private void Update()
    {
        time += Time.deltaTime * playbackSpeed;
        for (int i = 0; i < parts.Length; i++) UpdatePart(ref parts[i], emitters[parts[i].emitter]);
        if (time < duration) return;

        if (finish == Finish.Destroy) Destroy(gameObject);
        else gameObject.SetActive(false);
    }

    private void UpdatePart(ref Part part, FxEmitter emitter)
    {
        float age = time - emitter.Delay;
        bool alive = age >= 0f && age < emitter.Lifetime;
        if (part.transform.gameObject.activeSelf != alive) part.transform.gameObject.SetActive(alive);
        if (!alive) return;

        float life = age / emitter.Lifetime;
        // 往外的速度依 drag 衰減 (積分後的位移)；往上受重力
        float outward = emitter.Drag > 0f ? part.outward * (1f - Mathf.Exp(-emitter.Drag * age)) / emitter.Drag : part.outward * age;
        float up = emitter.StartHeight + part.upward * age - 0.5f * emitter.Gravity * age * age;
        part.transform.localPosition = part.direction * (part.radius + outward) + Vector3.up * up;

        float pop = emitter.PopTime > 0f ? Mathf.Clamp01(age / emitter.PopTime) : 1f;
        float size = part.size * Mathf.Lerp(1f, emitter.EndScale, 1f - (1f - life) * (1f - life)) * (1f - (1f - pop) * (1f - pop));
        part.transform.localScale = new Vector3(size, size, size);

        float alpha = life < emitter.FadeStart ? 1f : 1f - Mathf.InverseLerp(emitter.FadeStart, 1f, life);
        float erode = emitter.ErodeStart < 1f ? Mathf.InverseLerp(emitter.ErodeStart, 1f, life) : 0f;
        part.renderer.GetPropertyBlock(block);
        block.SetFloat(AlphaId, alpha);
        block.SetFloat(SpinId, part.spin * age);
        block.SetColor(ColorId, part.color);
        block.SetFloat(ErodeId, erode);
        block.SetFloat(SeedId, part.seed);
        part.renderer.SetPropertyBlock(block);
    }

    // 共用的 1×1 四邊形 (中心在原點，UV 0~1)
    public static Mesh QuadMesh()
    {
        if (quadMesh != null) return quadMesh;

        quadMesh = new Mesh { name = "FxQuad" };
        quadMesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
        quadMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        quadMesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        quadMesh.RecalculateBounds();
        // 面片在 shader 裡會面向鏡頭或放大，包圍盒給大一點避免被誤判在畫面外
        quadMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
        return quadMesh;
    }
}
