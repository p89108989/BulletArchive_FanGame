using UnityEngine;

// 醫療箱：生成後先播光柱落下的演出，landDelay 秒後箱子出現在地上 (之後才撿得到)；
// 玩家碰到就回血並消失 (可超過最大血量，見 PlayerHealth.Heal)；玩家已經全滿時留在地上，等受傷後再撿。
// 用 OnTriggerStay：落地時玩家正好站在上面也撿得到
[RequireComponent(typeof(Collider))]
public class HealPack : MonoBehaviour
{
    [Header("Heal")]
    [SerializeField, Min(1), Tooltip("回復的血量")] private int healAmount = 3;

    [Header("Drop")]
    [SerializeField, Min(0f), Tooltip("生成後幾秒箱子落地 (光柱打到地面)，之前看不到也撿不到")] private float landDelay = 0.4f;
    [SerializeField, Tooltip("箱子模型 (落地前隱藏)，可留空")] private Transform model;

    [Header("Idle")]
    [SerializeField, Tooltip("落地後上下浮動的幅度 (m)")] private float bobHeight = 0.4f;
    [SerializeField, Tooltip("上下浮動一次的時間 (秒)")] private float bobPeriod = 1.6f;
    [SerializeField, Tooltip("每秒轉幾度")] private float spinSpeed = 60f;

    [Header("Effects")]
    [SerializeField, Tooltip("被撿起時生成的特效 Prefab，可留空")] private GameObject pickupEffect;
    [SerializeField, Tooltip("光柱落下的聲音")] private SoundEffect spawnSound = new SoundEffect();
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

    private void Start()
    {
        spawnSound.Play();
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (model == null || !HasLanded) return;

        if (!model.gameObject.activeSelf) model.gameObject.SetActive(true);
        float bob = bobPeriod > 0f ? (Mathf.Sin((age - landDelay) / bobPeriod * Mathf.PI * 2f) * 0.5f + 0.5f) * bobHeight : 0f;
        model.localPosition = modelBase + Vector3.up * bob;
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!HasLanded) return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || !player.Heal(healAmount)) return;

        pickupSound.Play();
        if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
