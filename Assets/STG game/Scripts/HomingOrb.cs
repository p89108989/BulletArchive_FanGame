using UnityEngine;

// 飛向目標的能量球 (打破紅符文飛向 Wakamo、打破藍黃綠符文飛向玩家)：
// 先朝目標反方向向外甩出、側向大弧繞回並加速撞上目標，撞擊瞬間在目標身上綻放淡淡煙霧散去。
// 目標在飛行中移動也能精準追上 (每幀即時依目標當前位置重算貝茲曲線)
public class HomingOrb : MonoBehaviour
{
    [SerializeField, Min(0.05f), Tooltip("整段向外甩出再繞回撞擊的飛行時間 (秒)")] private float flightTime = 0.88f;
    [SerializeField, Min(0f), Tooltip("起飛時先往目標反方向甩出的距離 (m)")] private float outwardDistance = 20f;
    [SerializeField, Min(0f), Tooltip("繞回途中往側邊張開的弧度幅度 (m)")] private float sideSweep = 18f;
    [SerializeField, Min(0f), Tooltip("飛行途中最高點抬升高度 (m)")] private float arcHeight = 9.5f;
    [SerializeField, Tooltip("撞擊落點在目標腳底往上多少 (m)")] private float targetHeight = 4.2f;
    [SerializeField, Tooltip("撞擊目標時生成的淡淡霧氣特效，可留空")] private GameObject arrivalPrefab;

    private static int nextSideToggle;

    private Transform target;
    private Vector3 start;
    private Vector3 launchAway;
    private Vector3 launchSide;
    private float elapsed;

    public void Launch(Transform destination)
    {
        target = destination;
        start = transform.position + Vector3.up * 1.5f;
        transform.position = start;
        elapsed = 0f;

        Vector3 toTarget = destination != null ? destination.position - start : Vector3.forward;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.001f)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            toTarget = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        // 先往目標相反方向 (外側) 彈出，並左右交替大弧繞回，多顆同時飛也不重疊
        launchAway = -toTarget.normalized;
        float sideSign = (nextSideToggle++ % 2 == 0) ? 1f : -1f;
        launchSide = Vector3.Cross(Vector3.up, launchAway).normalized * sideSign;
    }

    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / flightTime);
        Vector3 end = target.position + Vector3.up * targetHeight;

        // 立方貝茲曲線：P0 起點 → P1 向外高速彈出 → P2 側翼高弧轉折蓄勢 → P3 俯衝撞擊目標
        Vector3 p0 = start;
        Vector3 p1 = start + launchAway * outwardDistance + launchSide * (sideSweep * 0.65f) + Vector3.up * (arcHeight * 0.72f);
        Vector3 p2 = Vector3.Lerp(start, end, 0.52f) + launchAway * (outwardDistance * 0.22f) + launchSide * sideSweep + Vector3.up * (arcHeight * 1.12f);
        Vector3 p3 = end;

        // 起飛俐落彈出、繞彎後強加速俯衝撞擊 (t=0 速度 0.45 → t=1 撞擊速度 2.10)
        float u = Mathf.Clamp01(0.45f * t + 0.55f * t * t * t);
        Vector3 prev = transform.position;
        Vector3 pos = CubicBezier(p0, p1, p2, p3, u);
        transform.position = pos;

        Vector3 dir = pos - prev;
        if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

        if (t < 1f) return;

        SpawnArrivalEffect(end);
        DetachTrails();
        Destroy(gameObject);
    }

    private void SpawnArrivalEffect(Vector3 at)
    {
        if (arrivalPrefab == null) return;

        GameObject fx = Instantiate(arrivalPrefab, at, Quaternion.identity);
        fx.SetActive(true);
        // 保底清除：若粒子系統已設定 stopAction=Destroy 會更早自行刪除
        Destroy(fx, 3.5f);
    }

    // 撞擊後讓光帶拖尾留在原地順暢收尾淡出，不生硬截斷
    private void DetachTrails()
    {
        TrailRenderer[] trails = GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < trails.Length; i++)
        {
            TrailRenderer tr = trails[i];
            if (tr == null) continue;
            tr.emitting = false;
            if (tr.gameObject == gameObject) continue;
            tr.transform.SetParent(null, true);
            Destroy(tr.gameObject, Mathf.Max(0.15f, tr.time + 0.1f));
        }
    }

    private static Vector3 CubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float inv = 1f - t;
        float inv2 = inv * inv;
        float t2 = t * t;
        return (inv2 * inv) * p0 + (3f * inv2 * t) * p1 + (3f * inv * t2) * p2 + (t2 * t) * p3;
    }
}
