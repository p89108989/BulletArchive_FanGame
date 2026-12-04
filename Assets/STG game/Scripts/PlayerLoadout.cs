using System;
using UnityEngine;

// 戰鬥開始時依選角畫面選到的角色 (GameSelection) 換裝：
// 只顯示那個角色的模型、換上它的 Animator Controller、套用它的武器數值、WeaponAim 改用它的手 / 槍 / 槍口，
// 而且只開它自己的技能元件 (例如 Rio 的無人機轟炸)。沒有選角或選到還沒做的角色時用第一個。
// 比其他玩家元件先執行，它們在 Awake 讀到的就已經是選到的角色
[DefaultExecutionOrder(-100)]
public class PlayerLoadout : MonoBehaviour
{
    // 一個角色在玩家物件上的部分：設定檔 (資料) + 場景中的模型與骨頭、專屬技能元件
    [Serializable]
    public class CharacterRig
    {
        [SerializeField, Tooltip("角色設定檔")] private CharacterProfile profile;
        [SerializeField, Tooltip("玩家底下這個角色的模型 (例如 CH0331)，沒選到時隱藏")] private GameObject model;
        [SerializeField, Tooltip("握槍的手 (Bip001 R Hand)")] private Transform hand;
        [SerializeField, Tooltip("槍的骨頭 (Bip001_Weapon)")] private Transform weapon;
        [SerializeField, Tooltip("槍口 (fire_01)")] private Transform muzzle;
        [SerializeField, Tooltip("這個角色專屬的技能元件 (例如 PlayerDroneStrike)，沒選到時停用")] private Behaviour[] skills = Array.Empty<Behaviour>();
        [SerializeField, Tooltip("只有選到這個角色時才顯示的其他物件 (例如複製它網格的護盾外皮)")] private GameObject[] extraObjects = Array.Empty<GameObject>();

        public CharacterProfile Profile => profile;
        public GameObject Model => model;
        public Transform Hand => hand;
        public Transform Weapon => weapon;
        public Transform Muzzle => muzzle;
        public Behaviour[] Skills => skills;
        public GameObject[] ExtraObjects => extraObjects;
    }

    [Header("Selection")]
    [SerializeField, Tooltip("選角場景寫入的選擇，可留空 (用第一個角色)")] private GameSelection gameSelection;
    [SerializeField, Tooltip("可操作的角色 (第一個是預設)")] private CharacterRig[] characters = Array.Empty<CharacterRig>();

    [Header("Player Components")]
    [SerializeField, Tooltip("玩家的 Animator (換成角色的 Controller)")] private Animator animator;
    [SerializeField, Tooltip("玩家的武器 (套用角色的武器數值)，可留空")] private PlayerLaser laser;
    [SerializeField, Tooltip("握槍 / 對準修正 (改用角色的骨頭)，可留空")] private WeaponAim weaponAim;

    private CharacterRig selected;

    // 這場戰鬥使用的角色 (HUD 等用來換圖)
    public CharacterProfile Profile => selected != null ? selected.Profile : null;

    private void Awake()
    {
        selected = Pick();
        if (selected == null) return;

        for (int i = 0; i < characters.Length; i++)
        {
            bool isSelected = characters[i] == selected;
            if (characters[i].Model != null) characters[i].Model.SetActive(isSelected);
            SetEnabled(characters[i].Skills, isSelected);
            SetActive(characters[i].ExtraObjects, isSelected);
        }

        CharacterProfile profile = selected.Profile;
        // 模型開關之後才換 Controller，重新綁定時才找得到剛顯示的骨頭
        if (animator != null && profile.AnimatorController != null) animator.runtimeAnimatorController = profile.AnimatorController;
        if (laser != null)
        {
            laser.ApplyWeapon(profile.Weapon);
            laser.SetMuzzle(selected.Muzzle);
        }
        if (weaponAim != null && selected.Model != null)
        {
            weaponAim.Configure(selected.Model.transform, selected.Hand, selected.Weapon, selected.Muzzle, profile.GripClip);
        }
    }

    private CharacterRig Pick()
    {
        string id = gameSelection != null && gameSelection.HasSelection ? gameSelection.CharacterId : null;
        CharacterRig first = null;
        for (int i = 0; i < characters.Length; i++)
        {
            CharacterRig rig = characters[i];
            if (rig == null || rig.Profile == null) continue;
            if (first == null) first = rig;
            if (!string.IsNullOrEmpty(id) && rig.Profile.CharacterId == id) return rig;
        }

        return first;
    }

    private static void SetActive(GameObject[] objects, bool active)
    {
        for (int i = 0; i < objects.Length; i++)
        {
            if (objects[i] != null) objects[i].SetActive(active);
        }
    }

    private static void SetEnabled(Behaviour[] behaviours, bool enabled)
    {
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null) behaviours[i].enabled = enabled;
        }
    }
}
