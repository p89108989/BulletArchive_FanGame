using UnityEngine;
using UnityEngine.UI;

// 教學「畫面說明」的聚光燈：整個畫面壓暗，只留目標區域是亮的。
// 用四塊暗色長條 (上、下、左、右) 圍出一個洞，不需要特殊 Shader；四塊都在 root 底下
public class TutorialSpotlight : MonoBehaviour
{
    [SerializeField, Tooltip("鋪滿畫面的根節點 (四塊暗色長條的父物件)")] private RectTransform root;
    [SerializeField, Tooltip("洞上方的暗色長條")] private Image top;
    [SerializeField, Tooltip("洞下方的暗色長條")] private Image bottom;
    [SerializeField, Tooltip("洞左邊的暗色長條")] private Image left;
    [SerializeField, Tooltip("洞右邊的暗色長條")] private Image right;
    [SerializeField, Tooltip("框住亮區的外框，可留空")] private RectTransform frame;

    private readonly Vector3[] corners = new Vector3[4];

    public bool IsShowing => root != null && root.gameObject.activeSelf && top.gameObject.activeSelf;

    // 照亮 target (外擴 padding px)；target 為 null = 整個畫面壓暗
    public void Focus(RectTransform target, float padding)
    {
        root.gameObject.SetActive(true);
        SetShadesActive(true);

        Rect bounds = root.rect;
        Rect hole = target != null ? HoleFor(target, padding, bounds) : new Rect(bounds.center, Vector2.zero);

        Place(top.rectTransform, new Rect(bounds.xMin, hole.yMax, bounds.width, bounds.yMax - hole.yMax));
        Place(bottom.rectTransform, new Rect(bounds.xMin, bounds.yMin, bounds.width, hole.yMin - bounds.yMin));
        Place(left.rectTransform, new Rect(bounds.xMin, hole.yMin, hole.xMin - bounds.xMin, hole.height));
        Place(right.rectTransform, new Rect(hole.xMax, hole.yMin, bounds.xMax - hole.xMax, hole.height));

        if (frame == null) return;
        frame.gameObject.SetActive(target != null);
        Place(frame, hole);
    }

    public void Hide()
    {
        SetShadesActive(false);
        if (frame != null) frame.gameObject.SetActive(false);
    }

    // target 的四個角轉到 root 的座標，夾在畫面內
    private Rect HoleFor(RectTransform target, float padding, Rect bounds)
    {
        target.GetWorldCorners(corners);
        Vector2 min = root.InverseTransformPoint(corners[0]);
        Vector2 max = root.InverseTransformPoint(corners[2]);
        min -= Vector2.one * padding;
        max += Vector2.one * padding;
        min = Vector2.Max(min, bounds.min);
        max = Vector2.Min(max, bounds.max);
        return Rect.MinMaxRect(min.x, min.y, Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
    }

    // area 是 root.rect 的座標 (以 root 的 pivot 為原點)；錨點放在 root 的 pivot 上就能直接套用 (寬高為負時當 0)
    private void Place(RectTransform rect, Rect area)
    {
        rect.anchorMin = rect.anchorMax = root.pivot;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = area.position;
        rect.sizeDelta = new Vector2(Mathf.Max(0f, area.width), Mathf.Max(0f, area.height));
    }

    private void SetShadesActive(bool active)
    {
        top.gameObject.SetActive(active);
        bottom.gameObject.SetActive(active);
        left.gameObject.SetActive(active);
        right.gameObject.SetActive(active);
    }
}
