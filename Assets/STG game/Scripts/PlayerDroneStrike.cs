using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Rio 的特殊技能「無人機轟炸」：按 strikeKey 花一次次數，先播角色特寫 (SkillCutIn)，特寫結束時 droneCount 架無人機從 Rio 身上衝出，
// 追著各自的目標飛 flightTime 秒，到達時爆炸、對目標造成 damage 傷害。
// 選目標見 DroneStrikeTargeting (Boss 優先、再依距離；目標不足時多的打 Boss 或最近的)；
// 盾兵能量盾這類附屬物 (EnemyHealth.CountsAsKill = false) 不算目標。
// 每場次數有上限 (maxCharges)，特殊敵人掉的道具 (DroneChargePickup) 可回復；場上沒有敵人時按了不扣次數
public class PlayerDroneStrike : MonoBehaviour
{
    [Header("Input")]
    [SerializeField, Tooltip("發動的按鍵")] private Key strikeKey = Key.Q;

    [Header("Charges")]
    [SerializeField, Min(1), Tooltip("每場戰鬥的次數上限 (開場就是滿的)")] private int maxCharges = 3;

    [Header("Strike")]
    [SerializeField, Min(1), Tooltip("一次派出幾架無人機 (= 最多幾個目標)")] private int droneCount = 5;
    [SerializeField, Min(1), Tooltip("每架無人機造成的傷害")] private int damage = 30;
    [SerializeField, Min(0.05f), Tooltip("無人機從 Rio 飛到目標的時間 (秒)")] private float flightTime = 0.8f;
    [SerializeField, Min(0f), Tooltip("每架無人機依序起飛的間隔 (秒)")] private float launchInterval = 0.08f;
    [SerializeField, Tooltip("無人機起飛點相對 Rio 腳下的高度 (m)")] private float launchHeight = 7f;
    [SerializeField, Min(0f), Tooltip("飛行路線往上拱起的高度 (m)")] private float arcHeight = 6f;

    [Header("Visuals")]
    [SerializeField, Tooltip("發動時的角色特寫 (HUD)，播完才派出無人機；可留空 (立刻派出)")] private SkillCutIn cutIn;
    [SerializeField, Tooltip("發動時在 Rio 身邊播的無人機登場演出 Prefab (自己播完自己移除)，可留空")] private GameObject escortPrefab;
    [SerializeField, Tooltip("無人機外觀 Prefab (飛行時跟著移動，到達後移除)，可留空")] private GameObject dronePrefab;
    [SerializeField, Min(1f), Tooltip("無人機剛衝出來時的放大倍數 (飛行前段縮回原本大小)，做出「噴出來」的感覺")] private float launchPopScale = 2f;
    [SerializeField, Tooltip("命中時的爆炸特效 Prefab，可留空")] private GameObject impactEffectPrefab;
    [SerializeField, Min(0.01f), Tooltip("爆炸特效的縮放")] private float impactEffectScale = 0.5f;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久後移除 (秒)")] private float impactEffectLifetime = 3f;

    [Header("Sound")]
    [SerializeField, Tooltip("發動的聲音")] private SoundEffect launchSound = new SoundEffect();
    [SerializeField, Tooltip("每架無人機命中的聲音")] private SoundEffect impactSound = new SoundEffect();

    private readonly List<EnemyHealth> candidates = new List<EnemyHealth>();
    private readonly List<EnemyHealth> targets = new List<EnemyHealth>();
    private static readonly Func<EnemyHealth, Vector3> PositionOf = enemy => AimPoint(enemy);
    private static readonly Func<EnemyHealth, bool> IsBoss = enemy => enemy.GetComponentInParent<BossDeathPerformance>() != null;

    public int Charges { get; private set; }
    public int MaxCharges => maxCharges;

    // 成功發動時觸發 (語音、演出用)
    public event Action OnStrikeStarted;

