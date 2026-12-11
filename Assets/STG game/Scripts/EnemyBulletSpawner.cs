using System.Collections;
using UnityEngine;

public class EnemyBulletSpawner : MonoBehaviour, ICombatPhaseListener
{
    [Header("Bullet")]
    [SerializeField, Tooltip("要生成的子彈 Prefab (需帶有 EnemyBullet 元件)")] private GameObject bulletPrefab;
    [SerializeField, Tooltip("子彈飛行速度 (m/s)")] private float bulletSpeed = 37.5f;
    [SerializeField, Tooltip("物件池預先建立的子彈數量 (齊射時同時在場上的子彈很多，不夠會在遊戲中臨時生成)")] private int poolPrewarmCount = 80;
    [SerializeField, Tooltip("每發子彈從這些屬性中隨機挑一種")] private BulletPolarity[] randomPolarities = { BulletPolarity.Blue, BulletPolarity.Yellow };

    [Header("Spawn Points")]
    [SerializeField, Tooltip("地圖外圍的生成點，依序輪流發射")] private Transform[] spawnPoints;

    [Header("Fire Timing")]
    [SerializeField, Min(0.05f), Tooltip("齊射輪：這一輪開始後幾秒全部一起開火 (之後接著下一輪)")] private float fireInterval = 1.2f;

    [Header("Volley")]
    [SerializeField, Min(1), Tooltip("每一輪有幾座砲台同時開火 (輪流挑還沒被摧毀的砲台，同一輪不重複)")] private int turretsPerVolley = 3;
    [SerializeField, Tooltip("每座砲台一組扇形的子彈數 (在最小 ~ 最大之間隨機，含兩端)")] private Vector2Int bulletsPerShot = new Vector2Int(2, 3);
    [SerializeField, Tooltip("扇形相鄰兩發的夾角 (度)，每組在最小 ~ 最大之間隨機")] private Vector2 spreadAngleRange = new Vector2(5f, 10f);

    [Header("Staggered Volley")]
    [SerializeField, Range(0f, 1f), Tooltip("每一輪改成「依序開火」的機率 (其餘為同時齊射)")] private float staggerChance = 0.5f;
    [SerializeField, Tooltip("依序開火時，第 1、2、3… 座砲台在這一輪開始後第幾秒開火 (座數多於時間點時沿用最後一個)；最後一座開火後接著下一輪")] private float[] staggerTimes = { 1.0f, 1.2f, 1.4f };
    [SerializeField, Tooltip("砲台發射的聲音")] private SoundEffect fireSound = new SoundEffect();

    [Header("Targeting")]
    [SerializeField, Tooltip("瞄準目標，留空時會自動抓場景中 Tag 為 Player 的角色")] private Transform target;
    [SerializeField, Tooltip("瞄準點在目標身上往上偏移的高度，對準角色軀幹而非腳底")] private float aimHeightOffset = 5.8f;

    private GameObjectPool bulletPool;
    private int nextSpawnIndex;
    private bool isPaused;

