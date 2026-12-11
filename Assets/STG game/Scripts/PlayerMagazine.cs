using System;
using UnityEngine;

// Wakamo 的彈匣：一般射擊 (PlayerLaser 的 Magazine 模式) 每發從這裡取子彈，射完自動換彈。
// 一次裝填 = 一般子彈 loadNormal 發 + 強化子彈 loadEmpowered 發 (強化的最後射，傷害 × empoweredMultiplier 四捨五入，槍口噴火光)。
// F 快速裝填 (PlayerLaser 的 QuickReload 大招)：花任意顏色合計 quickReloadCost 的能量 (先扣多的那色)，
// 立刻再裝一批疊在最上面先射 (可溢補到 capacity，換彈中按下直接結束換彈)，而且接下來 fastShotCount 發的間隔縮短。
// 只有選到 Wakamo 時開啟 (PlayerLoadout 的角色技能元件)
[RequireComponent(typeof(PlayerEnergy))]
public class PlayerMagazine : MonoBehaviour
{
    [Header("Magazine")]
    [SerializeField, Min(1), Tooltip("彈匣上限 (F 溢補最多到這麼多發)")] private int capacity = 8;
    [SerializeField, Min(0), Tooltip("一次裝填的一般子彈數")] private int loadNormal = 3;
    [SerializeField, Min(0), Tooltip("一次裝填的強化子彈數 (放在一般子彈下面，最後才射)")] private int loadEmpowered = 1;
    [SerializeField, Min(1f), Tooltip("強化子彈的傷害倍率 (結果四捨五入)")] private float empoweredMultiplier = 1.5f;
    [SerializeField, Tooltip("子彈會穿過敵人繼續飛 (路上的每個敵人各打一次)")] private bool pierces = true;

    [Header("Timing")]
    [SerializeField, Min(0.01f), Tooltip("每發的間隔 (秒)")] private float shotInterval = 0.8f;
    [SerializeField, Min(0.01f), Tooltip("換彈時間 (秒)：Normal_Reload 動畫的長度")] private float reloadTime = 2.333f;

    [Header("Quick Reload (F)")]
    [SerializeField, Min(0f), Tooltip("F 花的能量 (%，藍黃合計；每格 10%)")] private float quickReloadCost = 40f;
    [SerializeField, Min(0), Tooltip("F 之後有幾發用比較短的間隔")] private int fastShotCount = 4;
    [SerializeField, Min(0.01f), Tooltip("F 之後那幾發的間隔 (秒)")] private float fastShotInterval = 0.3f;

    [Header("Muzzle Flash")]
    [SerializeField, Tooltip("強化子彈射出時槍口的火光 (粒子 Prefab)，可留空")] private GameObject muzzleFlashPrefab;
    [SerializeField, Tooltip("火光的位置 (槍口)，留空用角色位置")] private Transform muzzle;
    [SerializeField, Min(0.01f), Tooltip("火光的縮放")] private float muzzleFlashScale = 0.2f;

    [Header("Empowered Trail")]
    [SerializeField, Tooltip("強化子彈 (第 4 發) 身上纏繞的紅光 (粒子 Prefab，World 空間)，可留空")] private GameObject empoweredTrailPrefab;
    [SerializeField, Min(1), Tooltip("紅光粒子預先生成幾個 (同時在飛的強化子彈數)")] private int trailPoolSize = 3;

    [Header("Sound")]
    [SerializeField, Tooltip("開始換彈的聲音")] private SoundEffect reloadSound = new SoundEffect();

    private ShotMagazine magazine;
    private PlayerEnergy energy;
    private Transform flash;
    private ParticleSystem flashParticles;
    private ParticleSystem[] trails = Array.Empty<ParticleSystem>();
    private int nextTrail;
    private float nextShotTime;
    private float reloadEndTime;
    // 這次換彈實際要花的時間 (含射速 buff / debuff)
    private float reloadDuration;
    private PlayerStatModifiers statModifiers;

    public int Count => magazine.Count;
    public int Capacity => capacity;
    public bool Pierces => pierces;
    public bool IsReloading { get; private set; }
    // 換彈進度 0~1 (HUD 子彈條用)
    public float ReloadProgress => IsReloading ? Mathf.Clamp01(1f - (reloadEndTime - Time.time) / reloadDuration) : 1f;
    public int FastShotsRemaining { get; private set; }
    public int FastShotCount => fastShotCount;
    // 一次裝填的子彈數 (換彈中 HUD 顯示的空位數)
    public int LoadSize => loadNormal + loadEmpowered;
    public float QuickReloadCost => quickReloadCost;
    // 這場戰鬥是否噴過槍口火光 (測試 / 除錯用)
    public bool MuzzleFlashPlayed { get; private set; }
    // 能不能按 F：能量合計夠、彈匣沒滿 (滿了再補只會浪費能量)
    public bool CanQuickReload => magazine.Count < capacity && energy.GetEnergy(BulletPolarity.Blue) + energy.GetEnergy(BulletPolarity.Yellow) >= quickReloadCost - 0.0001f;

