using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Rio 的特殊技能「無人機轟炸」：按 strikeKey 花一次次數，先播角色特寫 (SkillCutIn)，特寫結束時對 droneCount 個目標各派一組無人機。
// 每組無人機照 CH0158 原作的演出 (sortieLength 秒的動畫，playbackSpeed 倍速)：從上方降到目標身邊 → 繞著目標轉圈，
// 期間在 bombTimes 各轟炸一次 (把 damage 平均分成幾次，目標身上爆一下) → 往上飛走後移除。無人機組跟著會移動的目標走。
// 選目標見 DroneStrikeTargeting (Boss 優先、再依距離；目標不足時多的打 Boss 或最近的)；
// 盾兵能量盾這類附屬物 (EnemyHealth.CountsAsKill = false) 不算目標。
// 每場次數有上限 (maxCharges)，特殊敵人掉的道具 (DroneChargePickup) 可回復；場上沒有敵人時按了不扣次數
public class PlayerDroneStrike : MonoBehaviour, IChargedSkill
{
    [Header("Input")]
    [SerializeField, Tooltip("發動的按鍵")] private Key strikeKey = Key.Q;

    [Header("Charges")]
    [SerializeField, Min(1), Tooltip("每場戰鬥的次數上限 (開場就是滿的)")] private int maxCharges = 3;
    [SerializeField, Min(0), Tooltip("發動時回復的血量 (和 Toki 的 Q 一樣，可超過最大血量)")] private int healAmount = 5;

    [Header("Strike")]
    [SerializeField, Min(1), Tooltip("一次派出幾組無人機 (= 最多幾個目標)")] private int droneCount = 5;
    [SerializeField, Min(1), Tooltip("每組無人機對目標造成的總傷害 (分成 bombTimes 的次數)")] private int damage = 30;
    [SerializeField, Min(0f), Tooltip("每組無人機依序出動的間隔 (秒)")] private float sortieInterval = 0.1f;

    [Header("Sortie (CH0158 無人機演出，時間以動畫秒數計)")]
    [SerializeField, Tooltip("一組無人機的外觀 Prefab (播降下 → 繞圈 → 飛走的動畫，可帶 ClipSegmentPlayer)，可留空")] private GameObject sortiePrefab;
    [SerializeField, Min(0.1f), Tooltip("整段演出的長度 (動畫秒數)，播完移除")] private float sortieLength = 6.33f;
    [SerializeField, Min(0.1f), Tooltip("演出的播放速度倍率")] private float playbackSpeed = 1.5f;
    [SerializeField, Tooltip("繞圈期間轟炸的時間點 (動畫秒數)")] private float[] bombTimes = { 1.6f, 2.6f, 3.6f };
    [SerializeField, Tooltip("繞圈的高度 (動畫裡約 1 單位，乘上縮放)：無人機組放在目標中心往下這麼多，繞圈剛好在目標中間的高度")] private float circleHeight = 1f;
    [SerializeField, Min(0.1f), Tooltip("縮放 = 目標水平半徑 × 這個值 (動畫的繞圈半徑約 0.75 單位，1.7 倍 ≈ 繞在目標外圍)")] private float scalePerTargetRadius = 1.7f;
    [SerializeField, Tooltip("縮放的最小 / 最大值 (小砲台也看得到、Boss 不會太誇張)")] private Vector2 scaleRange = new Vector2(16f, 36f);
    [SerializeField, Min(0.01f), Tooltip("動畫裡的繞圈半徑 (單位，約 0.8)")] private float clipOrbitRadius = 0.8f;
    [SerializeField, Min(1f), Tooltip("繞圈半徑 = 目標水平半徑 × 這個值：貼著目標外圍轉 (無人機放大後，原動畫的繞圈會離目標太遠)")] private float orbitPerTargetRadius = 1.4f;

    [Header("Visuals")]
    [SerializeField, Tooltip("發動時的角色特寫 (HUD)，播完才派出無人機；可留空 (立刻派出)")] private SkillCutIn cutIn;
    [SerializeField, Tooltip("每次轟炸在目標身上的爆炸特效 Prefab，可留空")] private GameObject impactEffectPrefab;
    [SerializeField, Min(0.01f), Tooltip("爆炸特效的縮放")] private float impactEffectScale = 0.35f;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久後移除 (秒)")] private float impactEffectLifetime = 3f;

    [Header("Sound")]
    [SerializeField, Tooltip("無人機出動的聲音")] private SoundEffect launchSound = new SoundEffect();
    [SerializeField, Tooltip("每次轟炸的聲音")] private SoundEffect impactSound = new SoundEffect();

    private readonly List<EnemyHealth> candidates = new List<EnemyHealth>();
    private readonly List<EnemyHealth> targets = new List<EnemyHealth>();
    private static readonly Func<EnemyHealth, Vector3> PositionOf = EnemyTargets.AimPoint;
    private static readonly Func<EnemyHealth, bool> IsBoss = EnemyTargets.IsBoss;

    public int Charges { get; private set; }
    public int MaxCharges => maxCharges;
    // 特寫播放中 (還沒派出無人機)
    public bool IsCasting { get; private set; }

    // 成功發動時觸發 (語音、演出用)
    public event Action OnStrikeStarted;

    public bool IsEquipped => enabled;
    public float ActiveTimeRemaining => 0f;
    public float ActiveDuration => 0f;

    event Action IChargedSkill.OnSkillStarted
    {
        add => OnStrikeStarted += value;
        remove => OnStrikeStarted -= value;
    }

    private PlayerHealth health;

