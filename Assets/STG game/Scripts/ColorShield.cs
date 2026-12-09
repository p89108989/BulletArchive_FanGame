using System.Collections.Generic;
using UnityEngine;

// 小雞身上的屬性盾 (藍 / 黃 / 綠 / 紅，召喚時由 Boss 指定)：盾還在時本體完全不受傷；
// 跟盾兵的能量盾同一套規則：藍盾要黃色打、黃盾要藍色打 (同色打不動)；綠色 (技能與無極性子彈) 藍黃綠盾都能削。
// 削完盾破、之後任何攻擊都打得到本體。
// 紅盾玩家打不破，要被 Boss 的雷射掃到 (BreakRedShieldsNear) 才會破 —— 引導王的雷射去掃小雞。
// 球體外觀等小雞落地的出場動畫播完 (appearDelay) 才「啵」一下長出來；出場期間照樣擋傷害，不能趁落地偷打
[RequireComponent(typeof(EnemyHealth))]
public class ColorShield : MonoBehaviour, IDamageGate
{
    [Header("Shield")]
    [SerializeField, Tooltip("盾的顏色 (生成時由 SetColor 指定)")] private AttackColor color = AttackColor.Blue;
    [SerializeField, Min(1), Tooltip("破得了這面盾的攻擊要削掉多少傷害才破盾")] private int shieldHealth = 10;

    [Header("Visual")]
    [SerializeField, Tooltip("包住小雞的球體盾外觀，可留空")] private Renderer sphere;
    [SerializeField, Min(0f), Tooltip("生成後幾秒才顯示球體 (= 小雞出場動畫的長度)")] private float appearDelay = 1.07f;
    [SerializeField, Min(0.01f), Tooltip("球體從 0 長到原本大小的時間 (秒)")] private float popDuration = 0.25f;
    [SerializeField, Tooltip("各顏色的盾材質，依 AttackColor 順序 (藍、黃、綠、紅)")] private Material[] colorMaterials = System.Array.Empty<Material>();
    [SerializeField, Tooltip("盾破時生成的特效，可留空")] private GameObject breakEffect;
    [SerializeField, Tooltip("削到盾的聲音 (有最短間隔)")] private SoundEffect hitSound = new SoundEffect();
    [SerializeField, Tooltip("盾破的聲音")] private SoundEffect breakSound = new SoundEffect();

    // 場上還有盾的小雞 (Boss 雷射掃過時找紅盾用)；數量很少，直接線性找
    private static readonly List<ColorShield> Active = new List<ColorShield>();

    private int remaining;
    private float age;
    private Vector3 sphereScale = Vector3.one;

    public AttackColor Color => color;
    public bool IsBroken => remaining <= 0;

    // 專案關掉了 Domain Reload，靜態清單每次進 Play 要清空
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active.Clear();
    }

    private void Awake()
    {
        remaining = shieldHealth;
        if (sphere != null) sphereScale = sphere.transform.localScale;
    }

    // 出場動畫期間隱藏，之後由 0 長到原本大小；長完就不用再每幀處理
    private void Update()
    {
        if (sphere == null || IsBroken || age >= appearDelay + popDuration) return;

        age += Time.deltaTime;
        float grow = Mathf.Clamp01((age - appearDelay) / popDuration);
        sphere.enabled = grow > 0f;
        // 稍微衝過頭再收回，看起來像彈出來
        float overshoot = 1f + Mathf.Sin(grow * Mathf.PI) * 0.15f;
        sphere.transform.localScale = sphereScale * (grow * overshoot);
    }

    private void OnEnable()
    {
        Active.Add(this);
        ApplyVisual();
    }

    private void OnDisable()
    {
        Active.Remove(this);
    }

    // 換顏色並補滿盾 (召喚時呼叫)
    public void SetColor(AttackColor shieldColor)
    {
        color = shieldColor;
        remaining = shieldHealth;
        age = 0f;
        ApplyVisual();
    }

    public bool Absorbs(int amount, AttackColor attackColor)
    {
        if (IsBroken) return false;
        if (!BrokenBy(attackColor)) return true;

        remaining -= amount;
        if (remaining <= 0) Break();
        else hitSound.Play();
        return true;
    }

    // 這面盾吃不吃得到這個顏色的攻擊；紅盾只有 Boss 雷射 (BreakRedShieldsNear) 破得了
    public bool BrokenBy(AttackColor attackColor)
    {
        switch (color)
        {
            case AttackColor.Blue: return attackColor == AttackColor.Yellow || attackColor == AttackColor.Green;
            case AttackColor.Yellow: return attackColor == AttackColor.Blue || attackColor == AttackColor.Green;
            case AttackColor.Green: return attackColor == AttackColor.Green;
            default: return false;
        }
    }

    // Boss 雷射的落點掃過時呼叫：範圍內 (水平距離) 的紅盾全部破掉
    public static void BreakRedShieldsNear(Vector3 point, float radius)
    {
        float radiusSqr = radius * radius;
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            ColorShield shield = Active[i];
            if (shield.color != AttackColor.Red || shield.IsBroken) continue;

            Vector3 offset = shield.transform.position - point;
            offset.y = 0f;
            if (offset.sqrMagnitude <= radiusSqr) shield.Break();
        }
    }

    private void Break()
    {
        remaining = 0;
        breakSound.Play();
        if (sphere != null) sphere.enabled = false;
        if (breakEffect != null) Instantiate(breakEffect, transform.position, Quaternion.identity).SetActive(true);
    }

    private void ApplyVisual()
    {
        if (sphere == null) return;

        sphere.enabled = !IsBroken && age >= appearDelay;
        int index = (int)color;
        if (index < colorMaterials.Length && colorMaterials[index] != null) sphere.sharedMaterial = colorMaterials[index];
    }
}