    private void Awake()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        bulletPool = new GameObjectPool(bulletPrefab, transform, poolPrewarmCount);
    }

    private void OnEnable()
    {
        StartCoroutine(FireLoop());
    }

    // 連同進行中的依序開火一起停
    private void OnDisable()
    {
        StopAllCoroutines();
    }

    // 一輪接一輪：每輪開始時隨機決定這一輪是哪一種，這一輪打完才開始下一輪 (不會重疊)
    // 齊射輪 = 等 fireInterval 秒後全部一起開火；依序輪 = 在 staggerTimes 的時間點一座接一座開火
    private IEnumerator FireLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(fireInterval);
        while (true)
        {
            if (Random.value < staggerChance)
            {
                yield return StaggeredVolley();
            }
            else
            {
                yield return wait;
                if (CanFire()) FireVolley();
            }
        }
    }

    private bool CanFire()
    {
        return !isPaused && !EnemyCeasefire.Active && spawnPoints != null && spawnPoints.Length > 0 && target != null && bulletPrefab != null;
    }

    // 同時齊射：挑出 turretsPerVolley 座還在的砲台一起開火；繞完一圈都不夠就只用剩下的
    private void FireVolley()
    {
        // 同一輪不重複：最多檢查一圈
        int checkedTurrets = 0;
        for (int fired = 0; fired < turretsPerVolley; fired++)
        {
            Transform spawnPoint = NextAliveTurret(ref checkedTurrets);
            if (spawnPoint == null) return;

            FireFrom(spawnPoint);
        }
    }

    // 依序開火：第 i 座在這一輪開始後 staggerTimes[i] 秒開火 (開火當下才挑砲台，被摧毀的跳過)；
    // 不能開火 (例如 Boss 戰) 時照樣等完這一輪的時間，避免迴圈空轉
    private IEnumerator StaggeredVolley()
    {
        float start = Time.time;
        int checkedTurrets = 0;
        for (int i = 0; i < turretsPerVolley; i++)
        {
            float at = staggerTimes != null && staggerTimes.Length > 0 ? staggerTimes[Mathf.Min(i, staggerTimes.Length - 1)] : fireInterval;
            do yield return null;
            while (Time.time - start < at);
            if (!CanFire()) continue;

            Transform spawnPoint = NextAliveTurret(ref checkedTurrets);
            if (spawnPoint != null) FireFrom(spawnPoint);
        }
    }

    // 輪流順序的下一座還在的砲台 (被摧毀 = 停用的跳過)；這一輪已經檢查完一圈則回傳 null
    private Transform NextAliveTurret(ref int checkedTurrets)
    {
        while (checkedTurrets < spawnPoints.Length)
        {
            Transform spawnPoint = spawnPoints[nextSpawnIndex];
            nextSpawnIndex = (nextSpawnIndex + 1) % spawnPoints.Length;
            checkedTurrets++;
            if (spawnPoint != null && spawnPoint.gameObject.activeInHierarchy) return spawnPoint;
        }

        return null;
    }

    // 一組瞄準玩家的扇形：發數、夾角每組隨機，每一發的顏色各自隨機
    private void FireFrom(Transform spawnPoint)
    {
        int count;
        // Endless Nightmare 依階段決定發數 (例如 1~3 發、3 發 20%)；否則用自己的範圍平均隨機
        if (EndlessNightmare.Settings != null)
        {
            count = EndlessNightmare.Active.RollTurretShots();
        }
        else
        {
            int min = Mathf.Max(1, bulletsPerShot.x);
            count = Random.Range(min, Mathf.Max(min, bulletsPerShot.y) + 1);
        }
        float spread = Random.Range(Mathf.Min(spreadAngleRange.x, spreadAngleRange.y), Mathf.Max(spreadAngleRange.x, spreadAngleRange.y));
        Vector3 aim = AimDirection(spawnPoint.position);
        for (int i = 0; i < count; i++) Launch(spawnPoint.position, BulletPattern.FanDirection(aim, i, count, spread), PickRandomPolarity());
        fireSound.Play();
    }

    private Vector3 AimDirection(Vector3 from)
    {
        Vector3 aimPoint = target.position + Vector3.up * aimHeightOffset;
        return (aimPoint - from).normalized;
    }

    private void Launch(Vector3 position, Vector3 direction, BulletPolarity polarity)
    {
        GameObject bulletObject = bulletPool.Get(position, Quaternion.identity);
        bulletObject.GetComponent<EnemyBullet>().Launch(direction, bulletSpeed, polarity, ReturnBulletToPool);
    }

    // Boss 戰期間砲台暫停發射 (計時照跑，回到一般戰鬥時直接接續)
    public void OnCombatPhaseChanged(CombatPhase phase)
    {
        isPaused = phase == CombatPhase.Boss;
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
