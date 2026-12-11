using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 教學模式左上角的目標清單：每個階段一個標題 + 幾條目標，完成的那條變灰並劃一條橫線。
// 列由 rowTemplate (底下有 Label 文字與 Strike 橫線) 複製；列數很少，換階段時重用，不足才複製
public class TutorialObjectiveList : MonoBehaviour
{
    [SerializeField, Tooltip("整個清單 (隱藏 / 顯示用)")] private GameObject panel;
    [SerializeField, Tooltip("階段標題")] private Text titleLabel;
    [SerializeField, Tooltip("一條目標的範本 (隱藏)：子物件 Label (Text) 與 Strike (Image 橫線)")] private RectTransform rowTemplate;
    [SerializeField, Tooltip("還沒完成的文字顏色")] private Color pendingColor = Color.white;
    [SerializeField, Tooltip("完成後的文字與橫線顏色")] private Color doneColor = new Color(0.55f, 0.58f, 0.62f, 1f);
    [SerializeField, Min(0f), Tooltip("列與列的間距 (px)")] private float rowSpacing = 6f;

    private readonly List<Row> rows = new List<Row>();
    private readonly List<bool> done = new List<bool>();
    private int count;

    private struct Row
    {
        public RectTransform rect;
        public Text label;
        public Image strike;
    }

    public int Count => count;
    public bool AllComplete
    {
        get
        {
            for (int i = 0; i < count; i++)
            {
                if (!done[i]) return false;
            }
            return true;
        }
    }

    private void Awake()
    {
        if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
    }

    // 換成新的一組目標 (全部未完成)
    public void Show(string title, params string[] items)
    {
        if (panel != null) panel.SetActive(true);
        if (titleLabel != null) titleLabel.text = title;

        count = items.Length;
        while (rows.Count < count) rows.Add(CreateRow());
        while (done.Count < count) done.Add(false);

        float y = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            bool used = i < count;
            row.rect.gameObject.SetActive(used);
            if (!used) continue;

            done[i] = false;
            row.label.text = items[i];
            row.label.color = pendingColor;
            row.strike.gameObject.SetActive(false);
            row.rect.anchoredPosition = rowTemplate.anchoredPosition + Vector2.down * y;
            y += row.rect.sizeDelta.y + rowSpacing;
        }
    }

    // 第 index 條完成：變灰 + 劃線 (橫線長度跟著文字寬度)
    public void Complete(int index)
    {
        if (index < 0 || index >= count || done[index]) return;

        done[index] = true;
        Row row = rows[index];
        row.label.color = doneColor;
        row.strike.color = doneColor;
        Vector2 size = row.strike.rectTransform.sizeDelta;
        size.x = Mathf.Max(1f, row.label.preferredWidth);
        row.strike.rectTransform.sizeDelta = size;
        row.strike.gameObject.SetActive(true);
    }

    public bool IsComplete(int index)
    {
        return index >= 0 && index < count && done[index];
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    public Text RowLabel(int index) => rows[index].label;
    public Image RowStrike(int index) => rows[index].strike;

    private Row CreateRow()
    {
        RectTransform rect = Instantiate(rowTemplate, rowTemplate.parent);
        Row row = new Row
        {
            rect = rect,
            label = rect.Find("Label").GetComponent<Text>(),
            strike = rect.Find("Strike").GetComponent<Image>(),
        };

        // 橫線靠左、從文字左邊開始，垂直置中
        RectTransform strike = row.strike.rectTransform;
        strike.anchorMin = strike.anchorMax = strike.pivot = new Vector2(0f, 0.5f);
        RectTransform label = row.label.rectTransform;
        strike.anchoredPosition = new Vector2(label.offsetMin.x, 0f);
        if (strike.sizeDelta.y <= 0f) strike.sizeDelta = new Vector2(0f, 3f);
        return row;
    }
}
