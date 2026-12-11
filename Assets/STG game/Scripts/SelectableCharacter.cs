using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 選角畫面上的一個角色：平常播 Idle，被選上時播 Pickup (Animator 的 bool 參數 Picked)，名牌外框跟著變色。
// 點模型 (相機需有 PhysicsRaycaster、模型要有 Collider) 或點名牌按鈕都算點到這個角色
public class SelectableCharacter : MonoBehaviour, IPointerClickHandler
{
    private static readonly int PickedHash = Animator.StringToHash("Picked");

    [Header("Character")]
    [SerializeField, Tooltip("角色 ID (CH0331 等)，寫進 GameSelection")] private string characterId;
    [SerializeField, Tooltip("名牌上顯示的名字")] private string displayName;

    [Header("Lock")]
    [SerializeField, Tooltip("解鎖條件的 ID (CharacterUnlocks)；留空 = 一開始就能選")] private string unlockId;
    [SerializeField, Tooltip("上鎖時顯示的鎖頭 (名牌上)，可留空")] private GameObject lockIcon;
    [SerializeField, Tooltip("上鎖時模型壓暗成的顏色")] private Color lockedTint = new Color(0.12f, 0.12f, 0.16f, 1f);
    [SerializeField, Tooltip("上鎖時名牌文字的顏色")] private Color lockedTextColor = new Color(0.45f, 0.47f, 0.52f, 1f);
    [SerializeField, Tooltip("名牌文字 (上鎖時變灰)，可留空")] private Graphic nameplateText;

    [Header("References")]
    [SerializeField, Tooltip("角色模型的 Animator (需有 bool 參數 Picked：false = Idle、true = Pickup)，可留空")] private Animator animator;
    [SerializeField, Tooltip("名牌按鈕 (點名牌也能選角色)，可留空")] private Button nameplateButton;
    [SerializeField, Tooltip("名牌外框 (選中時變色)，可留空")] private Graphic nameplateFrame;

    [Header("Nameplate")]
    [SerializeField, Tooltip("沒被選中時的名牌外框顏色")] private Color normalFrameColor = new Color(1f, 1f, 1f, 0.9f);
    [SerializeField, Tooltip("被選中時的名牌外框顏色 (參考圖的黃框)")] private Color pickedFrameColor = new Color(1f, 0.87f, 0.2f, 1f);

    public string CharacterId => characterId;
    public string DisplayName => displayName;
    public bool IsPicked { get; private set; }
    public bool IsLocked => !CharacterUnlocks.IsUnlocked(unlockId);

    // 這個角色被點到 (由 CharacterSelectScreen 決定要不要選它)
    public event Action<SelectableCharacter> OnClicked;

    // 壓暗用：不同 shader 的主色名稱不一樣 (URP Lit、glTFast、舊版)，三個都設
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int GltfColorId = Shader.PropertyToID("baseColorFactor");

    private Renderer[] renderers;
    private MaterialPropertyBlock lockBlock;
    private Color textColor;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        lockBlock = new MaterialPropertyBlock();
        if (nameplateText != null) textColor = nameplateText.color;
    }

    private void OnEnable()
    {
        if (nameplateButton != null) nameplateButton.onClick.AddListener(Click);
        CharacterUnlocks.OnUnlocked += HandleUnlocked;
        ApplyPicked();
        ApplyLocked();
    }

    private void OnDisable()
    {
        if (nameplateButton != null) nameplateButton.onClick.RemoveListener(Click);
        CharacterUnlocks.OnUnlocked -= HandleUnlocked;
    }

    private void HandleUnlocked(string id)
    {
        if (id == unlockId) ApplyLocked();
    }

    // 上鎖：模型整個壓暗、名牌變灰加鎖頭；解鎖後清掉 (回到材質原本的顏色)
    private void ApplyLocked()
    {
        bool locked = IsLocked;
        lockBlock.Clear();
        if (locked)
        {
            lockBlock.SetColor(BaseColorId, lockedTint);
            lockBlock.SetColor(ColorId, lockedTint);
            lockBlock.SetColor(GltfColorId, lockedTint);
        }
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].SetPropertyBlock(locked ? lockBlock : null);
        }
        if (lockIcon != null) lockIcon.SetActive(locked);
        if (nameplateText != null) nameplateText.color = locked ? lockedTextColor : textColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Click();
    }

    public void Click()
    {
        OnClicked?.Invoke(this);
    }

    public void SetPicked(bool picked)
    {
        IsPicked = picked;
        ApplyPicked();
    }

    private void ApplyPicked()
    {
        if (animator != null && animator.runtimeAnimatorController != null) animator.SetBool(PickedHash, IsPicked);
        if (nameplateFrame != null) nameplateFrame.color = IsPicked ? pickedFrameColor : normalFrameColor;
    }
}
