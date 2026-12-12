using UnityEngine;
using UnityEngine.InputSystem;

// 玩家武器：按住射擊鍵朝滑鼠游標方向攻擊，有兩種模式 (數值與方式依角色設定檔，見 ApplyWeapon)。
// 一般射擊 — 一小段一小段的光束子彈 (顏色跟隨目前極性)，打到第一個敵人造成傷害；不消除敵方子彈、不耗能量。
//   連射 (Rio)：按住一直射；三連射 (Toki，半自動)：扣一下板機射完一組，按住則每組之間等一段時間。
// 大招 — 按 F 花藍、黃能量各一筆，開啟一段時間的綠色 (藍黃合併) 攻擊，同時消除藍、黃兩色子彈 (紅色攻擊仍只能閃避)：
//   光束 (Rio)：持續傷害的粗光束；綠色子彈 (Toki)：按住全自動連射。時間到自動回到一般射擊
//   能量球 (Arisu)：接下來幾發改成拋物線能量球 (PlayerOrbLauncher)，射完才回到一般射擊
//   快速裝填 (Wakamo)：一般射擊是彈匣 (PlayerMagazine，綠色貫穿子彈)，F 花任意顏色的能量補子彈並加快射速
// 技能可以暫時換掉攻擊：裝甲機槍 (Toki 的 Q)、卡通光束 (Arisu 的 Q，BeginBeamOverride)
[RequireComponent(typeof(PlayerPolarity))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerEnergy))]
public class PlayerLaser : MonoBehaviour, ICombatPhaseListener, IAimSource
{
    [Header("Input")]
    [SerializeField, Tooltip("按住滑鼠左鍵射擊")] private bool fireWithMouse = true;
    [SerializeField, Tooltip("另一個可按住射擊的鍵盤按鍵")] private Key alternateFireKey = Key.J;
    [SerializeField, Tooltip("開啟大招光束的按鍵")] private Key burstKey = Key.F;

    [Header("Aim")]
    [SerializeField, Tooltip("射擊起點，留空時以角色位置往上 originHeight 計算")] private Transform beamOrigin;
    [SerializeField, Tooltip("射擊起點離地高度 (未指定 beamOrigin 時；Toki 裝甲機槍也用這個高度)")] private float originHeight = 5.8f;
    [SerializeField, Tooltip("射擊起點往瞄準方向前移的距離，避免從角色身體中間射出")] private float originForwardOffset = 2.5f;
    [SerializeField, Tooltip("槍口 (fire_01)：有指定時子彈直接從槍口射出，不用上面的起點設定 (換角色時由 PlayerLoadout 指定)")] private Transform muzzle;
    [SerializeField, Tooltip("射程 (m)")] private float maxRange = 150f;

    [Header("Normal Shot")]
    [SerializeField, Tooltip("一般射擊的光束子彈外觀 (需帶 LineRenderer)")] private GameObject shotPrefab;
    [SerializeField, Tooltip("連射 (按住一直射) 或三連射 (半自動)")] private PlayerShotMode shotMode = PlayerShotMode.FullAuto;
    [SerializeField, Min(0.1f), Tooltip("連射時每秒射出幾發")] private float shotsPerSecond = 8f;
    [SerializeField, Min(1), Tooltip("三連射：一組幾發")] private int volleyCount = 3;
    [SerializeField, Min(0.01f), Tooltip("三連射：同一組每發的間隔 (秒)")] private float volleyShotInterval = 0.07f;
    [SerializeField, Min(0f), Tooltip("三連射：一組射完到下一組的間隔 (秒)")] private float volleyCooldown = 0.9f;
    [SerializeField, Min(1f), Tooltip("子彈飛行速度 (m/s)")] private float shotSpeed = 150f;
    [SerializeField, Min(0.1f), Tooltip("每發光束的長度 (m)")] private float shotLength = 7f;
    [SerializeField, Min(0.05f), Tooltip("子彈的命中判定半徑 (m)")] private float shotHitRadius = 0.8f;
    [SerializeField, Min(1), Tooltip("每發的傷害")] private int shotDamage = 1;
    [SerializeField, Min(0.1f), Tooltip("子彈粗細與命中判定的倍率")] private float shotScale = 1f;
    [SerializeField, Tooltip("一般子彈的材質，留空用子彈 Prefab 原本的 (角色設定檔會覆蓋)")] private Material shotMaterial;
    [SerializeField, Tooltip("各武器專屬火光細線材質 (依 PlayerShotStyle 索引：1=Rio手槍, 2=Toki步槍, 3=Arisu光束步槍, 4=Wakamo狙擊)")] private Material[] styleMaterials = System.Array.Empty<Material>();
    [SerializeField, Tooltip("藍色極性的子彈顏色 (偏白的淡藍，和敵方子彈區分)")] private Color blueColor = new Color(0.5f, 0.6f, 1f, 1f);
    [SerializeField, Tooltip("黃色極性的子彈顏色 (偏白的淡黃，和敵方子彈區分)")] private Color yellowColor = new Color(1f, 0.93f, 0.55f, 1f);

