using UnityEngine;

// 地面環形 (甜甜圈) 警示：標出內外半徑之間的危險範圍，倒數時填充由內圈往外擴張。
// 網格在第一次顯示時建好，之後只更新頂點，不會每幀產生垃圾
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GroundRingWarning : MonoBehaviour
{
    [SerializeField, Range(16, 256), Tooltip("圓周切幾段 (越多越圓)")] private int segments = 96;
    [SerializeField, Tooltip("倒數填充 (同樣的環形，另一個材質)；留空就只顯示範圍")] private MeshFilter fill;
    [SerializeField, Tooltip("警示離地高度，避免與地板 Z-fighting")] private float heightAboveGround = 0.05f;

    private Mesh outlineMesh;
    private Mesh fillMesh;
    private Vector3[] vertices;
    private float innerRadius;
    private float outerRadius;

    public void Show(Vector3 center, float inner, float outer)
    {
        innerRadius = inner;
        outerRadius = outer;
        gameObject.SetActive(true);
        transform.SetPositionAndRotation(center + Vector3.up * heightAboveGround, Quaternion.identity);

        if (outlineMesh == null)
        {
            outlineMesh = CreateMesh("RingWarning");
            GetComponent<MeshFilter>().sharedMesh = outlineMesh;
        }
        UpdateMesh(outlineMesh, innerRadius, outerRadius);

        if (fill != null && fillMesh == null)
        {
            fillMesh = CreateMesh("RingWarningFill");
            fill.sharedMesh = fillMesh;
        }
        SetProgress(0f);
    }

    // 倒數進度 0~1
    public void SetProgress(float progress)
    {
        if (fillMesh == null) return;

        UpdateMesh(fillMesh, innerRadius, Mathf.Lerp(innerRadius, outerRadius, Mathf.Clamp01(progress)));
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (outlineMesh != null) Destroy(outlineMesh);
        if (fillMesh != null) Destroy(fillMesh);
    }

    private Mesh CreateMesh(string meshName)
    {
        if (vertices == null) vertices = new Vector3[(segments + 1) * 2];

        Mesh mesh = new Mesh { name = meshName };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        // 警示材質用圓形貼圖 (中心實心、角落透明)：UV 全部指到貼圖正中央，環形才看得到
        Vector2[] uv = new Vector2[vertices.Length];
        for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f);
        mesh.uv = uv;

        int[] triangles = new int[segments * 6];
        for (int i = 0; i < segments; i++)
        {
            int v = i * 2;
            int t = i * 6;
            triangles[t] = v;
            triangles[t + 1] = v + 2;
            triangles[t + 2] = v + 1;
            triangles[t + 3] = v + 1;
            triangles[t + 4] = v + 2;
            triangles[t + 5] = v + 3;
        }
        mesh.triangles = triangles;
        return mesh;
    }

    private void UpdateMesh(Mesh mesh, float inner, float outer)
    {
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            vertices[i * 2] = new Vector3(x * inner, 0f, z * inner);
            vertices[i * 2 + 1] = new Vector3(x * outer, 0f, z * outer);
        }
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
    }
}
