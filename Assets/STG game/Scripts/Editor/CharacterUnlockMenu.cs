#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// 測試解鎖流程用：把 Wakamo 重新上鎖，不必手動清 PlayerPrefs。
// (原本在 CharacterInfoPanelBuilder 裡，2026-12-15 包體整理刪除一次性 builder 時抽出來保留)
public static class CharacterUnlockMenu
{
    private const string LockedCharacterId = "CH0175";

    // 讓 Wakamo 回到未解鎖狀態，方便重測標題畫面的解鎖演出
    [MenuItem("Tools/STG/Reset Character Unlocks")]
    private static void ResetUnlocks()
    {
        CharacterUnlocks.Lock(LockedCharacterId);
        Debug.Log("[CharacterUnlockMenu] Wakamo 已重新上鎖");
    }
}
#endif