    [Header("Burst Beam")]
    [SerializeField, Tooltip("綠色光束或綠色全自動子彈")] private PlayerBurstMode burstMode = PlayerBurstMode.Beam;
    [SerializeField, Tooltip("大招光束外觀 Prefab (需帶有 LaserBeamVisual)")] private GameObject beamPrefab;
    [SerializeField, Min(0.1f), Tooltip("按下後可以使用光束的時間 (秒)")] private float burstDuration = 5f;
    [SerializeField, Min(0f), Tooltip("開啟時藍、黃能量各扣多少 (%)，任一色不足就無法開啟")] private float burstEnergyCost = 30f;
    [SerializeField, Tooltip("光束顏色 (藍 + 黃 = 綠)")] private Color burstColor = new Color(0.3f, 1f, 0.35f, 1f);
    [SerializeField, Tooltip("光束外觀寬度")] private float beamWidth = 10f;
    [SerializeField, Tooltip("光束判定半徑 (m)，越大越容易掃到子彈")] private float hitRadius = 3f;
    [SerializeField, Tooltip("光束每次判定造成的傷害")] private int damagePerTick = 1;
    [SerializeField, Tooltip("光束傷害判定間隔 (秒)")] private float tickInterval = 0.1f;
    [SerializeField, Min(0.1f), Tooltip("綠色子彈：每秒射出幾發")] private float burstShotsPerSecond = 10f;
    [SerializeField, Min(1), Tooltip("綠色子彈：每發的傷害")] private int burstShotDamage = 2;

    [Header("Layers")]
    [SerializeField, Tooltip("會被打中的敵人 Layer")] private LayerMask enemyLayers;
    [SerializeField, Tooltip("大招光束可消除的敵方子彈 Layer")] private LayerMask bulletLayers;

    [Header("Phase Transition")]
    [SerializeField, Min(0f), Tooltip("進入 Boss 戰後幾秒內無法射擊 (與相機轉場時間相同)")] private float bossTransitionLockDuration = 2f;

    // 連射最多同時在場上的子彈數 (射速 × 飛行時間，再留餘裕)
    private const int ShotPoolSize = 32;

    private LaserBeamTracer beamTracer;
    private PlayerShotVolley volley;
    private readonly Camera[] cameraBuffer = new Camera[4];
    private PlayerPolarity playerPolarity;
    private PlayerMovement playerMovement;
    private PlayerEnergy playerEnergy;
    private LaserBeamVisual beamVisual;
    private float tickTimer;
    private float nextShotTime;
    private float lockedUntil;
    private float burstUntil;
    private bool isFiring;
    private bool beamShowing;
    // 三連射：這一組還剩幾發、下一發 / 下一組最早什麼時候可以射
    private int volleyRemaining;
    private float nextVolleyShotTime;
    private float nextVolleyTime;
    // 裝甲機槍 / 武器鎖 (Toki 的 Q)
    private bool armorGunActive;
    private Transform[] armorMuzzles = System.Array.Empty<Transform>();
    private int armorMuzzleIndex;
    private float armorShotsPerSecond = 8f;
    private int armorShotDamage = 1;
    private bool weaponLocked;
    private PlayerActionLock actionLock;
    // 能量球 (Arisu 的 F)：這次 F 還剩幾發
    private PlayerOrbLauncher orbLauncher;
    private int orbsRemaining;
    // 彈匣 (Wakamo 的一般射擊與 F)
    private PlayerMagazine magazine;
    // 卡通光束 (Arisu 的 Q)：按住射擊時取代所有攻擊
    private BossBeamVisual overrideBeam;
    private int overrideDamagePerTick;
    private float overrideTickInterval;
    private float overrideBeamTime;
    private float overrideBeamDuration;
    private bool overrideBeamShowing;
    private float overrideOriginForward;
    private float overrideOriginHeight;
    private PlayerShotStyle shotStyle = PlayerShotStyle.Default;
    private float defaultShotLength;
    private bool hasDefaultShotLength;

    // 展示影片錄製／自動化腳本用的程式化操作覆寫（正常遊玩時保持預設 false / null）
    public bool ForceFireOverride { get; set; }
    public Vector3? AimPointOverride { get; set; }

