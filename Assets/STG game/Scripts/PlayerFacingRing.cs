using UnityEngine;

// 角色腳底面向光圈控制：
// 1. 即時跟隨玩家護盾極性變色（藍「脈衝」／黃「烈焰」／護盾失效時白銀中性，與準心色系一致）。
// 2. 玩家衝刺 (Dash) 進入冷卻時，光圈同步壓暗並隨冷卻進度順時針掃回亮色，冷卻完成時微閃提示。
public class PlayerFacingRing : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int CooldownProgressId = Shader.PropertyToID("_CooldownProgress");
    private static readonly int ReadyFlashId = Shader.PropertyToID("_ReadyFlash");

    [Header("References")]
    [SerializeField, Tooltip("腳底面向光圈的 Renderer，留空時自動抓同物件")] private Renderer ringRenderer;
    [SerializeField, Tooltip("玩家護盾極性，留空時自動往父物件尋找")] private PlayerPolarity playerPolarity;
    [SerializeField, Tooltip("玩家移動元件 (讀取衝刺冷卻)，留空時自動往父物件尋找")] private PlayerMovement playerMovement;

    [Header("Shield Colors")]
    [SerializeField, Tooltip("藍色護盾極性 (脈衝) 時的光圈顏色")] private Color blueColor = new Color(0.14f, 0.72f, 1.00f, 0.68f);
    [SerializeField, Tooltip("黃色護盾極性 (烈焰) 時的光圈顏色")] private Color yellowColor = new Color(1.00f, 0.78f, 0.14f, 0.72f);
    [SerializeField, Tooltip("護盾暫時失效時的中性白銀光圈顏色")] private Color suppressedColor = new Color(0.78f, 0.84f, 0.92f, 0.52f);

    [Header("Dash Cooldown Feedback")]
    [SerializeField, Min(0f), Tooltip("衝刺冷卻完成瞬間的微閃持續時間 (秒)")] private float readyFlashDuration = 0.18f;

    private MaterialPropertyBlock propertyBlock;
    private bool wasCoolingDown;
    private float readyFlashRemaining;

    private Color appliedColor;
    private float appliedRecovery = -1f;
    private float appliedFlash = -1f;

    public Color CurrentColor { get; private set; }
    public float CurrentDashRecovery { get; private set; } = 1f;

    private void Awake()
    {
        ResolveReferences();
        propertyBlock = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        ResolveReferences();
        if (playerPolarity != null)
        {
            playerPolarity.OnPolarityChanged += HandlePolarityChanged;
            playerPolarity.OnShieldSuppressionChanged += HandleSuppressionChanged;
        }
        Refresh(force: true);
    }

    private void OnDisable()
    {
        if (playerPolarity != null)
        {
            playerPolarity.OnPolarityChanged -= HandlePolarityChanged;
            playerPolarity.OnShieldSuppressionChanged -= HandleSuppressionChanged;
        }
    }

    private void Update()
    {
        if (readyFlashRemaining > 0f)
        {
            readyFlashRemaining = Mathf.Max(0f, readyFlashRemaining - Time.deltaTime);
        }
        Refresh(force: false);
    }

    private void ResolveReferences()
    {
        if (ringRenderer == null) ringRenderer = GetComponent<Renderer>();
        if (playerPolarity == null) playerPolarity = GetComponentInParent<PlayerPolarity>();
        if (playerMovement == null) playerMovement = GetComponentInParent<PlayerMovement>();
    }

    private void HandlePolarityChanged(BulletPolarity _) => Refresh(force: false);
    private void HandleSuppressionChanged(bool _) => Refresh(force: false);

    public Color EvaluateShieldColor()
    {
        if (playerPolarity == null) return blueColor;
        if (playerPolarity.IsShieldSuppressed) return suppressedColor;
        return playerPolarity.CurrentPolarity == BulletPolarity.Yellow ? yellowColor : blueColor;
    }

    public float EvaluateDashRecovery()
    {
        if (playerMovement == null || !playerMovement.isActiveAndEnabled) return 1f;
        float cd = playerMovement.DashCooldown;
        if (cd <= 0.001f) return 1f;
        float rem = playerMovement.DashCooldownRemaining;
        if (rem <= 0.001f) return 1f;
        return Mathf.Clamp01(1f - rem / cd);
    }

    public void Refresh(bool force)
    {
        Color desiredColor = EvaluateShieldColor();
        float recovery = EvaluateDashRecovery();
        bool coolingNow = recovery < 0.999f;

        if (wasCoolingDown && !coolingNow && readyFlashDuration > 0f)
        {
            readyFlashRemaining = readyFlashDuration;
        }
        wasCoolingDown = coolingNow;

        float flash = readyFlashDuration > 0.001f
            ? Mathf.Clamp01(readyFlashRemaining / readyFlashDuration)
            : 0f;

        CurrentColor = desiredColor;
        CurrentDashRecovery = recovery;

        if (ringRenderer == null) return;

        bool changed = force
            || desiredColor != appliedColor
            || Mathf.Abs(recovery - appliedRecovery) > 0.0005f
            || Mathf.Abs(flash - appliedFlash) > 0.001f;
        if (!changed) return;

        if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
        ringRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(BaseColorId, desiredColor);
        propertyBlock.SetFloat(CooldownProgressId, recovery);
        propertyBlock.SetFloat(ReadyFlashId, flash);
        ringRenderer.SetPropertyBlock(propertyBlock);

        appliedColor = desiredColor;
        appliedRecovery = recovery;
        appliedFlash = flash;
    }
}
