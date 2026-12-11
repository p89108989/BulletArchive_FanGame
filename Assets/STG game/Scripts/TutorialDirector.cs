using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 教學模式 (標題畫面的「教學」按鈕，固定 Rio)：沿用戰鬥場景，進場時把砲台、直升機、戰車、Boss 流程等全部關掉，
// 玩家先沒有藍黃護盾、不能攻擊、也不會倒下。開場先用臉部特寫讓 Rio 打招呼 (IBattleOpening，擋住 START)，
// 戰鬥開始後依序跑 6 個階段：移動 → 攻擊 → 護盾 → 特殊敵人 → 能量條技能 → UI 介紹，
// 每階段左上角列出目標 (完成的劃線變灰)、左下角 Rio 講解，完成時稱讚老師；全部結束顯示勝利並進結算。
// 只有教學模式才動作，一般戰鬥時這個元件什麼都不做
[DefaultExecutionOrder(-900)]
public class TutorialDirector : MonoBehaviour, IBattleOpening
{
    private const int MoveKeyCount = 5;

    [Header("Mode")]
    [SerializeField, Tooltip("這場的選擇 (標題畫面按教學時會標記為教學)")] private GameSelection gameSelection;
    [SerializeField, Tooltip("戰鬥流程 (開場、勝利結算)")] private BattleFlow flow;
    [SerializeField, Tooltip("玩家")] private PlayerHealth player;
    [SerializeField, Tooltip("教學時整個關掉的物件 (砲台群、直升機、戰車、盾兵生成、無盡模式...)")] private GameObject[] disabledObjects = System.Array.Empty<GameObject>();
    [SerializeField, Tooltip("教學時關掉的元件 (Boss 流程、測試快捷鍵...)")] private Behaviour[] disabledBehaviours = System.Array.Empty<Behaviour>();

    [Header("UI")]
    [SerializeField, Tooltip("左上角的教學目標")] private TutorialObjectiveList objectives;
    [SerializeField, Tooltip("左下角 Rio 的對話框")] private TutorialDialogue dialogue;
    [SerializeField, Tooltip("UI 介紹用的聚光燈")] private TutorialSpotlight spotlight;
    [SerializeField, Tooltip("開場的臉部特寫鏡頭，可留空")] private TutorialOpeningCamera openingCamera;

    [Header("Spawns")]
    [SerializeField, Tooltip("教學用的砲台 Prefab")] private GameObject turretPrefab;
    [SerializeField, Tooltip("砲台生成點，留空時生在玩家「畫面上方」turretDistance 處")] private Transform turretSpawnPoint;
    [SerializeField, Tooltip("遊玩視角的相機：敵人生在畫面上方 (鏡頭前方) 才看得到；留空時用角色的正面")] private Transform viewCamera;
    [SerializeField, Min(1f), Tooltip("沒有生成點時，砲台離玩家多遠 (m)")] private float turretDistance = 30f;
    [SerializeField, Tooltip("盾兵 Prefab (需帶 ShieldTrooper)")] private GameObject trooperPrefab;
    [SerializeField, Tooltip("屬性盾雞 Prefab (需帶 PeroroMinion + ColorShield)")] private GameObject chickenPrefab;
    [SerializeField, Tooltip("彈藥包 Prefab (需帶 EnergyBox)")] private GameObject energyBoxPrefab;
    [SerializeField, Tooltip("場地的最小 X / Z (盾兵活動範圍、彈藥包落點)")] private Vector2 areaMin = new Vector2(-95f, 0f);
    [SerializeField, Tooltip("場地的最大 X / Z")] private Vector2 areaMax = new Vector2(-5f, 79f);
    [SerializeField, Tooltip("地板高度")] private float groundHeight = 0.31f;

    [Header("Turret Fire")]
    [SerializeField, Tooltip("砲台子彈 Prefab (需帶 EnemyBullet)")] private GameObject bulletPrefab;
    [SerializeField, Min(0.2f), Tooltip("護盾教學時砲台每隔幾秒開一槍")] private float fireInterval = 1.2f;
    [SerializeField, Tooltip("子彈速度 (m/s)")] private float bulletSpeed = 30f;
    [SerializeField, Tooltip("瞄準玩家身上往上偏移的高度")] private float aimHeight = 5.8f;

