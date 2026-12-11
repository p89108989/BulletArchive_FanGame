using UnityEngine;

// 增益道具 (砲台被打掉時機率掉落，使用者 2026-12-11)：玩家碰到就從 kinds 隨機給一種 buff (攻擊 / 射速 / 移速)，
// 持續 buffDuration 秒 (已經有同一種時重新計時)。跟醫療箱、彈藥箱一樣先播綠色光柱落下 (子物件 SpawnFx)，
// landDelay 秒後才出現、才撿得到；落地後上下浮動、自轉，掉在地上 lifetime 秒後消失。
// buff 的倍率與 HUD 顯示都在 PlayerStatModifiers
[RequireComponent(typeof(Collider))]
public class BuffBox : MonoBehaviour
{
    [Header("Buff")]
    [SerializeField, Tooltip("隨機從這幾種裡挑一種")] private PlayerStatKind[] kinds = { PlayerStatKind.Damage, PlayerStatKind.FireRate, PlayerStatKind.MoveSpeed };
    [SerializeField, Min(0.1f), Tooltip("buff 持續幾秒")] private float buffDuration = 10f;

    [Header("Drop")]
    [SerializeField, Min(0f), Tooltip("生成後幾秒落地 (光柱打到地面)，之前看不到也撿不到")] private float landDelay;
    [SerializeField, Min(0f), Tooltip("掉在地上幾秒後消失 (0 = 不消失)")] private float lifetime = 20f;

    [Header("Idle")]
    [SerializeField, Tooltip("模型 (落地前隱藏；落地後浮動、自轉)，可留空")] private Transform model;
    [SerializeField, Tooltip("上下浮動的幅度 (m)")] private float bobHeight = 0.4f;
    [SerializeField, Tooltip("上下浮動一次的時間 (秒)")] private float bobPeriod = 1.6f;
    [SerializeField, Tooltip("每秒轉幾度")] private float spinSpeed = 60f;

    [Header("Effects")]
    [SerializeField, Tooltip("被撿起時生成的特效 Prefab，可留空")] private GameObject pickupEffect;
    [SerializeField, Tooltip("撿起的聲音")] private SoundEffect pickupSound = new SoundEffect();

    private float age;
    private Vector3 modelBase;

    public bool HasLanded => age >= landDelay;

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
        if (lifetime > 0f && age >= landDelay + lifetime)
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
        PlayerStatModifiers stats = other.GetComponentInParent<PlayerStatModifiers>();
        if (stats != null) Collect(stats);
    }

    // 撿起：給一個隨機 buff 並消失；還沒落地時不撿 (回傳 false)
    public bool Collect(PlayerStatModifiers stats)
    {
        if (!HasLanded || kinds.Length == 0) return false;

        stats.ApplyFor(kinds[Random.Range(0, kinds.Length)], true, buffDuration);
        pickupSound.Play();
        if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
        return true;
    }
}
