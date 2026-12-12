using UnityEngine;

// 盾兵舉在前面的能量盾 (自己有血量與碰撞體，擋在本體前面)：
// 玩家同色的子彈打到時不受傷，改成反彈一發紅色子彈 (傷害 reflectDamage) 飛回玩家 — 紅色是玩家護盾擋不住的；
// 異色子彈、大招光束 (綠) 照常削減血量，歸零時盾破 (關掉碰撞體與外觀)，之後子彈就能打到本體
[RequireComponent(typeof(EnemyHealth))]
public class EnergyShield : MonoBehaviour, IDamageScale
{
    [Header("Polarity")]
    [SerializeField, Tooltip("盾的顏色 (生成時由 ShieldTrooper.Initialize 設定)")] private BulletPolarity polarity = BulletPolarity.Blue;
    [SerializeField, Tooltip("盾的外觀 (顏色依極性切換、受擊閃一下)，可留空")] private Renderer[] visuals = System.Array.Empty<Renderer>();
    [SerializeField, ColorUsage(true, true), Tooltip("藍盾的顏色")] private Color blueColor = new Color(0.16f, 0.72f, 1f, 0.78f);
    [SerializeField, ColorUsage(true, true), Tooltip("黃盾的顏色")] private Color yellowColor = new Color(1f, 0.78f, 0.12f, 0.78f);

    [Header("Reflect")]
    [SerializeField, Tooltip("反彈出去的子彈 Prefab (需帶 EnemyBullet)")] private GameObject reflectedBulletPrefab;
    [SerializeField, Tooltip("反彈子彈的速度 (m/s)")] private float reflectSpeed = 37.5f;
    [SerializeField, Min(1), Tooltip("反彈子彈的傷害 (一般敵方子彈的兩倍)")] private int reflectDamage = 2;
    [SerializeField, Tooltip("瞄準玩家身上往上偏移的高度")] private float aimHeight = 5.8f;
    [SerializeField, Tooltip("反彈的聲音")] private SoundEffect reflectSound = new SoundEffect();

    [Header("Break")]
    [SerializeField, Tooltip("盾破時生成的特效，可留空")] private GameObject breakEffect;

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int AssembleId = Shader.PropertyToID("_Assemble");
    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");

    private EnemyHealth health;
    private Collider shieldCollider;
    private GameObjectPool bulletPool;
    private GameObject bulletHolder;
    private MaterialPropertyBlock block;
    private Transform target;
    private float assembleProgress = 1f;
    private float assembleSpeed;
    private float hitFlash;

    public BulletPolarity Polarity => polarity;
    public EnemyHealth Health => health;
    // 同色子彈被反彈時 (教學偵測用)
    public event System.Action OnDeflected;

    public bool IsBroken => health != null && health.IsDead;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        shieldCollider = GetComponent<Collider>();
        block = new MaterialPropertyBlock();
        if (reflectedBulletPrefab == null) return;

        // 反彈的子彈不能掛在盾兵底下 (會跟著盾兵移動)；放在獨立的容器，盾兵消失時一起清掉
        bulletHolder = new GameObject(name + "_ReflectedBullets");
        bulletPool = new GameObjectPool(reflectedBulletPrefab, bulletHolder.transform, 2);
    }

    // 綠色攻擊 (大招光束、技能) 打藍黃盾只吃一半
    public float DamageScale(AttackColor color)
    {
        return AttackColors.ShieldScale(polarity == BulletPolarity.Yellow ? AttackColor.Yellow : AttackColor.Blue, color);
    }

    private void OnEnable()
    {
        health.OnDied += Break;
        assembleProgress = 1f;
        assembleSpeed = 0f;
        hitFlash = 0f;
        ApplyVisualState();
    }

    private void Update()
    {
        bool dirty = false;
        if (assembleSpeed > 0f && assembleProgress < 1f)
        {
            assembleProgress = Mathf.MoveTowards(assembleProgress, 1f, assembleSpeed * Time.deltaTime);
            if (assembleProgress >= 1f) assembleSpeed = 0f;
            dirty = true;
        }
        if (hitFlash > 0f)
        {
            hitFlash = Mathf.MoveTowards(hitFlash, 0f, 4f * Time.deltaTime);
            dirty = true;
        }
        if (dirty) ApplyVisualState();
    }

    // 隱藏盾面直到落地起身時由六邊形逐塊展開組裝
    public void SetHiddenForAppear()
    {
        assembleProgress = 0f;
        assembleSpeed = 0f;
        ApplyVisualState();
    }

    // 啟動六邊形蜂巢格由中心向外逐塊組裝展開動畫
    public void PlayAssemble(float duration = 0.72f)
    {
        assembleProgress = 0.01f;
        assembleSpeed = 1f / Mathf.Max(0.05f, duration);
        ApplyVisualState();
    }

    private void OnDisable()
    {
        health.OnDied -= Break;
    }

    private void OnDestroy()
    {
        if (bulletHolder != null) Destroy(bulletHolder);
    }

    public void Setup(BulletPolarity shieldPolarity, Transform player)
    {
        polarity = shieldPolarity;
        target = player;
        ApplyColor();
    }

    // 玩家一般射擊打到盾時呼叫：同色就反彈並回傳 true (這發不造成傷害)
    public bool TryDeflect(BulletPolarity shotPolarity, Vector3 hitPoint)
    {
        if (IsBroken || shotPolarity == BulletPolarity.None || shotPolarity != polarity) return false;

        OnDeflected?.Invoke();
        hitFlash = 1f;
        ApplyVisualState();
        reflectSound.Play();
        if (bulletPool == null || target == null) return true;

        Vector3 direction = (target.position + Vector3.up * aimHeight - hitPoint).normalized;
        GameObject bulletObject = bulletPool.Get(hitPoint + direction, Quaternion.identity);
        bulletObject.GetComponent<EnemyBullet>().Launch(direction, reflectSpeed, BulletPolarity.None, reflectDamage, ReturnBullet);
        return true;
    }

    private void ReturnBullet(EnemyBullet bullet)
    {
        bulletPool.Release(bullet.gameObject);
    }

    private void Break()
    {
        if (shieldCollider != null) shieldCollider.enabled = false;
        for (int i = 0; i < visuals.Length; i++)
        {
            if (visuals[i] != null) visuals[i].enabled = false;
        }

        if (breakEffect != null) Instantiate(breakEffect, transform.position, Quaternion.identity).SetActive(true);
    }

    private void ApplyColor()
    {
        ApplyVisualState();
    }

    private void ApplyVisualState()
    {
        Color color = polarity == BulletPolarity.Yellow ? yellowColor : blueColor;
        for (int i = 0; i < visuals.Length; i++)
        {
            if (visuals[i] == null) continue;

            visuals[i].GetPropertyBlock(block);
            block.SetColor(ColorId, color);
            block.SetFloat(AssembleId, assembleProgress);
            block.SetFloat(HitFlashId, hitFlash);
            visuals[i].SetPropertyBlock(block);
        }
    }
}
