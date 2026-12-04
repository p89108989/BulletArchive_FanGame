using UnityEngine;
using UnityEngine.InputSystem;

// 玩家武器：按住射擊鍵朝滑鼠游標方向攻擊，有兩種模式 (數值與方式依角色設定檔，見 ApplyWeapon)。
// 一般射擊 — 一小段一小段的光束子彈 (顏色跟隨目前極性)，打到第一個敵人造成傷害；不消除敵方子彈、不耗能量。
//   連射 (Rio)：按住一直射；三連射 (Toki，半自動)：扣一下板機射完一組，按住則每組之間等一段時間。
// 大招 — 按 F 花藍、黃能量各一筆，開啟一段時間的綠色 (藍黃合併) 攻擊，同時消除藍、黃兩色子彈 (紅色攻擊仍只能閃避)：
//   光束 (Rio)：持續傷害的粗光束；綠色子彈 (Toki)：按住全自動連射。時間到自動回到一般射擊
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
    [SerializeField, Tooltip("藍色極性的子彈顏色")] private Color blueColor = new Color(0.2f, 0.5f, 1f, 1f);
    [SerializeField, Tooltip("黃色極性的子彈顏色")] private Color yellowColor = new Color(1f, 0.75f, 0.1f, 1f);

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
    [SerializeField, Tooltip("按 F 開啟大招時的音效")] private SoundEffect burstSound = new SoundEffect();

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

    public bool IsFiring => isFiring;
    // 目前是一組一組射 (三連射角色、F 大招沒開)：動畫每組播一次三連射，不播循環射擊
    public bool FiresInVolleys => shotMode == PlayerShotMode.Volley && !IsBurstActive && !armorGunActive;
    // 裝甲機槍 (Toki 的 Q) 使用中：全自動綠色子彈，輪流從各個槍管射出
    public bool IsArmorGunActive => armorGunActive;
    public bool IsWeaponLocked => weaponLocked;
    // 最近一次開槍的方向 (WeaponAim 用來把槍管對準)
    public Vector3 AimDirection { get; private set; } = Vector3.forward;
    bool IAimSource.IsAiming => isFiring;
    public bool IsBurstActive => Time.time < burstUntil;
    // 大招光束剩餘秒數，供 UI 顯示
    public float BurstTimeRemaining => Mathf.Max(0f, burstUntil - Time.time);
    public int ActiveShotCount => volley != null ? volley.ActiveCount : 0;
    public float BurstDuration => burstDuration;
    // 大招開啟時觸發一次 (對話框等外部系統訂閱)
    public event System.Action OnBurstStarted;
    // 一般射擊每射出一發觸發一次 (槍聲由角色語音組決定)
    public event System.Action OnShotFired;
    // 三連射每一組開始時 (動畫用來每組播一次射擊動作)
    public event System.Action OnVolleyStarted;
    // 現在按 F 能不能開大招：藍、黃能量都夠，而且不在發動中 (技能卡用來顯示可用 / 能量不足)
    public bool CanStartBurst => !IsBurstActive && !armorGunActive && playerEnergy != null
        && playerEnergy.GetEnergy(BulletPolarity.Blue) >= burstEnergyCost
        && playerEnergy.GetEnergy(BulletPolarity.Yellow) >= burstEnergyCost;

    private void Awake()
    {
        playerPolarity = GetComponent<PlayerPolarity>();
        playerMovement = GetComponent<PlayerMovement>();
        playerEnergy = GetComponent<PlayerEnergy>();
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
        shotMode = stats.shotMode;
        shotsPerSecond = Mathf.Max(0.1f, stats.shotsPerSecond);
        shotDamage = Mathf.Max(1, stats.shotDamage);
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
        // 已射出的子彈放開射擊鍵後仍繼續飛
        volley.Tick(Time.deltaTime);

        if (Time.time < lockedUntil || weaponLocked)
        {
            volleyRemaining = 0;
            StopFiring();
            return;
        }

        TryStartBurst();
        // 這一幀內按下又放開 (點一下) 也算扣板機；三連射一組還沒射完時放開也會射完
        bool triggerHeld = IsFirePressed() || WasFirePressedThisFrame();
        if (!triggerHeld && volleyRemaining == 0)
        {
            StopFiring();
            return;
        }

        Vector3 origin = muzzle != null ? muzzle.position : beamOrigin != null ? beamOrigin.position : transform.position + Vector3.up * originHeight;
        Transform activeMuzzle = muzzle;
        if (armorGunActive && armorMuzzles.Length > 0)
        {
            // 外骨骼槍管舉得比敵人高 (BA 動作約 9 m)：水平位置跟著槍管，高度固定 originHeight (不受動作影響)，子彈才打得到
            activeMuzzle = armorMuzzles[armorMuzzleIndex % armorMuzzles.Length];
            if (activeMuzzle != null) origin = new Vector3(activeMuzzle.position.x, transform.position.y + originHeight, activeMuzzle.position.z);
        }

        Vector3 direction = GetAimDirection(origin);
        AimDirection = direction;
        playerMovement.SetFacingOverride(direction);
        Vector3 start = activeMuzzle != null ? origin : origin + direction * originForwardOffset;
        isFiring = true;

        if (armorGunActive) FireArmorShots(start, direction);
        else if (IsBurstActive)
        {
            volleyRemaining = 0;
            if (burstMode == PlayerBurstMode.Beam) FireBeam(start, direction);
            else FireGreenShots(start, direction);
        }
        else if (shotMode == PlayerShotMode.Volley) FireVolley(start, direction, triggerHeld);
        else FireShots(start, direction);
    }

    // 藍、黃能量都夠才開啟，兩色各扣一筆；光束使用中再按不會重複扣
    private void TryStartBurst()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[burstKey].wasPressedThisFrame || !CanStartBurst) return;

        playerEnergy.TrySpend(BulletPolarity.Blue, burstEnergyCost);
        playerEnergy.TrySpend(BulletPolarity.Yellow, burstEnergyCost);
        burstUntil = Time.time + burstDuration;
        tickTimer = 0f;
        burstSound.Play();
        OnBurstStarted?.Invoke();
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
            target.TakeDamage(damagePerTick);
            tickTimer = tickInterval;
        }
    }

    private void FireShots(Vector3 start, Vector3 direction)
    {
        HideBeam();
        if (Time.time < nextShotTime) return;

        FireOne(start, direction, shotDamage, ShotColor(), playerPolarity.CurrentPolarity, false);
        nextShotTime = Time.time + 1f / shotsPerSecond;
    }

    // 三連射：沒在射的時候扣板機開始一組 (距離上一組射完要隔 volleyCooldown)，之後每 volleyShotInterval 射一發直到射完
    private void FireVolley(Vector3 start, Vector3 direction, bool triggerHeld)
    {
        HideBeam();
        if (volleyRemaining == 0)
        {
            if (!triggerHeld || Time.time < nextVolleyTime) return;

            volleyRemaining = volleyCount;
            nextVolleyShotTime = Time.time;
            OnVolleyStarted?.Invoke();
        }

        if (Time.time < nextVolleyShotTime) return;

        FireOne(start, direction, shotDamage, ShotColor(), playerPolarity.CurrentPolarity, false);
        volleyRemaining--;
        nextVolleyShotTime = Time.time + volleyShotInterval;
        if (volleyRemaining == 0) nextVolleyTime = Time.time + volleyCooldown;
    }

    // 綠色全自動：按住就連射，子彈消掉路上的藍、黃子彈
    private void FireGreenShots(Vector3 start, Vector3 direction)
    {
        HideBeam();
        if (Time.time < nextShotTime) return;

        FireOne(start, direction, burstShotDamage, burstColor, BulletPolarity.None, true);
        nextShotTime = Time.time + 1f / burstShotsPerSecond;
    }

    // 裝甲機槍：按住全自動，每發換下一根槍管
    private void FireArmorShots(Vector3 start, Vector3 direction)
    {
        HideBeam();
        if (Time.time < nextShotTime) return;

        FireOne(start, direction, armorShotDamage, burstColor, BulletPolarity.None, true);
        nextShotTime = Time.time + 1f / armorShotsPerSecond;
        if (armorMuzzles.Length > 0) armorMuzzleIndex = (armorMuzzleIndex + 1) % armorMuzzles.Length;
    }

    private void FireOne(Vector3 start, Vector3 direction, int damage, Color color, BulletPolarity polarity, bool cancelsBullets)
    {
        volley.Fire(start, direction, shotSpeed, maxRange, shotLength, damage, color, polarity, cancelsBullets);
        OnShotFired?.Invoke();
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
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        return (fireWithMouse && mouse != null && mouse.leftButton.isPressed)
            || (keyboard != null && keyboard[alternateFireKey].isPressed);
    }

    private void StopFiring()
    {
        HideBeam();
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
