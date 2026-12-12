using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Arisu 的特殊技能「全彈發射」：按 key 花一次次數 (每場 maxCharges 次，道具可回復)。
// 1. 蓄力 chargeTime 秒：光束出發點 (角色正中線) 的光球由小長大 (和 Toki 光束砲同一種光球)，這段不能射擊
// 2. 發射 duration 秒 (HUD 倒數從這裡開始)：
//    - 攻擊換成卡通光束 (PlayerLaser.BeginBeamOverride)，不用按射擊，一直往角色面向照射；按住射擊時角色轉向游標，光束跟著轉。
//      每 beamTickInterval 秒造成 beamDamagePerTick
//    - 每 missileInterval 秒從飛彈莢艙對最近的 missileTargets 個敵人各射一發飛彈 (抵達時 missileDamage)
// 3. 整段期間翅膀的噴射火焰增強 (ThrusterFlames)
// 動畫：發動時 FullBurstStart (Exs01 架起光束砲)，期間 FullBurst = true。場上沒有敵人時按了不扣次數
[RequireComponent(typeof(PlayerLaser))]
public class PlayerFullBurst : MonoBehaviour, IChargedSkill
{
    [Header("Input")]
    [SerializeField, Tooltip("發動的按鍵")] private Key key = Key.Q;

    [Header("Charges")]
    [SerializeField, Min(1), Tooltip("每場戰鬥的次數上限 (開場就是滿的)")] private int maxCharges = 3;
    [SerializeField, Min(0), Tooltip("發動時回復的血量 (和 Toki 的 Q 一樣，可超過最大血量)")] private int healAmount = 5;
    [SerializeField, Min(0.1f), Tooltip("光束發射持續幾秒 (蓄力完才開始倒數，HUD 顯示)")] private float duration = 5f;

    [Header("Charge")]
    [SerializeField, Min(0f), Tooltip("發射前在槍口蓄力幾秒")] private float chargeTime = 2f;
    [SerializeField, Tooltip("蓄力時在槍口長大的光球 Prefab，可留空")] private GameObject chargeOrbPrefab;
    [SerializeField, Min(0.1f), Tooltip("蓄力光球最後的直徑 (m)")] private float chargeOrbSize = 8f;

    [Header("Beam")]
    [SerializeField, Tooltip("光束外觀 Prefab (需帶 BossBeamVisual：卡通光束)")] private GameObject beamPrefab;
    [SerializeField, Min(0f), Tooltip("光束起點 (與蓄力光球) 在角色正前方幾公尺 (正中線上，不跟著槍口：動作中電磁砲會甩到身側)")] private float beamOriginForward = 2.5f;
    [SerializeField, Min(0f), Tooltip("光束起點 (與蓄力光球) 離腳底的高度 (m)")] private float beamOriginHeight = 5.8f;
    [SerializeField, Min(1), Tooltip("光束每次判定的傷害")] private int beamDamagePerTick = 5;
    [SerializeField, Min(0.01f), Tooltip("光束傷害判定間隔 (秒)")] private float beamTickInterval = 0.25f;

    [Header("Missiles")]
    [SerializeField, Min(0.05f), Tooltip("每隔幾秒發射一輪飛彈")] private float missileInterval = 1f;
    [SerializeField, Min(1), Tooltip("每輪鎖定最近的幾個敵人 (每個一發)")] private int missileTargets = 3;
    [SerializeField, Min(1), Tooltip("每發飛彈的傷害")] private int missileDamage = 5;
    [SerializeField, Tooltip("飛彈外觀 Prefab (StrikeMissile)")] private GameObject missilePrefab;
    [SerializeField, Tooltip("飛彈發射的位置 (左右飛彈莢艙)，輪流使用；留空從角色上方")] private Transform[] missileMuzzles = Array.Empty<Transform>();
    [SerializeField, Min(0.05f), Tooltip("飛彈飛到目標的時間 (秒)")] private float missileFlightTime = 0.6f;
    [SerializeField, Min(0.01f), Tooltip("飛彈外觀的長度 (m)")] private float missileLength = 3f;
    [SerializeField, Tooltip("飛彈命中的爆炸特效 Prefab，可留空")] private GameObject missileImpactPrefab;
    [SerializeField, Min(0.01f), Tooltip("爆炸特效的縮放")] private float missileImpactScale = 0.2f;
    [SerializeField, Min(0.1f), Tooltip("爆炸特效存在多久後移除 (秒)")] private float missileImpactLifetime = 2f;

    [Header("Visuals / Sound")]
    [SerializeField, Tooltip("發動時的聲音，可留空")] private SoundEffect startSound = new SoundEffect();
    [SerializeField, Tooltip("蓄力中播放 (光束一出就停，音檔比蓄力長也會切掉)，可留空")] private LoopingSound chargeLoop;
    [SerializeField, Tooltip("光束照射期間循環播放，可留空")] private LoopingSound beamLoop;
    [SerializeField, Tooltip("發動時的角色特寫 (HUD)，可留空")] private SkillCutIn cutIn;
    [SerializeField, Tooltip("翅膀的噴射火焰 (技能中增強)，可留空")] private ThrusterFlames thrusters;
    [SerializeField, Tooltip("發射飛彈的聲音")] private SoundEffect missileSound = new SoundEffect();

