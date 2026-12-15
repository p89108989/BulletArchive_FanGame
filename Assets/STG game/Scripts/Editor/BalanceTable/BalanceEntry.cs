#if UNITY_EDITOR
using System.Globalization;
using UnityEditor;
using UnityEngine;

// 平衡表的一列：指向某個 prefab / 場景物件 / 設定檔上的一個數值欄位，讀寫都經過 SerializedObject (支援 Undo、標記 dirty)
public sealed class BalanceEntry
{
    public BalanceCategory Category { get; private set; }
    // prefab / 設定檔 / 場景的資產路徑
    public string AssetPath { get; private set; }
    // 從根物件開始的階層路徑 (Turret/Body)
    public string ObjectPath { get; private set; }
    // 元件類別名稱；同一物件上有多個同類元件時加 #序號
    public string ComponentName { get; private set; }
    public string PropertyPath { get; private set; }
    public string Label { get; private set; }
    public string Tooltip { get; private set; }
    public bool IsInteger { get; private set; }
    public Object Target { get; private set; }
    // CSV 匯入時用來對應的唯一鍵
    public string Key { get; private set; }

    private readonly SerializedObject serializedObject;

    public BalanceEntry(BalanceCategory category, string assetPath, string objectPath, string componentName,
        SerializedObject serializedObject, SerializedProperty property, string label)
    {
        Category = category;
        AssetPath = assetPath;
        ObjectPath = objectPath;
        ComponentName = componentName;
        PropertyPath = property.propertyPath;
        Label = label;
        Tooltip = property.tooltip;
        IsInteger = property.propertyType == SerializedPropertyType.Integer;
        Target = serializedObject.targetObject;
        Key = MakeKey(assetPath, objectPath, componentName, PropertyPath);
        this.serializedObject = serializedObject;
    }

    public static string MakeKey(string assetPath, string objectPath, string componentName, string propertyPath)
    {
        return assetPath + "|" + objectPath + "|" + componentName + "|" + propertyPath;
    }

    // 目標物件被刪掉 (例如重新載入場景) 後這列就失效，需要重新掃描
    public bool IsValid => Target != null;

    public double GetValue()
    {
        SerializedProperty property = Find();
        if (property == null) return 0;
        return IsInteger ? property.intValue : property.floatValue;
    }

    // 寫回原物件；整數欄位四捨五入
    public void SetValue(double value)
    {
        SerializedProperty property = Find();
        if (property == null) return;
        if (IsInteger) property.intValue = (int)System.Math.Round(value);
        else property.floatValue = (float)value;
        serializedObject.ApplyModifiedProperties();
    }

    // 用欄位原本的精度輸出 (float 0.1 → "0.1"，不會變成 0.100000001)
    public string FormatValue()
    {
        SerializedProperty property = Find();
        if (property == null) return "";
        return IsInteger
            ? property.intValue.ToString(CultureInfo.InvariantCulture)
            : property.floatValue.ToString("R", CultureInfo.InvariantCulture);
    }

    private SerializedProperty Find()
    {
        if (!IsValid) return null;
        serializedObject.Update();
        return serializedObject.FindProperty(PropertyPath);
    }
}
#endif
