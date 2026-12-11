using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 氣墊船 ex03 第九輪 (使用者 2026-12-11)：誘導裝置還在時，飛彈從場外四面八方沿拋物線飛進來，
// 每隔一段時間一次落下一輪 (預設 3 秒 4 顆)；第一顆瞄準玩家，其餘散在玩家附近。
// 和迫擊砲一樣有落點警示圈、落地圈內扣血，但不留地面火焰、不掉道具箱
public class HoverShipMissileBarrage : MonoBehaviour
{
    [Header("Volley")]
    [SerializeField, Tooltip("飛行中的飛彈外觀 (輪流使用，機頭朝飛行方向)")] private ArcProjectile[] missilePrefabs = Array.Empty<ArcProjectile>();
    [SerializeField, Min(1), Tooltip("一輪幾顆")] private int missilesPerVolley = 4;
    [SerializeField, Min(0.1f), Tooltip("每輪間隔 (秒)")] private float volleyInterval = 3f;
    [SerializeField, Min(0f), Tooltip("開始後多久射第一輪 (秒)，讓玩家先看清楚裝置和巨大飛彈")] private float firstVolleyDelay = 2f;
    [SerializeField, Min(0.05f), Tooltip("飛行時間 = 落點警示時間 (秒)")] private float flightTime = 1.5f;
    [SerializeField, Min(0f), Tooltip("拋物線最高點比直線高多少 (m)")] private float arcHeight = 40f;
    [SerializeField, Min(0f), Tooltip("從場地中心往外多遠出發 (m，要在畫面外)")] private float spawnDistance = 110f;
    [SerializeField, Min(0f), Tooltip("出發高度 (m)")] private float spawnHeight = 30f;
    [SerializeField, Range(0f, 45f), Tooltip("每顆出發方向在平均分配的角度上再隨機偏多少度")] private float directionJitter = 20f;

    [Header("Damage")]
    [SerializeField, Min(0.5f), Tooltip("爆炸半徑 (m)")] private float strikeRadius = 7f;
    [SerializeField, Min(1), Tooltip("命中扣多少血")] private int damage = 2;
    [SerializeField, Min(0f), Tooltip("其他幾顆離玩家最近多遠 (m)")] private float spreadMin = 16f;
    [SerializeField, Min(0f), Tooltip("其他幾顆離玩家最遠多遠 (m)")] private float spreadMax = 34f;
    [SerializeField, Tooltip("落點範圍 (X / Z) 最小角 = 整個場地")] private Vector2 areaMin = new Vector2(-109f, -9f);
    [SerializeField, Tooltip("落點範圍 (X / Z) 最大角")] private Vector2 areaMax = new Vector2(7.3f, 88.5f);
    [SerializeField, Tooltip("地面高度")] private float groundHeight = 0.31f;

    [Header("Visuals")]
    [SerializeField, Tooltip("落點警示圈，可留空")] private GroundWarningCircle warningPrefab;
    [SerializeField, Tooltip("落地爆炸特效，可留空")] private GameObject explosionPrefab;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久 (秒)")] private float explosionLifetime = 3f;

    [Header("Sound")]
    [SerializeField, Tooltip("每顆落地的爆炸聲")] private SoundEffect landSound = new SoundEffect();

    // 每顆飛彈出發時 (出發點, 落點)
    public event Action<Vector3, Vector3> OnMissileLaunched;
    public bool IsRunning => routine != null;

    private readonly List<GameObject> inFlight = new List<GameObject>();
    private Coroutine routine;
    private PlayerHealth target;
    private int missileIndex;

    public void Begin(PlayerHealth player)
    {
        Stop();
        target = player;
        routine = StartCoroutine(Run());
    }

    // 停止並收掉還在飛的飛彈與警示圈 (還沒落地的不算傷害)
    public void Stop()
    {
        // 連同還在飛的每一顆一起停 (各自是一個協程)
        StopAllCoroutines();
        routine = null;
        foreach (GameObject item in inFlight)
        {
            if (item != null) Destroy(item);
        }
        inFlight.Clear();
    }

    private void OnDisable()
    {
        Stop();
    }

    private IEnumerator Run()
    {
        if (firstVolleyDelay > 0f) yield return new WaitForSeconds(firstVolleyDelay);
        while (true)
        {
            if (target != null && !target.IsDead) FireVolley();
            yield return new WaitForSeconds(volleyInterval);
        }
    }

    // 出發方向平均分成一圈再加一點隨機，保證每輪都是從不同方向來
    private void FireVolley()
    {
        Vector3 aim = target.transform.position;
        Vector3 centre = new Vector3((areaMin.x + areaMax.x) * 0.5f, spawnHeight, (areaMin.y + areaMax.y) * 0.5f);
        float step = 360f / missilesPerVolley;
        float baseAngle = UnityEngine.Random.Range(0f, 360f);
        for (int i = 0; i < missilesPerVolley; i++)
        {
            Vector3 point = i == 0 ? aim : HealPackDrop.PickSpot(aim, spreadMin, spreadMax, areaMin, areaMax);
            point.y = groundHeight;
            float angle = baseAngle + step * i + UnityEngine.Random.Range(-directionJitter, directionJitter);
            Vector3 from = centre + Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * spawnDistance;
            StartCoroutine(Missile(from, point));
        }
    }

    private IEnumerator Missile(Vector3 from, Vector3 point)
    {
        OnMissileLaunched?.Invoke(from, point);
        GroundWarningCircle warning = null;
        if (warningPrefab != null)
        {
            warning = Instantiate(warningPrefab);
            warning.Show(point, strikeRadius);
            inFlight.Add(warning.gameObject);
        }
        ArcProjectile prefab = missilePrefabs.Length > 0 ? missilePrefabs[missileIndex++ % missilePrefabs.Length] : null;
        GameObject missileObject = null;
        if (prefab != null)
        {
            ArcProjectile missile = Instantiate(prefab);
            missile.gameObject.SetActive(true);
            missile.Launch(from, point, flightTime, arcHeight, null);
            missileObject = missile.gameObject;
            inFlight.Add(missileObject);
        }

        for (float elapsed = 0f; elapsed < flightTime; elapsed += Time.deltaTime)
        {
            if (warning != null) warning.SetProgress(elapsed / flightTime);
            yield return null;
        }

        if (warning != null)
        {
            inFlight.Remove(warning.gameObject);
            Destroy(warning.gameObject);
        }
        // 落地後飛彈自己消失 (ArcProjectile)，不用再收
        inFlight.Remove(missileObject);
        Land(point);
    }

    private void Land(Vector3 point)
    {
        landSound.Play();
        if (explosionPrefab != null)
        {
            GameObject explosion = Instantiate(explosionPrefab, point, Quaternion.identity);
            explosion.SetActive(true);
            Destroy(explosion, explosionLifetime);
        }
        if (target == null) return;

        Vector3 offset = target.transform.position - point;
        offset.y = 0f;
        if (offset.sqrMagnitude <= strikeRadius * strikeRadius) target.TakeDamage(damage);
    }
}
