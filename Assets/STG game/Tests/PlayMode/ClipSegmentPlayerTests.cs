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

    // 確認 Generic (legacy=false) 片段會透過 Animator + PlayableGraph 驅動，在建置版中同樣生效
    [UnityTest]
    public IEnumerator GenericClip_UsesAnimatorAndPlayableGraph_AndMovesBones()
    {
        GameObject root = new GameObject("GenericEscort");
        root.SetActive(false);
        Transform bone = new GameObject("Bone").transform;
        bone.SetParent(root.transform, false);
        AnimationClip generic = MoveUpClip();
        generic.legacy = false;
        ClipSegmentPlayer player = root.AddComponent<ClipSegmentPlayer>();
        TestUtil.SetField(player, "clip", generic);
        TestUtil.SetField(player, "startTime", 0.5f);
        TestUtil.SetField(player, "endTime", 0.8f);
        root.SetActive(true);

        Assert.IsNotNull(root.GetComponent<Animator>(), "attaches Animator for generic PlayableGraph evaluation");
        Assert.AreEqual(5f, bone.localPosition.y, 0.5f, "samples startTime immediately via PlayableGraph");
        yield return new WaitForSeconds(0.15f);
        Assert.Greater(bone.localPosition.y, 5.5f, "advances animation via PlayableGraph");

        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(root == null, "removed after endTime");
    }
}
