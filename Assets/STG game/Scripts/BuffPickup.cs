using System;
using UnityEngine;

// 溢傷機制 buff 符文掉出來的道具：玩家碰到就收下 (溢傷機制先存起來，引爆失敗時才生效) 並消失。
// 用 OnTriggerStay：掉出來時玩家正好站在上面也撿得到
[RequireComponent(typeof(Collider))]
public class BuffPickup : MonoBehaviour
{
    [Header("Idle")]
    [SerializeField, Tooltip("上下浮動的幅度 (m)")] private float bobHeight = 0.5f;
    [SerializeField, Tooltip("上下浮動一次的時間 (秒)")] private float bobPeriod = 1.6f;
    [SerializeField, Tooltip("每秒轉幾度")] private float spinSpeed = 90f;
    [SerializeField, Tooltip("浮動、旋轉的模型 (留空不動)")] private Transform model;

    [Header("Effects")]
    [SerializeField, Tooltip("被撿起時生成的特效 Prefab，可留空")] private GameObject pickupEffect;

    private float age;
    private Vector3 modelBase;
    private bool collected;

    public PlayerStatKind Kind { get; private set; }

    // 被玩家撿起時觸發
    public event Action<BuffPickup> OnCollected;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        if (model != null) modelBase = model.localPosition;
    }

    public void Initialize(PlayerStatKind kind)
    {
        Kind = kind;
    }

    private void Update()
    {
        if (model == null) return;

        age += Time.deltaTime;
        float bob = bobPeriod > 0f ? (Mathf.Sin(age / bobPeriod * Mathf.PI * 2f) * 0.5f + 0.5f) * bobHeight : 0f;
        model.localPosition = modelBase + Vector3.up * bob;
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerStay(Collider other)
    {
        if (collected || other.GetComponentInParent<PlayerHealth>() == null) return;

        collected = true;
        if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
        OnCollected?.Invoke(this);
        Destroy(gameObject);
    }
}
