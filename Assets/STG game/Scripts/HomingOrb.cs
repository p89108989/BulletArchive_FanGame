using UnityEngine;

// 飛向目標的能量球 (打破紅符文時飛向 Wakamo)：從起點沿一道往上拱的弧線飛到目標身上，抵達後消失。
// 目標在飛行中移動也追得上 (每幀用目標目前的位置算)
public class HomingOrb : MonoBehaviour
{
    [SerializeField, Min(0.05f), Tooltip("飛到目標要幾秒")] private float flightTime = 0.7f;
    [SerializeField, Min(0f), Tooltip("弧線最高點比直線高多少 (m)")] private float arcHeight = 6f;
    [SerializeField, Tooltip("落點在目標腳底往上多少 (m)，打在身上而不是腳底")] private float targetHeight = 3f;
    [SerializeField, Tooltip("抵達時的特效，可留空")] private GameObject arrivalPrefab;

    private Transform target;
    private Vector3 start;
    private float elapsed;

    public void Launch(Transform destination)
    {
        target = destination;
        start = transform.position;
        elapsed = 0f;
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
        // 先慢後快 (像被吸過去)
        float eased = t * t;
        transform.position = Vector3.Lerp(start, end, eased) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arcHeight);
        if (t < 1f) return;

        if (arrivalPrefab != null) Instantiate(arrivalPrefab, end, Quaternion.identity);
        Destroy(gameObject);
    }
}
