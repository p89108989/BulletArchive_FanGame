using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Wakamo 的 Q：按 strikeKey 花一次次數 (發動時回血，和其他角色的 Q 一樣)，先播角色特寫，
// 特寫結束時給場上所有敵方單位掛上印記 (DetonationMark)：markDuration 秒內受到的傷害累積起來，時間到一次引爆。
// 選目標和 Rio 的無人機一樣用 EnemyTargets (盾兵能量盾這類附屬物不算)；場上沒有敵人時按了不扣次數
public class PlayerDetonationMark : MonoBehaviour, IChargedSkill
{
    [Header("Input")]
    [SerializeField, Tooltip("發動的按鍵")] private Key strikeKey = Key.Q;

    [Header("Charges")]
    [SerializeField, Min(1), Tooltip("每場戰鬥的次數上限 (開場就是滿的)")] private int maxCharges = 3;
    [SerializeField, Min(0), Tooltip("發動時回復的血量 (和其他角色的 Q 一樣，可超過最大血量)")] private int healAmount = 5;

    [Header("Mark")]
    [SerializeField, Min(0.1f), Tooltip("印記持續幾秒後引爆")] private float markDuration = 10f;
    [SerializeField, Min(0f), Tooltip("引爆傷害 = 基礎傷害 + 印記期間受到的傷害 × 這個倍率 (四捨五入)")] private float detonationMultiplier = 1f;
    [SerializeField, Min(0), Tooltip("引爆的基礎傷害：印記期間沒被打到也會受到")] private int baseDamage = 10;

    [Header("Visuals")]
    [SerializeField, Tooltip("發動時的角色特寫 (HUD)，播完才掛印記；可留空 (立刻掛)")] private SkillCutIn cutIn;
    [SerializeField, Tooltip("施放 Q 時在 Wakamo 自身位置播放的專屬水墨櫻花特效 Prefab，可留空")] private GameObject castEffectPrefab;
    [SerializeField, Min(0.1f), Tooltip("施放特效存在多久後移除 (秒)")] private float castEffectLifetime = 2.4f;
    [SerializeField, Tooltip("印記期間纏繞在敵人身上的櫻花花瓣 (粒子 Prefab)，可留空")] private GameObject markEffectPrefab;
    [SerializeField, Tooltip("引爆時炸開的粒子 Prefab，可留空")] private GameObject detonationEffectPrefab;
    [SerializeField, Min(0.01f), Tooltip("特效縮放 = 敵人水平半徑 × 這個值")] private float effectScalePerRadius = 0.5f;
    [SerializeField, Tooltip("特效縮放的最小 / 最大值 (小砲台也看得到、Boss 不會太誇張)")] private Vector2 effectScaleRange = new Vector2(1f, 6f);
    [SerializeField, Min(0.1f), Tooltip("引爆特效存在多久後移除 (秒)")] private float detonationEffectLifetime = 3f;

    [Header("Sound")]
    [SerializeField, Tooltip("掛上印記的聲音")] private SoundEffect markSound = new SoundEffect();
    [SerializeField, Tooltip("每個印記引爆的聲音")] private SoundEffect detonateSound = new SoundEffect();

    private readonly List<EnemyHealth> candidates = new List<EnemyHealth>();
    private PlayerHealth health;
    // 最近一次掛的印記什麼時候引爆 (技能卡顯示倒數)
    private float detonateAt;

    public int Charges { get; private set; }
    public int MaxCharges => maxCharges;
    // 特寫播放中 (還沒掛印記)
    public bool IsCasting { get; private set; }
    public bool IsEquipped => enabled;
    public float ActiveTimeRemaining => Mathf.Max(0f, detonateAt - Time.time);
    public float ActiveDuration => markDuration;

    // 成功發動時觸發 (語音、動畫用)
    public event Action OnSkillStarted;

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
        if (Time.timeScale <= 0f) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[strikeKey].wasPressedThisFrame && !IsActionLocked) TryActivate();
    }

    // 有次數、場上有敵人、上一次的特寫已播完才發動；回傳是否發動
    public bool TryActivate()
    {
        if (Charges <= 0 || IsCasting) return false;

        EnemyTargets.CollectTargetable(candidates);
        if (candidates.Count == 0) return false;

        Charges--;
        IsCasting = true;
        if (health != null) health.Heal(healAmount);
        OnSkillStarted?.Invoke();
        StartCoroutine(Cast());
        return true;
    }

    public bool AddCharges(int amount)
    {
        if (amount <= 0 || Charges >= maxCharges) return false;

        Charges = Mathf.Min(maxCharges, Charges + amount);
        return true;
    }

    // 特寫結束才找目標 (特寫期間敵人可能已經倒下)；那時場上沒有敵人就退回次數
    private IEnumerator Cast()
    {
        float delay = cutIn != null ? cutIn.Play() : 0f;
        if (delay > 0f) yield return new WaitForSeconds(delay);

        IsCasting = false;
        EnemyTargets.CollectTargetable(candidates);
        if (candidates.Count == 0)
        {
            Charges++;
            yield break;
        }

        markSound.Play();
        if (castEffectPrefab != null)
        {
            GameObject castFx = Instantiate(castEffectPrefab, transform.position, transform.rotation);
            castFx.SetActive(true);
            Destroy(castFx, castEffectLifetime);
        }
        detonateAt = Time.time + markDuration;
        for (int i = 0; i < candidates.Count; i++) Mark(candidates[i]);
    }

    private void Mark(EnemyHealth enemy)
    {
        if (!enemy.TryGetComponent(out DetonationMark mark)) mark = enemy.gameObject.AddComponent<DetonationMark>();
        float scale = Mathf.Clamp(TargetRadius(enemy) * effectScalePerRadius, effectScaleRange.x, effectScaleRange.y);
        mark.Begin(markDuration, baseDamage, detonationMultiplier, markEffectPrefab, detonationEffectPrefab, scale, detonationEffectLifetime, detonateSound);
    }

    private static float TargetRadius(EnemyHealth enemy)
    {
        Collider collider = enemy.GetComponentInChildren<Collider>();
        if (collider == null || !collider.enabled) return 1f;

        Vector3 extents = collider.bounds.extents;
        return Mathf.Max(extents.x, extents.z);
    }
}
