using System;
using System.Collections;
using UnityEngine;

// HoverCraft 第一階段 → 第二階段的轉場 (掛在第一階段 Wakamo 的根物件上)：
// Wakamo 倒地 → Apache 從畫面外飛來放下繩梯，Wakamo 抓住繩梯 (Retreat 動作) 被吊起 → Apache 帶著她飛走
// → 相機換到俯視角、氣墊船從場地上方開進來停好 (至少一半船身在場上) → 再播一次 WARNING → 交棒給氣墊船開打，移除第一階段。
// 演出期間玩家無敵、不能操作 (使用者 2026-12-10 第二輪：Apache 飛走後船才開進來)
[RequireComponent(typeof(EnemyHealth), typeof(BossHandOver))]
public class HoverCraftTransition : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField, Min(0f), Tooltip("倒地後多久 Apache 開始飛來 (秒)，讓倒地動作播一段")] private float deathDelay = 2.5f;
    [SerializeField, Min(0f), Tooltip("Apache 從畫面外飛到 Wakamo 上空花多久 (秒)")] private float approachDuration = 1.5f;
    [SerializeField, Min(0.01f), Tooltip("吊上去花多久 (秒)")] private float liftDuration = 3f;
    [SerializeField, Min(0.01f), Tooltip("Apache 帶著 Wakamo 飛走花多久 (秒)")] private float flyAwayDuration = 2f;
    [SerializeField, Min(0.01f), Tooltip("氣墊船開進場花多久 (秒)，Apache 飛走後才開始")] private float driveDuration = 5f;
    [SerializeField, Min(0f), Tooltip("等 WARNING 字卡最多幾秒 (字卡被別的演出打斷時不會卡住)")] private float warningTimeout = 5f;

    [Header("Wakamo")]
    [SerializeField, Tooltip("要被吊走的東西 (Wakamo 模型)，留空就是整個根物件")] private Transform liftTarget;
    [SerializeField, Tooltip("Wakamo 的 Animator (播抓繩梯的動作)，可留空")] private Animator animator;
    [SerializeField, Tooltip("抓繩梯被吊走的動作狀態名稱")] private string retreatState = "Retreat";
    [SerializeField, Min(0f), Tooltip("切換動作的混合時間 (秒)")] private float crossFade = 0.2f;

    [Header("Apache")]
    [SerializeField, Tooltip("Apache 直升機 Prefab，可留空")] private GameObject apachePrefab;
    [SerializeField, Tooltip("Apache 停在 Wakamo 上空的位置 (相對 Wakamo，m)：在畫面外或剛好露出一點")] private Vector3 apacheOffset = new Vector3(0f, 55f, 0f);
    [SerializeField, Tooltip("Apache 從哪裡飛來 (相對停留位置，m)；-Z 是畫面上方")] private Vector3 approachOffset = new Vector3(0f, 30f, -120f);
    [SerializeField, Min(0f), Tooltip("吊上去多高 (m)")] private float liftHeight = 60f;
    [SerializeField, Tooltip("吊起後帶著 Wakamo 往哪裡飛走 (m)；要飛出畫面")] private Vector3 flyAwayOffset = new Vector3(0f, 80f, -220f);
    [SerializeField, Min(0.01f), Tooltip("Apache 的縮放")] private float apacheScale = 1f;

    [Header("Rope")]
    [SerializeField, Tooltip("繩梯 Prefab (掛在 Apache 下方往下垂)，可留空")] private GameObject ropePrefab;
    [SerializeField, Min(0.01f), Tooltip("繩梯模型原本的長度 (m)，用來拉長到碰到 Wakamo")] private float ropeModelLength = 17.5f;
    [SerializeField, Min(0.01f), Tooltip("繩梯的粗細倍數 (模型很細，Wakamo 有 16 m 高)")] private float ropeWidthScale = 6f;
    [SerializeField, Min(0f), Tooltip("繩梯上端在 Apache 中心下方多少 (m)")] private float ropeTopBelowApache = 8f;
    [SerializeField, Tooltip("繩梯下端接在 Wakamo 身上哪裡 (相對 Wakamo 的位置)")] private Vector3 ropeBottomOffset = new Vector3(0f, 14f, 0f);

    [Header("Camera")]
    [SerializeField, Tooltip("第二階段的相機位置 (和 Binah 一樣的俯視角)")] private Vector3 cameraPosition = new Vector3(-50f, 95f, 105f);
    [SerializeField, Tooltip("第二階段的相機旋轉 (尤拉角)")] private Vector3 cameraRotation = new Vector3(45f, 180f, 0f);

    [Header("Ship")]
    [SerializeField, Tooltip("第二階段的氣墊船")] private HoverShipBrain shipPrefab;
    [SerializeField, Tooltip("氣墊船停下來的位置 (船身至少一半在場地上)")] private Vector3 shipStopPosition = new Vector3(-50f, 0f, 0f);
    [SerializeField, Tooltip("氣墊船的朝向 (尤拉角)；0 = 船頭朝 +Z，朝向玩家與相機")] private Vector3 shipRotation = Vector3.zero;
    [SerializeField, Min(0f), Tooltip("氣墊船從停止位置往畫面上方 (-Z) 多遠的地方開進來 (m)")] private float shipEntryDistance = 110f;
    [SerializeField, Tooltip("氣墊船進場音效，可留空")] private AudioClip introSound;
    [SerializeField, Tooltip("Wakamo 倒下時的退場語音")] private SoundEffect retireVoice = new SoundEffect();

    [Header("Player")]
    [SerializeField, Tooltip("玩家的 Tag (沒有用 SetPlayer 指定時用)")] private string playerTag = "Player";
    [SerializeField, Tooltip("第二階段限制玩家範圍 (船身佔掉場地上方，不讓玩家走進船裡)")] private bool limitPlayerArea = true;
    [SerializeField, Tooltip("第二階段玩家範圍 (X / Z) 最小角")] private Vector2 playerAreaMin = new Vector2(-109f, 49f);
    [SerializeField, Tooltip("第二階段玩家範圍 (X / Z) 最大角")] private Vector2 playerAreaMax = new Vector2(7.3f, 88.5f);

    // 演出每一幀都把玩家的無敵延長這麼久：演出長度 (等字卡) 不固定，結束後很快恢復可受傷
    private const float SafetyMargin = 0.5f;

    private EnemyHealth health;
    private BossHandOver handOver;
    private PlayerHealth player;
    private Transform apache;
    private bool started;
    private bool warningFinished = true;
    private float warningStartedAt;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        handOver = GetComponent<BossHandOver>();
        if (liftTarget == null) liftTarget = transform;
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
    }

    private void OnDestroy()
    {
        if (apache != null) Destroy(apache.gameObject);
    }

    public void SetPlayer(PlayerHealth target)
    {
        player = target;
    }

    private void HandleDied()
    {
        if (started) return;

        started = true;
        retireVoice.PlayAsVoice();
        if (player == null) player = FindPlayer();
        StartCoroutine(Perform());
    }

    private IEnumerator Perform()
    {
        PlayerActionLock actionLock = player != null ? player.GetComponent<PlayerActionLock>() : null;
        if (actionLock != null) actionLock.Lock(this);

        yield return Wait(deathDelay);
        yield return PickUp();
        yield return FlyAway();
        HoverShipBrain ship = null;
        // WARNING 和船開進來同時開始 (使用者 2026-12-11)，兩個都結束才開打
        yield return DriveShipIn(spawned =>
        {
            ship = spawned;
            StartWarning();
        });
        yield return WaitForWarning();

        if (actionLock != null) actionLock.Unlock(this);
        if (ship != null)
        {
            ship.StartFighting(player, player != null ? player.GetComponent<PlayerStatModifiers>() : null);
            handOver.HandOver(ship.gameObject);
        }
        Destroy(gameObject);
    }

    // Apache 從畫面外飛到 Wakamo 上空、放下繩梯，Wakamo 抓住被吊起來
    private IEnumerator PickUp()
    {
        Vector3 hover = liftTarget.position + apacheOffset;
        apache = SpawnApache(hover);
        if (apache != null)
        {
            Vector3 from = hover + approachOffset;
            for (float elapsed = 0f; elapsed < approachDuration; elapsed += Time.deltaTime)
            {
                // 先快後慢停在上空
                float t = elapsed / approachDuration;
                apache.position = Vector3.Lerp(from, hover, 1f - (1f - t) * (1f - t));
                KeepPlayerSafe();
                yield return null;
            }
            apache.position = hover;
            SpawnRope(hover);
        }

        Play(retreatState);
        Vector3 liftStart = liftTarget.position;
        for (float elapsed = 0f; elapsed < liftDuration; elapsed += Time.deltaTime)
        {
            float t = elapsed / liftDuration;
            Vector3 rise = Vector3.up * (liftHeight * t * t);
            liftTarget.position = liftStart + rise;
            if (apache != null) apache.position = hover + rise;
            KeepPlayerSafe();
            yield return null;
        }
        liftTarget.position = liftStart + Vector3.up * liftHeight;
        if (apache != null) apache.position = hover + Vector3.up * liftHeight;
    }

    // 吊著 Wakamo 一起飛出畫面
    private IEnumerator FlyAway()
    {
        Vector3 wakamoStart = liftTarget.position;
        Vector3 apacheStart = apache != null ? apache.position : Vector3.zero;
        for (float elapsed = 0f; elapsed < flyAwayDuration; elapsed += Time.deltaTime)
        {
            float t = elapsed / flyAwayDuration;
            Vector3 offset = flyAwayOffset * (t * t);
            liftTarget.position = wakamoStart + offset;
            if (apache != null) apache.position = apacheStart + offset;
            KeepPlayerSafe();
            yield return null;
        }

        if (apache != null) Destroy(apache.gameObject);
        // 第一階段的 Wakamo 已經飛出畫面，留到交棒時才整個移除 (根物件上還在跑這段演出)
        apache = null;
    }

    // 相機換到俯視角、氣墊船開進來停好
    private IEnumerator DriveShipIn(Action<HoverShipBrain> onSpawned)
    {
        CameraPoseTransition cameraPose = FindFirstObjectByType<CameraPoseTransition>();
        if (cameraPose != null) cameraPose.MoveToPose(cameraPosition, Quaternion.Euler(cameraRotation));
        if (introSound != null) GameAudio.PlaySfx(introSound);
        // Boss 戰結束時 BossEncounter 會解除限制
        PlayerAreaLimiter limiter = limitPlayerArea ? FindFirstObjectByType<PlayerAreaLimiter>() : null;
        if (limiter != null) limiter.Restrict(playerAreaMin, playerAreaMax);

        HoverShipBrain ship = SpawnShip();
        onSpawned(ship);
        if (ship == null) yield break;

        Vector3 start = ship.transform.position;
        for (float elapsed = 0f; elapsed < driveDuration; elapsed += Time.deltaTime)
        {
            // 先快後慢停穩
            float t = elapsed / driveDuration;
            ship.transform.position = Vector3.Lerp(start, shipStopPosition, 1f - (1f - t) * (1f - t));
            KeepPlayerSafe();
            yield return null;
        }
        ship.transform.position = shipStopPosition;
    }

    // 再播一次進入 Boss 戰的 WARNING (船開進來的同時)
    private void StartWarning()
    {
        warningFinished = true;
        warningStartedAt = Time.time;
        BattleFlow flow = FindFirstObjectByType<BattleFlow>();
        if (flow == null) return;

        warningFinished = false;
        flow.ShowBossWarning(() => warningFinished = true);
    }

    // 船停好後字卡可能還沒播完：等它播完 (字卡被別的演出打斷時最多等 warningTimeout)
    private IEnumerator WaitForWarning()
    {
        while (!warningFinished && Time.time - warningStartedAt < warningTimeout)
        {
            KeepPlayerSafe();
            yield return null;
        }
    }

    private IEnumerator Wait(float seconds)
    {
        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
        {
            KeepPlayerSafe();
            yield return null;
        }
    }

    private void KeepPlayerSafe()
    {
        if (player != null) player.GrantInvincibility(SafetyMargin);
    }

    private void Play(string state)
    {
        if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(state)) return;

        int hash = Animator.StringToHash(state);
        if (animator.HasState(0, hash)) animator.CrossFadeInFixedTime(hash, crossFade, 0);
    }

    private Transform SpawnApache(Vector3 hover)
    {
        if (apachePrefab == null && ropePrefab == null) return null;

        Transform root = new GameObject("ApacheLift").transform;
        root.position = hover;
        if (apachePrefab != null)
        {
            GameObject model = Instantiate(apachePrefab, hover, Quaternion.Euler(0f, 180f, 0f), root);
            model.transform.localScale = apachePrefab.transform.localScale * apacheScale;
            model.SetActive(true);
        }
        return root;
    }

    // 繩梯從 Apache 垂到 Wakamo 身上 (掛在 Apache 底下一起移動)
    private void SpawnRope(Vector3 hover)
    {
        if (ropePrefab == null || apache == null) return;

        // 繩梯模型的中心在正中間：放在上下兩端的中點，再拉長到剛好接上
        Vector3 top = hover + Vector3.down * ropeTopBelowApache;
        Vector3 bottom = liftTarget.position + ropeBottomOffset;
        GameObject rope = Instantiate(ropePrefab, (top + bottom) * 0.5f, Quaternion.identity, apache);
        float length = Mathf.Max(0.01f, top.y - bottom.y);
        Vector3 scale = ropePrefab.transform.localScale;
        rope.transform.localScale = new Vector3(scale.x * ropeWidthScale, scale.y * length / ropeModelLength, scale.z * ropeWidthScale);
        rope.SetActive(true);
    }

    private HoverShipBrain SpawnShip()
    {
        if (shipPrefab == null) return null;

        Vector3 start = shipStopPosition + Vector3.back * shipEntryDistance;
        HoverShipBrain ship = Instantiate(shipPrefab, start, Quaternion.Euler(shipRotation));
        ship.name = shipPrefab.name;
        ship.gameObject.SetActive(true);
        return ship;
    }

    private PlayerHealth FindPlayer()
    {
        GameObject playerObject = GameObject.FindWithTag(playerTag);
        if (playerObject == null) return null;

        PlayerHealth found = playerObject.GetComponentInParent<PlayerHealth>();
        return found != null ? found : playerObject.GetComponentInChildren<PlayerHealth>();
    }
}
