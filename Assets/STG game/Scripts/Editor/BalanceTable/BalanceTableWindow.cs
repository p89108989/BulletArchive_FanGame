#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 數值平衡表 (Tools/STG/數值平衡表)：把 prefab / 戰鬥場景 / 設定檔上的平衡數值集中成一張表，
// 直接在表裡改值 (寫回原物件、可 Undo)，並可匯出 / 匯入 CSV 拿去 Excel 對照。
public class BalanceTableWindow : EditorWindow
{
    private const string BattleScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const float ValueWidth = 90f;

    // 一個元件的所有數值 (表格裡的一個可摺疊區塊)
    private sealed class Group
    {
        public string Title;
        public BalanceCategory Category;
        public Object Target;
        public readonly List<BalanceEntry> Entries = new List<BalanceEntry>();
        public bool Expanded;
    }

    private readonly List<Group> groups = new List<Group>();
    private List<BalanceEntry> entries = new List<BalanceEntry>();
    private bool includeAll;
    private bool includeBattleScene = true;
    private int categoryTab;
    private string search = "";
    private Vector2 scroll;
    private bool openedBattleScene;
    private GUIStyle groupStyle;

    private static readonly string[] TabNames = { "全部", "玩家角色", "Boss", "一般敵人", "道具掉落", "其他", "視覺/音效" };
    private static readonly BalanceCategory[] TabCategories =
    {
        BalanceCategory.Other, BalanceCategory.Player, BalanceCategory.Boss, BalanceCategory.Enemy,
        BalanceCategory.Item, BalanceCategory.Other, BalanceCategory.Cosmetic
    };

    [MenuItem("Tools/STG/數值平衡表")]
    private static void Open()
    {
        BalanceTableWindow window = GetWindow<BalanceTableWindow>("數值平衡表");
        window.minSize = new Vector2(560f, 300f);
        window.Rescan();
    }

    private void OnEnable()
    {
        Undo.undoRedoPerformed += Repaint;
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= Repaint;
        CloseBattleSceneIfOpenedByUs();
    }

    private void OnGUI()
    {
        if (groupStyle == null) groupStyle = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };

