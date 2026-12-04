using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// HUD 技能卡：依技能狀態顯示暗色遮罩、剩餘秒數、鎖頭
public class SkillCardUITests
{
    private GameObject player;
    private GameObject card;
    private PlayerMovement movement;

    [SetUp]
    public void SetUp()
    {
        player = new GameObject("Player");
        player.AddComponent<CapsuleCollider>();
        movement = player.AddComponent<PlayerMovement>();
        player.GetComponent<Rigidbody>().useGravity = false;
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(player);
        Object.Destroy(card);
    }

    private SkillCardUI CreateCard(SkillCardUI.SkillKind kind, out Image dim, out Image cooldown, out Text seconds, out GameObject lockIcon)
    {
        card = new GameObject("Card");
        card.SetActive(false);
        dim = new GameObject("Dim").AddComponent<Image>();
        dim.transform.SetParent(card.transform);
        cooldown = new GameObject("Cooldown").AddComponent<Image>();
        cooldown.transform.SetParent(card.transform);
        cooldown.type = Image.Type.Filled;
        seconds = new GameObject("Seconds").AddComponent<Text>();
        seconds.transform.SetParent(card.transform);
        lockIcon = new GameObject("Lock");
        lockIcon.transform.SetParent(card.transform);

        SkillCardUI ui = card.AddComponent<SkillCardUI>();
        TestUtil.SetField(ui, "kind", kind);
        TestUtil.SetField(ui, "playerMovement", movement);
        TestUtil.SetField(ui, "dimOverlay", dim.gameObject);
        TestUtil.SetField(ui, "cooldownFill", cooldown);
        TestUtil.SetField(ui, "secondsLabel", seconds);
        TestUtil.SetField(ui, "lockIcon", lockIcon);
        card.SetActive(true);
        return ui;
    }

    [UnityTest]
    public IEnumerator DashCard_ReadyIsBright()
    {
        CreateCard(SkillCardUI.SkillKind.Dash, out Image dim, out Image cooldown, out Text seconds, out _);
        yield return null;

        Assert.IsFalse(dim.gameObject.activeSelf);
        Assert.IsFalse(cooldown.gameObject.activeSelf);
        Assert.IsFalse(seconds.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator DashCard_AfterDashShowsCooldown()
    {
        CreateCard(SkillCardUI.SkillKind.Dash, out Image dim, out Image cooldown, out Text seconds, out _);
        yield return null;

        movement.TryStartDash();
        yield return null;

        // 冷卻中只顯示圓形倒數的暗色扇形；整張卡再加一層暗色會讓扇形的亮暗對比看不出來
        Assert.IsFalse(dim.gameObject.activeSelf, "only the radial wedge darkens the card while cooling down");
        Assert.IsTrue(cooldown.gameObject.activeSelf);
        Assert.Greater(cooldown.fillAmount, 0.9f, "just used: almost the whole cooldown is left");
        Assert.AreEqual(Mathf.CeilToInt(movement.DashCooldown).ToString(), seconds.text);
    }

    // 特殊技能 (無人機轟炸)：卡上顯示剩餘次數；用完變暗
    [UnityTest]
    public IEnumerator SpecialCard_ShowsTheChargesLeft_DimWhenOut()
    {
        PlayerDroneStrike strike = player.AddComponent<PlayerDroneStrike>();
        GameObject target = new GameObject("Target");
        target.AddComponent<BoxCollider>();
        target.AddComponent<EnemyHealth>();
        target.transform.position = new Vector3(10f, 0f, 0f);
        SkillCardUI ui = CreateCard(SkillCardUI.SkillKind.Special, out Image dim, out _, out _, out GameObject lockIcon);
        Text charges = new GameObject("Charges").AddComponent<Text>();
        charges.transform.SetParent(card.transform);
        TestUtil.SetField(ui, "playerDroneStrike", strike);
        TestUtil.SetField(ui, "chargesLabel", charges);
        yield return null;

        Assert.IsFalse(lockIcon.activeSelf, "unlocked");
        Assert.IsFalse(dim.gameObject.activeSelf);
        Assert.AreEqual("3", charges.text);

        strike.TryStrike();
        strike.TryStrike();
        strike.TryStrike();
        yield return null;

        Assert.AreEqual("0", charges.text);
        Assert.IsTrue(dim.gameObject.activeSelf, "out of charges");
        Object.Destroy(target);
    }

    [UnityTest]
    public IEnumerator SpecialCard_WithoutTheSkill_IsLocked()
    {
        CreateCard(SkillCardUI.SkillKind.Special, out Image dim, out _, out Text seconds, out GameObject lockIcon);
        yield return null;

        Assert.IsTrue(lockIcon.activeSelf);
        Assert.IsTrue(dim.gameObject.activeSelf);
        Assert.IsFalse(seconds.gameObject.activeSelf);
    }

    // 玩家身上有無人機轟炸，但這場選的是別的角色 (PlayerLoadout 把它停用了)：一樣上鎖
    [UnityTest]
    public IEnumerator SpecialCard_WhenTheSkillIsDisabled_IsLocked()
    {
        PlayerDroneStrike strike = player.AddComponent<PlayerDroneStrike>();
        strike.enabled = false;
        SkillCardUI ui = CreateCard(SkillCardUI.SkillKind.Special, out Image dim, out _, out _, out GameObject lockIcon);
        TestUtil.SetField(ui, "playerDroneStrike", strike);
        yield return null;

        Assert.IsTrue(lockIcon.activeSelf);
        Assert.IsTrue(dim.gameObject.activeSelf);
    }
}