    public bool IsFiring => isFiring;
    // 目前是一組一組射 (三連射角色、F 大招沒開)：動畫每組播一次三連射，不播循環射擊
    // 彈匣 (Wakamo) 也是一發一發射：每發播一次射擊動作
    public bool FiresInVolleys => (shotMode == PlayerShotMode.Magazine || (shotMode == PlayerShotMode.Volley && !IsBurstActive)) && !armorGunActive && !IsBeamOverrideActive;
    // 裝甲機槍 (Toki 的 Q) 使用中：全自動綠色子彈，輪流從各個槍管射出
    public bool IsArmorGunActive => armorGunActive;
    public bool IsWeaponLocked => weaponLocked;
    // F 能量球模式中 (Arisu 舉槍 Public01 的姿勢，射完五發才結束)
    public bool IsLobbing => burstMode == PlayerBurstMode.LobbedOrbs && orbsRemaining > 0;
    // 攻擊被技能換成卡通光束 (Arisu 的 Q)
    public bool IsBeamOverrideActive => overrideBeam != null;
    // 最近一次開槍的方向 (WeaponAim 用來把槍管對準)
    public Vector3 AimDirection { get; private set; } = Vector3.forward;
    // 子彈 / 光束出發的位置 (槍口；沒設定槍口時在角色上方 originHeight)，技能的蓄力光球也放這裡
    public Vector3 FirePoint => muzzle != null ? muzzle.position : beamOrigin != null ? beamOrigin.position : transform.position + Vector3.up * originHeight;
    // 角色面向正中線上、前方 forward 公尺、離腳底 height 公尺的點
    public Vector3 PointInFront(float forward, float height) => transform.position + FlatForward() * forward + Vector3.up * height;
    // 卡通光束 (Arisu 的 Q) 最近一次的起點
    public Vector3 OverrideBeamStart { get; private set; }
    // 能量球 (槍朝上拋射) 與卡通光束 (Exs 的姿勢) 期間不做一般射擊的握槍 / 對準修正，照動畫的姿勢
    // 換彈中 (Wakamo) 也不做：就算按著攻擊鍵，也要看得到換彈動作
    bool IAimSource.IsAiming => isFiring && !IsLobbing && !IsBeamOverrideActive && !IsReloading;
    // 彈匣換彈中 (Wakamo)
    public bool IsReloading => shotMode == PlayerShotMode.Magazine && magazine != null && magazine.IsReloading;
    // 快速裝填 (Wakamo) = 還有加速的子彈
    public bool IsBurstActive => burstMode == PlayerBurstMode.LobbedOrbs ? orbsRemaining > 0
        : burstMode == PlayerBurstMode.QuickReload ? magazine != null && magazine.FastShotsRemaining > 0
        : Time.time < burstUntil;
    // 大招剩餘秒數 (能量球模式 = 剩幾發、快速裝填 = 剩幾發加速)，供 UI 顯示
    public float BurstTimeRemaining => burstMode == PlayerBurstMode.LobbedOrbs ? orbsRemaining
        : burstMode == PlayerBurstMode.QuickReload ? (magazine != null ? magazine.FastShotsRemaining : 0)
        : Mathf.Max(0f, burstUntil - Time.time);
    public int ActiveShotCount => volley != null ? volley.ActiveCount : 0;
    public float BurstDuration => burstMode == PlayerBurstMode.LobbedOrbs && orbLauncher != null ? orbLauncher.OrbCount
        : burstMode == PlayerBurstMode.QuickReload && magazine != null ? magazine.FastShotCount
        : burstDuration;
    // 大招開啟時觸發一次 (對話框等外部系統訂閱)
    public event System.Action OnBurstStarted;
    // 每射出一發子彈觸發一次 (槍聲由角色語音組依 LastShotKind 決定)
    public event System.Action OnShotFired;
    // 最近一發子彈的種類 (一般 / F 連射 / 裝甲機槍)
    public PlayerShotKind LastShotKind { get; private set; }
    // 三連射每一組開始時 (動畫用來每組播一次射擊動作)
    public event System.Action OnVolleyStarted;
    // 現在按 F 能不能開大招：藍、黃能量都夠，而且不在發動中 (技能卡用來顯示可用 / 能量不足)
    // 快速裝填 (Wakamo)：藍黃合計夠、彈匣沒滿就能按 (加速中也可以再補)
    // 開大招要的藍、黃能量各多少 (能量條到這裡閃一下)
    public float BurstEnergyCost => burstEnergyCost;
    public bool CanStartBurst => burstMode == PlayerBurstMode.QuickReload
        ? !armorGunActive && !IsBeamOverrideActive && !weaponLocked && magazine != null && magazine.CanQuickReload
        : !IsBurstActive && !armorGunActive && !IsBeamOverrideActive && !weaponLocked && playerEnergy != null
        && (burstMode != PlayerBurstMode.LobbedOrbs || orbLauncher != null)
        && playerEnergy.GetEnergy(BulletPolarity.Blue) >= burstEnergyCost
        && playerEnergy.GetEnergy(BulletPolarity.Yellow) >= burstEnergyCost;

