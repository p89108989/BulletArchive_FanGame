using System.Collections;
using UnityEngine;

// 氣墊船 ex01：兩門砲集氣後打出幾顆電磁能量球，落在玩家周圍一圈 (角度、距離隨機抖動)，
// 全部落地後變成可以打的節點並連成電網 (HoverShipElectricNet) 把玩家圍住、慢慢往玩家縮。
// 原本落地留電場的版本和迫擊砲的地面火焰太像，2026-12-11 改成電網
public class HoverShipEmpOrbs : MonoBehaviour
{
    [Header("Orbs")]
    [SerializeField, Min(1), Tooltip("一次打出幾顆")] private int orbCount = 8;
    [SerializeField, Min(0f), Tooltip("集氣時間 (秒)，集氣特效播完才發射")] private float chargeTime = 2f;
    [SerializeField, Min(0f), Tooltip("每顆之間隔多久 (秒)")] private float orbInterval = 0.12f;
    [SerializeField, Min(0.05f), Tooltip("能量球飛行時間 (秒)")] private float flightTime = 1.1f;
    [SerializeField, Min(0f), Tooltip("拋物線最高點比直線高多少 (m)")] private float arcHeight = 25f;
    [SerializeField, Tooltip("兩門砲的砲口，輪流發射；留空用自己的位置")] private Transform[] muzzles;
    [SerializeField, Tooltip("飛行中的能量球外觀，可留空")] private ArcProjectile orbPrefab;

    [Header("Charge")]
    [SerializeField, Tooltip("集氣特效 (掛在砲口上、集氣時播放)，可留空")] private ParticleSystem[] chargeEffects;
    [SerializeField, Tooltip("開始集氣的電流聲")] private SoundEffect chargeSound = new SoundEffect();
    [SerializeField, Tooltip("每顆能量球射出的聲音 (和迫擊砲同一種砲台聲)")] private SoundEffect launchSound = new SoundEffect();

    [Header("Net")]
    [SerializeField, Tooltip("落地後的節點 (停用的 Prefab，要有 EnemyHealth 和打得到的碰撞體)")] private EnemyHealth nodePrefab;
    [SerializeField, Tooltip("電網設定 (停用的 Prefab)；留空用預設值")] private HoverShipElectricNet netPrefab;
    [SerializeField, Tooltip("落點圍成的橢圓半徑 (X / Z，m)：場地 Z 方向比較窄")] private Vector2 ringRadii = new Vector2(34f, 15f);
    [SerializeField, Range(0f, 30f), Tooltip("每顆落點的角度隨機偏移 (度)")] private float angleJitter = 12f;
    [SerializeField, Range(0f, 0.5f), Tooltip("每顆落點的距離隨機偏移 (比例)")] private float radiusJitter = 0.2f;
    [SerializeField, Min(0f), Tooltip("節點離地高度 (m)")] private float nodeHeight = 2f;
    [SerializeField, Tooltip("落點範圍 (X / Z) 最小角")] private Vector2 areaMin = new Vector2(-104f, 30f);
    [SerializeField, Tooltip("落點範圍 (X / Z) 最大角")] private Vector2 areaMax = new Vector2(2f, 84f);
    [SerializeField, Tooltip("地面高度")] private float groundHeight = 0.31f;

    private Vector3[] targets;
    private int orbsInFlight;

    private void Awake()
    {
        StopChargingImmediate();
    }

    private void OnDisable()
    {
        StopChargingImmediate();
    }

    private void StopChargingImmediate()
    {
        if (chargeEffects == null) return;
        for (int i = 0; i < chargeEffects.Length; i++)
        {
            if (chargeEffects[i] != null) chargeEffects[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // 集氣 → 發射 → 等全部落地、電網張開才結束 (電網自己會撐 duration 秒)
    public IEnumerator Fire(PlayerHealth player)
    {
        SetCharging(true);
        chargeSound.Play();
        if (chargeTime > 0f) yield return new WaitForSeconds(chargeTime);
        SetCharging(false);
        if (player == null) yield break;

        PickTargets(player.transform.position);
        for (int i = 0; i < orbCount; i++)
        {
            StartCoroutine(Orb(i, targets[i]));
            if (orbInterval > 0f) yield return new WaitForSeconds(orbInterval);
        }

        while (orbsInFlight > 0) yield return null;
        SpawnNet(player);
    }

    private void SetCharging(bool on)
    {
        if (chargeEffects == null) return;

        for (int i = 0; i < chargeEffects.Length; i++)
        {
            if (chargeEffects[i] == null) continue;
            if (on) chargeEffects[i].Play(true);
            else chargeEffects[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    // 依角度順序繞玩家一圈 (相鄰的才會連線，所以順序 = 圍成的形狀)，超出場地的拉回場內
    private void PickTargets(Vector3 centre)
    {
        if (targets == null || targets.Length != orbCount) targets = new Vector3[orbCount];

        float step = 360f / orbCount;
        float start = Random.Range(0f, step);
        for (int i = 0; i < orbCount; i++)
        {
            float angle = (start + step * i + Random.Range(-angleJitter, angleJitter)) * Mathf.Deg2Rad;
            float scale = 1f + Random.Range(-radiusJitter, radiusJitter);
            float x = Mathf.Clamp(centre.x + Mathf.Cos(angle) * ringRadii.x * scale, areaMin.x, areaMax.x);
            float z = Mathf.Clamp(centre.z + Mathf.Sin(angle) * ringRadii.y * scale, areaMin.y, areaMax.y);
            targets[i] = new Vector3(x, groundHeight + nodeHeight, z);
        }
    }

    private IEnumerator Orb(int index, Vector3 target)
    {
        orbsInFlight++;
        launchSound.Play();
        if (orbPrefab != null)
        {
            ArcProjectile orb = Instantiate(orbPrefab);
            orb.gameObject.SetActive(true);
            orb.Launch(MuzzlePosition(index), target, flightTime, arcHeight, null);
        }

        yield return new WaitForSeconds(flightTime);
        orbsInFlight--;
    }

    private void SpawnNet(PlayerHealth player)
    {
        if (nodePrefab == null) return;

        EnemyHealth[] nodes = new EnemyHealth[orbCount];
        for (int i = 0; i < orbCount; i++)
        {
            nodes[i] = Instantiate(nodePrefab, targets[i], Quaternion.identity);
            nodes[i].gameObject.SetActive(true);
        }

        HoverShipElectricNet net = netPrefab != null ? Instantiate(netPrefab) : new GameObject("HoverShip_ElectricNet").AddComponent<HoverShipElectricNet>();
        net.gameObject.SetActive(true);
        net.Begin(nodes, player);
    }

    private Vector3 MuzzlePosition(int index)
    {
        if (muzzles == null || muzzles.Length == 0) return transform.position;

        Transform muzzle = muzzles[index % muzzles.Length];
        return muzzle != null ? muzzle.position : transform.position;
    }
}
