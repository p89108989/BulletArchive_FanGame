using UnityEngine;
using UnityEngine.UI;

// HUD 上的「連打 A / D 解除」進度條：玩家變成雞時顯示，進度 = 左右交替按的次數；變回來時隱藏。
// HUD 是 Prefab，參考不到場景裡的玩家，所以在 Awake 自己找一次 PlayerChickenForm (不在 Update 找)
public class ChickenEscapeBarUI : MonoBehaviour
{
    [SerializeField, Tooltip("整條進度條 (變成雞時才顯示)")] private GameObject root;
    [SerializeField, Tooltip("填色 Image (Filled 類型)")] private Image fill;
    [SerializeField, Tooltip("玩家的變雞元件，留空時自動尋找")] private PlayerChickenForm chicken;

    private void Awake()
    {
        if (chicken == null) chicken = FindAnyObjectByType<PlayerChickenForm>();
        if (root != null) root.SetActive(false);
    }

    private void OnEnable()
    {
        if (chicken == null) return;

        chicken.OnChickenChanged += HandleChickenChanged;
        chicken.OnEscapeProgress += HandleProgress;
        HandleChickenChanged(chicken.IsChicken);
    }

    private void OnDisable()
    {
        if (chicken == null) return;

        chicken.OnChickenChanged -= HandleChickenChanged;
        chicken.OnEscapeProgress -= HandleProgress;
    }

    private void HandleChickenChanged(bool isChicken)
    {
        if (root != null) root.SetActive(isChicken);
        HandleProgress(isChicken ? chicken.EscapeProgress : 0f);
    }

    private void HandleProgress(float progress)
    {
        if (fill != null) fill.fillAmount = progress;
    }
}
