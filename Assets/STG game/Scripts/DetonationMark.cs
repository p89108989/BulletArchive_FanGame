using UnityEngine;

// Wakamo 的 Q 掛在敵人身上的印記 (PlayerDetonationMark 第一次標記這個敵人時加上，之後重複使用)：
// 印記期間把這個敵人受到的傷害累積起來，時間到一次引爆 (基礎傷害 + 累積量 × 倍率)，期間身上纏繞紅煙。
// 期間被打倒、或敵人被停用 (退場 / 回收) 就取消，不引爆
[RequireComponent(typeof(EnemyHealth))]
public class DetonationMark : MonoBehaviour
{
    private EnemyHealth health;
    private float remaining;
    private float multiplier = 1f;
    private int baseDamage;
    private int stored;
    private GameObject detonationEffectPrefab;
    private float effectScale = 1f;
    private float effectLifetime = 3f;
    private SoundEffect detonateSound;

    public bool IsActive { get; private set; }
    // 目前累積的傷害
    public int StoredDamage => stored;
    // 纏繞的紅煙 (第一次標記時建立，之後重用)
    public GameObject Smoke { get; private set; }
    // 引爆過幾次 (測試 / 除錯用)
    public int Detonations { get; private set; }

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
    }

    private void OnDisable()
    {
        Cancel();
    }

    // 開始一次印記：已經有印記時不重新計時 (之前累積的傷害照樣引爆)
    public void Begin(float duration, int detonationBaseDamage, float damageMultiplier, GameObject smokePrefab, GameObject blastPrefab, float scale, float blastLifetime, SoundEffect blastSound)
    {
        if (IsActive) return;

        IsActive = true;
        remaining = duration;
        baseDamage = detonationBaseDamage;
        multiplier = damageMultiplier;
        stored = 0;
        detonationEffectPrefab = blastPrefab;
        effectScale = scale;
        effectLifetime = blastLifetime;
        detonateSound = blastSound;
        health.OnDamageTaken += HandleDamageTaken;
        health.OnDied += Cancel;
        ShowSmoke(smokePrefab, scale);
    }

    private void Update()
    {
        if (!IsActive) return;

        remaining -= Time.deltaTime;
        if (remaining <= 0f) Detonate();
    }

    private void HandleDamageTaken(int amount)
    {
        stored += amount;
    }

    // 先結束印記再造成傷害：引爆的傷害不算進下一次的累積
    private void Detonate()
    {
        int damage = baseDamage + Mathf.FloorToInt(stored * multiplier + 0.5f);
        Vector3 center = EnemyTargets.AimPoint(health);
        End();
        Detonations++;
        if (detonateSound != null) detonateSound.Play();
        if (detonationEffectPrefab != null)
        {
            GameObject blast = Instantiate(detonationEffectPrefab, center, Quaternion.identity);
            blast.transform.localScale = detonationEffectPrefab.transform.localScale * effectScale;
            blast.SetActive(true);
            Destroy(blast, effectLifetime);
        }

        if (damage > 0) health.TakeDamage(damage);
    }

    private void Cancel()
    {
        if (IsActive) End();
    }

    private void End()
    {
        IsActive = false;
        health.OnDamageTaken -= HandleDamageTaken;
        health.OnDied -= Cancel;
        if (Smoke != null) Smoke.SetActive(false);
    }

    // 紅煙掛在敵人身上 (跟著移動)，放在碰撞體中心
    private void ShowSmoke(GameObject smokePrefab, float scale)
    {
        if (Smoke == null && smokePrefab != null)
        {
            Smoke = Instantiate(smokePrefab, transform);
            Smoke.name = smokePrefab.name;
        }

        if (Smoke == null) return;

        Smoke.transform.position = EnemyTargets.AimPoint(health);
        Smoke.transform.localScale = DivideByLossyScale(smokePrefab != null ? smokePrefab.transform.localScale * scale : Vector3.one * scale);
        Smoke.SetActive(true);
    }

    // 敵人本身有縮放：抵消掉，紅煙的大小只看 scale
    private Vector3 DivideByLossyScale(Vector3 wanted)
    {
        Vector3 parent = transform.lossyScale;
        return new Vector3(
            parent.x != 0f ? wanted.x / parent.x : wanted.x,
            parent.y != 0f ? wanted.y / parent.y : wanted.y,
            parent.z != 0f ? wanted.z / parent.z : wanted.z);
    }
}
