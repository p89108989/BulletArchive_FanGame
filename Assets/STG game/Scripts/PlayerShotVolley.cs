using System.Collections.Generic;
using UnityEngine;

// 玩家的射擊子彈 (純邏輯 + 外觀池，不含輸入)：每發子彈只是一小段往前飛的光束，沒有剛體或碰撞體，
// 每幀用 SphereCast 檢查這一步會不會打到敵人。一般子彈不消除敵方子彈；
// 「消彈」子彈 (Toki 的綠色大招) 會順便消掉路上的藍、黃子彈並繼續飛，紅色 (無極性) 攻擊不受影響。
// 外觀是預先生成的 LineRenderer 池，發射/命中只開關物件，不產生 GC
public class PlayerShotVolley
{
    private struct Shot
    {
        public bool active;
        public Vector3 head;
        public Vector3 direction;
        public float traveled;
        public float speed;
        public float range;
        public float length;
        public int damage;
        public BulletPolarity polarity;
        public bool cancelsBullets;
        // 貫穿 (Wakamo)：打到敵人不消失，路上每個敵人各打一次 (pierced 記已經打過的)
        public bool pierces;
        public EnemyHealth[] pierced;
        public int piercedCount;
        public float radius;
        public LineRenderer line;
        // 外觀 Prefab 原本的材質 (Fire 沒指定材質時換回這個)
        public Material defaultMaterial;
        // 跟著這發飛的粒子 (Wakamo 強化子彈的紅光)，可為 null
        public ParticleSystem trail;
    }

    private const int HitBufferSize = 32;
    // 子彈為水平俯視射擊，判定使用垂直膠囊上下寬容度，避免高度差造成擦身漏判 (水平精準度維持 radius 不變)
    private const float HitVerticalDown = 3.0f;
    private const float HitVerticalUp = 4.0f;
    // 一發貫穿子彈最多記幾個打過的敵人 (超過就不再造成傷害，只是穿過去)
    private const int PierceMemory = 16;

    private readonly Shot[] shots;
    // 外觀 Prefab 原本的粗細 (scale = 1)
    private readonly float baseWidth = 1f;
    private readonly float hitRadius;
    private readonly LayerMask enemyLayers;
    private readonly LayerMask bulletLayers;
    private readonly RaycastHit[] hits = new RaycastHit[HitBufferSize];
    private readonly Dictionary<Collider, EnemyHealth> enemyCache = new Dictionary<Collider, EnemyHealth>();
    private readonly Dictionary<Collider, EnergyShield> shieldCache = new Dictionary<Collider, EnergyShield>();
    private readonly Dictionary<Collider, EnemyBullet> bulletCache = new Dictionary<Collider, EnemyBullet>();

    public int ActiveCount { get; private set; }

    // shotPrefab：帶 LineRenderer 的外觀 (可為 null，只算判定不顯示)；bulletLayers：消彈子彈要找的敵方子彈 Layer
    public PlayerShotVolley(GameObject shotPrefab, int capacity, float hitRadius, LayerMask enemyLayers, LayerMask bulletLayers = default)
    {
        shots = new Shot[Mathf.Max(1, capacity)];
        for (int i = 0; i < shots.Length; i++) shots[i].pierced = new EnemyHealth[PierceMemory];
        this.hitRadius = hitRadius;
        this.enemyLayers = enemyLayers;
        this.bulletLayers = bulletLayers;
        if (shotPrefab == null) return;

        for (int i = 0; i < shots.Length; i++)
        {
            GameObject visual = Object.Instantiate(shotPrefab);
            visual.name = shotPrefab.name;
            shots[i].line = visual.GetComponent<LineRenderer>();
            if (shots[i].line != null)
            {
                shots[i].line.positionCount = 2;
                shots[i].defaultMaterial = shots[i].line.sharedMaterial;
                baseWidth = shots[i].line.widthMultiplier;
            }
            visual.SetActive(false);
        }
    }

