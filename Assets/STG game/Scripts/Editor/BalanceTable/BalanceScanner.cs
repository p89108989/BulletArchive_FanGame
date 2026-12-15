#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 找出遊戲裡所有可調的數值 (int / float 序列化欄位)：prefab、設定檔 (ScriptableObject)、場景物件。
// 只看專案自己的 STG.Gameplay 元件，Unity 內建元件 (Transform、粒子…) 不列入。
public static class BalanceScanner
{
    public const string AssetRoot = "Assets/STG game/GameAssets";
    private const string GameplayAssembly = "STG.Gameplay";

    // 掃描整個專案：GameAssets 下的 prefab 與設定檔，再加上指定場景裡「不是 prefab 實例」的物件 (玩家就放在戰鬥場景裡)
    public static List<BalanceEntry> ScanProject(IEnumerable<Scene> scenes, bool includeAll)
    {
        var entries = new List<BalanceEntry>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { AssetRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) ScanHierarchy(prefab, path, includeAll, false, entries);
        }
        foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { AssetRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (asset != null) entries.AddRange(ScanAsset(asset, path, includeAll));
        }
        foreach (Scene scene in scenes)
        {
            if (!scene.IsValid() || !scene.isLoaded) continue;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                // 場景裡的 prefab 實例數值來自 prefab 本身 (上面已列)，這裡跳過避免同一數值出現兩次
                ScanHierarchy(root, scene.path, includeAll, true, entries);
            }
        }
        return entries;
    }

    // 掃描一個物件階層 (prefab 根物件或測試建立的物件)
    public static List<BalanceEntry> ScanGameObject(GameObject root, string assetPath, bool includeAll)
    {
        var entries = new List<BalanceEntry>();
        ScanHierarchy(root, assetPath, includeAll, false, entries);
        return entries;
    }

    // 掃描一個設定檔 (CharacterProfile、BossProfile…)
    public static List<BalanceEntry> ScanAsset(ScriptableObject asset, string assetPath, bool includeAll)
    {
        var entries = new List<BalanceEntry>();
        if (asset.GetType().Assembly.GetName().Name != GameplayAssembly) return entries;
        BalanceCategory category = BalanceCategorizer.Categorize(asset.GetType().Name);
        if (!includeAll && category == BalanceCategory.Cosmetic) return entries;
        CollectFields(asset, category, assetPath, asset.name, asset.GetType().Name, includeAll, entries);
        return entries;
    }

    private static void ScanHierarchy(GameObject root, string assetPath, bool includeAll, bool skipPrefabInstances, List<BalanceEntry> entries)
    {
        var typeCount = new Dictionary<System.Type, int>();
        foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
        {
            typeCount.Clear();
            string objectPath = null;
            foreach (MonoBehaviour behaviour in node.GetComponents<MonoBehaviour>())
            {
                if (behaviour == null) continue;
                System.Type type = behaviour.GetType();
                int index;
                typeCount.TryGetValue(type, out index);
                typeCount[type] = index + 1;

                if (type.Assembly.GetName().Name != GameplayAssembly) continue;
                if (skipPrefabInstances && PrefabUtility.IsPartOfPrefabInstance(behaviour)) continue;
                BalanceCategory category = BalanceCategorizer.Categorize(type.Name);
                if (!includeAll && category == BalanceCategory.Cosmetic) continue;

                if (objectPath == null) objectPath = HierarchyPath(root.transform, node);
                string componentName = index == 0 ? type.Name : type.Name + "#" + index;
                CollectFields(behaviour, category, assetPath, objectPath, componentName, includeAll, entries);
            }
        }
    }

    private static void CollectFields(Object target, BalanceCategory category, string assetPath, string objectPath,
        string componentName, bool includeAll, List<BalanceEntry> entries)
    {
        var serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            // 進入自訂結構與陣列 (例如每波的設定)，但不進字串
            enterChildren = property.propertyType == SerializedPropertyType.Generic;
            bool isNumber = property.propertyType == SerializedPropertyType.Integer || property.propertyType == SerializedPropertyType.Float;
            if (!isNumber) continue;
            string path = property.propertyPath;
            // 陣列長度不是數值平衡項目，改了會增減元素
            if (path.EndsWith(".Array.size")) continue;
            if (!includeAll && BalanceCategorizer.IsCosmeticField(path)) continue;
            entries.Add(new BalanceEntry(category, assetPath, objectPath, componentName, serializedObject, property, MakeLabel(path)));
        }
    }

    // "waves.Array.data[2].count" → "Waves[2] / Count"
    private static string MakeLabel(string propertyPath)
    {
        string[] parts = propertyPath.Replace(".Array.data[", "[").Split('.');
        var builder = new StringBuilder();
        for (int i = 0; i < parts.Length; i++)
        {
            if (i > 0) builder.Append(" / ");
            string part = parts[i];
            int bracket = part.IndexOf('[');
            if (bracket >= 0) builder.Append(ObjectNames.NicifyVariableName(part.Substring(0, bracket))).Append(part.Substring(bracket));
            else builder.Append(ObjectNames.NicifyVariableName(part));
        }
        return builder.ToString();
    }

    private static string HierarchyPath(Transform root, Transform node)
    {
        string path = node.name;
        Transform current = node;
        while (current != root && current.parent != null)
        {
            current = current.parent;
            path = current.name + "/" + path;
        }
        return path;
    }
}
#endif