        DrawToolbar();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox("遊玩中不能修改 (改的值會在停止後消失)。請先停止 Play Mode。", MessageType.Warning);
            return;
        }
        if (groups.Count > 0 && groups[0].Target == null)
        {
            EditorGUILayout.HelpBox("場景或資產已重新載入，請按「重新掃描」。", MessageType.Info);
            return;
        }
        DrawTable();
    }

    private void DrawToolbar()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            if (GUILayout.Button("重新掃描", EditorStyles.toolbarButton, GUILayout.Width(70f))) Rescan();
            EditorGUI.BeginChangeCheck();
            includeAll = GUILayout.Toggle(includeAll, new GUIContent("顯示全部", "連特效、音效、動畫、UI 的數值也列出來"), EditorStyles.toolbarButton, GUILayout.Width(70f));
            includeBattleScene = GUILayout.Toggle(includeBattleScene, new GUIContent("含戰鬥場景", "玩家角色的數值在戰鬥場景裡；勾選時會以附加方式開啟 mian game 場景"), EditorStyles.toolbarButton, GUILayout.Width(80f));
            if (EditorGUI.EndChangeCheck()) Rescan();
            search = GUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.MinWidth(120f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("全部展開", EditorStyles.toolbarButton)) SetExpanded(true);
            if (GUILayout.Button("全部收合", EditorStyles.toolbarButton)) SetExpanded(false);
            if (GUILayout.Button("匯出 CSV", EditorStyles.toolbarButton)) ExportCsv();
            if (GUILayout.Button("匯入 CSV", EditorStyles.toolbarButton)) ImportCsv();
            if (GUILayout.Button("儲存", EditorStyles.toolbarButton, GUILayout.Width(50f))) SaveAll();
        }
        categoryTab = GUILayout.Toolbar(categoryTab, TabNames);
    }

    private void DrawTable()
    {
        bool searching = !string.IsNullOrEmpty(search);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (Group group in groups)
        {
            if (!PassesTab(group.Category)) continue;
            bool titleMatches = !searching || Contains(group.Title, search);
            if (searching && !titleMatches && !group.Entries.Exists(e => Contains(e.Label, search) || Contains(e.Tooltip, search))) continue;

            bool shown;
            using (new EditorGUILayout.HorizontalScope())
            {
                string header = "[" + BalanceCategorizer.DisplayName(group.Category) + "] " + group.Title + "  (" + group.Entries.Count + ")";
                // 搜尋時符合的區塊一律展開，不改變使用者原本的展開狀態
                shown = EditorGUILayout.Foldout(group.Expanded || searching, header, true, groupStyle);
                if (!searching) group.Expanded = shown;
                if (GUILayout.Button("定位", EditorStyles.miniButton, GUILayout.Width(40f))) Ping(group.Target);
            }
            if (!shown) continue;

            EditorGUI.indentLevel++;
            foreach (BalanceEntry entry in group.Entries)
            {
                if (searching && !titleMatches && !Contains(entry.Label, search) && !Contains(entry.Tooltip, search)) continue;
                DrawRow(entry);
            }
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndScrollView();
    }

    private void DrawRow(BalanceEntry entry)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(new GUIContent(entry.Label, entry.Tooltip), GUILayout.MinWidth(160f));
            EditorGUI.BeginChangeCheck();
            double value = entry.GetValue();
            double newValue = entry.IsInteger
                ? EditorGUILayout.DelayedIntField((int)value, GUILayout.Width(ValueWidth))
                : EditorGUILayout.DelayedFloatField((float)value, GUILayout.Width(ValueWidth));
            if (EditorGUI.EndChangeCheck()) entry.SetValue(newValue);
            GUILayout.Label(entry.Tooltip ?? "", EditorStyles.miniLabel, GUILayout.MinWidth(80f));
        }
    }

    // 重新找出所有數值並依「物件 + 元件」分組；保留原本展開的區塊
    private void Rescan()
    {
        var expanded = new HashSet<string>();
        foreach (Group group in groups) if (group.Expanded) expanded.Add(group.Title);

        var scenes = new List<Scene>();
        if (includeBattleScene) scenes.Add(EnsureBattleSceneLoaded());
        else CloseBattleSceneIfOpenedByUs();

        entries = BalanceScanner.ScanProject(scenes, includeAll);
        groups.Clear();
        var byTitle = new Dictionary<string, Group>();
        foreach (BalanceEntry entry in entries)
        {
            string title = Path.GetFileNameWithoutExtension(entry.AssetPath) + " › " + entry.ObjectPath + " › " + entry.ComponentName;
            Group group;
            if (!byTitle.TryGetValue(title, out group))
            {
                group = new Group { Title = title, Category = entry.Category, Target = entry.Target, Expanded = expanded.Contains(title) };
                byTitle.Add(title, group);
                groups.Add(group);
            }
            group.Entries.Add(entry);
        }
        groups.Sort((a, b) => a.Category != b.Category ? a.Category.CompareTo(b.Category) : string.CompareOrdinal(a.Title, b.Title));
        Repaint();
    }

    private Scene EnsureBattleSceneLoaded()
    {
        Scene scene = SceneManager.GetSceneByPath(BattleScenePath);
        if (scene.IsValid() && scene.isLoaded) return scene;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return scene;
        openedBattleScene = true;
        return EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Additive);
    }

    // 視窗自己附加開啟的戰鬥場景，關視窗時收掉 (有改動就先問要不要存)
    private void CloseBattleSceneIfOpenedByUs()
    {
        if (!openedBattleScene) return;
        openedBattleScene = false;
        Scene scene = SceneManager.GetSceneByPath(BattleScenePath);
        if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (scene.isDirty && EditorUtility.DisplayDialog("數值平衡表", "戰鬥場景的數值有修改，要儲存嗎？", "儲存", "不儲存"))
        {
            EditorSceneManager.SaveScene(scene);
        }
        if (SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
    }

    private void SaveAll()
    {
        AssetDatabase.SaveAssets();
        Scene scene = SceneManager.GetSceneByPath(BattleScenePath);
        if (scene.IsValid() && scene.isLoaded && scene.isDirty) EditorSceneManager.SaveScene(scene);
        ShowNotification(new GUIContent("已儲存"));
    }

    private void ExportCsv()
    {
        string path = EditorUtility.SaveFilePanel("匯出數值平衡表", "", "BalanceTable.csv", "csv");
        if (string.IsNullOrEmpty(path)) return;
        // 加 BOM，Excel 才會用 UTF-8 正確顯示中文
        File.WriteAllText(path, BalanceCsv.Write(entries), new UTF8Encoding(true));
        ShowNotification(new GUIContent("已匯出 " + entries.Count + " 個數值"));
    }

    private void ImportCsv()
    {
        string path = EditorUtility.OpenFilePanel("匯入數值平衡表", "", "csv");
        if (string.IsNullOrEmpty(path)) return;
        Dictionary<string, string> values = BalanceCsv.ReadValues(File.ReadAllText(path, Encoding.UTF8));
        var unmatched = new List<string>();
        Undo.IncrementCurrentGroup();
        int changed = BalanceCsv.Apply(entries, values, unmatched);
        Undo.SetCurrentGroupName("匯入數值平衡表");
        string message = "改變了 " + changed + " 個數值。";
        if (unmatched.Count > 0) message += "\n有 " + unmatched.Count + " 列對不到 (物件可能已改名或刪除)，例如：\n" + unmatched[0];
        message += "\n\n確認沒問題後請按「儲存」。";
        EditorUtility.DisplayDialog("匯入完成", message, "OK");
        Repaint();
    }

    private bool PassesTab(BalanceCategory category)
    {
        if (categoryTab == 0) return true;
        return category == TabCategories[categoryTab];
    }

    private void SetExpanded(bool value)
    {
        foreach (Group group in groups) group.Expanded = value;
    }

    private static void Ping(Object target)
    {
        if (target == null) return;
        Component component = target as Component;
        Object pingTarget = component != null && EditorUtility.IsPersistent(component)
            ? AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(component))
            : component != null ? component.gameObject : target;
        EditorGUIUtility.PingObject(pingTarget);
        Selection.activeObject = component != null ? component.gameObject : target;
    }

    private static bool Contains(string text, string keyword)
    {
        return !string.IsNullOrEmpty(text) && text.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
#endif
