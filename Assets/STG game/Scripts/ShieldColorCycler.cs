using UnityEngine;

// 氣墊船 ex03 的導彈誘導裝置：護盾每隔一段時間隨機換成藍 / 黃 / 綠 (只換顏色不補盾)，
// 玩家要跟著切換極性才打得動；盾破了就不再換
[RequireComponent(typeof(ColorShield))]
public class ShieldColorCycler : MonoBehaviour
{
    [SerializeField, Min(0.05f), Tooltip("每幾秒換一次顏色")] private float interval = 5f;
    [SerializeField, Min(0f), Tooltip("換色時盾閃爍提醒幾秒")] private float blinkDuration = 0.8f;
    [SerializeField, Tooltip("換色時噴出的光點 (顏色跟著新盾色)，可留空")] private ParticleSystem changeBurst;
    [SerializeField, Min(0), Tooltip("光點一次噴幾顆")] private int burstCount = 60;
    [SerializeField, Tooltip("光點顏色，依 AttackColor 順序 (藍、黃、綠、紅)")] private Color[] burstColors =
    {
        new Color(0.3f, 0.6f, 1f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 1f, 0.4f), new Color(1f, 0.2f, 0.2f),
    };
    [SerializeField, Range(0f, 1f), Tooltip("換成藍色的機率")] private float blueChance = 0.375f;
    [SerializeField, Range(0f, 1f), Tooltip("換成黃色的機率 (剩下的是綠色)")] private float yellowChance = 0.375f;

    private ColorShield shield;
    private float nextChangeAt;

    // 已經換了幾次 (測試、除錯用)
    public int CycleCount { get; private set; }

    // roll 是 0~1 的亂數：先落在藍、再黃，其餘綠
    public static AttackColor Pick(float roll, float blue, float yellow)
    {
        if (roll < blue) return AttackColor.Blue;
        if (roll < blue + yellow) return AttackColor.Yellow;
        return AttackColor.Green;
    }

    private void Awake()
    {
        shield = GetComponent<ColorShield>();
    }

    private void OnEnable()
    {
        shield.ChangeColor(Pick(Random.value, blueChance, yellowChance));
        nextChangeAt = Time.time + interval;
    }

    private void Update()
    {
        if (shield.IsBroken || Time.time < nextChangeAt) return;

        AttackColor next = Pick(Random.value, blueChance, yellowChance);
        shield.ChangeColor(next);
        shield.Blink(blinkDuration);
        PlayBurst(next);
        nextChangeAt = Time.time + interval;
        CycleCount++;
    }

    private void PlayBurst(AttackColor color)
    {
        if (changeBurst == null || burstCount <= 0) return;

        int index = (int)color;
        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
        if (index < burstColors.Length)
        {
            emit.startColor = burstColors[index];
        }
        changeBurst.Emit(emit, burstCount);
    }
}
