using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 播放動畫片段的一段 (例如 CH0158 無人機演出的開頭)：從 startTime 播到 endTime，播完把整個物件移除
public class ClipSegmentPlayerTests
{
    private static AnimationClip MoveUpClip()
    {
        AnimationClip clip = new AnimationClip();
        clip.SetCurve("Bone", typeof(Transform), "localPosition.y", AnimationCurve.Linear(0f, 0f, 2f, 20f));
        return clip;
    }

    [UnityTest]
    public IEnumerator PlaysTheSegment_ThenRemovesItself()
    {
        GameObject root = new GameObject("Escort");
        root.SetActive(false);
        Transform bone = new GameObject("Bone").transform;
        bone.SetParent(root.transform, false);
        ClipSegmentPlayer player = root.AddComponent<ClipSegmentPlayer>();
        TestUtil.SetField(player, "clip", MoveUpClip());
        TestUtil.SetField(player, "startTime", 1f);
        TestUtil.SetField(player, "endTime", 1.3f);
        root.SetActive(true);

        Assert.AreEqual(10f, bone.localPosition.y, 0.5f, "starts at startTime");
        yield return new WaitForSeconds(0.15f);
        Assert.Greater(bone.localPosition.y, 10.5f, "playing");

        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(root == null, "removed after endTime");
    }
}