    // 一發飛行中的飛彈與它的目標
    private struct MissileFlight
    {
        public StrikeMissile missile;
        public EnemyHealth target;
    }

    // 蓄力光球一開始的大小 (佔最後直徑的比例)
    private const float ChargeOrbStartFraction = 0.05f;
    private static readonly Func<EnemyHealth, Vector3> PositionOf = EnemyTargets.AimPoint;
    // 飛彈打「周圍」的敵人：純粹依距離，不優先 Boss
    private static readonly Func<EnemyHealth, bool> NeverBoss = _ => false;

    private readonly List<EnemyHealth> candidates = new List<EnemyHealth>();
    private readonly List<EnemyHealth> targets = new List<EnemyHealth>();
    private readonly List<MissileFlight> flights = new List<MissileFlight>(16);
    private PlayerLaser laser;
    private BossBeamVisual beamVisual;
    private GameObjectPool missilePool;
    private Action<StrikeMissile> missileArrived;
    private Transform chargeOrb;
    private float chargeEndTime;
    private float endTime;
    private float nextMissileTime;
    private int muzzleIndex;
    private PlayerHealth health;

    public bool IsEquipped => enabled;
    public int Charges { get; private set; }
    public int MaxCharges => maxCharges;
    // 蓄力 + 發射的整段期間
    public bool IsActive { get; private set; }
    // 蓄力中 (還沒發射光束)
    public bool IsCharging { get; private set; }
    // 倒數只算發射的時間：蓄力中停在滿的
    public float ActiveTimeRemaining => !IsActive ? 0f : IsCharging ? duration : Mathf.Max(0f, endTime - Time.time);
    public float ActiveDuration => duration;
    // 蓄力光球目前的直徑 (沒在蓄力 = 0)
    public float ChargeOrbScale => chargeOrb != null && chargeOrb.gameObject.activeSelf ? chargeOrb.localScale.x : 0f;
    public Vector3 ChargeOrbPosition => chargeOrb != null ? chargeOrb.position : Vector3.zero;

    public event Action OnSkillStarted;

    // 被鎖住不能攻擊 (例如變成雞) 時按鍵不發動
    private PlayerActionLock actionLock;
    private bool IsActionLocked => actionLock != null && actionLock.IsLocked;

    private void Awake()
    {
        Charges = maxCharges;
        actionLock = GetComponent<PlayerActionLock>();
        laser = GetComponent<PlayerLaser>();
        health = GetComponent<PlayerHealth>();
        missileArrived = HandleMissileArrived;

        // 光束、蓄力光球與飛彈不掛在角色底下 (角色縮放很大)，位置直接用世界座標設定
        if (beamPrefab != null)
        {
            GameObject beamObject = Instantiate(beamPrefab, Vector3.zero, Quaternion.identity);
            beamObject.name = beamPrefab.name + " (FullBurst)";
            beamVisual = beamObject.GetComponent<BossBeamVisual>();
            if (beamVisual != null) beamVisual.Hide();
        }

        if (chargeOrbPrefab != null)
        {
            chargeOrb = Instantiate(chargeOrbPrefab, Vector3.zero, Quaternion.identity).transform;
            chargeOrb.name = chargeOrbPrefab.name + " (FullBurst Charge)";
            chargeOrb.gameObject.SetActive(false);
        }

        if (missilePrefab != null) missilePool = new GameObjectPool(missilePrefab, null, missileTargets * 2);
    }

    private void OnDisable()
    {
        End();
        for (int i = 0; i < flights.Count; i++) ReleaseMissile(flights[i].missile);
        flights.Clear();
    }

    private void OnDestroy()
    {
        if (beamVisual != null) Destroy(beamVisual.gameObject);
        if (chargeOrb != null) Destroy(chargeOrb.gameObject);
    }

    // 有次數、場上有敵人、不在發動中才發動；回傳是否發動
    public bool TryActivate()
    {
        if (Charges <= 0 || IsActive) return false;

        EnemyTargets.CollectTargetable(candidates);
        if (candidates.Count == 0) return false;

        Charges--;
        if (health != null) health.Heal(healAmount);
        IsActive = true;
        IsCharging = true;
        chargeEndTime = Time.time + chargeTime;
        // 蓄力中不能射擊 (也不能開 F)
        laser.SetWeaponLocked(true);
        if (thrusters != null) thrusters.SetBoosted(true);
        if (cutIn != null) cutIn.Play();
        startSound.Play();
        if (chargeLoop != null) chargeLoop.SetPlaying(true);
        OnSkillStarted?.Invoke();
        return true;
    }