    private void Awake()
    {
        playerPolarity = GetComponent<PlayerPolarity>();
        playerMovement = GetComponent<PlayerMovement>();
        actionLock = GetComponent<PlayerActionLock>();
        playerEnergy = GetComponent<PlayerEnergy>();
        TryGetComponent(out orbLauncher);
        TryGetComponent(out magazine);
        TryGetComponent(out statModifiers);
        if (RequiredReference.IsMissing(beamPrefab, nameof(beamPrefab), this)) return;
        if (RequiredReference.IsMissing(shotPrefab, nameof(shotPrefab), this)) return;
        beamTracer = new LaserBeamTracer(hitRadius, maxRange, enemyLayers, bulletLayers);
        volley = new PlayerShotVolley(shotPrefab, ShotPoolSize, shotHitRadius, enemyLayers, bulletLayers);

        // 光束外觀不掛在角色底下，端點直接用世界座標設定
        GameObject beamObject = Instantiate(beamPrefab, Vector3.zero, Quaternion.identity);
        beamObject.name = beamPrefab.name;
        beamVisual = beamObject.GetComponent<LaserBeamVisual>();

        // 光束外觀缺元件或因自身欄位缺漏而停用時，武器也停用，避免之後每幀呼叫 Show 時才丟 NullReferenceException
        if (RequiredReference.IsMissing(beamVisual, nameof(beamPrefab) + " 上的 LaserBeamVisual", this) || !beamVisual.enabled)
        {
            enabled = false;
            Destroy(beamObject);
        }
    }

    private void OnDisable()
    {
        volleyRemaining = 0;
        orbsRemaining = 0;
        StopFiring();
        if (volley != null) volley.Clear();
    }

    private void OnDestroy()
    {
        if (volley != null) volley.DestroyVisuals();
    }

    // 換成選到的角色的武器數值 (PlayerLoadout 在戰鬥開始前呼叫)；Inspector 上的數值只是沒有設定檔時的預設
    // 每個角色握槍的位置不同，子彈要從當前角色的槍口出去
    public void SetMuzzle(Transform newMuzzle)
    {
        muzzle = newMuzzle;
    }

    public void ApplyWeapon(CharacterWeaponStats stats)
    {
        if (!hasDefaultShotLength)
        {
            defaultShotLength = shotLength;
            hasDefaultShotLength = true;
        }
        shotStyle = stats.shotStyle;
        shotMode = stats.shotMode;
        shotsPerSecond = Mathf.Max(0.1f, stats.shotsPerSecond);
        shotDamage = Mathf.Max(1, stats.shotDamage);
        shotScale = stats.shotScale > 0f ? stats.shotScale : 1f;
        shotMaterial = stats.shotMaterial;
        shotLength = stats.shotLength > 0f ? stats.shotLength : StyleShotLength(shotStyle, defaultShotLength);
        volleyCount = Mathf.Max(1, stats.volleyCount);
        volleyShotInterval = Mathf.Max(0.01f, stats.volleyShotInterval);
        volleyCooldown = Mathf.Max(0f, stats.volleyCooldown);
        burstMode = stats.burstMode;
        burstDuration = Mathf.Max(0.1f, stats.burstDuration);
        burstEnergyCost = Mathf.Max(0f, stats.burstEnergyCost);
        damagePerTick = Mathf.Max(1, stats.burstDamagePerTick);
        tickInterval = Mathf.Max(0.01f, stats.burstTickInterval);
        burstShotsPerSecond = Mathf.Max(0.1f, stats.burstShotsPerSecond);
        burstShotDamage = Mathf.Max(1, stats.burstShotDamage);
    }

    // 換成裝甲機槍 (Toki 的 Q)：按住全自動射綠色子彈 (消藍黃彈)，依序從 muzzles 各槍管射出；F 大招不能用 (使用中的直接結束)
    public void BeginArmorGun(Transform[] muzzles, float shotsPerSecond, int damage)
    {
        armorGunActive = true;
        armorMuzzles = muzzles ?? System.Array.Empty<Transform>();
        armorMuzzleIndex = 0;
        armorShotsPerSecond = Mathf.Max(0.1f, shotsPerSecond);
        armorShotDamage = Mathf.Max(1, damage);
        burstUntil = 0f;
        volleyRemaining = 0;
    }

    public void EndArmorGun()
    {
        armorGunActive = false;
        StopFiring();
    }

    // 攻擊換成卡通光束 (Arisu 的 Q)：不用按，從角色正前方 (originForward、originHeight) 往面向照射，
    // 每 tickInterval 秒對最近的敵人造成傷害、消藍黃彈；F 不能用 (能量球模式中的直接結束)
    public void BeginBeamOverride(BossBeamVisual visual, int damagePerTick, float tickInterval, float originForward, float originHeight, float totalDuration = 0f)
    {
        overrideBeam = visual;
        overrideOriginForward = originForward;
        overrideOriginHeight = originHeight;
        overrideDamagePerTick = Mathf.Max(1, damagePerTick);
        overrideTickInterval = Mathf.Max(0.01f, tickInterval);
        overrideBeamDuration = Mathf.Max(0f, totalDuration);
        tickTimer = 0f;
        burstUntil = 0f;
        orbsRemaining = 0;
        volleyRemaining = 0;
        if (overrideBeam != null) overrideBeam.Hide();
    }