    // 被鎖住不能攻擊 (例如變成雞) 時按鍵不發動
    private PlayerActionLock actionLock;
    private bool IsActionLocked => actionLock != null && actionLock.IsLocked;

    private void Awake()
    {
        Charges = maxCharges;
        actionLock = GetComponent<PlayerActionLock>();
        health = GetComponent<PlayerHealth>();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        IsCasting = false;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || SceneTransition.IsBusy) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[strikeKey].wasPressedThisFrame && !IsActionLocked) TryStrike();
    }

    // 有次數、場上有敵人、上一次的特寫已播完才發動；回傳是否發動
    public bool TryStrike()
    {
        if (Charges <= 0 || IsCasting) return false;

        CollectCandidates();
        if (candidates.Count == 0) return false;

        Charges--;
        IsCasting = true;
        if (health != null) health.Heal(healAmount);
        OnStrikeStarted?.Invoke();
        StartCoroutine(Cast());
        return true;
    }

    // 回復次數 (不超過上限)；已經滿了回傳 false (道具留在地上)
    public bool AddCharges(int amount)
    {
        if (amount <= 0 || Charges >= maxCharges) return false;

        Charges = Mathf.Min(maxCharges, Charges + amount);
        return true;
    }

    // 消耗一次次數 (教學模式第 6 階段用來騰出空間讓玩家實際撿取次數補充道具)
    public bool ConsumeCharge()
    {
        if (Charges <= 0) return false;

        Charges--;
        return true;
    }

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
        for (int i = 0; i < targets.Count; i++) StartCoroutine(Sortie(targets[i], i * sortieInterval));
    }

    // 發動時找一次 (不是每幀)：場上活著、現在打得到的敵方單位
    private void CollectCandidates()
    {
        EnemyTargets.CollectTargetable(candidates);
    }

    // 一組無人機：在目標身上播完整段演出，跟著目標移動，繞圈期間分次轟炸
    private IEnumerator Sortie(EnemyHealth target, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        SkillTargetAnchor anchor = target != null ? target.GetComponent<SkillTargetAnchor>() : null;
        float radius = EnemyTargets.EffectRadius(target);
        float scale = anchor != null && anchor.DroneScaleOverride > 0f
            ? anchor.DroneScaleOverride
            : Mathf.Clamp(radius * scalePerTargetRadius, scaleRange.x, scaleRange.y);
        float desiredOrbit = anchor != null && anchor.DroneOrbitRadiusOverride > 0f
            ? anchor.DroneOrbitRadiusOverride
            : radius * orbitPerTargetRadius;
        float impactSpread = anchor != null && anchor.DroneImpactSpread > 0f
            ? anchor.DroneImpactSpread
            : Mathf.Min(scale * 0.25f, radius * 0.6f);

        Vector3 aim = AimPoint(target);
        GameObject drones = null;
        DroneSortieVisual visual = null;
        if (sortiePrefab != null)
        {
            drones = Instantiate(sortiePrefab, SortiePosition(aim, scale), Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
            drones.transform.localScale = sortiePrefab.transform.localScale * scale;
            if (drones.TryGetComponent(out ClipSegmentPlayer player)) player.Speed = playbackSpeed;
            if (drones.TryGetComponent(out visual)) visual.OrbitScale = Mathf.Clamp(desiredOrbit / (clipOrbitRadius * scale), 0.15f, 2f);
            drones.SetActive(true);
        }

        int bomb = 0;
        int damagePerBomb = bombTimes.Length > 0 ? damage / bombTimes.Length : damage;
        for (float clipTime = 0f; clipTime < sortieLength; clipTime += Time.deltaTime * playbackSpeed)
        {
            if (target != null && !target.IsDead) aim = AimPoint(target);
            if (drones != null) drones.transform.position = SortiePosition(aim, scale);

            while (bomb < bombTimes.Length && clipTime >= bombTimes[bomb])
            {
                // 最後一次補上整除的餘數，總傷害維持 damage
                int amount = bomb == bombTimes.Length - 1 ? damage - damagePerBomb * bomb : damagePerBomb;
                if (visual != null) visual.Fire(aim);
                Bomb(target, aim, impactSpread, amount);
                bomb++;
            }

            yield return null;
        }

        for (; bomb < bombTimes.Length; bomb++) Bomb(target, aim, impactSpread, bomb == bombTimes.Length - 1 ? damage - damagePerBomb * bomb : damagePerBomb);
        if (drones != null) Destroy(drones);
    }

    private void Bomb(EnemyHealth target, Vector3 aim, float spread, int amount)
    {
        if (target != null && !target.IsDead) target.TakeDamage(amount);
        impactSound.Play();
        if (impactEffectPrefab == null) return;

        // 爆點在目標身體周圍隨機偏移，包含些微上下層次讓大型 Boss 身體周圍更具立體感
        Vector2 jitter = UnityEngine.Random.insideUnitCircle * spread;
        float yJitter = UnityEngine.Random.Range(-spread * 0.25f, spread * 0.25f);
        GameObject effect = Instantiate(impactEffectPrefab, aim + new Vector3(jitter.x, yJitter, jitter.y), Quaternion.identity);
        effect.transform.localScale = Vector3.one * impactEffectScale;
        effect.SetActive(true);
        Destroy(effect, impactEffectLifetime);
    }

    // 無人機組的根物件放在目標身體中心往下 circleHeight × scale：動畫裡繞圈的高度剛好對上目標身體中間
    private Vector3 SortiePosition(Vector3 aim, float scale)
    {
        return aim - Vector3.up * (circleHeight * scale);
    }

    private static Vector3 AimPoint(EnemyHealth enemy)
    {
        return EnemyTargets.AimPoint(enemy);
    }
}
