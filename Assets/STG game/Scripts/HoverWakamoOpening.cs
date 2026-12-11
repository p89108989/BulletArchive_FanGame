using System.Collections;
using UnityEngine;

// Boss Wakamo (HoverCraft 第一階段) 的開場 (使用者 2026-12-10)：
// Wakamo 先藏起來 → 一顆飛彈從天空斜斜射進場地正中間 → 爆炸冒出煙塵，把玩家沿「中心 → 玩家」方向強制推到牆邊 →
// 趁煙還濃的時候 Wakamo 就站進去 (第一輪回饋：不要煙散了才憑空出現) → 煙散完大腦開始出手
[RequireComponent(typeof(HoverWakamoBrain))]
public class HoverWakamoOpening : MonoBehaviour
{
    [Header("Wakamo")]
    [SerializeField, Tooltip("開場時藏起來的 Wakamo 模型")] private GameObject model;

    [Header("Missile")]
    [SerializeField, Tooltip("飛進來的飛彈外觀 (只是外觀)，可留空")] private GameObject missilePrefab;
    [SerializeField, Tooltip("飛彈從場中往這個偏移的位置出發 (m)；+Z 是靠鏡頭那側")] private Vector3 missileStartOffset = new Vector3(0f, 90f, -60f);
    [SerializeField, Tooltip("飛彈模型要再轉多少才是頭朝前 (度)")] private Vector3 missileModelEuler = Vector3.zero;
    [SerializeField, Min(0.05f), Tooltip("飛彈飛行時間 (秒)")] private float missileFlightTime = 1.2f;
    [SerializeField, Tooltip("飛彈飛行聲")] private SoundEffect missileSound = new SoundEffect();

    [Header("Impact")]
    [SerializeField, Tooltip("落地的爆炸特效，可留空")] private GameObject explosionPrefab;
    [SerializeField, Tooltip("爆炸後的煙塵 (會自己消失的粒子)，可留空")] private GameObject smokePrefab;
    [SerializeField, Min(0f), Tooltip("落地後多久 Wakamo 出現在煙裡 (秒)；要在煙最濃的時候，煙散開時她已經在了")] private float revealDelay = 0.4f;
    [SerializeField, Min(0f), Tooltip("落地後多久煙散完、開始戰鬥 (秒)")] private float smokeDuration = 1.8f;
    [SerializeField, Tooltip("爆炸聲")] private SoundEffect explosionSound = new SoundEffect();
    [SerializeField, Tooltip("Wakamo 在煙裡現身時的登場語音")] private SoundEffect entranceVoice = new SoundEffect();

    [Header("Push")]
    [SerializeField, Min(0.05f), Tooltip("玩家被推到牆邊花的時間 (秒)，期間不能操作")] private float pushDuration = 0.8f;
    [SerializeField, Min(0f), Tooltip("推到離活動範圍邊緣多遠 (m)")] private float wallMargin = 3f;

    private HoverWakamoBrain brain;
    private Coroutine routine;
    private GameObject missile;

    public bool IsFinished { get; private set; }

    private void Awake()
    {
        brain = GetComponent<HoverWakamoBrain>();
    }

    private void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (missile != null) Destroy(missile);
    }

    public void Play(PlayerHealth player, Vector2 areaMin, Vector2 areaMax)
    {
        if (routine != null) return;

        IsFinished = false;
        if (model != null) model.SetActive(false);
        routine = StartCoroutine(Run(player, areaMin, areaMax));
    }

    private IEnumerator Run(PlayerHealth player, Vector2 areaMin, Vector2 areaMax)
    {
        Vector3 center = transform.position;
        yield return FlyMissile(center);

        if (explosionPrefab != null) Instantiate(explosionPrefab, center, Quaternion.identity);
        if (smokePrefab != null) Instantiate(smokePrefab, center, Quaternion.identity);
        explosionSound.Play();
        PushPlayer(player, center, areaMin, areaMax);

        float reveal = Mathf.Min(revealDelay, smokeDuration);
        if (reveal > 0f) yield return new WaitForSeconds(reveal);
        if (model != null) model.SetActive(true);
        entranceVoice.PlayAsVoice();
        float rest = smokeDuration - reveal;
        if (rest > 0f) yield return new WaitForSeconds(rest);

        IsFinished = true;
        routine = null;
        brain.StartFighting();
    }

    private IEnumerator FlyMissile(Vector3 target)
    {
        Vector3 start = target + missileStartOffset;
        Quaternion facing = Quaternion.LookRotation(target - start) * Quaternion.Euler(missileModelEuler);
        if (missilePrefab != null) missile = Instantiate(missilePrefab, start, facing);
        missileSound.Play();

        for (float t = 0f; t < missileFlightTime; t += Time.deltaTime)
        {
            // 越飛越快，像加速衝下來
            float progress = t / missileFlightTime;
            if (missile != null) missile.transform.position = Vector3.Lerp(start, target, progress * progress);
            yield return null;
        }

        if (missile != null) Destroy(missile);
        missile = null;
    }

    private void PushPlayer(PlayerHealth player, Vector3 center, Vector2 areaMin, Vector2 areaMax)
    {
        if (player == null) return;

        if (player.TryGetComponent(out PlayerMovement movement))
        {
            movement.PushTo(PushDestination(player.transform.position, center, areaMin, areaMax, wallMargin), pushDuration);
        }
        if (player.TryGetComponent(out PlayerActionLock actionLock)) StartCoroutine(LockFor(actionLock, pushDuration));
    }

    private IEnumerator LockFor(PlayerActionLock actionLock, float duration)
    {
        actionLock.Lock(this);
        yield return new WaitForSeconds(duration);
        actionLock.Unlock(this);
    }

    // 從中心往玩家的方向一路推，碰到活動範圍邊緣 (往內留 margin) 為止；玩家正好在中心時往鏡頭那側 (+Z) 推
    public static Vector3 PushDestination(Vector3 player, Vector3 center, Vector2 areaMin, Vector2 areaMax, float margin)
    {
        Vector2 from = new Vector2(center.x, center.z);
        Vector2 direction = new Vector2(player.x, player.z) - from;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;
        direction.Normalize();

        float distance = float.MaxValue;
        distance = Mathf.Min(distance, AxisDistance(from.x, direction.x, areaMin.x + margin, areaMax.x - margin));
        distance = Mathf.Min(distance, AxisDistance(from.y, direction.y, areaMin.y + margin, areaMax.y - margin));
        Vector2 end = from + direction * Mathf.Max(0f, distance);
        return new Vector3(end.x, player.y, end.y);
    }

    private static float AxisDistance(float origin, float direction, float min, float max)
    {
        if (direction > 0.0001f) return (max - origin) / direction;
        if (direction < -0.0001f) return (min - origin) / direction;
        return float.MaxValue;
    }
}
