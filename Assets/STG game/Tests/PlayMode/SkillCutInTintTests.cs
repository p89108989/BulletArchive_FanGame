using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

// Q 的眼部特寫依角色換配色 (Rio 紅、Toki 靛、Arisu 天藍)：線條 / 瞄準框 / 閃光換成角色色、保留原本透明度，帶子底色是深色版
public class SkillCutInTintTests
{
    [Test]
    public void SetTint_RecolorsAccents_KeepsTheirAlpha_AndDarkensTheBand()
    {
        GameObject root = new GameObject("CutIn");
        try
        {
            Image line = new GameObject("Line").AddComponent<Image>();
            line.transform.SetParent(root.transform, false);
            line.color = new Color(0.85f, 0.08f, 0.12f, 0.6f);
            Image band = new GameObject("BandBg").AddComponent<Image>();
            band.transform.SetParent(root.transform, false);
            band.color = new Color(0.12f, 0.01f, 0.03f, 0.85f);
            SkillCutIn cutIn = root.AddComponent<SkillCutIn>();
            TestUtil.SetField(cutIn, "accentGraphics", new Graphic[] { line });
            TestUtil.SetField(cutIn, "bandBackground", band);

            Color sky = new Color(0.35f, 0.78f, 1f, 1f);
            cutIn.SetTint(sky);

            Assert.AreEqual(sky.b, line.color.b, 0.001f);
            Assert.AreEqual(sky.r, line.color.r, 0.001f);
            Assert.AreEqual(0.6f, line.color.a, 0.001f, "alpha kept");
            Assert.Less(band.color.b, 0.4f, "band stays dark");
            Assert.Greater(band.color.b, band.color.r, "band picks up the tint");
            Assert.AreEqual(0.85f, band.color.a, 0.001f);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
