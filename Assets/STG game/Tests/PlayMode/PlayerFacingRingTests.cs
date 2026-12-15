using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerFacingRingTests
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int CooldownProgressId = Shader.PropertyToID("_CooldownProgress");

    private float savedTimeScale;

    [SetUp]
    public void SetUp()
    {
        savedTimeScale = Time.timeScale;
        Time.timeScale = 1f;
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = savedTimeScale;
    }

    private static PlayerFacingRing CreateRig(out GameObject root, out PlayerPolarity polarity, out PlayerMovement movement, out MeshRenderer renderer)
    {
        root = new GameObject("TestPlayer");
        root.SetActive(false);
        root.AddComponent<Rigidbody>();
        root.AddComponent<CapsuleCollider>();
        root.AddComponent<Animator>();
        root.AddComponent<PlayerHealth>();
        polarity = root.AddComponent<PlayerPolarity>();
        movement = root.AddComponent<PlayerMovement>();
        TestUtil.SetField(movement, "dashCooldown", 0.35f);
        TestUtil.SetField(movement, "dashDuration", 0.08f);

        GameObject ringGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        ringGo.name = "FacingRing";
        Object.Destroy(ringGo.GetComponent<Collider>());
        ringGo.transform.SetParent(root.transform, false);
        renderer = ringGo.GetComponent<MeshRenderer>();
        PlayerFacingRing ring = ringGo.AddComponent<PlayerFacingRing>();

        root.SetActive(true);
        return ring;
    }

    // MaterialPropertyBlock 存取顏色會經過色彩空間轉換，有極小的浮點誤差，不能用精確相等比較
    private static void AssertColorNear(Color expected, Color actual)
    {
        Assert.AreEqual(expected.r, actual.r, 0.002f, "r");
        Assert.AreEqual(expected.g, actual.g, 0.002f, "g");
        Assert.AreEqual(expected.b, actual.b, 0.002f, "b");
        Assert.AreEqual(expected.a, actual.a, 0.002f, "a");
    }

    [UnityTest]
    public IEnumerator FacingRing_FollowsShieldPolarity_AndSuppressionColor()
    {
        PlayerFacingRing ring = CreateRig(out GameObject root, out PlayerPolarity polarity, out _, out MeshRenderer renderer);
        try
        {
            yield return null;

            MaterialPropertyBlock block = new MaterialPropertyBlock();

            // 預設藍護盾 → 藍色光圈
            renderer.GetPropertyBlock(block);
            Color blue = block.GetColor(BaseColorId);
            Assert.Greater(blue.b, blue.r + 0.5f, "Blue shield shows blue ring");
            AssertColorNear(blue, ring.CurrentColor);

            // 切換黃護盾 → 黃色光圈
            polarity.SetPolarity(BulletPolarity.Yellow);
            yield return null;
            renderer.GetPropertyBlock(block);
            Color yellow = block.GetColor(BaseColorId);
            Assert.Greater(yellow.r, yellow.b + 0.5f, "Yellow shield shows yellow ring");
            Assert.Greater(yellow.g, yellow.b + 0.3f);

            // 護盾失效 → 中性白銀光圈
            polarity.SetShieldSuppressed(true);
            yield return null;
            renderer.GetPropertyBlock(block);
            Color neutral = block.GetColor(BaseColorId);
            Assert.Less(Mathf.Abs(neutral.r - neutral.b), 0.25f, "Suppressed shield shows neutral silver ring");

            // 恢復護盾 → 回到黃色光圈
            polarity.SetShieldSuppressed(false);
            yield return null;
            AssertColorNear(yellow, ring.CurrentColor);
        }
        finally
        {
            Object.Destroy(root);
        }
    }

    [UnityTest]
    public IEnumerator FacingRing_ShowsDashCooldownCountdown_AndRecoversToReady()
    {
        PlayerFacingRing ring = CreateRig(out GameObject root, out _, out PlayerMovement movement, out MeshRenderer renderer);
        try
        {
            yield return null;
            Assert.AreEqual(1f, ring.CurrentDashRecovery, 0.001f, "Ready before dash");

            Assert.IsTrue(movement.TryStartDash(), "Dash should start cleanly");
            yield return null;

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            float startProgress = block.GetFloat(CooldownProgressId);
            Assert.Less(startProgress, 0.35f, "Ring dims immediately when dash cooldown begins");
            Assert.AreEqual(startProgress, ring.CurrentDashRecovery, 0.001f);

            // 等待冷卻過半，確認進度單調遞增
            yield return new WaitForSeconds(0.18f);
            renderer.GetPropertyBlock(block);
            float midProgress = block.GetFloat(CooldownProgressId);
            Assert.Greater(midProgress, startProgress, "Cooldown progress sweeps forward over time");

            // 等待冷卻結束，確認回到 1.0 全亮狀態
            yield return new WaitForSeconds(0.28f);
            renderer.GetPropertyBlock(block);
            Assert.AreEqual(1f, block.GetFloat(CooldownProgressId), 0.001f, "Ring recovers to 1.0 when dash is ready");
            Assert.AreEqual(1f, ring.CurrentDashRecovery, 0.001f);
        }
        finally
        {
            Object.Destroy(root);
        }
    }
}