    private void Awake()
    {
        Charges = maxCharges;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        IsCasting = false;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[strikeKey].wasPressedThisFrame) TryStrike();
    }

    // 有次數、場上有敵人、上一次的特寫已播完才發動；回傳是否發動
    public bool TryStrike()
    {
        if (Charges <= 0 || IsCasting) return false;

        CollectCandidates();
        if (candidates.Count == 0) return false;

        Charges--;
        IsCasting = true;
        if (escortPrefab != null) Instantiate(escortPrefab, transform.position, transform.rotation).SetActive(true);
        OnStrikeStarted?.Invoke();
        StartCoroutine(Cast());
        return true;
    }

    // 特寫播放中 (還沒派出無人機)
    public bool IsCasting { get; private set; }

    // 先播特寫，特寫結束才選目標、派出無人機 (特寫期間敵人可能已經倒下)；那時場上沒有敵人就退回次數
    private IEnumerator Cast()
    {
        float delay = cutIn != null ? cutIn.Play() : 0f;
        if (delay > 0f) yield return new WaitForSeconds(delay);

        IsCasting = false;
        CollectCandidates();
        DroneStrikeTargeting.Assign(candidates, PositionOf, IsBoss, transform.position, droneCount, targets);
        if (targets.Count == 0)
        {
            Charges++;
            yield break;
        }

        launchSound.Play();
        for (int i = 0; i < targets.Count; i++) StartCoroutine(Fly(targets[i], i * launchInterval));
    }

    // 回復次數 (不超過上限)；已經滿了回傳 false (道具留在地上)
    public bool AddCharges(int amount)
    {
        if (amount <= 0 || Charges >= maxCharges) return false;

        Charges = Mathf.Min(maxCharges, Charges + amount);
        return true;
    }

    // 發動時找一次 (不是每幀)：場上活著、現在打得到的敵方單位
    private void CollectCandidates()
    {
        candidates.Clear();
        EnemyHealth[] all = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            EnemyHealth enemy = all[i];
            if (!enemy.IsDead && enemy.CountsAsKill && enemy.isActiveAndEnabled && HasActiveCollider(enemy)) candidates.Add(enemy);
        }
    }

    // 直升機、坦克還沒出場 (或已退場) 時把模型連同碰撞體藏起來，Boss 倒下時關掉碰撞體：這些都不是目標
    private static bool HasActiveCollider(EnemyHealth enemy)
    {
        Collider[] colliders = enemy.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].enabled) return true;
        }

        return false;
    }

    private IEnumerator Fly(EnemyHealth target, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        Vector3 start = transform.position + Vector3.up * launchHeight;
        Vector3 end = AimPoint(target);
        GameObject drone = dronePrefab != null ? Instantiate(dronePrefab, start, Quaternion.identity) : null;
        Vector3 droneScale = drone != null ? drone.transform.localScale : Vector3.one;
        if (drone != null) drone.SetActive(true);

        for (float elapsed = 0f; elapsed < flightTime; elapsed += Time.deltaTime)
        {
            // 目標還在就一路追著它 (會移動的敵人)，倒下了就飛到最後看到的位置
            if (target != null && !target.IsDead) end = AimPoint(target);
            float t = elapsed / flightTime;
            Vector3 position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arcHeight);
            if (drone != null)
            {
                // 只轉水平方向：無人機是圓餅形，機身保持水平
                Vector3 heading = position - drone.transform.position;
                heading.y = 0f;
                if (heading.sqrMagnitude > 0.0001f) drone.transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
                drone.transform.position = position;
                // 剛衝出來時放大，飛行的前 30% 縮回原本大小
                drone.transform.localScale = droneScale * Mathf.Lerp(launchPopScale, 1f, Mathf.Clamp01(t / 0.3f));
            }

            yield return null;
        }

        if (drone != null) Destroy(drone);
        if (target != null && !target.IsDead) target.TakeDamage(damage);
        impactSound.Play();
        if (impactEffectPrefab == null) yield break;

        GameObject effect = Instantiate(impactEffectPrefab, end, Quaternion.identity);
        effect.transform.localScale = Vector3.one * impactEffectScale;
        effect.SetActive(true);
        Destroy(effect, impactEffectLifetime);
    }

    // 瞄準敵人碰撞體的中心 (Boss 根物件在海面下，用 transform.position 會打到海底)
    private static Vector3 AimPoint(EnemyHealth enemy)
    {
        Collider collider = enemy.GetComponentInChildren<Collider>();
        return collider != null && collider.enabled ? collider.bounds.center : enemy.transform.position;
    }
}
