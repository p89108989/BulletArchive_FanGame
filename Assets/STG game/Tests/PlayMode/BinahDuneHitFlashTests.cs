using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 沙堆每次受擊都閃一下 (不像敵人有節流)，讓玩家能看出實際被打中的頻率；HitCount 記錄受擊次數
public class BinahDuneHitFlashTests
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private GameObject duneObject;
    private BinahDune dune;
    private Renderer body;
    private MaterialPropertyBlock block;
    private float originalBrightness;

    [SetUp]
    public void SetUp()
    {
        duneObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        duneObject.SetActive(false);
        dune = duneObject.AddComponent<BinahDune>();
        TestUtil.SetField(dune, "maxHealth", 10);
        TestUtil.SetField(dune, "flashHold", 0.03f);
        TestUtil.SetField(dune, "flashFade", 0.05f);
        body = duneObject.GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        Color original = body.sharedMaterial.GetColor(BaseColorId);
        originalBrightness = original.r + original.g + original.b;
        duneObject.SetActive(true);
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(duneObject);
    }

    private float ExtraBrightness()
    {
        body.GetPropertyBlock(block, 0);
        if (!block.HasColor(BaseColorId)) return 0f;
        Color color = block.GetColor(BaseColorId);
        return color.r + color.g + color.b - originalBrightness;
    }

    [UnityTest]
    public IEnumerator EveryHit_FlashesAndIsCounted()
    {
        yield return null;

        dune.TakeDamage(1);
        yield return null;
        Assert.Greater(ExtraBrightness(), 0.3f, "the dune lights up on the hit");

        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(0f, ExtraBrightness(), 0.01f, "back to its own colour");

        dune.TakeDamage(1);
        yield return null;
        Assert.Greater(ExtraBrightness(), 0.3f, "a second hit flashes again (no throttling)");
        Assert.AreEqual(2, dune.HitCount);
    }
}