    public void EndBeamOverride()
    {
        HideOverrideBeam();
        overrideBeam = null;
        StopFiring();
    }

    // 鎖住武器 (例如 Toki 發射光束砲時)：不能射擊
    public void SetWeaponLocked(bool locked)
    {
        weaponLocked = locked;
        if (locked)
        {
            volleyRemaining = 0;
            StopFiring();
        }
    }

    // 進入 Boss 戰的轉場 (相機移到 Boss 視角) 期間鎖住武器，避免在畫面還在移動時亂射
    public void OnCombatPhaseChanged(CombatPhase phase)
    {
        if (phase == CombatPhase.Boss) lockedUntil = Time.time + bossTransitionLockDuration;
    }

    private void Update()
    {
        // 開場 START 前、暫停中、結算中或轉場期間不接受射擊／大招輸入
        if (Time.timeScale <= 0f || SceneTransition.IsBusy)
        {
            StopFiring();
            return;
        }

        // 已射出的子彈放開射擊鍵後仍繼續飛
        volley.Tick(Time.deltaTime);

        // 變成雞等「不能攻擊」狀態：和武器鎖住一樣，不射擊也不能開大招
        if (Time.time < lockedUntil || weaponLocked || (actionLock != null && actionLock.IsLocked))
        {
            volleyRemaining = 0;
            StopFiring();
            return;
        }

        TryStartBurst();
        // 這一幀內按下又放開 (點一下) 也算扣板機；三連射一組還沒射完時放開也會射完
        bool triggerHeld = IsFirePressed() || WasFirePressedThisFrame();
        // 卡通光束 (Arisu 的 Q) 不用按：一直往角色面向照射
        if (IsBeamOverrideActive)
        {
            FireOverrideBeamAlongFacing(triggerHeld);
            return;
        }

        if (!triggerHeld && volleyRemaining == 0)
        {
            StopFiring();
            return;
        }

        Vector3 origin = FirePoint;
        Transform activeMuzzle = muzzle;
        if (armorGunActive && armorMuzzles.Length > 0)
        {
            // 外骨骼槍管舉得比敵人高 (BA 動作約 9 m)：水平位置跟著槍管，高度固定 originHeight (不受動作影響)，子彈才打得到
            activeMuzzle = armorMuzzles[armorMuzzleIndex % armorMuzzles.Length];
            if (activeMuzzle != null) origin = new Vector3(activeMuzzle.position.x, transform.position.y + originHeight, activeMuzzle.position.z);
        }
        else if (activeMuzzle != null)
        {
            // Wakamo 等角色在後座力舉槍動畫時，槍口 (fire_01) 高度會升至 8~14 m 超過敵人碰撞體頂部：
            // 水平位置保留槍口，高度上限壓在射擊平面 (originHeight)，避免子彈從敵人頭頂飛過打不到！
            float maxShotY = transform.position.y + originHeight;
            if (origin.y > maxShotY) origin.y = maxShotY;
        }

        Vector3 direction = GetAimDirection(origin);
        AimDirection = direction;
        playerMovement.SetFacingOverride(direction);
        Vector3 start = activeMuzzle != null ? origin : origin + direction * originForwardOffset;
        isFiring = true;

        if (armorGunActive) FireArmorShots(start, direction);
        else if (IsBurstActive && burstMode != PlayerBurstMode.QuickReload)
        {
            volleyRemaining = 0;
            if (burstMode == PlayerBurstMode.Beam) FireBeam(start, direction);
            else if (burstMode == PlayerBurstMode.LobbedOrbs) FireOrb(origin, direction);
            else FireGreenShots(start, direction);
        }
        else if (shotMode == PlayerShotMode.Magazine) FireMagazine(start, direction, triggerHeld);
        else if (shotMode == PlayerShotMode.Volley) FireVolley(start, direction, triggerHeld);
        else FireShots(start, direction);
    }

