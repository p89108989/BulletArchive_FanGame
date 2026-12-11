using UnityEngine;

// 一個可操作角色的設定檔：外觀 (Animator Controller、握槍動畫)、武器數值、HUD 用的圖。
// 新增角色 (Arisu、Wakamo…) 只要再做一份設定檔，並在玩家的 PlayerLoadout 加上它的模型
[CreateAssetMenu(menuName = "STG/Character Profile", fileName = "CharacterProfile")]
public class CharacterProfile : ScriptableObject
{
    [Header("Identity")]
    [SerializeField, Tooltip("角色 ID (與選角畫面 / GameSelection 相同，例如 CH0331)")] private string characterId;
    [SerializeField, Tooltip("顯示名稱")] private string displayName;

    [Header("Model")]
    [SerializeField, Tooltip("這個角色的 Animator Controller (動畫路徑從玩家根物件算起，例如 CH0187/bone_root/...)")] private RuntimeAnimatorController animatorController;
    [SerializeField, Tooltip("射擊動畫：WeaponAim 用它量出槍在手上的握法")] private AnimationClip gripClip;

    [Header("Weapon")]
    [SerializeField, Tooltip("一般射擊與 F 大招的數值")] private CharacterWeaponStats weapon = new CharacterWeaponStats
    {
        shotMode = PlayerShotMode.FullAuto,
        shotsPerSecond = 4f,
        shotDamage = 2,
        volleyCount = 3,
        volleyShotInterval = 0.07f,
        volleyCooldown = 0.9f,
        burstMode = PlayerBurstMode.Beam,
        burstDuration = 5f,
        burstEnergyCost = 30f,
        burstDamagePerTick = 1,
        burstTickInterval = 0.1f,
        burstShotsPerSecond = 10f,
        burstShotDamage = 2,
    };

    [Header("HUD")]
    [SerializeField, Tooltip("左下角色頭像 (也用在對話框)，留空保留 HUD 原本的圖")] private Sprite portrait;
    [SerializeField, Tooltip("F 大招技能卡的圖示，留空保留原本的")] private Sprite burstIcon;
    [SerializeField, Tooltip("F 大招技能卡的名稱，留空保留原本的")] private string burstName;
    [SerializeField, TextArea, Tooltip("放 F 大招時左上對話框的台詞，留空保留對話框原本的")] private string burstLine;
    [SerializeField, Tooltip("Q 特殊技能卡的圖示，留空保留原本的")] private Sprite specialIcon;
    [SerializeField, Tooltip("Q 特殊技能卡的名稱，留空保留原本的")] private string specialName;
    [SerializeField, Tooltip("發動 Q 時的角色特寫立繪 (大招剪影)，留空保留原本的")] private Texture cutInTexture;
    [SerializeField, Tooltip("特寫立繪中要放大的範圍 (像素，原點在左上角)")] private RectInt cutInRect = new RectInt(0, 0, 190, 66);
    [SerializeField, Tooltip("特寫帶的代表色 (線條、瞄準框、閃光)；透明度 0 = 保留 HUD 原本的紅色")] private Color cutInTint = Color.clear;

    [Header("Character Select Info")]
    [SerializeField, Tooltip("選角資訊面板顯示的武器種類")] private WeaponType weaponType = WeaponType.AR;
    [SerializeField, TextArea(2, 5), Tooltip("F 大招的說明 (選角資訊面板)")] private string burstDescription;
    [SerializeField, TextArea(2, 5), Tooltip("Q 特殊技能的說明 (選角資訊面板)")] private string specialDescription;
    [SerializeField, Tooltip("F 大招的展示影片 (循環播放)，留空顯示佔位畫面")] private UnityEngine.Video.VideoClip burstVideo;
    [SerializeField, Tooltip("Q 特殊技能的展示影片 (循環播放)，留空顯示佔位畫面")] private UnityEngine.Video.VideoClip specialVideo;

    public string CharacterId => characterId;
    public string DisplayName => displayName;
    public RuntimeAnimatorController AnimatorController => animatorController;
    public AnimationClip GripClip => gripClip;
    public CharacterWeaponStats Weapon => weapon;
    public Sprite Portrait => portrait;
    public Sprite BurstIcon => burstIcon;
    public string BurstName => burstName;
    public string BurstLine => burstLine;
    public Sprite SpecialIcon => specialIcon;
    public string SpecialName => specialName;
    public Texture CutInTexture => cutInTexture;
    public RectInt CutInRect => cutInRect;
    public Color CutInTint => cutInTint;
    public WeaponType WeaponType => weaponType;
    public string BurstDescription => burstDescription;
    public string SpecialDescription => specialDescription;
    public UnityEngine.Video.VideoClip BurstVideo => burstVideo;
    public UnityEngine.Video.VideoClip SpecialVideo => specialVideo;
}
