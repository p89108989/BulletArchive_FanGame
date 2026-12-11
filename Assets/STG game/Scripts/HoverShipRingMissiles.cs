using System.Collections;
using UnityEngine;

// 氣墊船 ex02：Wakamo 升起飛彈艙射出兩發飛彈，場地中央的同心圓 (內圈圓盤 + 外圈環形，合起來涵蓋大部分場地)
// 依隨機順序各炸一次：先顯示警示、倒數結束時飛彈落下爆炸，範圍內的玩家扣血並減速一段時間。
// 玩家要在兩次爆炸之間換到另一區躲
public class HoverShipRingMissiles : MonoBehaviour
{
    [Header("Area")]
    [SerializeField, Tooltip("同心圓的中心 (場地中央)")] private Vector3 centre = new Vector3(-50f, 0.31f, 40f);
    [SerializeField, Min(0f), Tooltip("內圈半徑 (m)")] private float innerRadius = 22f;
    [SerializeField, Min(0f), Tooltip("外圈半徑 (m)，到這裡為止都會被炸")] private float outerRadius = 52f;

    [Header("Timing")]
    [SerializeField, Min(0f), Tooltip("發射動作到第一個警示出現的時間 (秒)")] private float launchDelay = 1f;
    [SerializeField, Min(0.05f), Tooltip("每一區的警示時間 (秒)")] private float warningTime = 2.2f;
    [SerializeField, Min(0f), Tooltip("第一區爆炸後隔多久換第二區的警示 (秒)")] private float gapBetween = 0.3f;

    [Header("Hit")]
    [SerializeField, Min(1), Tooltip("命中扣多少血")] private int damage = 4;
    [SerializeField, Min(0f), Tooltip("命中後減速幾秒")] private float slowDuration = 10f;

    [Header("Visuals")]
    [SerializeField, Tooltip("內圈的警示 (圓盤)")] private GroundWarningCircle discWarningPrefab;
    [SerializeField, Tooltip("外圈的警示 (環形)")] private GroundRingWarning ringWarningPrefab;
    [SerializeField, Tooltip("從天上落下的飛彈外觀，可留空")] private Transform missilePrefab;
    [SerializeField, Min(0f), Tooltip("飛彈從多高落下 (m)")] private float missileDropHeight = 120f;
    [SerializeField, Min(0.05f), Tooltip("飛彈落下花多久 (秒)，在警示的最後這段時間落下")] private float missileDropTime = 0.5f;
    [SerializeField, Tooltip("爆炸特效 (含 ParticleSystem)，可留空")] private GameObject explosionPrefab;
    [SerializeField, Min(1), Tooltip("一區炸幾團爆炸特效 (分布在範圍裡)")] private int explosionsPerZone = 10;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久 (秒)")] private float explosionLifetime = 3f;
    [SerializeField, Tooltip("一區炸開時的爆炸聲 (一區一聲，不是每團特效一聲)")] private SoundEffect explosionSound = new SoundEffect();

    // 點在不在內外半徑之間 (只看水平距離)
    public static bool InRing(Vector3 point, Vector3 centre, float inner, float outer)
    {
        Vector3 offset = point - centre;
        offset.y = 0f;
        float sqr = offset.sqrMagnitude;
        return sqr >= inner * inner && sqr <= outer * outer;
    }

    // 兩區依隨機順序各炸一次，全部炸完才結束
    public IEnumerator Fire(PlayerHealth player, PlayerStatModifiers stats)
    {
        if (launchDelay > 0f) yield return new WaitForSeconds(launchDelay);

        bool innerFirst = Random.value < 0.5f;
        yield return Strike(innerFirst, player, stats);
        if (gapBetween > 0f) yield return new WaitForSeconds(gapBetween);
        yield return Strike(!innerFirst, player, stats);
    }

    private IEnumerator Strike(bool inner, PlayerHealth player, PlayerStatModifiers stats)
    {
        float from = inner ? 0f : innerRadius;
        float to = inner ? innerRadius : outerRadius;

        GroundWarningCircle disc = null;
        GroundRingWarning ring = null;
        if (inner && discWarningPrefab != null)
        {
            disc = Instantiate(discWarningPrefab);
            disc.Show(centre, innerRadius);
        }
        else if (!inner && ringWarningPrefab != null)
        {
            ring = Instantiate(ringWarningPrefab);
            ring.Show(centre, innerRadius, outerRadius);
        }

        Transform missile = null;
        Vector3 impact = inner ? centre : centre + Vector3.forward * ((innerRadius + outerRadius) * 0.5f);
        for (float elapsed = 0f; elapsed < warningTime; elapsed += Time.deltaTime)
        {
            float progress = elapsed / warningTime;
            if (disc != null) disc.SetProgress(progress);
            if (ring != null) ring.SetProgress(progress);
            missile = UpdateMissile(missile, impact, warningTime - elapsed);
            yield return null;
        }

        if (missile != null) Destroy(missile.gameObject);
        if (disc != null) Destroy(disc.gameObject);
        if (ring != null) Destroy(ring.gameObject);
        explosionSound.Play();
        Explode(from, to);

        if (player != null && InRing(player.transform.position, centre, from, to))
        {
            player.TakeDamage(damage);
            if (stats != null) stats.ApplyFor(PlayerStatKind.MoveSpeed, false, slowDuration);
        }
    }

    // 倒數最後一小段才從天上落下 (看起來是剛才射上去的飛彈掉回來)
    private Transform UpdateMissile(Transform missile, Vector3 impact, float remaining)
    {
        if (missilePrefab == null || remaining > missileDropTime) return missile;

        if (missile == null)
        {
            missile = Instantiate(missilePrefab);
            missile.gameObject.SetActive(true);
            // 模型的機頭朝 +Z，轉成朝下
            missile.rotation = Quaternion.LookRotation(Vector3.down);
        }

        float t = 1f - remaining / missileDropTime;
        missile.position = impact + Vector3.up * (missileDropHeight * (1f - t * t));
        return missile;
    }

    // 爆炸特效平均灑在這一區裡
    private void Explode(float from, float to)
    {
        if (explosionPrefab == null) return;

        for (int i = 0; i < explosionsPerZone; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            // 開根號讓點在面積上平均分布，不會擠在圓心
            float distance = Mathf.Sqrt(Random.Range(from * from, to * to));
            Vector3 point = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            GameObject explosion = Instantiate(explosionPrefab, point, Quaternion.identity);
            explosion.SetActive(true);
            Destroy(explosion, explosionLifetime);
        }
    }
}
