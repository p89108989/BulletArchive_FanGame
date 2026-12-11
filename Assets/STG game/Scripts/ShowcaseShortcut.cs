using UnityEngine;
using UnityEngine.InputSystem;

// Debug 用快捷鍵：拍技能影片的展示模式 (使用者 2026-12-11)。按數字鍵 6 開 / 關：
// 藍黃能量一直是滿的、Q 技能次數用不完、所有敵人停火 (EnemyCeasefire，玩家也不會受傷)，打開的瞬間清掉場上已經飛出來的子彈與導彈。
// 只在 Editor 與 Development Build 讀鍵盤
public class ShowcaseShortcut : MonoBehaviour
{
    [SerializeField, Tooltip("玩家，留空時自動抓 Tag 為 Player 的角色")] private GameObject player;
    [SerializeField, Tooltip("開 / 關的按鍵")] private Key toggleKey = Key.Digit6;

    private PlayerEnergy energy;
    private IChargedSkill[] skills = System.Array.Empty<IChargedSkill>();

    public bool IsOn { get; private set; }

    private void Awake()
    {
        if (player == null) player = GameObject.FindWithTag("Player");
    }

    private void Start()
    {
        CachePlayer();
    }

    private void OnDisable()
    {
        SetShowcase(false);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame) SetShowcase(!IsOn);
        if (IsOn) KeepFull();
    }
#else
    private void Update()
    {
        if (IsOn) KeepFull();
    }
#endif

    public void SetShowcase(bool on)
    {
        if (IsOn == on) return;

        IsOn = on;
        EnemyCeasefire.Set(on);
        if (!on) return;

        CachePlayer();
        ClearEnemyShots();
        KeepFull();
        Debug.Log("[Showcase] 展示模式開啟：能量無限、敵人停火 (再按 6 關閉)");
    }

    private void CachePlayer()
    {
        if (player == null) return;

        energy = player.GetComponent<PlayerEnergy>();
        skills = player.GetComponents<IChargedSkill>();
    }

    // 只在不滿時補，避免每幀觸發能量變化事件
    private void KeepFull()
    {
        if (energy != null)
        {
            Refill(BulletPolarity.Blue);
            Refill(BulletPolarity.Yellow);
        }

        for (int i = 0; i < skills.Length; i++)
        {
            IChargedSkill skill = skills[i];
            if (skill != null && skill.IsEquipped && skill.Charges < skill.MaxCharges) skill.AddCharges(skill.MaxCharges - skill.Charges);
        }
    }

    private void Refill(BulletPolarity polarity)
    {
        float missing = energy.MaxEnergy - energy.GetEnergy(polarity);
        if (missing > 0f) energy.Add(polarity, missing);
    }

    // 開啟的瞬間場上還在飛的攻擊直接消失 (之後敵人不會再發新的)
    private static void ClearEnemyShots()
    {
        foreach (EnemyBullet bullet in FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None)) bullet.Intercept();
        foreach (GuidedMissile missile in FindObjectsByType<GuidedMissile>(FindObjectsSortMode.None)) missile.Defuse();
    }
}
