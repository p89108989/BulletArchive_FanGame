using UnityEngine;
using UnityEngine.UI;

// HUD 左下血條右邊的玩家 buff / debuff 圖示 (使用者 2026-12-10)：射速、移速、攻擊各一個圖示，
// 只有數值有變化的才顯示 (buff = 帶上升箭頭的圖示、debuff = 帶下降箭頭的圖示)，不顯示數字。
// 圖示排在 HorizontalLayoutGroup 裡，沒顯示的自動讓位；只在倍率改變時更新
public class PlayerStatsUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("玩家的 buff / debuff，留空時自動抓 Tag 為 Player 的角色")] private PlayerStatModifiers stats;
    [SerializeField, Tooltip("每種數值的圖示，依 PlayerStatKind 順序 (射速、移速、攻擊)")] private Image[] icons = new Image[3];

    [Header("Icons")]
    [SerializeField, Tooltip("buff 中的圖示 (帶上升箭頭)，順序同上")] private Sprite[] buffIcons = new Sprite[3];
    [SerializeField, Tooltip("debuff 中的圖示 (帶下降箭頭)，順序同上")] private Sprite[] debuffIcons = new Sprite[3];

    private const int KindCount = 3;

    private void Awake()
    {
        if (stats != null) return;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) stats = player.GetComponentInParent<PlayerStatModifiers>();
    }

    private void OnEnable()
    {
        if (stats != null) stats.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (stats != null) stats.OnChanged -= Refresh;
    }

    private void Refresh()
    {
        for (int i = 0; i < KindCount; i++)
        {
            Image icon = At(icons, i);
            if (icon == null) continue;

            PlayerStatKind kind = (PlayerStatKind)i;
            bool buff = stats != null && stats.Has(kind, true);
            bool debuff = stats != null && stats.Has(kind, false);
            bool visible = buff || debuff;
            if (icon.gameObject.activeSelf != visible) icon.gameObject.SetActive(visible);
            if (!visible) continue;

            Sprite sprite = buff ? At(buffIcons, i) : At(debuffIcons, i);
            if (sprite != null) icon.sprite = sprite;
        }
    }

    private static T At<T>(T[] array, int index) where T : class
    {
        return array != null && index < array.Length ? array[index] : null;
    }
}