    // 子彈數、換彈狀態改變時觸發 (HUD 子彈條)
    public event Action OnChanged;

    private void Awake()
    {
        energy = GetComponent<PlayerEnergy>();
        TryGetComponent(out statModifiers);
        magazine = new ShotMagazine(capacity);
        magazine.Load(loadNormal, loadEmpowered);
        CreateTrails();
        if (muzzleFlashPrefab == null) return;

        // 火光只建一個，每次射強化子彈時移到槍口重播
        GameObject instance = Instantiate(muzzleFlashPrefab);
        instance.name = muzzleFlashPrefab.name;
        flash = instance.transform;
        flash.localScale = muzzleFlashPrefab.transform.localScale * muzzleFlashScale;
        flashParticles = instance.GetComponent<ParticleSystem>();
        if (flashParticles != null) flashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDestroy()
    {
        if (flash != null) Destroy(flash.gameObject);
        for (int i = 0; i < trails.Length; i++)
        {
            if (trails[i] != null) Destroy(trails[i].gameObject);
        }
    }

    // 紅光粒子預先生成 (射擊時不 Instantiate)；平常停著
    private void CreateTrails()
    {
        if (empoweredTrailPrefab == null) return;

        trails = new ParticleSystem[trailPoolSize];
        for (int i = 0; i < trails.Length; i++)
        {
            GameObject instance = Instantiate(empoweredTrailPrefab);
            instance.name = empoweredTrailPrefab.name;
            trails[i] = instance.GetComponent<ParticleSystem>();
            if (trails[i] != null) trails[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // 輪流拿一個紅光粒子給強化子彈 (沒設定時回傳 null)
    public ParticleSystem TakeEmpoweredTrail()
    {
        if (trails.Length == 0) return null;

        ParticleSystem trail = trails[nextTrail];
        nextTrail = (nextTrail + 1) % trails.Length;
        return trail;
    }

    private void Update()
    {
        if (IsReloading && Time.time >= reloadEndTime) FinishReload();
    }

    // 到了間隔、彈匣有子彈才射：取出最上面一發；射空就開始換彈
    public bool TryFire(out bool empowered)
    {
        empowered = false;
        if (IsReloading || Time.time < nextShotTime || !magazine.TryTake(out empowered)) return false;

        if (FastShotsRemaining > 0) FastShotsRemaining--;
        nextShotTime = Time.time + (FastShotsRemaining > 0 ? fastShotInterval : shotInterval / FireRate);
        if (empowered) PlayMuzzleFlash();
        if (magazine.Count == 0) StartReload();
        OnChanged?.Invoke();
        return true;
    }

    private float FireRate => statModifiers != null ? statModifiers.FireRate : 1f;

    // 這發的傷害 (強化子彈 × 倍率四捨五入)
    public int DamageFor(int baseDamage, bool empowered)
    {
        return empowered ? ShotMagazine.EmpoweredDamage(baseDamage, empoweredMultiplier) : baseDamage;
    }

    // F：扣能量 → 結束換彈 → 疊上一批新子彈 → 接下來幾發加速；不能用時回傳 false
    public bool TryQuickReload()
    {
        if (!CanQuickReload) return false;
        if (!EnergySplit.SpendFromFuller(energy.GetEnergy(BulletPolarity.Blue), energy.GetEnergy(BulletPolarity.Yellow), quickReloadCost,
            out float spendBlue, out float spendYellow)) return false;

        energy.Drain(BulletPolarity.Blue, spendBlue);
        energy.Drain(BulletPolarity.Yellow, spendYellow);
        IsReloading = false;
        magazine.Load(loadNormal, loadEmpowered);
        FastShotsRemaining = fastShotCount;
        // 正在等一般間隔時，改成從上一發算起的短間隔
        nextShotTime = Mathf.Min(nextShotTime, nextShotTime - shotInterval + fastShotInterval);
        OnChanged?.Invoke();
        return true;
    }

    // 從最上面 (下一發 = 0) 數第 index 發是不是強化子彈
    public bool IsEmpoweredFromTop(int index) => magazine.IsEmpoweredFromTop(index);

    private void StartReload()
    {
        IsReloading = true;
        reloadDuration = reloadTime / (statModifiers != null ? statModifiers.ReloadSpeed : 1f);
        reloadEndTime = Time.time + reloadDuration;
        reloadSound.Play();
    }

    private void FinishReload()
    {
        IsReloading = false;
        magazine.Load(loadNormal, loadEmpowered);
        OnChanged?.Invoke();
    }

    private void PlayMuzzleFlash()
    {
        MuzzleFlashPlayed = true;
        if (flash == null) return;

        Transform anchor = muzzle != null ? muzzle : transform;
        flash.SetPositionAndRotation(anchor.position, anchor.rotation);
        if (flashParticles == null) return;

        flashParticles.Clear(true);
        flashParticles.Play(true);
    }
}
