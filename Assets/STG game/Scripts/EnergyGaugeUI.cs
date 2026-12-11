using UnityEngine;
using UnityEngine.UI;

// HUD 右下的能量條 (蔚藍檔案 COST 條風格)：一種顏色一條 (Pulse = 藍、Flame = 黃)，
// 10 格各代表 10%，前面的數字牌顯示已填滿的格數。只在能量改變時更新。
// 使用者 2026-12-10：能量剛好填滿、或剛好夠開大招時整條閃一下 (格子變白再淡回原色)
public class EnergyGaugeUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("玩家能量，留空時會自動抓場景中 Tag 為 Player 的角色")] private PlayerEnergy playerEnergy;
    [SerializeField, Tooltip("這條顯示哪一種顏色的能量")] private BulletPolarity polarity = BulletPolarity.Blue;
    [SerializeField, Tooltip("每一格的填色 Image (Filled 類型)，由左到右")] private Image[] segmentFills = System.Array.Empty<Image>();
    [SerializeField, Tooltip("數字牌上的數字")] private Text numberLabel;
    [SerializeField, Tooltip("大招 (讀開啟消耗的能量，到這裡閃一下)，留空時會自動抓 Tag 為 Player 的角色")] private PlayerLaser playerLaser;

    [Header("Flash")]
    [SerializeField, Tooltip("閃一下的顏色")] private Color flashColor = Color.white;
    [SerializeField, Min(0.05f), Tooltip("閃光淡回原色的時間 (秒)")] private float flashDuration = 0.4f;

    // 數字只有 0~格數，預先做好字串，更新時不產生 GC
    private string[] numberTexts;
    private bool started;
    private Color[] baseColors;
    private float shownValue = -1f;
    private float flashTimer;

    private void Awake()
    {
        if (playerEnergy == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerEnergy = player.GetComponentInParent<PlayerEnergy>();
        }

        if (playerLaser == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerLaser = player.GetComponentInParent<PlayerLaser>();
        }

        baseColors = new Color[segmentFills.Length];
        for (int i = 0; i < segmentFills.Length; i++) baseColors[i] = segmentFills[i] != null ? segmentFills[i].color : Color.white;

        numberTexts = new string[segmentFills.Length + 1];
        for (int i = 0; i < numberTexts.Length; i++) numberTexts[i] = i.ToString();
        RequiredReference.IsMissing(playerEnergy, nameof(playerEnergy), this);
    }

    private void OnEnable()
    {
        if (playerEnergy == null) return;

        playerEnergy.OnEnergyChanged += HandleEnergyChanged;
        if (started) Refresh();
    }

    // 初次顯示放在 Start：此時玩家能量的 Awake 必定已執行，不受物件初始化順序影響
    private void Start()
    {
        started = true;
        Refresh();
    }

    private void OnDisable()
    {
        if (playerEnergy != null) playerEnergy.OnEnergyChanged -= HandleEnergyChanged;
    }

    private void Refresh()
    {
        if (playerEnergy != null) Show(playerEnergy.GetEnergy(polarity), playerEnergy.MaxEnergy);
    }

    private void HandleEnergyChanged(BulletPolarity changed, float value, float max)
    {
        if (changed == polarity) Show(value, max);
    }

    // 只有閃光中才每幀改顏色
    private void Update()
    {
        if (flashTimer <= 0f) return;

        flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
        float t = flashTimer / flashDuration;
        for (int i = 0; i < segmentFills.Length; i++)
        {
            if (segmentFills[i] != null) segmentFills[i].color = Color.Lerp(baseColors[i], flashColor, t);
        }
    }

    private void Show(float value, float max)
    {
        // 第一次顯示 (shownValue < 0) 不閃，只有「往上越過」門檻才閃
        if (shownValue >= 0f && (Crossed(shownValue, value, max) || (playerLaser != null && Crossed(shownValue, value, playerLaser.BurstEnergyCost)))) Flash();
        shownValue = value;

        for (int i = 0; i < segmentFills.Length; i++)
        {
            if (segmentFills[i] != null) segmentFills[i].fillAmount = EnergyGauge.SegmentFill(value, max, i, segmentFills.Length);
        }

        if (numberLabel != null) numberLabel.text = numberTexts[EnergyGauge.FullSegments(value, max, segmentFills.Length)];
    }

    private static bool Crossed(float before, float after, float threshold)
    {
        return threshold > 0f && before < threshold && after >= threshold;
    }

    private void Flash()
    {
        flashTimer = flashDuration;
        for (int i = 0; i < segmentFills.Length; i++)
        {
            if (segmentFills[i] != null) segmentFills[i].color = flashColor;
        }
    }
}
