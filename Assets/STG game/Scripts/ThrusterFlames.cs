using UnityEngine;

// 推進器的噴射火焰 (Arisu 翅膀與腳的藍色火焰，維持飛行的感覺)：平常小小地閃爍，
// 技能中 (SetBoosted) 拉長變粗。每個火焰是掛在噴口骨頭底下的物件，沿自己的 +Z 噴出，縮放它即可
public class ThrusterFlames : MonoBehaviour
{
    [Header("Flames")]
    [SerializeField, Tooltip("火焰物件 (沿 +Z 噴出，平常的大小就是 Prefab 裡的縮放)")] private Transform[] flames = System.Array.Empty<Transform>();

    [Header("Boost")]
    [SerializeField, Min(1f), Tooltip("增強時火焰長度的倍率")] private float boostLength = 2.2f;
    [SerializeField, Min(1f), Tooltip("增強時火焰粗細的倍率")] private float boostWidth = 1.4f;
    [SerializeField, Min(0.1f), Tooltip("平常 ⇄ 增強切換的速度 (每秒)")] private float blendSpeed = 6f;

    [Header("Flicker")]
    [SerializeField, Range(0f, 0.5f), Tooltip("閃爍時長度變化的比例")] private float flickerAmount = 0.12f;
    [SerializeField, Min(0f), Tooltip("閃爍的速度")] private float flickerSpeed = 30f;

    private Vector3[] baseScales = System.Array.Empty<Vector3>();
    private float boost;

    public bool IsBoosted { get; private set; }

    private void Awake()
    {
        baseScales = new Vector3[flames.Length];
        for (int i = 0; i < flames.Length; i++)
        {
            if (flames[i] != null) baseScales[i] = flames[i].localScale;
        }
    }

    public void SetBoosted(bool boosted)
    {
        IsBoosted = boosted;
    }

    private void OnDisable()
    {
        IsBoosted = false;
        boost = 0f;
    }

    private void LateUpdate()
    {
        boost = Mathf.MoveTowards(boost, IsBoosted ? 1f : 0f, blendSpeed * Time.deltaTime);
        float length = Mathf.Lerp(1f, boostLength, boost);
        float width = Mathf.Lerp(1f, boostWidth, boost);
        for (int i = 0; i < flames.Length; i++)
        {
            if (flames[i] == null) continue;

            // 每個火焰的閃爍錯開，不會整齊地一起跳
            float flicker = 1f + flickerAmount * Mathf.Sin(Time.time * flickerSpeed + i * 1.7f);
            Vector3 scale = baseScales[i];
            flames[i].localScale = new Vector3(scale.x * width, scale.y * width, scale.z * length * flicker);
        }
    }
}
