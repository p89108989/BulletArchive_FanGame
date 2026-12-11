using System;
using UnityEngine;

// UI 介紹的一站：要亮起來的 HUD 區域與 Rio 的說明
[Serializable]
public class TutorialSpotlightStop
{
    [SerializeField, Tooltip("要亮起來的 HUD 區域 (隱藏中的會跳過)")] private RectTransform target;
    [SerializeField, TextArea, Tooltip("這一站 Rio 的說明 (玩家按一下才往下)")] private string line;

    public RectTransform Target => target;
    public string Line => line;

    public TutorialSpotlightStop(RectTransform target, string line)
    {
        this.target = target;
        this.line = line;
    }
}