    [Header("Pacing")]
    [SerializeField, Min(0f), Tooltip("稱讚說完後再停幾秒才進下一階段 (真實時間)")] private float praiseHoldSeconds = 0.8f;
    [SerializeField, Min(0f), Tooltip("UI 介紹時聚光燈框比區域大多少 (px)")] private float spotlightPadding = 16f;

    [Header("Lines")]
    [SerializeField, TextArea, Tooltip("開場 (臉部特寫) 依序說的話，玩家按一下才往下")]
    private string[] openingLines =
    {
        "老師，你來了。這裡是千年科學學園的模擬訓練場。",
        "接下來由我，調月莉音，帶你熟悉實戰需要的基本操作。",
        "放心，這裡受到的傷害都只是模擬數據……不用緊張。",
        "那麼，開始吧。",
    };
    [SerializeField] private TutorialLessonText moveLesson = new TutorialLessonText(
        "1. 移動",
        new[] { "W 往上", "A 往左", "S 往下", "D 往右", "Shift 衝刺" },
        new[] { "先從移動開始。用 W A S D 在場地上走動看看。", "按 Shift 可以衝刺，衝刺的瞬間不會受到傷害。" },
        "做得很好，老師。移動很穩。");
    [SerializeField] private TutorialLessonText attackLesson = new TutorialLessonText(
        "2. 攻擊",
        new[] { "按住滑鼠左鍵射擊", "打中砲台" },
        new[] { "前面出現了一座砲台。", "按住滑鼠左鍵就會朝滑鼠的方向射擊，試著打中它。" },
        "命中確認。做得很好，老師。");
    [SerializeField] private TutorialLessonText shieldLesson = new TutorialLessonText(
        "3. 護盾",
        new[] { "吸收藍色攻擊", "吸收黃色攻擊", "破壞砲台" },
        new[] { "接下來是護盾。現在幫老師套上藍黃護盾了。", "護盾的顏色和攻擊一樣時，就能把攻擊吸收成能量。按 Space 切換顏色。", "砲台開始發射藍色子彈了，用藍色護盾吸收它。" },
        "完美。這就是我們的戰鬥方式，老師。");
    [SerializeField, Tooltip("護盾教學中，藍色吸收成功後換黃色時說的話")] private string shieldYellowLine = "很好。接下來換黃色，記得切換護盾的顏色。";
    [SerializeField, Tooltip("護盾教學中，兩色都吸收後說的話")] private string shieldDestroyLine = "攻擊解鎖了。把那座砲台破壞掉吧。";
    [SerializeField] private TutorialLessonText specialLesson = new TutorialLessonText(
        "4. 特殊敵人",
        new[] { "盾兵把子彈反彈回來", "破壞盾兵的能量盾", "破壞雞的屬性盾" },
        new[] { "實戰中還會遇到特殊的敵人。", "盾兵的能量盾會把同顏色的子彈反彈回來，要用不同顏色的攻擊才打得破。", "雞身上的屬性盾也一樣，同顏色打不動，要換成不同顏色的攻擊。把兩邊的盾都打掉吧。" },
        "做得很好，老師。特殊敵人也難不倒你。");
    [SerializeField] private TutorialLessonText skillLesson = new TutorialLessonText(
        "5. 能量條技能",
        new[] { "撿起彈藥包", "按 F 使用技能", "按 Q 使用特殊技能" },
        new[] { "右下角的能量條，靠吸收攻擊累積。", "我放了一個彈藥包，撿起來能量就會補滿。", "藍黃能量足夠時按 F 發動技能。Q 是我的無人機轟炸，次數有限，關鍵時刻再用。" },
        "做得很好，老師。技能的時機掌握得很好。");
    [SerializeField, Tooltip("UI 介紹開始時說的話 (玩家按一下才往下)")] private string uiIntroLine = "最後，介紹一下畫面上的資訊。";
    [SerializeField, Tooltip("UI 介紹：依序亮起的區域與說明")] private TutorialSpotlightStop[] uiStops = System.Array.Empty<TutorialSpotlightStop>();
    [SerializeField, TextArea, Tooltip("全部結束時說的話 (玩家按一下才往下)")]
    private string[] endingLines =
    {
        "以上就是全部的基本操作。做得很好，老師。",
        "實戰就交給老師了。我很期待喔。",
    };

