using UnityEngine;

// 技能特寫的時間軸 (純計算，SkillCutIn 每幀拿目前時間換算外觀)：
// 臉部特寫帶展開 (openTime) → 停留並慢慢放大 (holdTime) → 淡出 (closeTime)；
// 淡出結束 = LaunchTime (無人機起飛)，同時六角形閃光擴散淡出 (flashTime)，結束 = TotalTime
public readonly struct SkillCutInTimeline
{
    public struct Frame
    {
        // 特寫帶的展開程度 (0 = 一條線，1 = 全高)
        public float bandOpen;
        public float bandAlpha;
        // 臉部的放大倍率 (從 1 慢慢變大)
        public float zoom;
        public float flashScale;
        public float flashAlpha;
        public bool finished;
    }

    private const float ZoomAmount = 0.15f;
    private const float FlashStartScale = 0.3f;
    private const float FlashEndScale = 3f;

    private readonly float openTime;
    private readonly float holdTime;
    private readonly float closeTime;
    private readonly float flashTime;

    public SkillCutInTimeline(float openTime, float holdTime, float closeTime, float flashTime)
    {
        this.openTime = Mathf.Max(0.0001f, openTime);
        this.holdTime = Mathf.Max(0f, holdTime);
        this.closeTime = Mathf.Max(0.0001f, closeTime);
        this.flashTime = Mathf.Max(0.0001f, flashTime);
    }

    public float LaunchTime => openTime + holdTime + closeTime;
    public float TotalTime => LaunchTime + flashTime;

    public Frame Evaluate(float time)
    {
        Frame frame = new Frame { zoom = 1f + ZoomAmount * Mathf.Clamp01(time / LaunchTime), finished = time >= TotalTime };
        if (time < openTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, time / openTime);
            frame.bandOpen = t;
            frame.bandAlpha = t;
        }
        else if (time < LaunchTime)
        {
            frame.bandOpen = 1f;
            frame.bandAlpha = 1f - Mathf.Clamp01((time - openTime - holdTime) / closeTime);
        }

        if (time < LaunchTime || frame.finished) return frame;

        float flash = (time - LaunchTime) / flashTime;
        frame.flashScale = Mathf.Lerp(FlashStartScale, FlashEndScale, 1f - (1f - flash) * (1f - flash));
        frame.flashAlpha = 1f - flash * flash;
        return frame;
    }
}
