using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 程式驅動的小特效：
// FxSpriteBurst — 每組 (星星、煙團…) 在延遲後一起冒出 count 片，壽命到就收起來；全部播完後依設定停用或刪除自己。
// FxBeamDrop — 光柱從天上落到地面 (dropTime 秒觸地)，停留後變細消失
public class FxBurstTests
{
    private readonly List<Object> spawned = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in spawned)
        {
            if (o != null) Object.Destroy(o);
        }

        spawned.Clear();
    }

    private T Track<T>(T o) where T : Object
    {
        spawned.Add(o);
        return o;
    }

    private static int VisibleParts(GameObject root)
    {
        int count = 0;
        foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.gameObject.activeInHierarchy) count++;
        }

        return count;
    }

    private FxSpriteBurst CreateBurst(FxSpriteBurst.Finish finish)
    {
        GameObject go = Track(new GameObject("Burst"));
        go.SetActive(false);
        FxSpriteBurst burst = go.AddComponent<FxSpriteBurst>();
        FxEmitter stars = new FxEmitter();
        TestUtil.SetField(stars, "count", 4);
        TestUtil.SetField(stars, "delay", 0.1f);
        TestUtil.SetField(stars, "lifetime", 0.2f);
        TestUtil.SetField(burst, "emitters", new[] { stars });
        TestUtil.SetField(burst, "finish", finish);
        go.SetActive(true);
        return burst;
    }

    [UnityTest]
    public IEnumerator Burst_PartsAppearAfterTheDelay_ThenGo()
    {
        FxSpriteBurst burst = CreateBurst(FxSpriteBurst.Finish.Disable);
        yield return null;
        Assert.AreEqual(0, VisibleParts(burst.gameObject), "waiting for the delay");

        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(4, VisibleParts(burst.gameObject));

        yield return new WaitForSeconds(0.3f);
        Assert.IsFalse(burst.gameObject.activeSelf, "finished: switched off");
    }

    // 播放速度 0.5 = 整段慢一倍 (延遲、壽命都變兩倍)
    [UnityTest]
    public IEnumerator Burst_HalfSpeed_TakesTwiceAsLong()
    {
        FxSpriteBurst burst = CreateBurst(FxSpriteBurst.Finish.Disable);
        TestUtil.SetField(burst, "playbackSpeed", 0.5f);
        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(0, VisibleParts(burst.gameObject), "delay 0.1 now takes 0.2");

        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(4, VisibleParts(burst.gameObject));
    }

    [UnityTest]
    public IEnumerator Beam_HalfSpeed_FallsTwiceAsLong()
    {
        GameObject go = Track(new GameObject("Beam"));
        go.SetActive(false);
        FxBeamDrop beam = go.AddComponent<FxBeamDrop>();
        TestUtil.SetField(beam, "height", 50f);
        TestUtil.SetField(beam, "dropTime", 0.2f);
        TestUtil.SetField(beam, "playbackSpeed", 0.5f);
        go.SetActive(true);
        yield return new WaitForSeconds(0.3f);

        Assert.That(beam.BottomHeight, Is.GreaterThan(1f), "0.2s drop now takes 0.4s");
    }

    [UnityTest]
    public IEnumerator Burst_CanDestroyItselfWhenDone()
    {
        FxSpriteBurst burst = CreateBurst(FxSpriteBurst.Finish.Destroy);
        yield return new WaitForSeconds(0.5f);

        Assert.IsTrue(burst == null);
    }

    [UnityTest]
    public IEnumerator Beam_DropsToTheGround_ThenFades()
    {
        GameObject go = Track(new GameObject("Beam"));
        go.SetActive(false);
        go.transform.position = new Vector3(0f, 0f, 0f);
        FxBeamDrop beam = go.AddComponent<FxBeamDrop>();
        TestUtil.SetField(beam, "height", 50f);
        TestUtil.SetField(beam, "dropTime", 0.2f);
        TestUtil.SetField(beam, "holdTime", 0.1f);
        TestUtil.SetField(beam, "fadeTime", 0.1f);
        go.SetActive(true);
        yield return new WaitForSeconds(0.1f);

        Assert.That(beam.BottomHeight, Is.GreaterThan(1f), "still falling");

        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(0f, beam.BottomHeight, 0.01f, "touched the ground");

        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(0, VisibleParts(go));
    }
}
