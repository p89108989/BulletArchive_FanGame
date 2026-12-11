using System;
using UnityEngine;

// 角色解鎖狀態 (使用者 2026-12-11：Wakamo 預設上鎖，標題畫面點她 5 次解鎖)。
// 存在 PlayerPrefs，關掉遊戲再開也保持解鎖；編輯器選單 Tools/STG/Reset Character Unlocks 可以重設
public static class CharacterUnlocks
{
    private const string Prefix = "STG.Unlocked.";

    // 某個角色剛被解鎖 (參數 = 角色 ID)
    public static event Action<string> OnUnlocked;

    public static string Key(string id) => Prefix + id;

    // 沒有解鎖條件 (ID 空白) 的角色一律可用
    public static bool IsUnlocked(string id)
    {
        return string.IsNullOrEmpty(id) || PlayerPrefs.GetInt(Key(id), 0) == 1;
    }

    public static void Unlock(string id)
    {
        if (IsUnlocked(id)) return;

        PlayerPrefs.SetInt(Key(id), 1);
        PlayerPrefs.Save();
        OnUnlocked?.Invoke(id);
    }

    public static void Lock(string id)
    {
        if (string.IsNullOrEmpty(id)) return;

        PlayerPrefs.DeleteKey(Key(id));
        PlayerPrefs.Save();
    }
}
