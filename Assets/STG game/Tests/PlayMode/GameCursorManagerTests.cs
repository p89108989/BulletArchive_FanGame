using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class GameCursorManagerTests
{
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

    [Test]
    public void CursorTextures_ExistInResources_AndAreReadable()
    {
        string[] names =
        {
            "Cursors/Cursor_MenuArrow",
            "Cursors/Cursor_Crosshair_Blue",
            "Cursors/Cursor_Crosshair_Yellow",
            "Cursors/Cursor_Crosshair_Neutral"
        };

        foreach (string n in names)
        {
            Texture2D tex = Resources.Load<Texture2D>(n);
            Assert.IsNotNull(tex, "missing cursor texture: " + n);
            Assert.IsTrue(tex.isReadable, "cursor texture must be readable: " + n);
            Assert.AreEqual(64, tex.width, n);
            Assert.AreEqual(64, tex.height, n);
        }
    }

    [UnityTest]
    public IEnumerator Cursor_SwitchesBetweenMenuArrow_AndPolarityCrosshairs()
    {
        GameObject playerGo = new GameObject("TestPlayer");
        try
        {
            GameCursorManager mgr = GameCursorManager.Instance;
            Assert.IsNotNull(mgr, "GameCursorManager should auto-bootstrap");

            // 場上尚未有玩家極性元件時 -> 選單藍色箭頭
            yield return null;
            Assert.AreEqual(GameCursorManager.CursorKind.MenuArrow, mgr.EvaluateDesiredKind());

            PlayerPolarity polarity = playerGo.AddComponent<PlayerPolarity>();
            polarity.SetPolarity(BulletPolarity.Blue);

            // 模擬場景物件綁定與刷新
            yield return null;
            Assert.AreEqual(GameCursorManager.CursorKind.CrosshairBlue, mgr.EvaluateDesiredKind());

            // 切換黃護盾 -> 黃色戰術準心
            polarity.SetPolarity(BulletPolarity.Yellow);
            yield return null;
            Assert.AreEqual(GameCursorManager.CursorKind.CrosshairYellow, mgr.EvaluateDesiredKind());

            // 護盾暫時失效 -> 中性白銀準心
            polarity.SetShieldSuppressed(true);
            yield return null;
            Assert.AreEqual(GameCursorManager.CursorKind.CrosshairNeutral, mgr.EvaluateDesiredKind());

            polarity.SetShieldSuppressed(false);
            yield return null;
            Assert.AreEqual(GameCursorManager.CursorKind.CrosshairYellow, mgr.EvaluateDesiredKind());

            // 暫停或介面鎖定 (TimeScale = 0) -> 切回藍色箭頭
            Time.timeScale = 0f;
            yield return null;
            Assert.AreEqual(GameCursorManager.CursorKind.MenuArrow, mgr.EvaluateDesiredKind());
        }
        finally
        {
            Object.Destroy(playerGo);
        }
    }

    [UnityTest]
    public IEnumerator Cursor_DimsDuringDashCooldown_AndRecoversBackToFullBrightness()
    {
        GameObject playerGo = new GameObject("TestDashPlayer");
        try
        {
            GameCursorManager mgr = GameCursorManager.Instance;
            Assert.IsNotNull(mgr);

            playerGo.AddComponent<Rigidbody>();
            playerGo.AddComponent<PlayerHealth>();
            PlayerPolarity polarity = playerGo.AddComponent<PlayerPolarity>();
            polarity.SetPolarity(BulletPolarity.Blue);
            PlayerMovement move = playerGo.AddComponent<PlayerMovement>();
            TestUtil.SetField(move, "dashCooldown", 0.35f);
            TestUtil.SetField(move, "dashDuration", 0.05f);

            yield return null;
            Assert.AreEqual(1f, mgr.CurrentDashRecovery, 0.01f, "ready before dashing");
            Assert.AreEqual(12, mgr.CurrentCooldownStep, "full brightness step when ready");

            // 觸發衝刺進入冷卻 -> 游標立刻變暗（step 下降）
            Assert.IsTrue(move.TryStartDash());
            yield return null;
            Assert.Less(mgr.CurrentDashRecovery, 0.5f, "just dashed -> recovery near 0");
            Assert.Less(mgr.CurrentCooldownStep, 12, "cursor dims immediately on dash cooldown");
            int dimmedStep = mgr.CurrentCooldownStep;

            // 冷卻進行到一半 -> 回復進度逐步上升
            yield return new WaitForSeconds(0.18f);
            Assert.Greater(mgr.CurrentCooldownStep, dimmedStep, "cursor gradually brightens as cooldown recovers");

            // 冷卻結束 -> 回到完全明亮
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(1f, mgr.CurrentDashRecovery, 0.01f);
            Assert.AreEqual(12, mgr.CurrentCooldownStep, "back to full brightness when dash ready");
        }
        finally
        {
            Object.Destroy(playerGo);
        }
    }
}
