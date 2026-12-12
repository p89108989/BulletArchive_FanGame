using System;
using UnityEngine;

// HoverCraft 第一階段溢傷機制的符文 (使用者 2026-12-10)：
// - buff 符文 (藍 / 黃 / 綠)：玩家要用對應顏色打破 (規則同屬性盾：藍吃黃、黃吃藍、綠吃綠；綠打藍黃減半)，
//   破掉時掉出一個隨機種類的 buff 道具 (顏色不對應種類)
// - debuff 符文 (紅)：玩家打不動，要引導 Wakamo 的子彈 (BossLineShooter) 打到 hitsToBreak 下才破
[RequireComponent(typeof(EnemyHealth))]
public class OverflowRune : MonoBehaviour, IDamageGate, IDamageScale, IBossShotTarget
{
    public enum RuneKind
    {
        Buff,
        Debuff,
    }

    [Header("Rune")]
    [SerializeField, Tooltip("buff 或 debuff 符文 (生成時由 Setup 指定)")] private RuneKind kind = RuneKind.Buff;
    [SerializeField, Tooltip("符文顏色 (生成時由 Setup 指定)")] private AttackColor color = AttackColor.Blue;
    [SerializeField, Min(1), Tooltip("紅色符文被 Wakamo 打幾下破掉")] private int hitsToBreak = 2;
    [SerializeField, Min(0f), Tooltip("Wakamo 子彈打得到的範圍 (水平半徑，m)")] private float hitRadius = 2.5f;

    [Header("Drop")]
    [SerializeField, Tooltip("破掉時是否生成地面道具 (false = 改由飛向玩家的綠色能量球直接賦予 Buff)")] private bool spawnPickupOnBreak = false;
    [SerializeField, Tooltip("buff 道具 Prefab，依 PlayerStatKind 順序 (射速、移速、傷害)")] private BuffPickup[] pickupPrefabs = Array.Empty<BuffPickup>();
    [SerializeField, Tooltip("道具生成在符文位置往上多高 (m)")] private float pickupHeight = 0f;

    [Header("Visual")]
    [SerializeField, Tooltip("依顏色換色的外觀，可留空")] private Renderer[] tinted = Array.Empty<Renderer>();
    [SerializeField, Tooltip("各顏色的色調，依 AttackColor 順序 (藍、黃、綠、紅)")] private Color[] colors =
    {
        new Color(0.3f, 0.6f, 1f), new Color(1f, 0.85f, 0.2f), new Color(0.35f, 1f, 0.45f), new Color(1f, 0.25f, 0.2f),
    };
    [SerializeField, Min(1f), Tooltip("顏色亮度倍率 (乘在貼圖上，>1 比較鮮豔)")] private float tintBrightness = 1.6f;
    [SerializeField, Min(0f), Tooltip("自發光強度 (同顏色)，讓符文在地板上更顯眼")] private float glowStrength = 1.5f;
    [SerializeField, Tooltip("上下浮動的外觀 (不旋轉，使用者 2026-12-10)，可留空")] private Transform floatingModel;
    [SerializeField, Min(0f), Tooltip("浮動幅度 (往上往下各多少，local 單位)")] private float floatHeight = 1f;
    [SerializeField, Min(0.05f), Tooltip("浮動一個來回的時間 (秒)")] private float floatPeriod = 2.4f;
    [SerializeField, Tooltip("被 Wakamo 打到一下時閃一下的時間 (秒)")] private float hitFlashTime = 0.15f;
    [SerializeField, Tooltip("破掉時生成的特效，可留空")] private GameObject breakEffect;
    [SerializeField, Tooltip("破掉的聲音")] private SoundEffect breakSound = new SoundEffect();
    [SerializeField, Tooltip("紅色符文被 Wakamo 打到的聲音")] private SoundEffect hitSound = new SoundEffect();

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private EnemyHealth health;
    private MaterialPropertyBlock block;
    private int bossHits;
    private float flashUntil;
    private Vector3 floatBase;
    private float floatPhase;

    public RuneKind Kind => kind;
    public AttackColor Color => color;
    public bool IsBroken { get; private set; }

