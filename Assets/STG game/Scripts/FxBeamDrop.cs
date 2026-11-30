using UnityEngine;

// 從天而降的光柱 (醫療箱生成)：上端固定在 height 高，下端在 dropTime 秒內從天上落到地面 (本物件的位置)，
// 停留 holdTime 秒後在 fadeTime 秒內變細消失。用一片只繞垂直軸面向鏡頭的四邊形 (STG/FxSprite 的 Beam 形狀)
public class FxBeamDrop : MonoBehaviour
{
    [SerializeField, Tooltip("光柱材質 (STG/FxSprite，Shape = Beam，Facing = Axial)")] private Material material;
    [SerializeField, Min(1f), Tooltip("光柱上端的高度 (m)")] private float height = 70f;
    [SerializeField, Min(0.1f), Tooltip("光柱粗細 (m)")] private float width = 2.4f;
    [SerializeField, Min(0.01f), Tooltip("落到地面所需時間 (秒)")] private float dropTime = 0.15f;
    [SerializeField, Min(0f), Tooltip("觸地後停留的時間 (秒)")] private float holdTime = 0.2f;
    [SerializeField, Min(0.01f), Tooltip("變細消失的時間 (秒)")] private float fadeTime = 0.2f;
    [SerializeField, Min(0.01f), Tooltip("播放速度 (0.5 = 整段慢一倍)")] private float playbackSpeed = 1f;

    private Transform beam;
    private float time;

    // 光柱下端離地多高 (0 = 已觸地)
    public float BottomHeight { get; private set; }

    private void Awake()
    {
        GameObject go = new GameObject("Beam");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = FxSpriteBurst.QuadMesh();
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        beam = go.transform;
    }

    private void OnEnable()
    {
        time = 0f;
        Apply();
    }

    private void Update()
    {
        time += Time.deltaTime * playbackSpeed;
        Apply();
    }

    private void Apply()
    {
        // 加速落下 (t²)：一開始慢、觸地前最快
        float drop = Mathf.Clamp01(time / dropTime);
        BottomHeight = height * (1f - drop * drop);
        float fade = Mathf.Clamp01((time - dropTime - holdTime) / fadeTime);
        bool visible = fade < 1f;
        if (beam.gameObject.activeSelf != visible) beam.gameObject.SetActive(visible);
        if (!visible) return;

        float length = Mathf.Max(0.01f, height - BottomHeight);
        beam.localPosition = Vector3.up * (BottomHeight + length * 0.5f);
        beam.localScale = new Vector3(width * (1f - fade), length, 1f);
    }
}