    // 蓄力完：收起光球、換成光束，倒數與飛彈從這裡開始
    private void StartBeam()
    {
        IsCharging = false;
        if (chargeOrb != null) chargeOrb.gameObject.SetActive(false);
        if (chargeLoop != null) chargeLoop.SetPlaying(false);
        if (beamLoop != null) beamLoop.SetPlaying(true);
        laser.SetWeaponLocked(false);
        if (beamVisual != null) laser.BeginBeamOverride(beamVisual, beamDamagePerTick, beamTickInterval, beamOriginForward, beamOriginHeight, duration);
        endTime = Time.time + duration;
        nextMissileTime = Time.time;
    }

    // 光球在光束出發的位置 (角色正中線上)，整段蓄力等速由小長大，加一點脈動
    private void ShowChargeOrb(float progress)
    {
        if (chargeOrb == null) return;

        if (!chargeOrb.gameObject.activeSelf) chargeOrb.gameObject.SetActive(true);
        float grow = Mathf.Lerp(ChargeOrbStartFraction, 1f, Mathf.Clamp01(progress));
        float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 40f);
        chargeOrb.position = laser.PointInFront(beamOriginForward, beamOriginHeight);
        chargeOrb.localScale = Vector3.one * (chargeOrbSize * grow * pulse);
    }

    public bool AddCharges(int amount)
    {
        if (amount <= 0 || Charges >= maxCharges) return false;

        Charges = Mathf.Min(maxCharges, Charges + amount);
        return true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || SceneTransition.IsBusy) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[key].wasPressedThisFrame && !IsActionLocked) TryActivate();
        if (!IsActive) return;

        if (IsCharging)
        {
            if (Time.time < chargeEndTime)
            {
                ShowChargeOrb(chargeTime > 0f ? 1f - (chargeEndTime - Time.time) / chargeTime : 1f);
                return;
            }

            StartBeam();
        }

        if (Time.time >= endTime)
        {
            End();
            return;
        }

        if (Time.time >= nextMissileTime)
        {
            FireMissiles();
            nextMissileTime = Time.time + missileInterval;
        }
    }

    private void End()
    {
        if (!IsActive) return;

        IsActive = false;
        if (IsCharging && laser != null) laser.SetWeaponLocked(false);
        IsCharging = false;
        if (chargeOrb != null) chargeOrb.gameObject.SetActive(false);
        if (laser != null) laser.EndBeamOverride();
        if (thrusters != null) thrusters.SetBoosted(false);
        if (chargeLoop != null) chargeLoop.SetPlaying(false);
        if (beamLoop != null) beamLoop.SetPlaying(false);
    }

    // 最近的 missileTargets 個敵人各一發 (敵人不夠時多的打最近的)
    private void FireMissiles()
    {
        EnemyTargets.CollectTargetable(candidates);
        if (candidates.Count == 0) return;

        DroneStrikeTargeting.Assign(candidates, PositionOf, NeverBoss, transform.position, Mathf.Min(missileTargets, candidates.Count), targets);
        missileSound.Play();
        for (int i = 0; i < targets.Count; i++) Launch(targets[i]);
    }

    private void Launch(EnemyHealth target)
    {
        Vector3 from = NextMuzzlePosition();
        Vector3 to = EnemyTargets.AimPoint(target);
        if (missilePool == null)
        {
            target.TakeDamage(missileDamage);
            return;
        }

        StrikeMissile missile = missilePool.Get(from, Quaternion.identity).GetComponent<StrikeMissile>();
        missile.Launch(from, to, missileFlightTime, BulletPolarity.None, missileLength, missileArrived);
        flights.Add(new MissileFlight { missile = missile, target = target });
    }

    private Vector3 NextMuzzlePosition()
    {
        if (missileMuzzles.Length == 0) return transform.position + Vector3.up * 6f;

        Transform muzzle = missileMuzzles[muzzleIndex % missileMuzzles.Length];
        muzzleIndex++;
        return muzzle != null ? muzzle.position : transform.position + Vector3.up * 6f;
    }

    // 飛彈抵達：目標還活著就造成傷害 (目標在飛行中移動了也算打中)，原地爆炸
    private void HandleMissileArrived(StrikeMissile missile)
    {
        for (int i = 0; i < flights.Count; i++)
        {
            if (flights[i].missile != missile) continue;

            EnemyHealth target = flights[i].target;
            if (target != null && !target.IsDead) target.TakeDamage(missileDamage);
            flights.RemoveAt(i);
            break;
        }

        if (missileImpactPrefab != null)
        {
            GameObject impact = Instantiate(missileImpactPrefab, missile.transform.position, Quaternion.identity);
            impact.transform.localScale = Vector3.one * missileImpactScale;
            Destroy(impact, missileImpactLifetime);
        }

        ReleaseMissile(missile);
    }

    private void ReleaseMissile(StrikeMissile missile)
    {
        if (missile != null && missilePool != null) missilePool.Release(missile.gameObject);
    }
}
