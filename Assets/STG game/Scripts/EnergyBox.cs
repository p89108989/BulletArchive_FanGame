using UnityEngine;

// 能量道具箱 (Perorozilla 的石塊、Binah 的能量球落地與砲台被打掉時機率掉落)：玩家碰到就藍、黃能量各回一格半 (15%) 並消失；
// 兩種能量都滿時留在地上。跟醫療箱一樣先播綠色光柱落下 (子物件 SpawnFx)，landDelay 秒後箱子才出現、才撿得到；
// 落地後上下浮動、自轉，一眼看得出是可以撿的東西。
// 用 OnTriggerStay：掉下來時玩家正好站在上面也撿得到
[RequireComponent(typeof(Collider))]
public class EnergyBox : MonoBehaviour
{
    [Header("Energy")]
    [SerializeField, Min(0f), Tooltip("藍、黃能量各回復多少 (%)；能量條一格 = 10%")] private float energyPerColor = 15f;

    [Header("Drop")]
    [SerializeField, Min(0f), Tooltip("生成後幾秒箱子落地 (光柱打到地面)，之前看不到也撿不到")] private float landDelay;

    [Header("Idle")]
    [SerializeField, Tooltip("箱子模型 (落地前隱藏；落地後浮動、自轉)，可留空")] private Transform model;
    [SerializeField, Tooltip("上下浮動的幅度 (m)")] private float bobHeight = 0.4f;
    [SerializeField, Tooltip("上下浮動一次的時間 (秒)")] private float bobPeriod = 1.6f;
    [SerializeField, Tooltip("每秒轉幾度")] private float spinSpeed = 60f;
    [SerializeField, Min(0f), Tooltip("掉在地上幾秒後消失 (0 = 不消失)")] private float lifetime = 20f;

    [Header("Effects")]
    [SerializeField, Tooltip("被撿起時生成的特效 Prefab，可留空")] private GameObject pickupEffect;

    private float age;
    private Vector3 modelBase;

    public bool HasLanded => age >= landDelay;

    // 調整落地存活時間 (0 = 不自動消失，供教學模式避免玩家讀對話時道具先消失)
    public void SetLifetime(float seconds) => lifetime = Mathf.Max(0f, seconds);

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        if (model == null) return;

        modelBase = model.localPosition;
        model.gameObject.SetActive(landDelay <= 0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (lifetime > 0f && age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (model == null || !HasLanded) return;

        if (!model.gameObject.activeSelf) model.gameObject.SetActive(true);
        float bob = bobPeriod > 0f ? (Mathf.Sin((age - landDelay) / bobPeriod * Mathf.PI * 2f) * 0.5f + 0.5f) * bobHeight : 0f;
        model.localPosition = modelBase + Vector3.up * bob;
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerStay(Collider other)
    {
        PlayerEnergy energy = other.GetComponentInParent<PlayerEnergy>();
        if (energy != null) Collect(energy);
    }

    // 撿起：還沒落地或兩種能量都已滿時不撿 (回傳 false)
    public bool Collect(PlayerEnergy energy)
    {
        if (!HasLanded) return false;
        if (energy.GetEnergy(BulletPolarity.Blue) >= energy.MaxEnergy && energy.GetEnergy(BulletPolarity.Yellow) >= energy.MaxEnergy) return false;

        energy.Add(BulletPolarity.Blue, energyPerColor);
        energy.Add(BulletPolarity.Yellow, energyPerColor);
        if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
        return true;
    }
}
