using UnityEngine;

// 氣墊船 ex01 的電網 (使用者 2026-12-11)：落地的電球 (節點) 依序和相鄰的連成一圈電線，把玩家圍在裡面，
// 節點慢慢往玩家靠近 (圈越縮越小)；玩家碰到電線定時扣血。節點可以被打掉，打掉後連著它的兩條線就斷了 (開出缺口)。
// 時間到電網和剩下的節點一起消失。判定用水平距離，電線不需要碰撞體
public class HoverShipElectricNet : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField, Min(0.1f), Tooltip("電網存在多久 (秒)")] private float duration = 5f;
    [SerializeField, Min(0f), Tooltip("節點往玩家靠近的速度 (m/s)")] private float creepSpeed = 3f;
    [SerializeField, Min(0f), Tooltip("節點離玩家這麼近 (m) 就不再靠近")] private float stopDistance = 6f;

    [Header("Damage")]
    [SerializeField, Min(0.1f), Tooltip("離電線多近 (m，水平) 算碰到")] private float lineHalfWidth = 2.2f;
    [SerializeField, Min(0.05f), Tooltip("碰到電線時每隔幾秒扣一次血")] private float tickInterval = 0.5f;
    [SerializeField, Min(1), Tooltip("每次扣多少血")] private int damagePerTick = 1;

    [Header("Visuals")]
    [SerializeField, Tooltip("電線材質，可留空")] private Material lineMaterial;
    [SerializeField, Tooltip("電線顏色")] private Color lineColor = new Color(1f, 0.15f, 0.1f, 1f);
    [SerializeField, Min(0.05f), Tooltip("電線粗細 (m)")] private float lineWidth = 1.2f;
    [SerializeField, Min(0f), Tooltip("電線離地高度 (m)")] private float lineHeight = 2f;
    [SerializeField, Range(2, 32), Tooltip("每條電線幾個折點 (越多越鋸齒)")] private int pointsPerLine = 10;
    [SerializeField, Min(0f), Tooltip("折點左右亂跳的幅度 (m)")] private float jitter = 0.9f;
    [SerializeField, Min(0.01f), Tooltip("每隔幾秒重新亂跳一次")] private float jitterInterval = 0.06f;
    [SerializeField, Tooltip("節點被打掉時的爆炸特效，可留空")] private GameObject breakEffectPrefab;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久 (秒)")] private float breakEffectLifetime = 2f;

    [Header("Sound")]
    [SerializeField, Tooltip("電網張開期間一直響的電流聲 (同物件上的 LoopingSound)，可留空")] private LoopingSound hum;
    [SerializeField, Tooltip("節點被打掉時的爆炸聲")] private SoundEffect breakSound = new SoundEffect();

    private EnemyHealth[] nodes;
    private bool[] alive;
    private LineRenderer[] lines;
    private Vector3[] linePoints;
    private PlayerHealth player;
    private Vector3 previousPlayerPosition;
    private float age;
    private float nextTick;
    private float nextJitter;
    private bool begun;

    public int NodeCount => nodes != null ? nodes.Length : 0;

    // 兩端節點都還在的電線數
    public int IntactLinks
    {
        get
        {
            int count = 0;
            for (int i = 0; i < NodeCount; i++)
            {
                if (LinkIntact(i)) count++;
            }
            return count;
        }
    }

    public EnemyHealth Node(int index) => nodes[index];

    // 節點依順序相鄰相連，最後一顆接回第一顆
    public void Begin(EnemyHealth[] netNodes, PlayerHealth target)
    {
        nodes = netNodes;
        player = target;
        alive = new bool[nodes.Length];
        lines = new LineRenderer[nodes.Length];
        linePoints = new Vector3[pointsPerLine];
        for (int i = 0; i < nodes.Length; i++)
        {
            alive[i] = nodes[i] != null;
            if (alive[i])
            {
                int index = i;
                nodes[i].OnDied += () => BreakNode(index);
            }
            lines[i] = CreateLine(i);
        }

        age = 0f;
        // 張開當下即可判定傷害，不再等待第一個 tickInterval
        nextTick = 0f;
        nextJitter = 0f;
        previousPlayerPosition = player != null ? player.transform.position : Vector3.zero;
        begun = true;
        if (hum != null) hum.SetPlaying(true);
        RefreshLines(true);
    }

    // 點 (水平) 是否碰到任何一條還連著的電線
    public bool Touches(Vector3 point)
    {
        for (int i = 0; i < NodeCount; i++)
        {
            if (!LinkIntact(i)) continue;
            if (DistanceToSegment(point, nodes[i].transform.position, nodes[Next(i)].transform.position) <= lineHalfWidth) return true;
        }
        return false;
    }

    // 玩家本幀移動路徑 (from -> to，水平) 是否碰到或穿越任何一條還連著的電線
    public bool Crosses(Vector3 from, Vector3 to)
    {
        Vector2 p1 = new Vector2(from.x, from.z);
        Vector2 p2 = new Vector2(to.x, to.z);
        for (int i = 0; i < NodeCount; i++)
        {
            if (!LinkIntact(i)) continue;
            Vector3 a = nodes[i].transform.position;
            Vector3 b = nodes[Next(i)].transform.position;
            if (SegmentToSegmentDistance(p1, p2, new Vector2(a.x, a.z), new Vector2(b.x, b.z)) <= lineHalfWidth) return true;
        }
        return false;
    }

    // 點 (水平) 是否在節點圍成的多邊形裡 (含被打掉的節點的位置，看的是原本圍的範圍)
    public bool Surrounds(Vector3 point)
    {
        bool inside = false;
        for (int i = 0, j = NodeCount - 1; i < NodeCount; j = i++)
        {
            if (nodes[i] == null || nodes[j] == null) continue;
            Vector3 a = nodes[i].transform.position;
            Vector3 b = nodes[j].transform.position;
            if ((a.z > point.z) != (b.z > point.z) && point.x < (b.x - a.x) * (point.z - a.z) / (b.z - a.z) + a.x) inside = !inside;
        }
        return inside;
    }

    private void Update()
    {
        if (!begun) return;

        age += Time.deltaTime;
        if (age >= duration)
        {
            Finish();
            return;
        }

        Creep();
        // 每幀持續偵測接觸與穿越路徑，避免玩家高速走過電線時剛好閃過固定 0.5 秒取樣點
        if (player != null)
        {
            Vector3 currentPos = player.transform.position;
            bool hit = Touches(currentPos) || Crosses(previousPlayerPosition, currentPos);
            previousPlayerPosition = currentPos;
            if (hit && age >= nextTick && !player.IsInvincible)
            {
                player.TakeDamage(damagePerTick);
                nextTick = age + tickInterval;
            }
        }

        bool rejitter = age >= nextJitter;
        if (rejitter) nextJitter = age + jitterInterval;
        RefreshLines(rejitter);
    }

    private void Creep()
    {
        if (player == null || creepSpeed <= 0f) return;

        Vector3 target = player.transform.position;
        for (int i = 0; i < NodeCount; i++)
        {
            if (!alive[i]) continue;
            Transform node = nodes[i].transform;
            Vector3 offset = target - node.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= stopDistance) continue;
            float step = Mathf.Min(creepSpeed * Time.deltaTime, distance - stopDistance);
            node.position += offset / distance * step;
        }
    }

    private void BreakNode(int index)
    {
        if (!alive[index]) return;

        alive[index] = false;
        breakSound.Play();
        EnemyHealth node = nodes[index];
        if (breakEffectPrefab != null)
        {
            GameObject effect = Instantiate(breakEffectPrefab, node.transform.position, Quaternion.identity);
            effect.SetActive(true);
            Destroy(effect, breakEffectLifetime);
        }
        Destroy(node.gameObject);
        RefreshLines(true);
    }

    private void Finish()
    {
        begun = false;
        if (hum != null) hum.SetPlaying(false);
        for (int i = 0; i < NodeCount; i++)
        {
            if (alive[i] && nodes[i] != null) Destroy(nodes[i].gameObject);
        }
        Destroy(gameObject);
    }

    private bool LinkIntact(int index) => NodeCount > 1 && alive[index] && alive[Next(index)] && nodes[index] != null && nodes[Next(index)] != null;

    private int Next(int index) => (index + 1) % NodeCount;

    private LineRenderer CreateLine(int index)
    {
        GameObject go = new GameObject("Line_" + index);
        go.transform.SetParent(transform, false);
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = pointsPerLine;
        line.widthMultiplier = lineWidth;
        line.startColor = lineColor;
        line.endColor = lineColor;
        line.numCapVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        if (lineMaterial != null) line.sharedMaterial = lineMaterial;
        return line;
    }

    // 斷掉的線隱藏；連著的線沿兩節點拉直，中間的折點左右亂跳 (每 jitterInterval 秒重畫一次，節點移動也是這時跟上)
    private void RefreshLines(bool rejitter)
    {
        for (int i = 0; i < NodeCount; i++)
        {
            LineRenderer line = lines[i];
            bool intact = LinkIntact(i);
            if (line.enabled != intact) line.enabled = intact;
            if (!intact || !rejitter) continue;

            Vector3 a = nodes[i].transform.position + Vector3.up * lineHeight;
            Vector3 b = nodes[Next(i)].transform.position + Vector3.up * lineHeight;
            Vector3 side = Vector3.Cross(b - a, Vector3.up);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
            int last = pointsPerLine - 1;
            for (int p = 0; p <= last; p++)
            {
                float t = (float)p / last;
                float wobble = p == 0 || p == last ? 0f : Random.Range(-jitter, jitter);
                linePoints[p] = Vector3.Lerp(a, b, t) + side * wobble + Vector3.up * (wobble * 0.5f);
            }
            line.SetPositions(linePoints);
        }
    }

    private static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        return DistanceToSegment2D(new Vector2(point.x, point.z), new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    private static float DistanceToSegment2D(Vector2 p, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        float lengthSq = segment.sqrMagnitude;
        float t = lengthSq > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - start, segment) / lengthSq) : 0f;
        return Vector2.Distance(p, start + segment * t);
    }

    private static float SegmentToSegmentDistance(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
    {
        if (SegmentsIntersect(a1, a2, b1, b2)) return 0f;

        float d1 = DistanceToSegment2D(a1, b1, b2);
        float d2 = DistanceToSegment2D(a2, b1, b2);
        float d3 = DistanceToSegment2D(b1, a1, a2);
        float d4 = DistanceToSegment2D(b2, a1, a2);
        return Mathf.Min(Mathf.Min(d1, d2), Mathf.Min(d3, d4));
    }

    private static bool SegmentsIntersect(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
    {
        float d1 = Cross2D(b2 - b1, a1 - b1);
        float d2 = Cross2D(b2 - b1, a2 - b1);
        float d3 = Cross2D(a2 - a1, b1 - a1);
        float d4 = Cross2D(a2 - a1, b2 - a1);
        return ((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) &&
               ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f));
    }

    private static float Cross2D(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
}
