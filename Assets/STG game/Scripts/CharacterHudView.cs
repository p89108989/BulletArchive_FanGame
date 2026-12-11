using UnityEngine;
using UnityEngine.UI;

// HUD 依這場戰鬥的角色換圖：左下頭像 (與對話框頭像)、F 大招 / Q 特殊技能卡的圖示與名稱、Q 的角色特寫。
// 設定檔沒填的圖或名稱保留 HUD 原本的 (美術之後補上即可)
public class CharacterHudView : MonoBehaviour
{
    [Header("Source")]
    [SerializeField, Tooltip("玩家的換裝元件，留空時自動抓 Tag 為 Player 的角色")] private PlayerLoadout loadout;

    [Header("Targets")]
    [SerializeField, Tooltip("顯示角色頭像的圖 (左下角色狀態、對話框)")] private Image[] portraits = System.Array.Empty<Image>();
    [SerializeField, Tooltip("F 大招技能卡的圖示")] private Image burstIcon;
    [SerializeField, Tooltip("F 大招技能卡的名稱，可留空")] private Text burstName;
    [SerializeField, Tooltip("Q 特殊技能卡的圖示")] private Image specialIcon;
    [SerializeField, Tooltip("Q 特殊技能卡的名稱，可留空")] private Text specialName;
    [SerializeField, Tooltip("Q 發動時的角色特寫，可留空")] private SkillCutIn cutIn;
    [SerializeField, Tooltip("左上的技能對話框 (換 F 大招台詞)，留空時自動找 HUD 底下的")] private SkillDialogUI skillDialog;

    // 玩家的 PlayerLoadout 在 Awake 選好角色，這裡 Start 才讀
    private void Start()
    {
        if (loadout == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) loadout = player.GetComponentInParent<PlayerLoadout>();
        }

        if (skillDialog == null) skillDialog = GetComponentInChildren<SkillDialogUI>(true);
        if (loadout != null) Apply(loadout.Profile);
    }

    public void Apply(CharacterProfile profile)
    {
        if (profile == null) return;

        for (int i = 0; i < portraits.Length; i++) SetSprite(portraits[i], profile.Portrait);
        SetSprite(burstIcon, profile.BurstIcon);
        SetText(burstName, profile.BurstName);
        SetSprite(specialIcon, profile.SpecialIcon);
        SetText(specialName, profile.SpecialName);
        if (cutIn != null && profile.CutInTexture != null) cutIn.SetFace(profile.CutInTexture, profile.CutInRect);
        if (cutIn != null && profile.CutInTint.a > 0f) cutIn.SetTint(profile.CutInTint);
        if (skillDialog != null) skillDialog.SetBurstLine(profile.BurstLine);
    }

    private static void SetSprite(Image image, Sprite sprite)
    {
        if (image != null && sprite != null) image.sprite = sprite;
    }

    private static void SetText(Text label, string text)
    {
        if (label != null && !string.IsNullOrEmpty(text)) label.text = text;
    }
}
