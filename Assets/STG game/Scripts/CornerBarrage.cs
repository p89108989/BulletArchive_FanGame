using System.Collections;
using UnityEngine;

// 角落砲台的特殊射擊：每隔 interval 秒，從四個角落中隨機挑一組對角 (同時兩台)，
// 不瞄準玩家，而是在兩面牆之間從 minAngle 往 maxAngle 每 angleStep 度射一發、到底再掃回來，
// 每發間隔 shotInterval 秒 (顏色各自隨機)，形成漸漸散開的彈幕。
// 被摧毀的砲台不射；Boss 戰期間不發動 (與一般砲台射擊一樣)
public class CornerBarrage : MonoBehaviour, ICombatPhaseListener
{
    [Header("Bullet")]
    [SerializeField, Tooltip("子彈 Prefab (需帶有 EnemyBullet 元件)")] private GameObject bulletPrefab;
    [SerializeField, Tooltip("子彈飛行速度 (m/s)")] private float bulletSpeed = 37.5f;
    [SerializeField, Tooltip("每發從這些顏色中隨機挑一種")] private BulletPolarity[] randomPolarities = { BulletPolarity.Blue, BulletPolarity.Yellow };
    [SerializeField, Tooltip("物件池預先建立的子彈數量")] private int poolPrewarmCount = 20;

    [Header("Corners")]
    [SerializeField, Tooltip("四個角落砲台的發射點，依繞場地一圈的順序排 (0 和 2、1 和 3 是對角)")] private Transform[] corners = new Transform[4];

    [Header("Schedule")]
    [SerializeField, Min(0f), Tooltip("開場後第一次特殊射擊的延遲 (秒)")] private float firstDelay = 20f;
    [SerializeField, Min(1f), Tooltip("每次特殊射擊的間隔 (秒)")] private float interval = 20f;

    [Header("Sweep")]
    [SerializeField, Min(1), Tooltip("每台射幾發")] private int shotCount = 10;
    [SerializeField, Range(0f, 90f), Tooltip("掃射起點角度 (從第一面牆往場內量，度)")] private float minAngle = 20f;
    [SerializeField, Range(0f, 90f), Tooltip("掃射終點角度 (度)，掃到這裡再掃回來")] private float maxAngle = 70f;
    [SerializeField, Min(0.1f), Tooltip("每發相差幾度")] private float angleStep = 10f;
    [SerializeField, Min(0.01f), Tooltip("每發的間隔 (秒)")] private float shotInterval = 0.2f;

    [Header("Sound")]
    [SerializeField, Tooltip("每發的聲音")] private SoundEffect fireSound = new SoundEffect();

    private GameObjectPool bulletPool;
    private bool isPaused;

    private void Awake()
    {
        if (RequiredReference.IsMissing(bulletPrefab, nameof(bulletPrefab), this)) return;

        bulletPool = new GameObjectPool(bulletPrefab, transform, poolPrewarmCount);
    }

    private void OnEnable()
    {
        if (bulletPool != null) StartCoroutine(BarrageLoop());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    // Boss 戰期間不發動 (進行中的掃射也停下)；回到一般戰鬥後照原本的計時繼續
    public void OnCombatPhaseChanged(CombatPhase phase)
    {
        isPaused = phase == CombatPhase.Boss;
    }

    private IEnumerator BarrageLoop()
    {
        if (firstDelay > 0f) yield return new WaitForSeconds(firstDelay);

        WaitForSeconds wait = new WaitForSeconds(interval);
        while (true)
        {
            if (!isPaused && !EnemyCeasefire.Active) FireDiagonalPair();
            yield return wait;
        }
    }

    // 隨機挑一組對角；挑到的兩台都被摧毀了就改用另一組
    private void FireDiagonalPair()
    {
        if (corners == null || corners.Length < 4) return;

        int first = Random.Range(0, 2);
        if (!IsAlive(first) && !IsAlive(first + 2)) first = 1 - first;

        for (int corner = first; corner < 4; corner += 2)
        {
            if (IsAlive(corner)) StartCoroutine(Sweep(corner));
        }
    }

    private IEnumerator Sweep(int corner)
    {
        Transform point = corners[corner];
        // 兩面牆的方向 = 往環狀順序的下一個角落、上一個角落
        Vector3 firstWall = corners[(corner + 1) % 4].position - point.position;
        Vector3 secondWall = corners[(corner + 3) % 4].position - point.position;
        WaitForSeconds wait = new WaitForSeconds(shotInterval);
        for (int i = 0; i < shotCount; i++)
        {
            if (isPaused || !IsAlive(corner)) yield break;

            float angle = BulletPattern.SweepAngle(i, minAngle, maxAngle, angleStep);
            Launch(point.position, BulletPattern.CornerDirection(firstWall, secondWall, angle));
            if (i < shotCount - 1) yield return wait;
        }
    }

    private bool IsAlive(int corner)
    {
        Transform point = corners[corner % 4];
        return point != null && point.gameObject.activeInHierarchy;
    }

    private void Launch(Vector3 position, Vector3 direction)
    {
        GameObject bulletObject = bulletPool.Get(position, Quaternion.identity);
        bulletObject.GetComponent<EnemyBullet>().Launch(direction, bulletSpeed, PickRandomPolarity(), ReturnBulletToPool);
        fireSound.Play();
    }

    private BulletPolarity PickRandomPolarity()
    {
        if (randomPolarities == null || randomPolarities.Length == 0) return BulletPolarity.Blue;
        return randomPolarities[Random.Range(0, randomPolarities.Length)];
    }

    private void ReturnBulletToPool(EnemyBullet bullet)
    {
        bulletPool.Release(bullet.gameObject);
    }
}
