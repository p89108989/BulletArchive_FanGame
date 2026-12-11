using System;
using UnityEngine;

// 教學一個階段的文字：左上角的標題與目標、開始時 Rio 說的話、完成時的稱讚。
// 全部放在 Inspector 讓台詞可以直接改 (目標的「數量與順序」由程式的偵測決定，只改文字)
[Serializable]
public class TutorialLessonText
{
    [SerializeField, Tooltip("左上角的階段標題")] private string title;
    [SerializeField, Tooltip("左上角的目標 (順序固定，對應程式的偵測)")] private string[] objectives;
    [SerializeField, TextArea, Tooltip("階段開始時 Rio 依序說的話 (不擋操作，打完字自己往下)")] private string[] lines;
    [SerializeField, Tooltip("階段完成時的稱讚")] private string praise;

    public string Title => title;
    public string[] Objectives => objectives ?? Array.Empty<string>();
    public string[] Lines => lines ?? Array.Empty<string>();
    public string Praise => praise;

    public TutorialLessonText(string title, string[] objectives, string[] lines, string praise)
    {
        this.title = title;
        this.objectives = objectives;
        this.lines = lines;
        this.praise = praise;
    }
}
