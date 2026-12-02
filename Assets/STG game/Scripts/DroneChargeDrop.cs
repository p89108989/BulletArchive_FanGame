using UnityEngine;

// 掛在特殊敵人 (盾兵等) 上：被玩家打倒時在原地掉一個無人機轟炸的次數道具；
// 系統直接清掉的 (Demolish，例如進入 Boss 戰) 不掉
[RequireComponent(typeof(EnemyHealth))]
public class DroneChargeDrop : MonoBehaviour
{
    [SerializeField, Tooltip("次數道具 Prefab (需帶有 DroneChargePickup)")] private GameObject pickupPrefab;
    [SerializeField, Tooltip("地板高度 (道具放在地上)")] private float groundHeight = 0.31f;

    private EnemyHealth health;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    private void OnEnable()
    {
        health.OnKilled += HandleKilled;
    }

    private void OnDisable()
    {
        health.OnKilled -= HandleKilled;
    }

    private void HandleKilled()
    {
        if (pickupPrefab == null) return;

        Vector3 spot = transform.position;
        spot.y = groundHeight;
        Instantiate(pickupPrefab, spot, Quaternion.identity).SetActive(true);
    }
}
