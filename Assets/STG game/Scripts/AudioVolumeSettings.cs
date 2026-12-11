using System;
using UnityEngine;

// 玩家在設定面板調的三種音量 (BGM / 語音 / 特效音，0 ~ 1)，存在 PlayerPrefs 跨場景、跨次遊玩保留。
// 實際播放時乘在各聲音自己的音量上 (GameAudio、LoopingSound)，所以 Inspector 調好的相對大小不會被打亂
public static class AudioVolumeSettings
{
    private const float DefaultVolume = 1f;

    // 用快取避免每幀讀 PlayerPrefs (GameAudio 每幀要用 BGM 音量)
    private static readonly float[] cache = new float[3];
    private static readonly bool[] loaded = new bool[3];

    // 任何一種音量改變時 (已經在播的聲音要跟著調)
    public static event Action OnChanged;

    // 關閉 Domain Reload 時靜態欄位不會自動清空
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnChanged = null;
        Array.Clear(loaded, 0, loaded.Length);
    }

    public static string Key(AudioCategory category) => "STG.Volume." + category;

    public static float Get(AudioCategory category)
    {
        int index = (int)category;
        if (!loaded[index])
        {
            cache[index] = Mathf.Clamp01(PlayerPrefs.GetFloat(Key(category), DefaultVolume));
            loaded[index] = true;
        }

        return cache[index];
    }

    public static void Set(AudioCategory category, float value)
    {
        value = Mathf.Clamp01(value);
        int index = (int)category;
        cache[index] = value;
        loaded[index] = true;
        PlayerPrefs.SetFloat(Key(category), value);
        OnChanged?.Invoke();
    }
}
