using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Toki 的特殊技能「外骨骼裝甲」(BA 的 Abi Eshuh 型態)：按 key 花一次次數 (每場 maxCharges 次，道具可回復)。
// 1. 光柱罩住 Toki (transformTime 秒)，換成裝甲型態：女僕裝 → 戰鬥服 + 外骨骼、換裝甲動畫，
//    播外骨骼出現的動作 Exs01 (前 formEnterLength 秒無敵、不能操作，之後移動會打斷)，回 healAmount 血 (可超過上限)
// 2. 可以操作時才開始倒數 armorDuration 秒 (HUD 顯示)：攻擊改成全自動綠色機槍 (消藍黃彈)，F、Q 不能用
// 3. 倒數到 0 直接進光束砲：播 BA 的 Exs02，無敵、不能操作；選一個目標 (Boss 優先、再找最近的) 並轉向它，
//    砲管甩上來 (cannonFireTime) 後在砲口蓄力 cannonChargeTime 秒，再發射卡通光束造成 cannonDamage，
//    光束一結束就接下一步 (不播收砲)
// 4. 光柱再罩一次，變回一般型態並播 FormRelease；這時已經可以操作 (移動會打斷這個動作)，減少不能操作的時間。
//    外骨骼空殼 (ReleasedArmorShell) 留在原地滑開、淡出
// 場上沒有敵人時按了不扣次數
[RequireComponent(typeof(PlayerLaser))]
public class PlayerArmorForm : MonoBehaviour, IChargedSkill
{
    [Header("Input")]
    [SerializeField, Tooltip("發動的按鍵")] private Key key = Key.Q;

    [Header("Charges")]
    [SerializeField, Min(1), Tooltip("每場戰鬥的次數上限 (開場就是滿的)")] private int maxCharges = 3;

    [Header("Transform")]
    [SerializeField, Min(0.01f), Tooltip("光柱罩住後多久換裝 (秒，這段時間無敵)")] private float transformTime = 0.4f;
    [SerializeField, Min(0), Tooltip("變身時回復的血量 (可超過最大血量，上限見 PlayerHealth)")] private int healAmount = 5;
    [SerializeField, Tooltip("一般型態才顯示的物件 (例如女僕裝 CH0187_A_Body)")] private GameObject[] normalObjects = Array.Empty<GameObject>();
    [SerializeField, Tooltip("裝甲型態才顯示的物件 (例如戰鬥服 CH0187_B_Body、外骨骼 CH0187_Machine)")] private GameObject[] armorObjects = Array.Empty<GameObject>();
    [SerializeField, Tooltip("裝甲型態的 Animator Controller (待機、移動、射擊、光束砲 = ExSkill)")] private RuntimeAnimatorController armorController;
    [SerializeField, Tooltip("裝甲型態時停用的元件 (例如手持步槍用的 WeaponAim)")] private Behaviour[] disabledWhileArmored = Array.Empty<Behaviour>();
    [SerializeField, Tooltip("變身 / 變回時罩住角色的光柱特效 Prefab，可留空")] private GameObject transformEffectPrefab;
    [SerializeField, Min(0.1f), Tooltip("光柱特效存在多久後移除 (秒)")] private float transformEffectLifetime = 2f;
    [SerializeField, Min(0f), Tooltip("光柱後外骨骼出現的動作 (Exs01) 鎖住操作幾秒 (無敵)；之後動作繼續播但移動會打斷，倒數從這時開始。原作 2 秒時外骨骼已擺好姿勢")] private float formEnterLength = 2f;
    [SerializeField, Tooltip("變回時留在原地的外骨骼空殼 Prefab (ReleasedArmorShell)，可留空")] private GameObject releaseShellPrefab;
    [SerializeField, Tooltip("空殼生成的位置、方向、大小 (原作掛在模型的 bone_root)")] private Transform releaseShellAnchor;

    [Header("Armor")]
    [SerializeField, Min(0.1f), Tooltip("可以操作後倒數幾秒進入光束砲 (HUD 顯示這個倒數，光柱、Exs01 鎖定期間不算)")] private float armorDuration = 10f;
    [SerializeField, Tooltip("機槍的槍管 (fire_02~04)，子彈輪流從這些位置射出")] private Transform[] gunMuzzles = Array.Empty<Transform>();
    [SerializeField, Min(0.1f), Tooltip("機槍每秒總共射出幾發")] private float gunShotsPerSecond = 16f;
    [SerializeField, Min(1), Tooltip("機槍每發的傷害")] private int gunDamage = 2;

