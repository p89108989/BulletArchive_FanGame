using UnityEngine;

// 投擲物落地時往四周散開的一圈子彈 (Binah 普通攻擊的能量球)：每次 bulletCount 範圍內隨機幾發，
// 平均分佈成一圈 (整圈角度隨機轉一下)、貼地水平飛出；子彈用物件池重用
public class LandingBurst : MonoBehaviour
{
    [SerializeField, Tooltip("散開的子彈 Prefab (需帶 EnemyBullet)")] private GameObject bulletPrefab;
    [SerializeField, Tooltip("每次散開幾發 (最少 / 最多，含兩端)")] private Vector2Int bulletCount = new Vector2Int(10, 10);
    [SerializeField, Min(0.1f), Tooltip("子彈速度 (m/s)")] private float bulletSpeed = 22f;
    [SerializeField, Tooltip("子彈離地高度 (m)，要打得到玩家的身體")] private float height = 4f;
    [SerializeField, Tooltip("每發子彈從這些屬性中隨機挑 (藍黃可用護盾吸收)")] private BulletPolarity[] polarities = { BulletPolarity.Blue, BulletPolarity.Yellow };
    [SerializeField, Min(0), Tooltip("物件池預先建立的子彈數量")] private int poolPrewarmCount = 24;

    private GameObjectPool pool;
    private System.Action<EnemyBullet> returnBullet;

    // 累計散開過幾次 (測試與除錯用)
    public int BurstsFired { get; private set; }

    private void Awake()
    {
        returnBullet = ReturnBullet;
    }

    // point = 落地點 (高度另外加 height)
    public void Fire(Vector3 point)
    {
        if (bulletPrefab == null) return;
        if (pool == null) pool = new GameObjectPool(bulletPrefab, null, poolPrewarmCount);

        int count = Random.Range(bulletCount.x, Mathf.Max(bulletCount.x, bulletCount.y) + 1);
        if (count <= 0) return;

        float step = 360f / count;
        float offset = Random.Range(0f, step);
        Vector3 origin = new Vector3(point.x, point.y + height, point.z);
        for (int i = 0; i < count; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, offset + i * step, 0f) * Vector3.forward;
            GameObject bullet = pool.Get(origin, Quaternion.LookRotation(direction));
            BulletPolarity polarity = polarities.Length > 0 ? polarities[Random.Range(0, polarities.Length)] : BulletPolarity.None;
            bullet.GetComponent<EnemyBullet>().Launch(direction, bulletSpeed, polarity, returnBullet);
        }

        BurstsFired++;
    }

    private void ReturnBullet(EnemyBullet bullet)
    {
        pool.Release(bullet.gameObject);
    }
}