    // 藍、黃能量都夠才開啟，兩色各扣一筆；光束使用中再按不會重複扣
    private void TryStartBurst()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[burstKey].wasPressedThisFrame) return;
        TriggerBurstProgrammatically();
    }

    // 程式化發動 F 大招（與按下 F 鍵走完全相同流程，供展示影片錄製或測試使用）
    public bool TriggerBurstProgrammatically()
    {
        if (!CanStartBurst) return false;

        if (burstMode == PlayerBurstMode.QuickReload)
        {
            if (magazine.TryQuickReload())
            {
                OnBurstStarted?.Invoke();
                return true;
            }
            return false;
        }

        playerEnergy.TrySpend(BulletPolarity.Blue, burstEnergyCost);
        playerEnergy.TrySpend(BulletPolarity.Yellow, burstEnergyCost);
        burstUntil = Time.time + burstDuration;
        volleyRemaining = 0;
        if (burstMode == PlayerBurstMode.LobbedOrbs) orbsRemaining = orbLauncher.OrbCount;
        tickTimer = 0f;
        OnBurstStarted?.Invoke();
        return true;
    }

    // 綠色光束以 None 為「放行的顏色」：藍、黃子彈都會被消除，紅色 (None) 攻擊不受影響
    private void FireBeam(Vector3 start, Vector3 direction)
    {
        float length = beamTracer.Trace(start, direction, BulletPolarity.None, out EnemyHealth target);
        beamVisual.Show(start, start + direction * length, burstColor, beamWidth, target != null);
        beamShowing = true;

        tickTimer -= Time.deltaTime;
        if (target != null && tickTimer <= 0f)
        {
            target.TakeDamage(ScaledDamage(damagePerTick));
            tickTimer = tickInterval;
        }
    }

    // 能量球：每 LaunchInterval 秒射一顆，落點 = 游標指的敵人中心或地面 (夾在射程範圍內)；最後一顆射出就結束大招
    private void FireOrb(Vector3 origin, Vector3 direction)
    {
        HideBeam();
        if (Time.time < nextShotTime) return;

        Vector3 ground = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        Vector2 limits = orbLauncher.RangeLimits;
        Vector3 target = AimOrbTarget(origin, ground, direction, limits);
        orbLauncher.Launch(origin, target);
        orbsRemaining--;
        // 最後一發能量球射完切回 Volley 一般射擊時，同步推後 nextVolleyTime，避免下一幀立刻多射出一發一般子彈
        float cooldown = orbsRemaining == 0
            ? Mathf.Max(orbLauncher.LaunchInterval, volleyCooldown / FireRateMultiplier)
            : orbLauncher.LaunchInterval;
        nextShotTime = Time.time + cooldown;
        nextVolleyTime = Mathf.Max(nextVolleyTime, nextShotTime);
    }

    // 游標指到的落點：若游標正指著敵人或 Boss，直接精準鎖定該敵人水平中心 (消除俯視角視差落偏!)；否則用與 GetAimDirection 相同的射擊高度平面
    private Vector3 AimOrbTarget(Vector3 origin, Vector3 ground, Vector3 fallbackDirection, Vector2 limits)
    {
        if (AimPointOverride.HasValue)
        {
            Vector3 toTarget = AimPointOverride.Value - ground;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            Vector3 dir = dist > 0.01f ? toTarget / dist : fallbackDirection;
            return ground + dir * Mathf.Clamp(dist, limits.x, limits.y);
        }

        Camera cam = GetActiveCamera();
        Mouse mouse = Mouse.current;
        if (cam == null || mouse == null) return ground + fallbackDirection * Mathf.Clamp(limits.y * 0.5f, limits.x, limits.y);

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit enemyHit, 260f, enemyLayers, QueryTriggerInteraction.Collide))
        {
            Vector3 toEnemy = enemyHit.collider.bounds.center - ground;
            toEnemy.y = 0f;
            float dist = toEnemy.magnitude;
            Vector3 dir = dist > 0.01f ? toEnemy / dist : fallbackDirection;
            return ground + dir * Mathf.Clamp(dist, limits.x, limits.y);
        }

        Plane aimPlane = new Plane(Vector3.up, origin);
        if (!aimPlane.Raycast(ray, out float enter)) return ground + fallbackDirection * Mathf.Clamp(limits.y * 0.5f, limits.x, limits.y);

        Vector3 offset = ray.GetPoint(enter) - ground;
        offset.y = 0f;
        float planeDist = offset.magnitude;
        Vector3 planeDir = planeDist > 0.01f ? offset / planeDist : fallbackDirection;
        return ground + planeDir * Mathf.Clamp(planeDist, limits.x, limits.y);
    }

    // 光束沿角色面向照射 (光束跟著身體轉，不會和姿勢對不上)；按住射擊時讓角色轉向游標，放開就回到移動方向
    private void FireOverrideBeamAlongFacing(bool triggerHeld)
    {
        // 起點固定在角色正前方的正中線上：Exs01 的電磁砲會甩到身側 / 身後，跟著槍口光束會偏
        Vector3 start = PointInFront(overrideOriginForward, overrideOriginHeight);
        if (triggerHeld) playerMovement.SetFacingOverride(GetAimDirection(start));
        else playerMovement.ClearFacingOverride();

        Vector3 direction = FlatForward();
        AimDirection = direction;
        isFiring = true;
        OverrideBeamStart = start;
        FireOverrideBeam(start, direction);
    }

    private Vector3 FlatForward()
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
    }

    // 卡通光束：停在最近的敵人身上，途中的藍黃子彈全部消除；剛出現時粗細由 0 長到滿
    private void FireOverrideBeam(Vector3 start, Vector3 direction)
    {
        HideBeam();
        float length = beamTracer.Trace(start, direction, BulletPolarity.None, out EnemyHealth target);
        overrideBeamTime = overrideBeamShowing ? overrideBeamTime + Time.deltaTime : 0f;
        overrideBeamShowing = true;
        float grow = Mathf.Clamp01(overrideBeamTime / OverrideBeamGrowTime);
        // 結尾前快速收束成細雷射線 (鋼彈光束砲的經典收尾感)
        float fade = overrideBeamDuration > 0f
            ? Mathf.Clamp01((overrideBeamDuration - overrideBeamTime) / OverrideBeamFadeTime)
            : 1f;
        overrideBeam.SetBeam(start, start + direction * length, Mathf.Min(grow, fade));

        tickTimer -= Time.deltaTime;
        if (target != null && tickTimer <= 0f)
        {
            target.TakeDamage(overrideDamagePerTick);
            tickTimer = overrideTickInterval;
        }
    }

    private const float OverrideBeamGrowTime = 0.08f;
    private const float OverrideBeamFadeTime = 0.22f;

    private void HideOverrideBeam()
    {
        if (!overrideBeamShowing) return;

        overrideBeamShowing = false;
        if (overrideBeam != null) overrideBeam.Hide();
    }

    // buff / debuff 的倍率 (HoverCraft 溢傷機制)；沒有元件 = 1 倍
    private PlayerStatModifiers statModifiers;
    private float FireRateMultiplier => statModifiers != null ? statModifiers.FireRate : 1f;
    private int ScaledDamage(int damage) => statModifiers != null ? PlayerStatModifiers.ScaleDamage(damage, statModifiers.Damage) : damage;

    private void FireShots(Vector3 start, Vector3 direction)
    {
        HideBeam();
        if (Time.time < nextShotTime) return;

        FireOne(start, direction, shotDamage, ShotColor(), playerPolarity.CurrentPolarity, false, PlayerShotKind.Normal);
        nextShotTime = Time.time + 1f / (shotsPerSecond * FireRateMultiplier);
    }

    // 三連射：沒在射的時候扣板機開始一組 (距離上一組射完要隔 volleyCooldown)，之後每 volleyShotInterval 射一發直到射完
    private void FireVolley(Vector3 start, Vector3 direction, bool triggerHeld)
    {
        HideBeam();
        if (volleyRemaining == 0)
        {
            if (!triggerHeld || Time.time < nextVolleyTime || Time.time < nextShotTime) return;

            volleyRemaining = volleyCount;
            nextVolleyShotTime = Time.time;
            OnVolleyStarted?.Invoke();
        }

        if (Time.time < nextVolleyShotTime) return;

        FireOne(start, direction, shotDamage, ShotColor(), playerPolarity.CurrentPolarity, false, PlayerShotKind.Normal);
        volleyRemaining--;
        nextVolleyShotTime = Time.time + volleyShotInterval / FireRateMultiplier;
        if (volleyRemaining == 0) nextVolleyTime = Time.time + volleyCooldown / FireRateMultiplier;
    }

    // 彈匣 (Wakamo)：按住時每到間隔從彈匣取一發，綠色、貫穿、消藍黃彈；換彈中不能射。
    // 每發都播一次射擊動作 (OnVolleyStarted)
    private void FireMagazine(Vector3 start, Vector3 direction, bool triggerHeld)
    {
        HideBeam();
        if (!triggerHeld || magazine == null || !magazine.TryFire(out bool empowered)) return;

        OnVolleyStarted?.Invoke();
        // 綠色消彈子彈，但用角色自己的材質 (一般混合，加亮的綠疊在淺藍場地上看不清楚)
        // 強化子彈 (第 4 發) 身上纏著紅光
        FireOne(start, direction, magazine.DamageFor(shotDamage, empowered), burstColor, BulletPolarity.None, true,
            empowered ? PlayerShotKind.Empowered : PlayerShotKind.Normal, magazine.Pierces, shotMaterial,
            empowered ? magazine.TakeEmpoweredTrail() : null);
    }

    // 綠色全自動：按住就連射，子彈消掉路上的藍、黃子彈
    private void FireGreenShots(Vector3 start, Vector3 direction)
    {
        HideBeam();
        if (Time.time < nextShotTime) return;

        FireOne(start, direction, burstShotDamage, burstColor, BulletPolarity.None, true, PlayerShotKind.Burst);
        nextShotTime = Time.time + 1f / burstShotsPerSecond;
    }

    // 裝甲機槍：按住全自動，每發換下一根槍管
    private void FireArmorShots(Vector3 start, Vector3 direction)
    {
        HideBeam();
        if (Time.time < nextShotTime) return;

        FireOne(start, direction, armorShotDamage, burstColor, BulletPolarity.None, true, PlayerShotKind.Armor);
        nextShotTime = Time.time + 1f / armorShotsPerSecond;
        if (armorMuzzles.Length > 0) armorMuzzleIndex = (armorMuzzleIndex + 1) % armorMuzzles.Length;
    }

    private void FireOne(
        Vector3 start,
        Vector3 direction,
        int damage,
        Color color,
        BulletPolarity polarity,
        bool cancelsBullets,
        PlayerShotKind kind,
        bool pierces = false,
        Material materialOverride = null,
        ParticleSystem trail = null)
    {
        // 優先順序：顯式 materialOverride → 角色自訂 shotMaterial (非消彈) → 依武器風格的專屬火光細線材質 (styleMaterials)
        Material styleMat = GetStyleMaterial();
        Material material = materialOverride != null ? materialOverride : (!cancelsBullets && shotMaterial != null) ? shotMaterial : styleMat;
        volley.Fire(start, direction, shotSpeed, maxRange, shotLength, ScaledDamage(damage), color, polarity, cancelsBullets, shotScale, material, pierces, trail, StyleWidthMultiplier(shotStyle));
        LastShotKind = kind;
        OnShotFired?.Invoke();
    }

    private Material GetStyleMaterial()
    {
        int idx = (int)shotStyle;
        return idx > 0 && styleMaterials != null && idx < styleMaterials.Length ? styleMaterials[idx] : null;
    }

    private static float StyleShotLength(PlayerShotStyle style, float fallback)
    {
        switch (style)
        {
            case PlayerShotStyle.Handgun: return 7.5f;
            case PlayerShotStyle.AssaultRifle: return 8.8f;
            case PlayerShotStyle.BeamRifle: return 10.5f;
            case PlayerShotStyle.SniperPiercing: return 11.0f;
            default: return fallback;
        }
    }

    private static float StyleWidthMultiplier(PlayerShotStyle style)
    {
        switch (style)
        {
            case PlayerShotStyle.Handgun: return 0.82f;
            case PlayerShotStyle.AssaultRifle: return 1.05f;
            case PlayerShotStyle.BeamRifle: return 0.62f;
            case PlayerShotStyle.SniperPiercing: return 0.84f;
            default: return 1f;
        }
    }

    private bool WasFirePressedThisFrame()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        return (fireWithMouse && mouse != null && mouse.leftButton.wasPressedThisFrame)
            || (keyboard != null && keyboard[alternateFireKey].wasPressedThisFrame);
    }

    private bool IsFirePressed()
    {
        if (ForceFireOverride) return true;
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        return (fireWithMouse && mouse != null && mouse.leftButton.isPressed)
            || (keyboard != null && keyboard[alternateFireKey].isPressed);
    }

    private void StopFiring()
    {
        HideBeam();
        HideOverrideBeam();
        if (!isFiring) return;

        isFiring = false;
        playerMovement.ClearFacingOverride();
    }

    private void HideBeam()
    {
        if (!beamShowing) return;

        beamShowing = false;
        beamVisual.Hide();
    }

    // 滑鼠游標射線打到「射擊高度的水平面」的位置即為瞄準點；打不到時沿角色正前方
    private Vector3 GetAimDirection(Vector3 origin)
    {
        if (AimPointOverride.HasValue)
        {
            Vector3 toOverride = AimPointOverride.Value - origin;
            toOverride.y = 0f;
            if (toOverride.sqrMagnitude > 0.01f) return toOverride.normalized;
        }

        Camera cam = GetActiveCamera();
        Mouse mouse = Mouse.current;
        if (cam != null && mouse != null)
        {
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            Plane aimPlane = new Plane(Vector3.up, origin);
            if (aimPlane.Raycast(ray, out float enter))
            {
                Vector3 toAim = ray.GetPoint(enter) - origin;
                toAim.y = 0f;
                if (toAim.sqrMagnitude > 0.01f) return toAim.normalized;
            }
        }

        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.normalized;
    }

    // 場景中有兩台可切換的相機，取目前啟用中、深度最高的那台
    private Camera GetActiveCamera()
    {
        int count = Camera.GetAllCameras(cameraBuffer);
        Camera best = null;
        for (int i = 0; i < count; i++)
        {
            if (best == null || cameraBuffer[i].depth > best.depth) best = cameraBuffer[i];
        }
        return best;
    }

    private Color ShotColor()
    {
        return playerPolarity.CurrentPolarity == BulletPolarity.Yellow ? yellowColor : blueColor;
    }
}