    private readonly bool[] moveKeysDone = new bool[MoveKeyCount];
    private PlayerPolarity polarity;
    private PlayerActionLock actionLock;
    private PlayerEnergy energy;
    private PlayerLaser laser;
    private IChargedSkill specialSkill;
    private GameObjectPool bulletPool;
    private System.Action<EnemyBullet> releaseBullet;
    private Coroutine talk;
    private BulletPolarity firePolarity = BulletPolarity.None;
    private float nextFireTime;
    private Transform muzzle;
    private EnemyHealth turretHealth;
    private ShieldTrooper trooper;
    private PeroroMinion chicken;
    private ColorShield chickenShield;
    private bool lessonsStarted;

    public bool IsTutorial => gameSelection != null && gameSelection.HasSelection && gameSelection.IsTutorial;
    // 目前在第幾階段 (1~6)；還沒開始是 0，全部結束是 7
    public int CurrentLesson { get; private set; }
    public GameObject Turret { get; private set; }

    bool IBattleOpening.IsActive => IsTutorial && openingLines.Length > 0;

    private void Awake()
    {
        if (!IsTutorial)
        {
            enabled = false;
            return;
        }

        foreach (GameObject target in disabledObjects)
        {
            if (target != null) target.SetActive(false);
        }
        foreach (Behaviour behaviour in disabledBehaviours)
        {
            if (behaviour != null) behaviour.enabled = false;
        }

        if (player != null)
        {
            player.CannotDie = true;
            polarity = player.GetComponent<PlayerPolarity>();
            actionLock = player.GetComponent<PlayerActionLock>();
            energy = player.GetComponent<PlayerEnergy>();
            laser = player.GetComponent<PlayerLaser>();
        }
        if (polarity != null) polarity.SetShieldSuppressed(true);
        if (actionLock != null) actionLock.Lock(this);
        if (bulletPrefab != null) bulletPool = new GameObjectPool(bulletPrefab, null, 6);
        releaseBullet = ReleaseBullet;
        if (flow != null) flow.Opening = this;
    }

    private void OnEnable()
    {
        if (flow != null) flow.OnBattleStarted += StartLessons;
    }

    private void OnDisable()
    {
        if (flow != null) flow.OnBattleStarted -= StartLessons;
        if (talk != null) StopCoroutine(talk);
        talk = null;
    }

    private void Update()
    {
        if (CurrentLesson == 1) ReadMoveKeys();
        if (firePolarity != BulletPolarity.None && Time.time >= nextFireTime) FireAtPlayer();
    }

    // ---- 開場 ----

    IEnumerator IBattleOpening.Play()
    {
        if (openingCamera != null) openingCamera.FocusFace();
        foreach (string line in openingLines) yield return dialogue.Say(line, true);
        dialogue.Hide();
        if (openingCamera != null) yield return openingCamera.ReturnToPlay();
    }

    // ---- 流程 ----

    // 戰鬥開始 (START) 時由 BattleFlow 觸發；測試也直接呼叫
    public void StartLessons()
    {
        if (!IsTutorial || lessonsStarted) return;

        lessonsStarted = true;
        StartCoroutine(RunLessons());
    }

    private IEnumerator RunLessons()
    {
        yield return MoveLesson();
        yield return AttackLesson();
        yield return ShieldLesson();
        yield return SpecialEnemyLesson();
        yield return SkillLesson();
        yield return UiTour();
        yield return Ending();
    }

    // 第 1 階段：W A S D Shift 都按過一次
    private IEnumerator MoveLesson()
    {
        System.Array.Clear(moveKeysDone, 0, MoveKeyCount);
        BeginLesson(1, moveLesson);
        while (!objectives.AllComplete) yield return null;
        yield return FinishLesson(moveLesson);
    }

    // 1~5 對應 W A S D Shift (Update 讀鍵盤時呼叫；測試直接呼叫)
    public void NotifyMoveKey(int index)
    {
        if (CurrentLesson != 1 || index < 0 || index >= MoveKeyCount || moveKeysDone[index]) return;

        moveKeysDone[index] = true;
        objectives.Complete(index);
    }

