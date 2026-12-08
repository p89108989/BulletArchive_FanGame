using UnityEngine;
using UnityEngine.UI;

// HUD 血條上方的子彈條 (Wakamo)：由左到右依射出順序顯示彈匣裡剩下的子彈，一般子彈綠色、強化子彈紅色，每射一發少一顆。
// 換彈中顯示一次裝填數量的暗色空位，跟著換彈進度由下往上填滿。
// 這場的角色沒有彈匣 (PlayerMagazine 停用) 時整條隱藏。子彈數改變時才更新，只有換彈中每幀更新進度
public class MagazineBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("玩家的彈匣，留空時自動抓 Tag 為 Player 的角色")] private PlayerMagazine magazine;
    [SerializeField, Tooltip("子彈圖示 (由左到右，數量 = 彈匣上限；Filled 類型才看得到換彈進度)")] private Image[] slots = System.Array.Empty<Image>();

    [Header("Colors")]
    [SerializeField, Tooltip("一般子彈")] private Color normalColor = new Color(0.35f, 1f, 0.4f, 1f);
    [SerializeField, Tooltip("強化子彈 (× 1.5)")] private Color empoweredColor = new Color(1f, 0.25f, 0.2f, 1f);
    [SerializeField, Tooltip("換彈中的空位")] private Color emptyColor = new Color(1f, 1f, 1f, 0.35f);

    private bool wasReloading;

    private void Awake()
    {
        if (magazine != null) return;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) magazine = player.GetComponentInParent<PlayerMagazine>();
    }

    // PlayerLoadout 在 Awake 決定開哪個角色的技能，Start 時才知道這場有沒有彈匣
    private void Start()
    {
        if (magazine == null || !magazine.enabled)
        {
            gameObject.SetActive(false);
            return;
        }

        Refresh();
    }

    private void OnEnable()
    {
        if (magazine != null) magazine.OnChanged += Refresh;
    }

    private void OnDisable()
    {
        if (magazine != null) magazine.OnChanged -= Refresh;
    }

    private void Update()
    {
        if (magazine == null) return;

        if (magazine.IsReloading) RefreshReloadProgress();
        else if (wasReloading) Refresh();
        wasReloading = magazine.IsReloading;
    }

    private void Refresh()
    {
        if (magazine.IsReloading)
        {
            RefreshReloadProgress();
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            Image slot = slots[i];
            if (slot == null) continue;

            bool visible = i < magazine.Count;
            SetActive(slot.gameObject, visible);
            if (!visible) continue;

            slot.color = magazine.IsEmpoweredFromTop(i) ? empoweredColor : normalColor;
            slot.fillAmount = 1f;
        }
    }

    private void RefreshReloadProgress()
    {
        float progress = magazine.ReloadProgress;
        for (int i = 0; i < slots.Length; i++)
        {
            Image slot = slots[i];
            if (slot == null) continue;

            bool visible = i < magazine.LoadSize;
            SetActive(slot.gameObject, visible);
            if (!visible) continue;

            slot.color = emptyColor;
            slot.fillAmount = progress;
        }
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target.activeSelf != active) target.SetActive(active);
    }
}