    [Header("Cannon")]
    [SerializeField, Min(0f), Tooltip("光束砲動作 (Exs02) 開始後幾秒發射光束 (只用砲管甩上來的 0~0.25 秒，不等原作 2.7 秒的蓄力)")] private float cannonFireTime = 0.25f;
    [SerializeField, Min(0.05f), Tooltip("光束顯示多久 (秒)，結束後馬上光柱變回")] private float cannonBeamDuration = 1.5f;
    [SerializeField, Min(0f), Tooltip("砲管甩上來後蓄力幾秒才發射 (期間轉向目標)")] private float cannonChargeTime = 1f;
    [SerializeField, Tooltip("蓄力時在砲口長大的光球 Prefab，可留空")] private GameObject cannonChargeOrbPrefab;
    [SerializeField, Min(0.1f), Tooltip("蓄力光球最後的直徑 (m)")] private float cannonChargeOrbSize = 8f;
    [SerializeField, Min(0f), Tooltip("蓄力光球 (與光束起點) 在砲口往面向前推幾公尺；砲口貼著外骨骼，放在砲口上看起來黏在身上")] private float cannonChargeOrbForward = 2.5f;
    [SerializeField, Min(0.01f), Tooltip("光束出現 / 消失各花幾秒 (粗細由 0 長到滿)")] private float cannonBeamFadeTime = 0.12f;
    [SerializeField, Min(1), Tooltip("光束砲的傷害")] private int cannonDamage = 40;
    [SerializeField, Tooltip("光束砲的砲口 (fire_05)")] private Transform cannonMuzzle;
    [SerializeField, Tooltip("光束外觀 Prefab (需帶 BossBeamVisual：卡通光束，寬度、顏色在 Prefab 裡設定)")] private GameObject cannonBeamPrefab;
    [SerializeField, Min(1f), Tooltip("沒有目標時光束往前打的距離 (m)")] private float cannonRange = 150f;

    [Header("Visuals / Sound")]
    [SerializeField, Tooltip("發動時的角色特寫 (HUD)，可留空")] private SkillCutIn cutIn;
    [SerializeField, Tooltip("變身的聲音")] private SoundEffect transformSound = new SoundEffect();
    [SerializeField, Tooltip("光束砲發射的聲音")] private SoundEffect cannonSound = new SoundEffect();
    [SerializeField, Tooltip("外骨骼落地 (裝填) 的聲音")] private SoundEffect landSound = new SoundEffect();
    [SerializeField, Min(0f), Tooltip("Exs01 開始後幾秒外骨骼落地 (原作時間軸 1.5 秒)")] private float landSoundDelay = 1.5f;
    [SerializeField, Tooltip("機槍射擊中循環播放的連射聲，可留空")] private LoopingSound gunLoop;

    private readonly List<EnemyHealth> candidates = new List<EnemyHealth>();
    private readonly List<EnemyHealth> targets = new List<EnemyHealth>();
    private static readonly Func<EnemyHealth, Vector3> PositionOf = EnemyTargets.AimPoint;
    private static readonly Func<EnemyHealth, bool> IsBoss = EnemyTargets.IsBoss;
    // 兩個 Controller 的換裝動作都叫 FormChange (CharacterAnimatorBuilder 建立)
    private static readonly int FormChangeState = Animator.StringToHash("FormChange");

    private PlayerLaser laser;
    private PlayerMovement movement;
    private PlayerHealth health;
    private Animator animator;
    private BossBeamVisual beamVisual;
    private Transform chargeOrb;
    private RuntimeAnimatorController normalController;
    private bool busy;
    private float armorEndTime;
    private bool counting;

    public int Charges { get; private set; }
    public int MaxCharges => maxCharges;
    public bool IsEquipped => enabled;
    // 裝甲型態中 (含光束砲)
    public bool IsArmored { get; private set; }
    // Q 的倒數 (HUD)：換裝鎖定期間停在滿的，可以操作才開始倒數，到 0 進光束砲
    public float ActiveTimeRemaining => !busy ? 0f : counting ? Mathf.Max(0f, armorEndTime - Time.time) : armorDuration;
    public float ActiveDuration => armorDuration;
    // 光束砲蓄力中 (還沒發射)
    public bool IsChargingCannon { get; private set; }
    // 蓄力球與光束砲的起點：砲口往 (水平) 面向前推 cannonChargeOrbForward
    public Vector3 CannonChargePoint
    {
        get
        {
            Vector3 origin = cannonMuzzle != null ? cannonMuzzle.position : transform.position;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.0001f ? origin + forward.normalized * cannonChargeOrbForward : origin;
        }
    }

    public event Action OnSkillStarted;
    // 開始播光束砲動作時 (動畫切到 ExSkill)
    public event Action OnCannonStarted;

    // 被鎖住不能攻擊 (例如變成雞) 時按鍵不發動
    private PlayerActionLock actionLock;
    private bool IsActionLocked => actionLock != null && actionLock.IsLocked;

