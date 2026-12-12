using UnityEngine;
using VolumetricLines;

// 雷射光束的外觀：VolumetricLines 光束 + 槍口光暈 + 命中點火花。
// 根物件需放在世界原點、不掛在角色底下，光束端點直接以世界座標設定
public class LaserBeamVisual : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("光束本體 (VolumetricLines 光劍材質)")] private VolumetricLineBehavior line;
    [SerializeField, Tooltip("槍口光暈，放在光束起點")] private ParticleSystem muzzleParticles;
    [SerializeField, Tooltip("命中點特效，只在打中敵人時播放")] private ParticleSystem impactParticles;
    [SerializeField, Tooltip("需要跟著光束變色的粒子")] private ParticleSystem[] tintedParticles;

    [Header("Anime Beam Upgrade (Optional)")]
    [SerializeField, Tooltip("日系動畫 HDR 光束本體 (沿 +Z 長度 1 的光管)")] private Transform animeCoreBeam;
    [SerializeField, Tooltip("日系動畫外層電漿絲帶光管 (沿 +Z 長度 1)")] private Transform animeSheathBeam;
    [SerializeField, Tooltip("槍口高能動畫星芒球")] private Transform animeMuzzleFlare;
    [SerializeField, Tooltip("命中點高能動畫爆裂星芒")] private Transform animeImpactFlare;

    private static readonly int CoreColorId = Shader.PropertyToID("_CoreColor");
    private static readonly int MidColorId = Shader.PropertyToID("_MidColor");
    private static readonly int OuterColorId = Shader.PropertyToID("_OuterColor");
    private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
    private static readonly int AccentColorId = Shader.PropertyToID("_AccentColor");

    private MaterialPropertyBlock beamBlock;
    private Renderer[] coreRenderers = System.Array.Empty<Renderer>();
    private Renderer[] sheathRenderers = System.Array.Empty<Renderer>();
    private Renderer[] flareRenderers = System.Array.Empty<Renderer>();

    private const int LineVertexCount = 8;
    private const float MinBeamLength = 0.01f;

    // 光束 Mesh 的頂點/法線緩衝區重複使用：VolumetricLines 的 SetStartAndEndPoints 每次呼叫都會 new 兩個陣列，
    // 雷射按住時每幀更新會持續產生 GC，所以改由這裡直接寫入同樣排列的頂點資料
    private readonly Vector3[] linePositions = new Vector3[LineVertexCount];
    private readonly Vector3[] lineOthers = new Vector3[LineVertexCount];
    private MeshFilter lineMeshFilter;
    private Color currentColor;
    private float currentWidth;
    private bool isVisible;

    private void Awake()
    {
        if (RequiredReference.IsMissing(line, nameof(line), this)) return;
        if (RequiredReference.IsMissing(muzzleParticles, nameof(muzzleParticles), this)) return;
        if (RequiredReference.IsMissing(impactParticles, nameof(impactParticles), this)) return;

        lineMeshFilter = line.GetComponent<MeshFilter>();
        beamBlock = new MaterialPropertyBlock();
        coreRenderers = animeCoreBeam != null ? animeCoreBeam.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
        sheathRenderers = animeSheathBeam != null ? animeSheathBeam.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
        var flares = new System.Collections.Generic.List<Renderer>();
        if (animeMuzzleFlare != null) flares.AddRange(animeMuzzleFlare.GetComponentsInChildren<Renderer>(true));
        if (animeImpactFlare != null) flares.AddRange(animeImpactFlare.GetComponentsInChildren<Renderer>(true));
        flareRenderers = flares.ToArray();
        Hide();
    }

    // 每幀更新光束位置；顏色/寬度只在改變時才寫入材質，避免每幀設定材質參數
    public void Show(Vector3 start, Vector3 end, Color color, float width, bool showImpact)
    {
        if (!isVisible)
        {
            line.gameObject.SetActive(true);
            if (animeCoreBeam != null) animeCoreBeam.gameObject.SetActive(true);
            if (animeSheathBeam != null) animeSheathBeam.gameObject.SetActive(true);
            if (animeMuzzleFlare != null) animeMuzzleFlare.gameObject.SetActive(true);
            muzzleParticles.Play(true);
            isVisible = true;
        }

        if (color != currentColor) ApplyColor(color);
        if (!Mathf.Approximately(width, currentWidth))
        {
            line.LineWidth = animeCoreBeam != null ? width * 0.24f : width;
            currentWidth = width;
        }

        WriteLineEndpoints(line.transform.InverseTransformPoint(start), line.transform.InverseTransformPoint(end), width);
        muzzleParticles.transform.position = start;

        // 纖細俐落的手槍雷射比例：細白芯 + 緊貼翡翠光鞘 + 精巧科技槍口環，絕不笨重像大砲
        Vector3 dir = end - start;
        float len = dir.magnitude;
        if (len > MinBeamLength)
        {
            Quaternion rot = Quaternion.LookRotation(dir / len, Vector3.up);
            if (animeCoreBeam != null)
            {
                animeCoreBeam.SetPositionAndRotation(start, rot);
                animeCoreBeam.localScale = new Vector3(width * 0.21f, width * 0.21f, len);
            }
            if (animeSheathBeam != null)
            {
                animeSheathBeam.SetPositionAndRotation(start, rot);
                animeSheathBeam.localScale = new Vector3(width * 0.40f, width * 0.40f, len);
            }
            if (animeMuzzleFlare != null)
            {
                animeMuzzleFlare.SetPositionAndRotation(start, rot);
                float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 42f);
                animeMuzzleFlare.localScale = Vector3.one * (width * 0.48f * pulse);
            }
        }
        if (animeImpactFlare != null)
        {
            if (animeImpactFlare.gameObject.activeSelf != showImpact) animeImpactFlare.gameObject.SetActive(showImpact);
            if (showImpact)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 48f);
                animeImpactFlare.position = end;
                if (len > MinBeamLength) animeImpactFlare.rotation = Quaternion.LookRotation(-dir / len, Vector3.up);
                animeImpactFlare.localScale = Vector3.one * (width * 0.56f * pulse);
            }
        }

        // 貼著敵人開火時長度可能為 0，此時沿用上一幀的朝向，避免 LookRotation 收到零向量
        Vector3 back = start - end;
        if (back.sqrMagnitude > MinBeamLength * MinBeamLength) impactParticles.transform.SetPositionAndRotation(end, Quaternion.LookRotation(back, Vector3.up));
        else impactParticles.transform.position = end;

        if (showImpact && !impactParticles.isEmitting) impactParticles.Play(true);
        else if (!showImpact && impactParticles.isEmitting) impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    // 與 VolumetricLineBehavior.SetStartAndEndPoints 相同的頂點排列 (前 4 個為起點、後 4 個為終點，法線欄位存另一端點)，
    // 但重複使用陣列且自行設定 bounds；光束物件第一次 Start 前 Mesh 尚未建立，那一幀交給原本的方法處理
    private void WriteLineEndpoints(Vector3 localStart, Vector3 localEnd, float width)
    {
        Mesh mesh = lineMeshFilter.sharedMesh;
        if (mesh == null)
        {
            line.SetStartAndEndPoints(localStart, localEnd);
            return;
        }

        for (int i = 0; i < LineVertexCount; i++)
        {
            bool isStart = i < LineVertexCount / 2;
            linePositions[i] = isStart ? localStart : localEnd;
            lineOthers[i] = isStart ? localEnd : localStart;
        }
        mesh.vertices = linePositions;
        mesh.normals = lineOthers;

        Bounds bounds = new Bounds(localStart, Vector3.zero);
        bounds.Encapsulate(localEnd);
        bounds.Expand(width);
        mesh.bounds = bounds;

        // VolumetricLineBehavior 會在 transform.hasChanged 時用它記錄的舊端點重算 bounds，清掉旗標避免覆蓋上面的結果
        line.transform.hasChanged = false;
    }

    public void Hide()
    {
        line.gameObject.SetActive(false);
        if (animeCoreBeam != null) animeCoreBeam.gameObject.SetActive(false);
        if (animeSheathBeam != null) animeSheathBeam.gameObject.SetActive(false);
        if (animeMuzzleFlare != null) animeMuzzleFlare.gameObject.SetActive(false);
        if (animeImpactFlare != null) animeImpactFlare.gameObject.SetActive(false);
        muzzleParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        isVisible = false;
    }

    private void ApplyColor(Color color)
    {
        currentColor = color;
        line.LineColor = color;
        for (int i = 0; i < tintedParticles.Length; i++)
        {
            ParticleSystem.MainModule main = tintedParticles[i].main;
            main.startColor = color;
        }

        if (beamBlock == null) return;
        Color coreHdr = Color.Lerp(Color.white, color, 0.20f) * 3.4f;
        coreHdr.a = 1f;
        Color midHdr = new Color(color.r * 2.4f, color.g * 2.6f, color.b * 2.4f, 1f);
        Color outerHdr = new Color(color.r * 1.35f, color.g * 1.75f, color.b * 1.65f, 1f);
        Color accentHdr = Color.Lerp(midHdr, Color.white * 2.5f, 0.25f);
        accentHdr.a = 1f;

        ApplyBeamBlock(coreRenderers, coreHdr, midHdr, outerHdr, false);
        ApplyBeamBlock(sheathRenderers, accentHdr, midHdr * 0.9f, outerHdr * 0.85f, false);
        ApplyBeamBlock(flareRenderers, coreHdr, midHdr, outerHdr, true);
    }

    private void ApplyBeamBlock(Renderer[] renderers, Color c0, Color c1, Color c2, bool isFlare)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].GetPropertyBlock(beamBlock);
            beamBlock.SetColor(CoreColorId, c0);
            if (isFlare)
            {
                beamBlock.SetColor(RimColorId, c1);
                beamBlock.SetColor(AccentColorId, c2);
            }
            else
            {
                beamBlock.SetColor(MidColorId, c1);
                beamBlock.SetColor(OuterColorId, c2);
            }
            renderers[i].SetPropertyBlock(beamBlock);
        }
    }
}
