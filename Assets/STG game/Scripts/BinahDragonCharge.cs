using System;
using System.Collections;
using UnityEngine;

// Binah 換位時在地底發動的「龍車」：潛入後在場上隨機規劃 3~4 條貫穿場地的衝刺路線 (合計至少覆蓋 targetCoverage 的場地)。
// 表演順序：Binah 先消失 → 警示框一條一條出現 → 依出現順序衝刺 (只有頭部在場地內時看得到 Binah：進場後從沙裡竄出、
// 頭露出沙面、身體斜斜潛進地底，像鯊魚，到對面邊緣前再潛回沙裡)；
// 被身體撞到的玩家扣 damage 血 (每條最多一次)。全部衝完後交回 BinahReposition 竄出。
// 路線規劃：每條從多個隨機候選 (隨機方向 + 隨機位置) 裡挑新蓋到最多場地的那條；
// 排到 minCharges 條還不到目標覆蓋率就再加一條，最多 maxCharges 條。覆蓋率用場地上的格點取樣計算
public class BinahDragonCharge : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("Binah 的模型 (衝刺時改成橫躺的姿勢，結束後還原)，可留空")] private Transform model;
    [SerializeField, Tooltip("Binah 的 Animator：Move_Ing 很短，衝刺時重播像抽筋，所以衝刺期間定格在 Move_Ing 第一格 (計算衝刺姿勢用的那一格)，可留空")] private Animator animator;
    [SerializeField, Tooltip("定格的動畫狀態名稱")] private string chargeStateName = "MoveIng";
    [SerializeField, Tooltip("每條路線的警示框 (依寬與長縮放的根物件)，數量 = maxCharges，可留空")] private Transform[] warnings = Array.Empty<Transform>();
    [SerializeField, Tooltip("每條警示框裡漸漸塗滿的部分 (塗滿 = 衝過來)，可留空")] private WarningFill[] warningFills = Array.Empty<WarningFill>();
    [SerializeField, Tooltip("衝刺時跟著頭部噴沙的特效 (Binah 底下的子物件)，可留空")] private GameObject trailEffect;
    [SerializeField, Tooltip("留空時自動抓場景中 Tag 為 Player 的角色")] private PlayerHealth playerHealth;

    [Header("Field")]
    [SerializeField, Tooltip("場地 (地板) 的最小 X / Z")] private Vector2 fieldMin = new Vector2(-109f, -9f);
    [SerializeField, Tooltip("場地 (地板) 的最大 X / Z")] private Vector2 fieldMax = new Vector2(7.3f, 88.5f);
    [SerializeField, Tooltip("地板高度 (衝刺時 Binah 根物件的高度)")] private float groundHeight = 0.35f;

    [Header("Lanes")]
    [SerializeField, Min(1f), Tooltip("衝刺路線的寬度 (m) = Binah 身體的粗細")] private float laneWidth = 28f;
    [SerializeField, Min(1), Tooltip("最少衝幾次")] private int minCharges = 3;
    [SerializeField, Min(1), Tooltip("最多衝幾次 (覆蓋率不夠時加到這個數)")] private int maxCharges = 4;
    [SerializeField, Range(0f, 1f), Tooltip("所有路線合計至少覆蓋多少比例的場地")] private float targetCoverage = 0.8f;
    [SerializeField, Tooltip("路線可以用的方向 (Y 軸角度，另外隨機正反向)")] private float[] laneAngles = { 0f, 45f, 90f, 135f };
    [SerializeField, Min(1), Tooltip("每條路線從幾個隨機候選裡挑")] private int candidatesPerLane = 24;

    [Header("Timing")]
    [SerializeField, Min(0f), Tooltip("警示框一條接一條出現的間隔 (秒)；要長到看得出先後順序")] private float warningStagger = 0.6f;
    [SerializeField, Min(0f), Tooltip("最後一條警示出現後再等多久開始衝 (秒)")] private float warningHold = 0.8f;
    [SerializeField, Min(1f), Tooltip("衝刺速度 (m/s)")] private float chargeSpeed = 150f;
    [SerializeField, Min(0f), Tooltip("兩次衝刺之間的空檔 (秒)")] private float chargeGap = 0.15f;

    [Header("Body")]
    [SerializeField, Min(0f), Tooltip("身體長度 (m)：頭部後方這麼長都會撞到人，整條身體衝出場地才算衝完")] private float bodyLength = 110f;
    [SerializeField, Min(0f), Tooltip("頭部從場地邊緣外多遠開始衝 (m)")] private float startMargin = 15f;
    [SerializeField, Tooltip("衝刺時模型的本地旋轉 (把 Move_Ing 的潛入姿勢轉成水平、頭朝 +Z)")] private Vector3 chargeModelEuler;
    [SerializeField, Tooltip("衝刺時模型的本地位置 (讓頭部在根物件的位置、身體半埋在地面)")] private Vector3 chargeModelOffset;

    [Header("Swim")]
    [SerializeField, Range(0f, 20f), Tooltip("游動時左右擺頭的角度 (度)")] private float swimYaw = 5f;
    [SerializeField, Range(0f, 20f), Tooltip("游動時左右翻滾的角度 (度)")] private float swimRoll = 4f;
    [SerializeField, Min(0f), Tooltip("游動時上下起伏的幅度 (m)")] private float swimBob = 1.5f;
    [SerializeField, Min(0.01f), Tooltip("游動擺動的頻率 (次/秒)")] private float swimFrequency = 0.8f;

    [Header("Surface")]
    [SerializeField, Min(0.1f), Tooltip("頭部進到場地後花多遠 (m) 從沙裡完全竄出；場地外一律藏起來 (場地外沒有地板，埋在地下的身體會露出來)")] private float surfaceDistance = 30f;
    [SerializeField, Min(0.1f), Tooltip("離對面邊緣還有多遠 (m) 開始潛回沙裡，到邊緣時剛好整個沒入")] private float diveDistance = 40f;
    [SerializeField, Min(0.05f), Tooltip("潛回沙裡花多久 (秒)：潛入時減速，順順地沉下去 (照衝刺速度只要零點幾秒，太突然)")] private float diveDuration = 0.8f;
    [SerializeField, Min(0f), Tooltip("沒入沙裡時頭部往下沉多深 (m)")] private float buriedDepth = 35f;
    [SerializeField, Range(0f, 60f), Tooltip("竄出時抬頭 / 潛入時低頭的角度 (度)")] private float buriedPitch = 25f;

    [Header("Damage")]
    [SerializeField, Min(0), Tooltip("被撞到扣的血 (每條最多一次)")] private int damage = 4;

    [Header("Sound")]
    [SerializeField, Tooltip("每次衝刺開始的聲音")] private SoundEffect chargeSound = new SoundEffect();

    private const int SampleColumns = 24;
    private const int SampleRows = 20;
    private const float FarDistance = 1000f;

    private readonly bool[] covered = new bool[SampleColumns * SampleRows];
    private Vector3[] laneStarts = Array.Empty<Vector3>();
    private Vector3[] laneDirections = Array.Empty<Vector3>();
    private float[] laneTravels = Array.Empty<float>();
    private Vector3[] warningStarts = Array.Empty<Vector3>();
    private float[] warningLengths = Array.Empty<float>();
    // 規劃時的暫存：這一輪的候選組與目前最好的一組
    private Vector3[] attemptPoints = Array.Empty<Vector3>();
    private Vector3[] attemptDirections = Array.Empty<Vector3>();
    private Vector3[] bestPoints = Array.Empty<Vector3>();
    private Vector3[] bestDirections = Array.Empty<Vector3>();
    private int attemptCount;
    private Vector3 modelPosition;
    private Quaternion modelRotation;
    private bool poseApplied;
    private float animatorSpeed = 1f;
    private bool animatorFrozen;
    // 地底期間隱藏的模型網格與它們原本的顯示狀態
    private Renderer[] modelRenderers = Array.Empty<Renderer>();
    private bool[] rendererStates = Array.Empty<bool>();
    private bool modelHidden;
    // 這條衝刺目前是否露出 (頭部在場地內)
    private bool chargeVisible;
    // 每條路線預計開始衝的時間 (警示塗滿的時間點)
    private float[] chargeTimes = Array.Empty<float>();

    public bool IsCharging { get; private set; }
    public bool IsRunning { get; private set; }
    // 正在衝 (或剛衝完) 的是第幾條路線；還沒開始衝時為 -1
    public int CurrentLane { get; private set; } = -1;
    // 這次規劃了幾條路線、合計覆蓋多少比例的場地
    public int LaneCount { get; private set; }
    public float PlannedCoverage { get; private set; }

    private void Awake()
    {
        if (playerHealth == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerHealth = player.GetComponentInParent<PlayerHealth>();
        }

        HideWarnings();
        if (trailEffect != null) trailEffect.SetActive(false);
    }

    private void OnDisable()
    {
        Abort();
    }

    // 警示框顯示時會脫離 Binah (Binah 衝刺時會移動)，Binah 被刪除時要一起清掉
    private void OnDestroy()
    {
        for (int i = 0; i < warnings.Length; i++)
        {
            if (warnings[i] != null && warnings[i].parent != transform) Destroy(warnings[i].gameObject);
        }
    }

    public Vector3 GetLaneStart(int index) => laneStarts[index];
    public Vector3 GetLaneDirection(int index) => laneDirections[index];

    // 規劃路線並衝完 (給 BinahReposition 在地底時執行)
    public IEnumerator Run()
    {
        PlanLanes();
        yield return RunPlanned();
    }

    // 依照目前規劃好的路線：Binah 消失 → 依序顯示警示 → 依序衝刺 (每條衝的當下才現身)
    public IEnumerator RunPlanned()
    {
        IsRunning = true;
        CurrentLane = -1;
        SetModelVisible(false);

        // 時間表：第 i 條警示在 start + i × 間隔出現；最後一條出現後再等 warningHold 開始衝第一條；
        // 之後每條開衝 = 前一條開衝 + 衝刺時間 + 空檔 (衝刺速度固定，事先就算得出來)
        float start = Time.time;
        float[] shownAt = new float[LaneCount];
        float chargeAt = start + warningStagger * (LaneCount - 1) + warningHold;
        for (int i = 0; i < LaneCount; i++)
        {
            shownAt[i] = start + warningStagger * i;
            chargeTimes[i] = chargeAt;
            chargeAt += LaneDuration(i) + chargeGap;
        }

        for (int i = 0; i < LaneCount; i++)
        {
            yield return WaitAndFill(shownAt, shownAt[i]);
            ShowWarning(i);
        }

        yield return WaitAndFill(shownAt, chargeTimes[0]);
        ApplyChargePose();
        for (int i = 0; i < LaneCount; i++)
        {
            yield return ChargeAlong(i, shownAt);
            HideWarning(i);
            if (i < LaneCount - 1) yield return WaitAndFill(shownAt, chargeTimes[i + 1]);
        }

        Abort();
    }

    // 等到 until，期間持續更新警示的塗滿進度
    private IEnumerator WaitAndFill(float[] shownAt, float until)
    {
        while (Time.time < until)
        {
            UpdateWarningFills(shownAt);
            yield return null;
        }
    }

    private IEnumerator ChargeAlong(int index, float[] shownAt)
    {
        CurrentLane = index;
        IsCharging = true;
        if (index < warningFills.Length && warningFills[index] != null) warningFills[index].SetProgress(1f);
        chargeSound.Play();
        Vector3 direction = laneDirections[index];
        Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.SetPositionAndRotation(laneStarts[index], rotation);
        // 頭部在場地內的這一段 (起點在邊緣外 startMargin)：只有這段看得到，進場竄出、出場前潛回
        float entry = startMargin;
        float exit = startMargin + warningLengths[index];
        float duration = LaneDuration(index);
        float prevTravelled = 0f;
        bool hit = false;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float travelled = TravelAt(index, elapsed, out float dive);
            float stepDistance = Mathf.Max(0f, travelled - prevTravelled);
            prevTravelled = travelled;
            Vector3 head = laneStarts[index] + direction * travelled;
            transform.SetPositionAndRotation(head, rotation);
            bool inside = travelled > entry && travelled < exit && dive < 1f;
            if (inside != chargeVisible) ShowCharging(inside);
            float rise = Mathf.SmoothStep(0f, 1f, (travelled - entry) / surfaceDistance);
            float sunk = Mathf.SmoothStep(0f, 1f, dive);
            // 竄出時抬頭、潛入時低頭 (正的 X 角度 = 低頭)
            float pitch = 1f - rise > sunk ? -(1f - rise) * buriedPitch : sunk * buriedPitch;
            Swim(elapsed, Mathf.Max(1f - rise, sunk), pitch);
            // 只有 Binah 真正在沙面上衝刺（未完全潛入）時才造成傷害；
            // 有效判定長度隨潛入深度遞減，並限制在地表可見軀幹範圍（搭配 stepDistance 避免高幀步幅穿透）
            if (!hit && inside && sunk < 0.75f)
            {
                float surfacedLength = Mathf.Min(bodyLength, 40f) * Mathf.Clamp01(1f - sunk);
                float activeLength = Mathf.Min(bodyLength, Mathf.Max(surfacedLength, stepDistance));
                hit = TryHit(head, direction, activeLength);
            }
            UpdateWarningFills(shownAt);
            yield return null;
        }

        ShowCharging(false);
        HideWarning(index);
        IsCharging = false;
    }

    // 潛回段的長度：場內比 diveDistance 短時整段都在潛
    private float DiveSpan(int index) => Mathf.Min(diveDistance, warningLengths[index]);

    // 這條衝刺總共花幾秒：潛回段改用 diveDuration，其餘照衝刺速度
    private float LaneDuration(int index) => (laneTravels[index] - DiveSpan(index)) / chargeSpeed + diveDuration;

    // 衝刺開始 time 秒後頭部走了多遠；dive = 潛回的進度 (0 = 還沒開始潛、1 = 已沒入)。
    // 潛回段從衝刺速度平順減速 (Hermite 曲線，起點斜率 = 衝刺速度、終點斜率 0；斜率上限 3 才不會走回頭)，
    // 沒入後 (身體還在地底撞人) 再照衝刺速度把剩下的路線走完
    private float TravelAt(int index, float time, out float dive)
    {
        float span = DiveSpan(index);
        float diveStart = startMargin + warningLengths[index] - span;
        float diveAt = diveStart / chargeSpeed;
        if (time <= diveAt)
        {
            dive = 0f;
            return chargeSpeed * time;
        }

        if (time >= diveAt + diveDuration)
        {
            dive = 1f;
            return diveStart + span + chargeSpeed * (time - diveAt - diveDuration);
        }

        float t = (time - diveAt) / diveDuration;
        float slope = span > 0.01f ? Mathf.Min(3f, chargeSpeed * diveDuration / span) : 0f;
        float progress = (t * t * t - 2f * t * t + t) * slope + (3f - 2f * t) * t * t;
        dive = t;
        return diveStart + span * progress;
    }

    // 衝刺中露出 / 沒入：模型與噴沙一起切換
    private void ShowCharging(bool visible)
    {
        chargeVisible = visible;
        SetModelVisible(visible);
        if (trailEffect != null) trailEffect.SetActive(visible);
    }

    // 頭部到後方 activeLength 之間、路線寬度內的玩家被撞到
    private bool TryHit(Vector3 head, Vector3 direction, float activeLength)
    {
        if (playerHealth == null || activeLength <= 0.01f) return false;

        Vector3 tail = head - direction * activeLength;
        if (!LaneGeometry.Contains(tail, direction, activeLength, laneWidth, playerHealth.transform.position)) return false;

        int before = playerHealth.CurrentHealth;
        playerHealth.TakeDamage(damage);
        return playerHealth.CurrentHealth < before;
    }

    // 規劃這次的衝刺路線 (結果放在 LaneCount、PlannedCoverage、GetLaneStart/Direction)
    public void PlanLanes()
    {
        EnsureCapacity();
        int bestCount = 0;
        float bestCoverage = -1f;
        // 貪婪挑選偶爾會不夠好：重來幾次取最好的那組
        for (int attempt = 0; attempt < 8 && bestCoverage < targetCoverage; attempt++)
        {
            int count = PlanOnce(out float coverage);
            if (coverage <= bestCoverage) continue;

            bestCoverage = coverage;
            bestCount = count;
            CommitAttempt();
        }

        LaneCount = bestCount;
        PlannedCoverage = bestCoverage;
        RestoreBest();
    }

    private int PlanOnce(out float coverage)
    {
        Array.Clear(covered, 0, covered.Length);
        int coveredCount = 0;
        int count = 0;
        int limit = Mathf.Max(minCharges, maxCharges);
        while (count < limit)
        {
            if (count >= minCharges && coveredCount >= targetCoverage * covered.Length) break;

            int bestGain = -1;
            Vector3 bestPoint = Vector3.zero;
            Vector3 bestDirection = Vector3.forward;
            for (int c = 0; c < candidatesPerLane; c++)
            {
                Vector3 point = new Vector3(UnityEngine.Random.Range(fieldMin.x, fieldMax.x), 0f, UnityEngine.Random.Range(fieldMin.y, fieldMax.y));
                Vector3 direction = RandomDirection();
                int gain = CountNewlyCovered(point, direction, false);
                if (gain <= bestGain) continue;

                bestGain = gain;
                bestPoint = point;
                bestDirection = direction;
            }

            coveredCount += CountNewlyCovered(bestPoint, bestDirection, true);
            attemptPoints[count] = bestPoint;
            attemptDirections[count] = bestDirection;
            count++;
        }

        coverage = (float)coveredCount / covered.Length;
        attemptCount = count;
        return count;
    }

    private void CommitAttempt()
    {
        for (int i = 0; i < attemptCount; i++)
        {
            bestPoints[i] = attemptPoints[i];
            bestDirections[i] = attemptDirections[i];
        }
    }

    // 把最好的那組換算成衝刺起點、長度與警示框
    private void RestoreBest()
    {
        for (int i = 0; i < LaneCount; i++)
        {
            Vector3 direction = bestDirections[i];
            Vector3 far = bestPoints[i] - direction * FarDistance;
            LaneGeometry.ClipToRect(far, direction, FarDistance * 2f, fieldMin, fieldMax, out float enter, out float exit);
            Vector3 entry = far + direction * enter;
            entry.y = groundHeight;
            float inside = exit - enter;

            laneDirections[i] = direction;
            laneStarts[i] = entry - direction * startMargin;
            // 衝刺在 Binah 頭潛回對面邊緣沙裡（exit）的瞬間結束，不再多跑殘留的地底空窗與紅區判定
            laneTravels[i] = startMargin + inside;
            warningStarts[i] = entry;
            warningLengths[i] = inside;
        }
    }

    // 這條路線 (貫穿場地的無限長帶狀) 蓋到幾個還沒被蓋到的取樣點；mark = 順便標記為已覆蓋
    private int CountNewlyCovered(Vector3 point, Vector3 direction, bool mark)
    {
        int gain = 0;
        float halfWidth = laneWidth * 0.5f;
        for (int row = 0; row < SampleRows; row++)
        {
            float z = Mathf.Lerp(fieldMin.y, fieldMax.y, (row + 0.5f) / SampleRows);
            for (int column = 0; column < SampleColumns; column++)
            {
                int index = row * SampleColumns + column;
                if (covered[index]) continue;

                float x = Mathf.Lerp(fieldMin.x, fieldMax.x, (column + 0.5f) / SampleColumns);
                float across = (x - point.x) * direction.z - (z - point.z) * direction.x;
                if (Mathf.Abs(across) > halfWidth) continue;

                gain++;
                if (mark) covered[index] = true;
            }
        }

        return gain;
    }

    private Vector3 RandomDirection()
    {
        float angle = laneAngles.Length > 0 ? laneAngles[UnityEngine.Random.Range(0, laneAngles.Length)] : UnityEngine.Random.Range(0f, 180f);
        if (UnityEngine.Random.value < 0.5f) angle += 180f;
        return Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
    }

    private void EnsureCapacity()
    {
        int capacity = Mathf.Max(minCharges, maxCharges);
        if (laneStarts.Length == capacity) return;

        laneStarts = new Vector3[capacity];
        laneDirections = new Vector3[capacity];
        laneTravels = new float[capacity];
        warningStarts = new Vector3[capacity];
        warningLengths = new float[capacity];
        attemptPoints = new Vector3[capacity];
        attemptDirections = new Vector3[capacity];
        bestPoints = new Vector3[capacity];
        bestDirections = new Vector3[capacity];
        chargeTimes = new float[capacity];
    }

    // 警示框塗滿的進度：從出現到那一條開始衝 (chargeTimes)；已經衝過的不再更新
    private void UpdateWarningFills(float[] shownAt)
    {
        for (int i = CurrentLane + 1; i < LaneCount && i < warningFills.Length && i < shownAt.Length; i++)
        {
            if (warningFills[i] == null || !warnings[i].gameObject.activeSelf) continue;

            float span = Mathf.Max(0.01f, chargeTimes[i] - shownAt[i]);
            warningFills[i].SetProgress(Mathf.Clamp01((Time.time - shownAt[i]) / span));
        }
    }

    // 地底期間把模型的網格藏起來 (Animator 照跑，竄出時動作接得上)；第一次隱藏時記下每個網格原本的狀態
    private void SetModelVisible(bool visible)
    {
        if (model == null) return;

        if (!visible && !modelHidden)
        {
            modelRenderers = model.GetComponentsInChildren<Renderer>(true);
            if (rendererStates.Length < modelRenderers.Length) rendererStates = new bool[modelRenderers.Length];
            for (int i = 0; i < modelRenderers.Length; i++) rendererStates[i] = modelRenderers[i].enabled;
        }

        for (int i = 0; i < modelRenderers.Length; i++)
        {
            if (modelRenderers[i] != null) modelRenderers[i].enabled = visible && rendererStates[i];
        }

        modelHidden = !visible;
    }

    private void ShowWarning(int index)
    {
        if (index >= warnings.Length || warnings[index] == null) return;

        Transform warning = warnings[index];
        warning.SetParent(null, true);
        warning.SetPositionAndRotation(warningStarts[index], Quaternion.LookRotation(laneDirections[index], Vector3.up));
        warning.localScale = new Vector3(laneWidth, 1f, warningLengths[index]);
        if (index < warningFills.Length && warningFills[index] != null) warningFills[index].SetProgress(0f);
        warning.gameObject.SetActive(true);
    }

    private void HideWarning(int index)
    {
        if (index < warnings.Length && warnings[index] != null) warnings[index].gameObject.SetActive(false);
    }

    private void HideWarnings()
    {
        for (int i = 0; i < warnings.Length; i++) HideWarning(i);
    }

    private void ApplyChargePose()
    {
        FreezeAnimator();
        if (model == null || poseApplied) return;

        modelPosition = model.localPosition;
        modelRotation = model.localRotation;
        model.localPosition = chargeModelOffset;
        model.localRotation = Quaternion.Euler(chargeModelEuler);
        poseApplied = true;
    }

    // 定格在 Move_Ing 第一格：與 builder 計算衝刺姿勢時取樣的是同一格，頭部位置才對得上
    private void FreezeAnimator()
    {
        if (animator == null || animatorFrozen) return;

        if (animator.runtimeAnimatorController != null && !string.IsNullOrEmpty(chargeStateName))
        {
            animator.Play(chargeStateName, 0, 0f);
            animator.Update(0f);
        }

        animatorSpeed = animator.speed;
        animator.speed = 0f;
        animatorFrozen = true;
    }

    // 緩慢的游動：繞根物件 (頭部正下方) 左右擺頭、翻滾、上下起伏；time = 這一條衝了幾秒 (從 0 開始，起點就是衝刺姿勢)。
    // buried = 沒入沙裡的比例 (0 = 完全露出、1 = 沉到 buriedDepth)，pitch = 抬頭 / 低頭角度
    private void Swim(float time, float buried, float pitch)
    {
        if (!poseApplied) return;

        float phase = time * swimFrequency * Mathf.PI * 2f;
        Quaternion sway = Quaternion.Euler(pitch, Mathf.Sin(phase) * swimYaw, Mathf.Sin(phase + 1.2f) * swimRoll);
        model.localRotation = sway * Quaternion.Euler(chargeModelEuler);
        float height = Mathf.Sin(phase * 0.5f) * swimBob - buried * buriedDepth;
        model.localPosition = sway * chargeModelOffset + Vector3.up * height;
    }

    // 中斷或衝完：還原模型姿勢、收起警示與噴沙
    public void Abort()
    {
        if (poseApplied && model != null)
        {
            model.localPosition = modelPosition;
            model.localRotation = modelRotation;
        }

        poseApplied = false;
        if (animatorFrozen && animator != null) animator.speed = animatorSpeed;
        animatorFrozen = false;
        if (modelHidden) SetModelVisible(true);
        IsCharging = false;
        IsRunning = false;
        HideWarnings();
        if (trailEffect != null) trailEffect.SetActive(false);
    }
}
