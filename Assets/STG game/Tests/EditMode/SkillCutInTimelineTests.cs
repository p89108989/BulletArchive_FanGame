using NUnit.Framework;

// 技能特寫的時間軸：臉部特寫帶展開 → 停留 (慢慢放大) → 淡出；淡出結束時 (= 無人機起飛) 六角形閃光擴散，閃光結束整段完成
public class SkillCutInTimelineTests
{
    private static readonly SkillCutInTimeline Timeline = new SkillCutInTimeline(0.2f, 0.6f, 0.2f, 0.4f);

    [Test]
    public void LaunchTime_IsWhenTheBandHasFadedOut()
    {
        Assert.AreEqual(1f, Timeline.LaunchTime, 0.0001f);
        Assert.AreEqual(1.4f, Timeline.TotalTime, 0.0001f);
    }

    [Test]
    public void Start_BandClosed_NoFlash()
    {
        SkillCutInTimeline.Frame frame = Timeline.Evaluate(0f);

        Assert.AreEqual(0f, frame.bandOpen, 0.0001f);
        Assert.AreEqual(0f, frame.flashAlpha, 0.0001f);
    }

    [Test]
    public void Hold_BandFullyOpen_AndZoomsIn()
    {
        SkillCutInTimeline.Frame early = Timeline.Evaluate(0.25f);
        SkillCutInTimeline.Frame late = Timeline.Evaluate(0.75f);

        Assert.AreEqual(1f, early.bandOpen, 0.0001f);
        Assert.AreEqual(1f, early.bandAlpha, 0.0001f);
        Assert.Greater(late.zoom, early.zoom);
    }

    [Test]
    public void FadeOut_BandAlphaDrops()
    {
        Assert.Less(Timeline.Evaluate(0.9f).bandAlpha, 1f);
        Assert.AreEqual(0f, Timeline.Evaluate(1f).bandAlpha, 0.0001f);
    }

    [Test]
    public void AfterLaunch_FlashExpandsAndFades()
    {
        SkillCutInTimeline.Frame start = Timeline.Evaluate(1.02f);
        SkillCutInTimeline.Frame end = Timeline.Evaluate(1.35f);

        Assert.Greater(start.flashAlpha, 0.8f);
        Assert.Greater(end.flashScale, start.flashScale);
        Assert.Less(end.flashAlpha, start.flashAlpha);
        Assert.IsFalse(end.finished);
        Assert.IsTrue(Timeline.Evaluate(1.4f).finished);
    }
}
