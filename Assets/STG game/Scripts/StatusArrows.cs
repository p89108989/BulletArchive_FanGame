using UnityEngine;

// 角色身上的狀態箭頭 (使用者 2026-12-10 第三輪)：有 buff 時周圍持續往上飄金色箭頭，有 debuff 時紅色箭頭由上往下，
// 效果結束才收掉。兩組箭頭是子物件 (各自一個循環的粒子)，這裡只負責開關，由溢傷機制依狀態設定
public class StatusArrows : MonoBehaviour
{
    [SerializeField, Tooltip("buff：往上飄的箭頭 (子物件)")] private GameObject rising;
    [SerializeField, Tooltip("debuff：往下掉的箭頭 (子物件)")] private GameObject falling;

    public bool ShowingBuff => rising != null && rising.activeSelf;
    public bool ShowingDebuff => falling != null && falling.activeSelf;

    public void SetState(bool buff, bool debuff)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        SetActive(rising, buff);
        SetActive(falling, debuff);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active) target.SetActive(active);
    }
}