    // 發射一發；池滿時覆寫飛最遠 (最舊) 的那發，連射永遠不會卡住。polarity = 子彈的顏色 (打到同色能量盾會被反彈)；
    // cancelsBullets = 消掉飛行路上的藍、黃子彈；scale = 粗細與判定半徑的倍率 (Arisu 的電磁砲比較粗)；
    // material = 這發的材質 (null = Prefab 原本的)；pierces = 穿過敵人繼續飛 (每個敵人只打一次)；
    // trail = 跟著子彈頭飛的粒子 (World 空間，留下尾跡)，子彈消失時停止噴出、讓已噴出的自然淡掉
    public void Fire(Vector3 start, Vector3 direction, float speed, float range, float length, int damage, Color color,
        BulletPolarity polarity = BulletPolarity.None, bool cancelsBullets = false, float scale = 1f, Material material = null, bool pierces = false,
        ParticleSystem trail = null, float visualWidthScale = 1f)
    {
        int index = FindSlot();
        if (shots[index].active) Deactivate(ref shots[index]);
        ActiveCount++;

        shots[index].active = true;
        shots[index].head = start;
        shots[index].direction = direction.normalized;
        shots[index].traveled = 0f;
        shots[index].speed = speed;
        shots[index].range = range;
        shots[index].length = length;
        shots[index].damage = damage;
        shots[index].polarity = polarity;
        shots[index].cancelsBullets = cancelsBullets;
        shots[index].pierces = pierces;
        shots[index].piercedCount = 0;
        shots[index].radius = hitRadius * Mathf.Max(0.01f, scale);
        AttachTrail(index, trail);

        LineRenderer line = shots[index].line;
        if (line == null) return;

        // 尾端淡、前端亮，看起來像往前竄的光
        line.startColor = new Color(color.r, color.g, color.b, 0f);
        line.endColor = color;
        line.widthMultiplier = baseWidth * Mathf.Max(0.01f, scale * visualWidthScale);
        Material wanted = material != null ? material : shots[index].defaultMaterial;
        if (line.sharedMaterial != wanted) line.sharedMaterial = wanted;
        UpdateLine(ref shots[index]);
        line.gameObject.SetActive(true);
    }

    public void Tick(float deltaTime)
    {
        for (int i = 0; i < shots.Length; i++)
        {
            if (!shots[i].active) continue;

            float step = Mathf.Min(shots[i].speed * deltaTime, shots[i].range - shots[i].traveled);
            if (shots[i].cancelsBullets) CancelBullets(shots[i].head, shots[i].direction, step, shots[i].radius);
            if (shots[i].pierces)
            {
                if (PierceHits(ref shots[i], step))
                {
                    Deactivate(ref shots[i]);
                    continue;
                }
            }
            else if (TryHit(shots[i].head, shots[i].direction, step, shots[i].radius, out EnemyHealth enemy, out Collider hitCollider, out Vector3 hitPoint))
            {
                // 同色的能量盾把子彈反彈回去，不受傷害
                EnergyShield shield = GetShield(hitCollider);
                if (shield == null || !shield.TryDeflect(shots[i].polarity, hitPoint)) enemy.TakeDamage(shots[i].damage, AttackColors.FromShot(shots[i].polarity));
                Deactivate(ref shots[i]);
                continue;
            }

            shots[i].head += shots[i].direction * step;
            shots[i].traveled += step;
            if (shots[i].traveled >= shots[i].range)
            {
                Deactivate(ref shots[i]);
                continue;
            }

            UpdateLine(ref shots[i]);
            if (shots[i].trail != null) shots[i].trail.transform.position = shots[i].head;
        }
    }

    // 粒子池比子彈池小，同一個粒子可能還掛在別發上：先從那發拿掉。
    // 先停下再移到槍口才播放，免得依距離噴發的粒子沿著瞬移的路線噴一整排
    private void AttachTrail(int index, ParticleSystem trail)
    {
        shots[index].trail = trail;
        if (trail == null) return;

        for (int i = 0; i < shots.Length; i++)
        {
            if (i != index && shots[i].trail == trail) shots[i].trail = null;
        }

        trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        trail.transform.SetPositionAndRotation(shots[index].head, Quaternion.LookRotation(shots[index].direction));
        trail.gameObject.SetActive(true);
        trail.Play(true);
    }

    public void Clear()
    {
        for (int i = 0; i < shots.Length; i++)
        {
            if (shots[i].active) Deactivate(ref shots[i]);
        }
    }

    public void DestroyVisuals()
    {
        for (int i = 0; i < shots.Length; i++)
        {
            if (shots[i].line != null) Object.Destroy(shots[i].line.gameObject);
        }
    }

    private bool TryHit(Vector3 from, Vector3 direction, float distance, float radius, out EnemyHealth target, out Collider hitCollider, out Vector3 hitPoint)
    {
        target = null;
        hitCollider = null;
        hitPoint = from;
        if (distance <= 0f) return false;

        int count = Physics.CapsuleCastNonAlloc(from + Vector3.down * HitVerticalDown, from + Vector3.up * HitVerticalUp, radius, direction, hits, distance, enemyLayers, QueryTriggerInteraction.Collide);
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance >= nearest) continue;

