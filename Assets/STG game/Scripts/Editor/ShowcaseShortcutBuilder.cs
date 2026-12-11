#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 展示模式 (使用者 2026-12-11)：在戰鬥場景的 CombatPhase 物件 (跟其他 Debug 快捷鍵放一起) 加上 ShowcaseShortcut。
// 只加元件不重建其他東西，重跑不會蓋掉場景裡的設定
public static class ShowcaseShortcutBuilder
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    [MenuItem("Tools/STG/Add Showcase Shortcut")]
    public static void Build()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            if (!AddTo(scene)) return;
            EditorSceneManager.MarkSceneDirty(scene);
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
            Debug.Log("[ShowcaseShortcutBuilder] 已加入展示模式快捷鍵 (數字鍵 6)");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static bool AddTo(Scene scene)
    {
        CombatPhaseController phase = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            phase = root.GetComponentInChildren<CombatPhaseController>(true);
            if (phase != null) break;
        }
        if (phase == null)
        {
            Debug.LogError("[ShowcaseShortcutBuilder] 戰鬥場景找不到 CombatPhaseController");
            return false;
        }

        if (phase.GetComponent<ShowcaseShortcut>() == null) phase.gameObject.AddComponent<ShowcaseShortcut>();
        return true;
    }
}
#endif
