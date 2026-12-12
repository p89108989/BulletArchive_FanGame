using UnityEngine;

// Binah Boss 戰專用的「被沙淹沒場地」覆蓋控制器：
// 一般戰鬥或其他 Boss 戰時完全隱藏；進入 Binah Boss 戰 (BossProfile.UseSandArena == true) 時，
// 雕塑好的沙漠沙海網格會平滑從原場地底下湧升覆蓋整個場地與周圍海面，呈現原建築被黃沙淹沒的演出；
// 結束 Boss 戰回到一般戰鬥或切換至其他 Boss 時會平滑退回隱藏。
public class BinahSandArenaOverlay : MonoBehaviour, ICombatPhaseListener
{
    [Header("References")]
    [SerializeField, Tooltip("用來判斷目前 Boss 是否啟用沙漠場地覆蓋 (BossProfile.UseSandArena)")]
    private BossEncounter bossEncounter;
    [SerializeField, Tooltip("沙漠沙海覆蓋網格與環境沙塵的根物件")]
    private Transform sandRoot;
    [SerializeField, Tooltip("場地湧出黃沙瞬間揚起的風沙粒子 (可留空)")]
    private ParticleSystem riseDustBurst;

    [Header("Transition")]
    [SerializeField, Min(0f), Tooltip("黃沙淹沒／退去的漸變時間 (秒)，建議與 SkyEnvironment / CameraPoseTransition 同步")]
    private float transitionDuration = 2f;
    [SerializeField, Tooltip("隱藏時沙地往下沉入的深度 (m)")]
    private float buriedOffsetY = -8.5f;

    private float currentProgress;
    private float targetProgress;
    private float startProgress;
    private float elapsed;
    private bool transitioning;

    public bool IsSandActive => targetProgress > 0.5f;

    private void Awake()
    {
        ApplyProgress(0f);
    }

    public void OnCombatPhaseChanged(CombatPhase phase)
    {
        bool wantSand = phase == CombatPhase.Boss && bossEncounter != null && bossEncounter.Profile != null && bossEncounter.Profile.UseSandArena;
        BeginTransition(wantSand ? 1f : 0f, transitionDuration);
    }

    private void Update()
    {
        if (!transitioning) return;

        elapsed += Time.deltaTime;
        float t = transitionDuration > 0f ? Mathf.Clamp01(elapsed / transitionDuration) : 1f;
        // 湧沙時前快後緩 (Ease-Out Cubic)，更有浪沙鋪滿場地的重量感
        float eased = targetProgress > startProgress ? 1f - Mathf.Pow(1f - t, 3f) : Mathf.SmoothStep(0f, 1f, t);
        ApplyProgress(Mathf.Lerp(startProgress, targetProgress, eased));
        if (t >= 1f) transitioning = false;
    }

    private void BeginTransition(float target, float duration)
    {
        if (Mathf.Approximately(target, targetProgress) && !transitioning) return;

        startProgress = currentProgress;
        targetProgress = target;
        elapsed = 0f;

        if (target > 0.5f && riseDustBurst != null)
        {
            if (sandRoot != null) sandRoot.gameObject.SetActive(true);
            riseDustBurst.Play(true);
        }

        if (duration <= 0f)
        {
            transitioning = false;
            ApplyProgress(target);
        }
        else
        {
            transitioning = true;
            ApplyProgress(startProgress);
        }
    }

    private void ApplyProgress(float progress)
    {
        currentProgress = Mathf.Clamp01(progress);
        if (sandRoot == null) return;

        bool visible = currentProgress > 0.001f || targetProgress > 0.5f;
        if (sandRoot.gameObject.activeSelf != visible) sandRoot.gameObject.SetActive(visible);

        Vector3 pos = sandRoot.localPosition;
        pos.y = Mathf.Lerp(buriedOffsetY, 0f, currentProgress);
        sandRoot.localPosition = pos;
    }
}