            EnemyHealth enemy = GetEnemy(hits[i].collider);
            if (enemy == null || enemy.IsDead) continue;

            target = enemy;
            hitCollider = hits[i].collider;
            // 一開始就重疊的碰撞 point 為 0，改用起點
            hitPoint = hits[i].distance > 0f ? hits[i].point : from;
            nearest = hits[i].distance;
        }

        return target != null;
    }

    // 貫穿子彈：這一步掃到的敵人 (還沒打過的) 全部造成傷害；被同色能量盾反彈時回傳 true (子彈消失)
    private bool PierceHits(ref Shot shot, float distance)
    {
        if (distance <= 0f) return false;

        int count = Physics.CapsuleCastNonAlloc(shot.head + Vector3.down * HitVerticalDown, shot.head + Vector3.up * HitVerticalUp, shot.radius, shot.direction, hits, distance, enemyLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            EnemyHealth enemy = GetEnemy(hits[i].collider);
            if (enemy == null || enemy.IsDead || AlreadyPierced(ref shot, enemy)) continue;

            Vector3 hitPoint = hits[i].distance > 0f ? hits[i].point : shot.head;
            EnergyShield shield = GetShield(hits[i].collider);
            if (shield != null && shield.TryDeflect(shot.polarity, hitPoint)) return true;

            enemy.TakeDamage(shot.damage, AttackColors.FromShot(shot.polarity));
            if (shot.piercedCount < shot.pierced.Length) shot.pierced[shot.piercedCount++] = enemy;
        }

        return false;
    }

    private static bool AlreadyPierced(ref Shot shot, EnemyHealth enemy)
    {
        for (int i = 0; i < shot.piercedCount; i++)
        {
            if (shot.pierced[i] == enemy) return true;
        }

        return shot.piercedCount >= shot.pierced.Length;
    }

    // 這一步掃過的藍、黃子彈全部消掉 (子彈繼續飛)；紅色 (None) 只能閃避
    private void CancelBullets(Vector3 from, Vector3 direction, float distance, float radius)
    {
        if (distance <= 0f || bulletLayers.value == 0) return;

        int count = Physics.SphereCastNonAlloc(from, radius, direction, hits, distance, bulletLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            EnemyBullet bullet = GetBullet(hits[i].collider);
            if (bullet != null && bullet.Polarity != BulletPolarity.None) bullet.Intercept();
        }
    }

    private EnemyBullet GetBullet(Collider collider)
    {
        if (bulletCache.TryGetValue(collider, out EnemyBullet bullet)) return bullet;

        bullet = collider.GetComponent<EnemyBullet>();
        bulletCache[collider] = bullet;
        return bullet;
    }

    private EnergyShield GetShield(Collider collider)
    {
        if (shieldCache.TryGetValue(collider, out EnergyShield shield)) return shield;

        shield = collider.GetComponent<EnergyShield>();
        shieldCache[collider] = shield;
        return shield;
    }

    // 敵人的血量元件可能在父物件上 (碰撞體掛在子物件)
    private EnemyHealth GetEnemy(Collider collider)
    {
        if (enemyCache.TryGetValue(collider, out EnemyHealth enemy)) return enemy;

        enemy = collider.GetComponentInParent<EnemyHealth>();
        enemyCache[collider] = enemy;
        return enemy;
    }

    private int FindSlot()
    {
        int oldest = 0;
        for (int i = 0; i < shots.Length; i++)
        {
            if (!shots[i].active) return i;
            if (shots[i].traveled > shots[oldest].traveled) oldest = i;
        }

        return oldest;
    }

    private void Deactivate(ref Shot shot)
    {
        shot.active = false;
        ActiveCount--;
        if (shot.line != null) shot.line.gameObject.SetActive(false);
        if (shot.trail != null)
        {
            shot.trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            shot.trail = null;
        }
    }

    // 剛射出時尾端不超過槍口，飛出去後維持固定長度
    private static void UpdateLine(ref Shot shot)
    {
        if (shot.line == null) return;

        float tail = Mathf.Min(shot.length, shot.traveled);
        shot.line.SetPosition(0, shot.head - shot.direction * tail);
        shot.line.SetPosition(1, shot.head);
    }
}
