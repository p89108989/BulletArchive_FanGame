#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// 平衡表的 CSV 匯出 / 匯入：拿去 Excel 對照、調整後再匯回。
// 以「資產 + 物件 + 元件 + 欄位」對應回原本的數值，只有「數值」欄會被匯入，其他欄位改了也不影響。
public static class BalanceCsv
{
    private static readonly string[] Header = { "分類", "資產", "物件", "元件", "欄位", "名稱", "數值", "說明" };

    // 把所有列輸出成 CSV 文字 (Excel 用 \r\n 換行)
    public static string Write(IList<BalanceEntry> entries)
    {
        var builder = new StringBuilder();
        builder.Append(ToCsvLine(Header)).Append("\r\n");
        var fields = new List<string>(Header.Length);
        foreach (BalanceEntry entry in entries)
        {
            if (!entry.IsValid) continue;
            fields.Clear();
            fields.Add(BalanceCategorizer.DisplayName(entry.Category));
            fields.Add(entry.AssetPath);
            fields.Add(entry.ObjectPath);
            fields.Add(entry.ComponentName);
            fields.Add(entry.PropertyPath);
            fields.Add(entry.Label);
            fields.Add(entry.FormatValue());
            fields.Add(entry.Tooltip ?? "");
            builder.Append(ToCsvLine(fields)).Append("\r\n");
        }
        return builder.ToString();
    }

    // 讀 CSV，回傳 鍵 → 數值文字；依標題列找欄位，所以欄位順序被 Excel 調過也沒關係
    public static Dictionary<string, string> ReadValues(string csv)
    {
        var values = new Dictionary<string, string>();
        List<List<string>> rows = ParseRows(csv);
        if (rows.Count == 0) return values;
        List<string> header = rows[0];
        int asset = header.IndexOf("資產"), obj = header.IndexOf("物件"), component = header.IndexOf("元件");
        int field = header.IndexOf("欄位"), value = header.IndexOf("數值");
        if (asset < 0 || obj < 0 || component < 0 || field < 0 || value < 0) return values;
        int needed = System.Math.Max(System.Math.Max(asset, obj), System.Math.Max(System.Math.Max(component, field), value));
        for (int i = 1; i < rows.Count; i++)
        {
            List<string> row = rows[i];
            if (row.Count <= needed) continue;
            values[BalanceEntry.MakeKey(row[asset], row[obj], row[component], row[field])] = row[value];
        }
        return values;
    }

    // 把數值套回對應的列；回傳實際改變的數量，對不到的鍵放進 unmatched (例如物件已改名或刪除)
    public static int Apply(IList<BalanceEntry> entries, Dictionary<string, string> values, List<string> unmatched)
    {
        var byKey = new Dictionary<string, BalanceEntry>();
        foreach (BalanceEntry entry in entries) byKey[entry.Key] = entry;
        int changed = 0;
        foreach (KeyValuePair<string, string> pair in values)
        {
            BalanceEntry entry;
            if (!byKey.TryGetValue(pair.Key, out entry) || !entry.IsValid)
            {
                if (unmatched != null) unmatched.Add(pair.Key);
                continue;
            }
            double value;
            if (!double.TryParse(pair.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) continue;
            string before = entry.FormatValue();
            entry.SetValue(value);
            if (entry.FormatValue() != before) changed++;
        }
        return changed;
    }

    // 一列欄位 → CSV 一行 (不含換行)；有逗號、引號、換行的欄位加引號並把引號重複
    public static string ToCsvLine(IList<string> fields)
    {
        var builder = new StringBuilder();
        for (int i = 0; i < fields.Count; i++)
        {
            if (i > 0) builder.Append(',');
            string field = fields[i] ?? "";
            bool quote = field.IndexOf(',') >= 0 || field.IndexOf('"') >= 0 || field.IndexOf('\n') >= 0 || field.IndexOf('\r') >= 0;
            if (quote) builder.Append('"').Append(field.Replace("\"", "\"\"")).Append('"');
            else builder.Append(field);
        }
        return builder.ToString();
    }

    // CSV 文字 → 列；支援引號內的逗號、換行與 "" 跳脫，\r\n 與 \n 都可以
    public static List<List<string>> ParseRows(string csv)
    {
        var rows = new List<List<string>>();
        if (string.IsNullOrEmpty(csv)) return rows;
        if (csv[0] == '﻿') csv = csv.Substring(1);
        var row = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < csv.Length && csv[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else field.Append(c);
                continue;
            }
            if (c == '"') inQuotes = true;
            else if (c == ',') { row.Add(field.ToString()); field.Length = 0; }
            else if (c == '\r') { }
            else if (c == '\n')
            {
                row.Add(field.ToString());
                field.Length = 0;
                rows.Add(row);
                row = new List<string>();
            }
            else field.Append(c);
        }
        // 最後一行沒有換行結尾時也要收進來；檔尾的空行不算
        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row);
        }
        return rows;
    }
}
#endif