    private void Awake()
    {
        Charges = maxCharges;
        actionLock = GetComponent<PlayerActionLock>();
        laser = GetComponent<PlayerLaser>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        animator = GetComponent<Animator>();

        // 光束與蓄力光球不掛在角色底下 (角色縮放很大)，位置直接用世界座標設定
        if (cannonBeamPrefab != null)
        {
            GameObject beamObject = Instantiate(cannonBeamPrefab, Vector3.zero, Quaternion.identity);
            beamObject.name = cannonBeamPrefab.name + " (Cannon)";
            beamVisual = beamObject.GetComponent<BossBeamVisual>();
            if (beamVisual != null) beamVisual.Hide();
        }

        if (cannonChargeOrbPrefab != null)
        {
            chargeOrb = Instantiate(cannonChargeOrbPrefab, Vector3.zero, Quaternion.identity).transform;
            chargeOrb.name = cannonChargeOrbPrefab.name + " (Charge)";
            chargeOrb.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (health != null) health.OnDied += HandleDied;
    }

    // 中途停用 (例如換角色) 時直接變回一般型態
    private void OnDisable()
    {
        if (health != null) health.OnDied -= HandleDied;
        StopAllCoroutines();
        busy = false;
        counting = false;
        StopCannonVisuals();
        if (IsArmored) SetArmored(false);
        Lock(false);
        if (gunLoop != null) gunLoop.SetPlaying(false);
    }

    private void OnDestroy()
    {
        if (beamVisual != null) Destroy(beamVisual.gameObject);
        if (chargeOrb != null) Destroy(chargeOrb.gameObject);
    }

    private void Update()
    {
        // BA 的機槍聲是一段連射，按住射擊時循環 (暫停時 LoopingSound 自己會停)
        if (gunLoop != null) gunLoop.SetPlaying(laser != null && laser.IsArmorGunActive && laser.IsFiring);
        if (Time.timeScale <= 0f || SceneTransition.IsBusy) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[key].wasPressedThisFrame && !IsActionLocked) TryActivate();
    }

    // 有次數、場上有敵人、不在裝甲型態中才發動；回傳是否發動
    public bool TryActivate()
    {
        if (Charges <= 0 || busy) return false;

        EnemyTargets.CollectTargetable(candidates);
        if (candidates.Count == 0) return false;

        Charges--;
        busy = true;
        counting = false;
        OnSkillStarted?.Invoke();
        if (cutIn != null) cutIn.Play();
        StartCoroutine(Run());
        return true;
    }

    public bool AddCharges(int amount)
    {
        if (amount <= 0 || Charges >= maxCharges) return false;

        Charges = Mathf.Min(maxCharges, Charges + amount);
        return true;
    }

    private IEnumerator Run()
    {
        yield return TransformEffect(true);
        if (health != null) health.Heal(healAmount);
        counting = true;
        armorEndTime = Time.time + armorDuration;
        yield return new WaitForSeconds(armorDuration);

        yield return Cannon();
        yield return TransformEffect(false);
        busy = false;
    }

    // 光柱罩住 (無敵、不能操作) → 換裝 → 播換裝動作：變身 Exs01 鎖 formEnterLength 秒 (之後移動會打斷)；變回的 FormRelease 不鎖
    private IEnumerator TransformEffect(bool armored)
    {
        float actionLength = armored ? formEnterLength : 0f;
        Lock(true);
        if (health != null) health.GrantInvincibility(transformTime + actionLength + 0.2f);
        transformSound.Play();
        if (transformEffectPrefab != null)
        {
            GameObject effect = Instantiate(transformEffectPrefab, transform.position, Quaternion.identity);
            effect.SetActive(true);
            Destroy(effect, transformEffectLifetime);
        }

        yield return new WaitForSeconds(transformTime);
        if (!armored) LeaveShell();
        SetArmored(armored);
        if (animator != null && animator.HasState(0, FormChangeState)) animator.Play(FormChangeState, 0, 0f);
        if (armored) StartCoroutine(PlayLandSound());
        if (actionLength > 0f) yield return new WaitForSeconds(actionLength);
        Lock(false);
    }

    // 和換裝鎖定分開計時：鎖定時間 (formEnterLength) 可以比落地早結束
    private IEnumerator PlayLandSound()
    {
        if (landSoundDelay > 0f) yield return new WaitForSeconds(landSoundDelay);
        landSound.Play();
    }