    // 破掉時觸發 (符文, 掉出來的道具；紅色符文是 null)
    public event Action<OverflowRune, BuffPickup> OnBroken;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        block = new MaterialPropertyBlock();
        if (floatingModel != null) floatBase = floatingModel.localPosition;
        // 每顆起始相位不同，6 顆不會整齊同步上下
        floatPhase = UnityEngine.Random.value * Mathf.PI * 2f;
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
        if (kind == RuneKind.Debuff) BossLineShooter.Register(this);
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
        BossLineShooter.Unregister(this);
    }

    // 指定種類與顏色 (生成時呼叫)；紅色符文才會被 Wakamo 的子彈打到
    public void Setup(RuneKind runeKind, AttackColor runeColor)
    {
        kind = runeKind;
        color = runeColor;
        bossHits = 0;
        IsBroken = false;
        health.ResetHealth();
        if (kind == RuneKind.Debuff && isActiveAndEnabled) BossLineShooter.Register(this);
        else BossLineShooter.Unregister(this);
        ApplyTint(1f);
    }

    // 紅色符文擋下玩家所有攻擊；buff 符文只吃對應顏色
    public bool Absorbs(int amount, AttackColor attackColor)
    {
        return IsBroken || kind == RuneKind.Debuff || !AttackColors.Breaks(color, attackColor);
    }

    public float DamageScale(AttackColor attackColor)
    {
        return AttackColors.ShieldScale(color, attackColor);
    }

    public bool IsHitBy(Vector3 from, Vector3 to, float radius)
    {
        return !IsBroken && kind == RuneKind.Debuff && BossLineShooter.SegmentHits(from, to, transform.position, radius + hitRadius);
    }

    public void OnBossShotHit()
    {
        if (IsBroken || kind != RuneKind.Debuff) return;

        bossHits++;
        if (bossHits >= hitsToBreak)
        {
            Break(null);
            return;
        }

        hitSound.Play();
        flashUntil = Time.time + hitFlashTime;
        ApplyTint(2f);
    }

    private void Update()
    {
        if (floatingModel != null)
        {
            float wave = Mathf.Sin(Time.time * (Mathf.PI * 2f / floatPeriod) + floatPhase);
            floatingModel.localPosition = floatBase + Vector3.up * (wave * floatHeight);
        }

        // 被打到一下閃亮，時間到恢復
        if (flashUntil <= 0f || Time.time < flashUntil) return;

        flashUntil = 0f;
        ApplyTint(1f);
    }

    private void HandleDied()
    {
        if (IsBroken) return;

        Break(kind == RuneKind.Buff && spawnPickupOnBreak ? SpawnPickup() : null);
    }

    private void Break(BuffPickup pickup)
    {
        IsBroken = true;
        BossLineShooter.Unregister(this);
        breakSound.Play();
        if (breakEffect != null) Instantiate(breakEffect, transform.position, Quaternion.identity);
        OnBroken?.Invoke(this, pickup);
        gameObject.SetActive(false);
    }

    private BuffPickup SpawnPickup()
    {
        if (pickupPrefabs.Length == 0) return null;

        PlayerStatKind statKind = (PlayerStatKind)UnityEngine.Random.Range(0, 3);
        BuffPickup prefab = pickupPrefabs[Mathf.Min((int)statKind, pickupPrefabs.Length - 1)];
        if (prefab == null) return null;

        BuffPickup pickup = Instantiate(prefab, transform.position + Vector3.up * pickupHeight, Quaternion.identity);
        pickup.name = prefab.name;
        pickup.Initialize(statKind);
        pickup.gameObject.SetActive(true);
        return pickup;
    }

    private void ApplyTint(float brightness)
    {
        if (tinted.Length == 0 || (int)color >= colors.Length) return;

        Color tint = colors[(int)color] * (brightness * tintBrightness);
        tint.a = 1f;
        Color glow = colors[(int)color] * (brightness * glowStrength);
        glow.a = 1f;
        for (int i = 0; i < tinted.Length; i++)
        {
            if (tinted[i] == null) continue;
            tinted[i].GetPropertyBlock(block);
            block.SetColor(BaseColorId, tint);
            block.SetColor(ColorId, tint);
            block.SetColor(EmissionId, glow);
            tinted[i].SetPropertyBlock(block);
        }
    }
}
