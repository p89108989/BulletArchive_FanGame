using UnityEngine;

// 地面的扇形警示 (盾兵的散彈攻擊)：淡色的整塊扇形 + 從頂點往外長的填充 (倒數進度)。
// 扇形網格在 Awake 依角度建好 (半徑 1)，顯示時依攻擊範圍縮放；根物件放在頂點、+Z 朝扇形中線
public class ConeWarning : MonoBehaviour
{
    [SerializeField, Tooltip("整塊扇形的材質 (淡色底)")] private Material areaMaterial;
    [SerializeField, Tooltip("倒數填充的材質")] private Material fillMaterial;
    [SerializeField, Range(1f, 180f), Tooltip("扇形角度 (度)")] private float angle = 30f;
    [SerializeField, Min(2), Tooltip("扇形弧線的分段數")] private int segments = 16;
    [SerializeField, Tooltip("離地高度 (避免跟地板重疊閃爍)")] private float groundOffset = 0.05f;

    private Transform area;
    private Transform fill;

    private void Awake()
    {
        Mesh mesh = BuildFan(angle, segments);
        area = CreatePart("Area", mesh, areaMaterial);
        fill = CreatePart("Fill", mesh, fillMaterial);
        Hide();
    }

    // origin：扇形頂點 (地面高度另外處理)；forward：扇形中線方向 (只取水平)
    public void Show(Vector3 origin, Vector3 forward, float range)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        transform.SetPositionAndRotation(new Vector3(origin.x, origin.y + groundOffset, origin.z), Quaternion.LookRotation(forward.normalized, Vector3.up));
        transform.localScale = new Vector3(range, 1f, range);
        area.gameObject.SetActive(true);
        fill.gameObject.SetActive(true);
        SetProgress(0f);
    }

    public void SetProgress(float progress)
    {
        float scale = Mathf.Max(0.0001f, Mathf.Clamp01(progress));
        fill.localScale = new Vector3(scale, 1f, scale);
    }

    public void Hide()
    {
        if (area != null) area.gameObject.SetActive(false);
        if (fill != null) fill.gameObject.SetActive(false);
    }

    private Transform CreatePart(string partName, Mesh mesh, Material material)
    {
        GameObject go = new GameObject(partName);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go.transform;
    }

    // 半徑 1、平放在 XZ 平面的扇形，頂點在原點、對稱於 +Z
    private static Mesh BuildFan(float angleDegrees, int segmentCount)
    {
        Vector3[] vertices = new Vector3[segmentCount + 2];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[segmentCount * 3];
        vertices[0] = Vector3.zero;
        uvs[0] = new Vector2(0.5f, 0f);
        float half = angleDegrees * 0.5f * Mathf.Deg2Rad;
        for (int i = 0; i <= segmentCount; i++)
        {
            float a = Mathf.Lerp(-half, half, (float)i / segmentCount);
            vertices[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            uvs[i + 1] = new Vector2((float)i / segmentCount, 1f);
        }

        for (int i = 0; i < segmentCount; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }

        Mesh mesh = new Mesh { name = "ConeWarningFan", vertices = vertices, uv = uvs, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