    // 光束砲：無敵、不能操作，一開始就選好目標並轉向它；砲管甩上來 (cannonFireTime) 後在砲口蓄力，
    // 蓄力完對目標發射 (目標在蓄力中死掉就重選)，光束結束就回去 (接著光柱變回，鎖定不中斷)
    private IEnumerator Cannon()
    {
        Lock(true);
        if (health != null) health.GrantInvincibility(cannonFireTime + cannonChargeTime + cannonBeamDuration + 0.2f);
        OnCannonStarted?.Invoke();
        EnemyHealth target = PickTarget();

        float windUp = cannonFireTime + cannonChargeTime;
        for (float t = 0f; t < windUp; t += Time.deltaTime)
        {
            Face(target);
            IsChargingCannon = t >= cannonFireTime;
            if (IsChargingCannon) ShowChargeOrb(cannonChargeTime > 0f ? (t - cannonFireTime) / cannonChargeTime : 1f);
            yield return null;
        }

        IsChargingCannon = false;
        if (chargeOrb != null) chargeOrb.gameObject.SetActive(false);
        if (target == null || target.IsDead) target = PickTarget();
        if (target != null) target.TakeDamage(cannonDamage);
        cannonSound.Play();

        for (float t = 0f; t < cannonBeamDuration; t += Time.deltaTime)
        {
            Face(target);
            // 粗細由 0 長到滿、結尾再收回 (卡通光束的展開 / 消散)
            float intensity = Mathf.Clamp01(Mathf.Min(t, cannonBeamDuration - t) / cannonBeamFadeTime);
            ShowBeam(target, intensity);
            yield return null;
        }

        StopCannonVisuals();
    }

    private EnemyHealth PickTarget()
    {
        EnemyTargets.CollectTargetable(candidates);
        DroneStrikeTargeting.Assign(candidates, PositionOf, IsBoss, transform.position, 1, targets);
        return targets.Count > 0 ? targets[0] : null;
    }

    // 光束砲期間面向目標 (操作鎖住時 PlayerMovement 仍會照這個方向轉身)
    private void Face(EnemyHealth target)
    {
        if (movement == null || target == null || target.IsDead) return;

        movement.SetFacingOverride(EnemyTargets.AimPoint(target) - transform.position);
    }

    // 蓄力光球跟著砲口，progress 0~1 由小長大 (先快後慢)，加一點脈動
    private void ShowChargeOrb(float progress)
    {
        if (chargeOrb == null || cannonMuzzle == null) return;

        if (!chargeOrb.gameObject.activeSelf) chargeOrb.gameObject.SetActive(true);
        float grow = 1f - (1f - Mathf.Clamp01(progress)) * (1f - Mathf.Clamp01(progress));
        float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 40f);
        chargeOrb.position = CannonChargePoint;
        chargeOrb.localScale = Vector3.one * (cannonChargeOrbSize * grow * pulse);
    }

    private void ShowBeam(EnemyHealth target, float intensity)
    {
        if (beamVisual == null) return;

        Vector3 start = CannonChargePoint;
        bool hasTarget = target != null && !target.IsDead;
        Vector3 end = hasTarget ? EnemyTargets.AimPoint(target) : start + transform.forward * cannonRange;
        beamVisual.SetBeam(start, end, intensity);
    }

    private void StopCannonVisuals()
    {
        IsChargingCannon = false;
        if (beamVisual != null && beamVisual.gameObject.activeSelf) beamVisual.Hide();
        if (chargeOrb != null) chargeOrb.gameObject.SetActive(false);
        if (movement != null) movement.ClearFacingOverride();
    }

    // 原作變回時外骨骼不是直接消失：空殼留在原地滑開、淡出 (自己移除)，不掛在角色底下才不會跟著走
    private void LeaveShell()
    {
        if (releaseShellPrefab == null || releaseShellAnchor == null) return;

        GameObject shell = Instantiate(releaseShellPrefab, releaseShellAnchor.position, releaseShellAnchor.rotation);
        shell.transform.localScale = releaseShellAnchor.lossyScale;
        shell.SetActive(true);
    }

    private void Lock(bool locked)
    {
        if (laser != null) laser.SetWeaponLocked(locked);
        if (movement != null) movement.SetControlLocked(locked);
    }

    private void SetArmored(bool armored)
    {
        IsArmored = armored;
        SetActive(normalObjects, !armored);
        SetActive(armorObjects, armored);
        for (int i = 0; i < disabledWhileArmored.Length; i++)
        {
            if (disabledWhileArmored[i] != null) disabledWhileArmored[i].enabled = !armored;
        }

        if (animator != null && armorController != null)
        {
            if (armored) normalController = animator.runtimeAnimatorController;
            animator.runtimeAnimatorController = armored ? armorController : normalController;
        }

        if (laser == null) return;
        if (armored) laser.BeginArmorGun(gunMuzzles, gunShotsPerSecond, gunDamage);
        else laser.EndArmorGun();
    }

    // 死掉時停在當下的型態 (死亡動畫照播)，不再變身或發射
    private void HandleDied()
    {
        StopAllCoroutines();
        counting = false;
        StopCannonVisuals();
    }

    private static void SetActive(GameObject[] objects, bool active)
    {
        for (int i = 0; i < objects.Length; i++)
        {
            if (objects[i] != null) objects[i].SetActive(active);
        }
    }
}