    private void ReadMoveKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.wKey.wasPressedThisFrame) NotifyMoveKey(0);
        if (keyboard.aKey.wasPressedThisFrame) NotifyMoveKey(1);
        if (keyboard.sKey.wasPressedThisFrame) NotifyMoveKey(2);
        if (keyboard.dKey.wasPressedThisFrame) NotifyMoveKey(3);
        if (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame) NotifyMoveKey(4);
    }

    // 第 2 階段：生成砲台、解鎖攻擊；射擊過並打中砲台
    private IEnumerator AttackLesson()
    {
        SpawnTurret();
        BeginLesson(2, attackLesson);
        SetAttackLocked(false);
        if (laser != null) laser.OnShotFired += HandleShotFired;
        if (turretHealth != null) turretHealth.OnDamageTaken += HandleTurretHit;

        while (!objectives.AllComplete) yield return null;

        if (laser != null) laser.OnShotFired -= HandleShotFired;
        if (turretHealth != null) turretHealth.OnDamageTaken -= HandleTurretHit;
        // 打中就先收起攻擊並把砲台補滿血：下一階段要先練護盾，砲台不能在這裡就被打掉
        SetAttackLocked(true);
        if (turretHealth != null) turretHealth.ResetHealth();
        yield return FinishLesson(attackLesson);
    }

    private void HandleShotFired() => objectives.Complete(0);

    private void HandleTurretHit(int amount)
    {
        objectives.Complete(0);
        objectives.Complete(1);
    }

    // 第 3 階段：套上護盾 → 砲台打藍色、吸收後換黃色 → 兩色都吸收後解鎖攻擊、破壞砲台
    private IEnumerator ShieldLesson()
    {
        if (Turret == null) SpawnTurret();
        if (polarity != null) polarity.SetShieldSuppressed(false);
        BeginLesson(3, shieldLesson);
        if (polarity != null) polarity.OnAttackAbsorbed += HandleAbsorbed;
        StartFiring(BulletPolarity.Blue);

        while (!objectives.IsComplete(0)) yield return null;
        StartFiring(BulletPolarity.Yellow);
        Talk(shieldYellowLine);

        while (!objectives.IsComplete(1)) yield return null;
        StartFiring(BulletPolarity.None);
        if (polarity != null) polarity.OnAttackAbsorbed -= HandleAbsorbed;
        SetAttackLocked(false);
        Talk(shieldDestroyLine);

        while (turretHealth != null && !turretHealth.IsDead) yield return null;
        objectives.Complete(2);
        RemoveTurret();
        yield return FinishLesson(shieldLesson);
    }

    private void HandleAbsorbed(BulletPolarity absorbed)
    {
        if (absorbed == BulletPolarity.Blue && firePolarity == BulletPolarity.Blue) objectives.Complete(0);
        if (absorbed == BulletPolarity.Yellow && firePolarity == BulletPolarity.Yellow) objectives.Complete(1);
    }

    // 第 4 階段：藍盾的盾兵 + 黃色屬性盾的雞；盾兵反彈一次子彈、兩種盾都打破
    private IEnumerator SpecialEnemyLesson()
    {
        SpawnSpecialEnemies();
        BeginLesson(4, specialLesson);
        EnergyShield trooperShield = trooper != null ? trooper.Shield : null;
        if (trooperShield != null) trooperShield.OnDeflected += HandleDeflected;

        while (!objectives.AllComplete)
        {
            if (trooperShield == null || trooperShield.IsBroken) objectives.Complete(1);
            if (chickenShield == null || chickenShield.IsBroken) objectives.Complete(2);
            // 盾先被打破就沒機會反彈了：盾兵沒了也算看過
            if (trooperShield == null) objectives.Complete(0);
            yield return null;
        }

        if (trooperShield != null) trooperShield.OnDeflected -= HandleDeflected;
        if (trooper != null) Destroy(trooper.gameObject);
        if (chicken != null) Destroy(chicken.gameObject);
        yield return FinishLesson(specialLesson);
    }

    private void HandleDeflected() => objectives.Complete(0);

    private void SpawnSpecialEnemies()
    {
        Vector3 center = PlayerPosition();
        if (trooperPrefab != null)
        {
            GameObject go = Instantiate(trooperPrefab, GroundPoint(center + PlayerForward() * turretDistance + PlayerRight() * 12f), Quaternion.identity);
            trooper = go.GetComponent<ShieldTrooper>();
            if (trooper != null) trooper.Initialize(player != null ? player.transform : null, BulletPolarity.Blue, 1f, areaMin, areaMax);
            go.SetActive(true);
        }

        if (chickenPrefab != null)
        {
            Vector3 spot = GroundPoint(center + PlayerForward() * turretDistance - PlayerRight() * 12f);
            GameObject go = Instantiate(chickenPrefab, spot, Quaternion.LookRotation(-PlayerForward(), Vector3.up));
            chicken = go.GetComponent<PeroroMinion>();
            chickenShield = go.GetComponent<ColorShield>();
            if (chicken != null)
            {
                chicken.Initialize(null, BulletPolarity.Yellow, Mathf.Max(areaMin.x, spot.x - 12f), Mathf.Min(areaMax.x, spot.x + 12f));
                chicken.SetShieldColor(AttackColor.Yellow);
            }
            go.SetActive(true);
        }
    }

    // 第 5 階段：撿彈藥包 (藍黃直接補滿) → 按 F → 按 Q。放一座打不壞的砲台當 Q 的目標
    private IEnumerator SkillLesson()
    {
        SpawnTurret();
        if (turretHealth != null) turretHealth.DamageMultiplier = 0f;
        // 角色的技能在 PlayerLoadout 套用後才知道是哪個，到這裡再找
        if (player != null) specialSkill = FindEquippedSkill(player.gameObject);
        if (specialSkill != null) specialSkill.AddCharges(1);
        BeginLesson(5, skillLesson);
        if (laser != null) laser.OnBurstStarted += HandleBurst;
        if (specialSkill != null) specialSkill.OnSkillStarted += HandleSpecialSkill;

        GameObject box = SpawnEnergyBox();
        while (box != null) yield return null;
        objectives.Complete(0);
        FillEnergy();

        while (!objectives.AllComplete)
        {
            // 先按了 Q 把次數用掉、F 還沒成功：補回次數，免得卡住
            if (specialSkill != null && !objectives.IsComplete(2) && specialSkill.Charges <= 0) specialSkill.AddCharges(1);
            yield return null;
        }

        if (laser != null) laser.OnBurstStarted -= HandleBurst;
        if (specialSkill != null) specialSkill.OnSkillStarted -= HandleSpecialSkill;
        yield return FinishLesson(skillLesson);
        SetAttackLocked(true);
        RemoveTurret();
    }

    private void HandleBurst() => objectives.Complete(1);

    private void HandleSpecialSkill() => objectives.Complete(2);

    private GameObject SpawnEnergyBox()
    {
        if (energyBoxPrefab == null) return null;

        Vector3 spot = HealPackDrop.PickSpot(PlayerPosition(), 8f, 14f, areaMin, areaMax);
        GameObject box = Instantiate(energyBoxPrefab, GroundPoint(spot), Quaternion.identity);
        box.SetActive(true);
        return box;
    }

    private void FillEnergy()
    {
        if (energy == null) return;

        energy.Add(BulletPolarity.Blue, energy.MaxEnergy);
        energy.Add(BulletPolarity.Yellow, energy.MaxEnergy);
    }

    // 第 6 階段：遊戲暫停、畫面壓暗，HUD 各區域依序亮起來講解
    private IEnumerator UiTour()
    {
        CurrentLesson = 6;
        StopTalk();
        objectives.Hide();
        float previousScale = Time.timeScale;
        Time.timeScale = 0f;

        yield return dialogue.Say(uiIntroLine, true);
        foreach (TutorialSpotlightStop stop in uiStops)
        {
            if (stop.Target == null || !stop.Target.gameObject.activeInHierarchy) continue;

            if (spotlight != null) spotlight.Focus(stop.Target, spotlightPadding);
            yield return dialogue.Say(stop.Line, true);
        }

        if (spotlight != null) spotlight.Hide();
        Time.timeScale = previousScale;
    }

    private IEnumerator Ending()
    {
        CurrentLesson = 7;
        foreach (string line in endingLines) yield return dialogue.Say(line, true);
        dialogue.Hide();
        if (flow != null) flow.ShowVictory();
    }

    // ---- 共用 ----

    private void BeginLesson(int lesson, TutorialLessonText text)
    {
        CurrentLesson = lesson;
        objectives.Show(text.Title, text.Objectives);
        Talk(text.Lines);
    }

    // 目標全部完成：打斷還沒講完的說明，稱讚老師，停一下再進下一階段
    private IEnumerator FinishLesson(TutorialLessonText text)
    {
        StopTalk();
        if (!string.IsNullOrEmpty(text.Praise)) yield return dialogue.Say(text.Praise, false);
        if (praiseHoldSeconds > 0f) yield return new WaitForSecondsRealtime(praiseHoldSeconds);
    }

    private void Talk(params string[] lines)
    {
        StopTalk();
        if (dialogue != null && lines.Length > 0) talk = StartCoroutine(TalkLines(lines));
    }

    private IEnumerator TalkLines(string[] lines)
    {
        foreach (string line in lines) yield return dialogue.Say(line, false);
        talk = null;
    }

    private void StopTalk()
    {
        if (talk != null) StopCoroutine(talk);
        talk = null;
    }

    private void SetAttackLocked(bool locked)
    {
        if (actionLock == null) return;

        if (locked) actionLock.Lock(this);
        else actionLock.Unlock(this);
    }

    // 教學砲台：不掉落道具、不重生 (DisableOnDeath 倒下只是關掉，這裡另外整個移除)
    private void SpawnTurret()
    {
        RemoveTurret();
        if (turretPrefab == null) return;

        Vector3 position = turretSpawnPoint != null ? turretSpawnPoint.position : GroundPoint(PlayerPosition() + PlayerForward() * turretDistance);
        Turret = Instantiate(turretPrefab, position, Quaternion.LookRotation(-PlayerForward(), Vector3.up));
        HealPackDrop drop = Turret.GetComponent<HealPackDrop>();
        if (drop != null) drop.enabled = false;
        Turret.SetActive(true);
        turretHealth = Turret.GetComponent<EnemyHealth>();
        muzzle = FindChild(Turret.transform, "Muzzle");
    }

    private void RemoveTurret()
    {
        if (Turret != null) Destroy(Turret);
        Turret = null;
        turretHealth = null;
        muzzle = null;
    }

    private void StartFiring(BulletPolarity color)
    {
        firePolarity = color;
        nextFireTime = Time.time + fireInterval;
    }

    private void FireAtPlayer()
    {
        nextFireTime = Time.time + fireInterval;
        if (bulletPool == null || player == null || Turret == null || !Turret.activeInHierarchy) return;

        Vector3 from = muzzle != null ? muzzle.position : Turret.transform.position + Vector3.up * aimHeight;
        Vector3 direction = (player.transform.position + Vector3.up * aimHeight - from).normalized;
        GameObject bullet = bulletPool.Get(from, Quaternion.identity);
        bullet.GetComponent<EnemyBullet>().Launch(direction, bulletSpeed, firePolarity, releaseBullet);
    }

    private void ReleaseBullet(EnemyBullet bullet) => bulletPool.Release(bullet.gameObject);

    private Vector3 PlayerPosition() => player != null ? player.transform.position : transform.position;

    // 「前方」= 畫面上方 (鏡頭朝向的水平方向)；角色自己的正面常常朝著鏡頭，生在那邊會擋住畫面
    private Vector3 PlayerForward()
    {
        Vector3 forward = viewCamera != null ? viewCamera.forward : player != null ? player.transform.forward : Vector3.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
    }

    private Vector3 PlayerRight() => Vector3.Cross(Vector3.up, PlayerForward());

    // 夾在場地內、貼地
    private Vector3 GroundPoint(Vector3 point)
    {
        point.x = Mathf.Clamp(point.x, areaMin.x, areaMax.x);
        point.z = Mathf.Clamp(point.z, areaMin.y, areaMax.y);
        point.y = groundHeight;
        return point;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName) return child;
        }
        return null;
    }

    // 選到的角色的 Q 技能 (PlayerLoadout 只開選到的角色的技能)
    private static IChargedSkill FindEquippedSkill(GameObject owner)
    {
        foreach (IChargedSkill skill in owner.GetComponents<IChargedSkill>())
        {
            if (skill.IsEquipped) return skill;
        }
        return null;
    }
}
