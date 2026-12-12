using System;
using System.Collections.Generic;
using UnityEngine;

// Arisu 的 F：綠色能量球以拋物線 (ArcPath) 飛到落點，落地時擴散環形光波 (ShockwaveRing：範圍傷害、消藍黃彈)。
// 一次 F 可以射幾發 (orbCount)、間隔多久由這裡決定，PlayerLaser 在 LobbedOrbs 模式下扣板機時呼叫 Launch。
// 能量球與光波都用物件池，不在戰鬥中 Instantiate
public class PlayerOrbLauncher : MonoBehaviour
{
    // 一顆飛行中的能量球
    private struct Flight
    {
        public GameObject orb;
        public Vector3 from;
        public Vector3 to;
        public float elapsed;
    }

    [Header("Orbs")]
    [SerializeField, Min(1), Tooltip("按一次 F 之後，接下來幾發攻擊換成能量球")] private int orbCount = 5;
    [SerializeField, Min(0.05f), Tooltip("兩發能量球的最短間隔 (秒)")] private float launchInterval = 0.4f;
    [SerializeField, Tooltip("能量球外觀 Prefab")] private GameObject orbPrefab;
    [SerializeField, Min(0.05f), Tooltip("從槍口飛到落點的時間 (秒)")] private float flightTime = 0.8f;
    [SerializeField, Min(0f), Tooltip("拋物線最高點比直線高多少 (m)")] private float arcHeight = 14f;
    [SerializeField, Tooltip("落點距離角色的最近 / 最遠距離 (m)，游標超出範圍時夾在範圍內")] private Vector2 rangeLimits = new Vector2(12f, 70f);

    [Header("Wave")]
    [SerializeField, Tooltip("落地時擴散的環形光波 Prefab (需帶 ShockwaveRing)")] private GameObject wavePrefab;
    [SerializeField, Min(0.1f), Tooltip("光波最後的半徑 (m)，約半個場地")] private float waveRadius = 60f;
    [SerializeField, Min(0.01f), Tooltip("光波擴散到最大所花的時間 (秒)")] private float waveDuration = 0.6f;
    [SerializeField, Min(1), Tooltip("光波對每個敵人的傷害 (每顆能量球打一次)")] private int waveDamage = 15;
    [SerializeField, Tooltip("會被光波打到的敵人 Layer")] private LayerMask enemyLayers;
    [SerializeField, Tooltip("光波會消除的敵方子彈 Layer (藍、黃)")] private LayerMask bulletLayers;

    [Header("Sound")]
    [SerializeField, Tooltip("發射能量球的聲音")] private SoundEffect launchSound = new SoundEffect();
    [SerializeField, Tooltip("落地光波的聲音")] private SoundEffect landSound = new SoundEffect();

    private readonly List<Flight> flights = new List<Flight>(8);
    private GameObjectPool orbPool;
    private GameObjectPool wavePool;
    private Action<ShockwaveRing> releaseWave;

    public int OrbCount => orbCount;
    public float LaunchInterval => launchInterval;
    public Vector2 RangeLimits => rangeLimits;
    // 每發射一顆 (語音 / 動畫 / 測試用)
    public event Action OnOrbLaunched;
    // 能量球落地 (光波開始擴散) 的位置
    public event Action<Vector3> OnOrbLanded;

    private void Awake()
    {
        // 池裡的物件不掛在角色底下 (角色縮放很大、會轉身)
        if (orbPrefab != null) orbPool = new GameObjectPool(orbPrefab, null, orbCount);
        if (wavePrefab != null) wavePool = new GameObjectPool(wavePrefab, null, 2);
        releaseWave = wave => wavePool.Release(wave.gameObject);
    }

    private void OnDisable()
    {
        for (int i = 0; i < flights.Count; i++)
        {
            if (flights[i].orb != null) orbPool.Release(flights[i].orb);
        }

        flights.Clear();
    }

    // 從 from 射一顆能量球落到 target (地面上的點)
    public void Launch(Vector3 from, Vector3 target)
    {
        GameObject orb = orbPool != null ? orbPool.Get(from, Quaternion.identity) : null;
        flights.Add(new Flight { orb = orb, from = from, to = target });
        launchSound.Play();
        OnOrbLaunched?.Invoke();
    }

    private void Update()
    {
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            Flight flight = flights[i];
            flight.elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(flight.elapsed / flightTime);
            if (flight.orb != null)
            {
                flight.orb.transform.position = ArcPath.Evaluate(flight.from, flight.to, arcHeight, t);
                flight.orb.transform.Rotate(0f, 220f * Time.deltaTime, 90f * Time.deltaTime, Space.Self);
            }
            if (t < 1f)
            {
                flights[i] = flight;
                continue;
            }

            flights.RemoveAt(i);
            if (flight.orb != null) orbPool.Release(flight.orb);
            Land(flight.to);
        }
    }

    private void Land(Vector3 point)
    {
        landSound.Play();
        OnOrbLanded?.Invoke(point);
        if (wavePool == null) return;

        GameObject waveObject = wavePool.Get(point, Quaternion.identity);
        ShockwaveRing wave = waveObject.GetComponent<ShockwaveRing>();
        if (wave == null)
        {
            wavePool.Release(waveObject);
            return;
        }

        wave.Begin(point, waveRadius, waveDuration, waveDamage, enemyLayers, bulletLayers, releaseWave);
    }
}
