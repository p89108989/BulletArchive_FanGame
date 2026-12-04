using UnityEngine;

// Q 特殊技能的次數道具 (Rio 的無人機轟炸、Toki 的外骨骼裝甲都用它)：特殊敵人 (盾兵等) 被打倒時掉在原地 (DroneChargeDrop)，
// 玩家碰到就回復這場角色的 Q 技能 chargeAmount 次並消失；次數已滿時留在地上，等用掉再撿。
// 用 OnTriggerStay：玩家站在上面時用掉次數，也能馬上撿到
[RequireComponent(typeof(Collider))]
public class DroneChargePickup : MonoBehaviour
{
    [SerializeField, Min(1), Tooltip("回復幾次")] private int chargeAmount = 1;

    [Header("Idle")]
    [SerializeField, Tooltip("上下浮動的模型，可留空")] private Transform model;
    [SerializeField, Tooltip("上下浮動的幅度 (m)")] private float bobHeight = 0.4f;
    [SerializeField, Tooltip("上下浮動一次的時間 (秒)")] private float bobPeriod = 1.6f;
    [SerializeField, Tooltip("每秒轉幾度")] private float spinSpeed = 90f;

    [Header("Effects")]
    [SerializeField, Tooltip("被撿起時生成的特效 Prefab，可留空")] private GameObject pickupEffect;
    [SerializeField, Tooltip("撿起的聲音")] private SoundEffect pickupSound = new SoundEffect();

    private static readonly System.Collections.Generic.List<IChargedSkill> skillBuffer = new System.Collections.Generic.List<IChargedSkill>();
    private Vector3 modelBase;
    private float age;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        if (model != null) modelBase = model.localPosition;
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
        IChargedSkill skill = EquippedSkill(other);
        if (skill == null || !skill.AddCharges(chargeAmount)) return;

        pickupSound.Play();
        if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity).SetActive(true);
        Destroy(gameObject);
    }

    // 玩家身上可能同時有幾個角色的 Q 元件，只有這場選到的角色的是開著的
    private static IChargedSkill EquippedSkill(Collider other)
    {
        other.GetComponentsInParent(false, skillBuffer);
        for (int i = 0; i < skillBuffer.Count; i++)
        {
            if (skillBuffer[i].IsEquipped) return skillBuffer[i];
        }

        return null;
    }
}
