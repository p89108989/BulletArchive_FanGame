using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// HUD 依選到的角色換圖：左下頭像 (與對話框頭像)、F / Q 技能卡的圖示與名稱；
// 設定檔還沒填的圖保留 HUD 原本的 (美術之後補)
public class CharacterHudViewTests
{
    private GameObject hud;
    private CharacterProfile profile;
    private Sprite oldSprite;
    private Sprite newSprite;

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(hud);
        Object.Destroy(profile);
        Object.Destroy(oldSprite);
        Object.Destroy(newSprite);
    }

    private static Sprite CreateSprite(string name)
    {
        Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
        sprite.name = name;
        return sprite;
    }

    private Image AddImage(string name)
    {
        Image image = new GameObject(name).AddComponent<Image>();
        image.transform.SetParent(hud.transform);
        image.sprite = oldSprite;
        return image;
    }

    private Text AddText(string name)
    {
        Text text = new GameObject(name).AddComponent<Text>();
        text.transform.SetParent(hud.transform);
        text.text = "old";
        return text;
    }

    [UnityTest]
    public IEnumerator Apply_ReplacesPortraitAndSkillArt_KeepsWhatTheProfileLeavesEmpty()
    {
        oldSprite = CreateSprite("old");
        newSprite = CreateSprite("new");
        profile = ScriptableObject.CreateInstance<CharacterProfile>();
        TestUtil.SetField(profile, "portrait", newSprite);
        TestUtil.SetField(profile, "burstIcon", newSprite);
        TestUtil.SetField(profile, "burstName", "Burst");
        TestUtil.SetField(profile, "specialIcon", null);
        TestUtil.SetField(profile, "specialName", "");

        hud = new GameObject("HUD");
        hud.SetActive(false);
        Image portrait = AddImage("Portrait");
        Image dialogPortrait = AddImage("DialogPortrait");
        Image burstIcon = AddImage("BurstIcon");
        Image specialIcon = AddImage("SpecialIcon");
        Text burstName = AddText("BurstName");
        Text specialName = AddText("SpecialName");
        CharacterHudView view = hud.AddComponent<CharacterHudView>();
        TestUtil.SetField(view, "portraits", new[] { portrait, dialogPortrait });
        TestUtil.SetField(view, "burstIcon", burstIcon);
        TestUtil.SetField(view, "burstName", burstName);
        TestUtil.SetField(view, "specialIcon", specialIcon);
        TestUtil.SetField(view, "specialName", specialName);
        hud.SetActive(true);

        view.Apply(profile);
        yield return null;

        Assert.AreSame(newSprite, portrait.sprite);
        Assert.AreSame(newSprite, dialogPortrait.sprite);
        Assert.AreSame(newSprite, burstIcon.sprite);
        Assert.AreEqual("Burst", burstName.text);
        Assert.AreSame(oldSprite, specialIcon.sprite, "no Q art yet: keep the old icon");
        Assert.AreEqual("old", specialName.text);
    }

    [UnityTest]
    public IEnumerator Apply_GivesTheSkillDialogTheCharactersBurstLine_KeepsItWhenEmpty()
    {
        profile = ScriptableObject.CreateInstance<CharacterProfile>();
        TestUtil.SetField(profile, "burstLine", "時，出動。");

        hud = new GameObject("HUD");
        hud.SetActive(false);
        GameObject dialogObject = new GameObject("SkillDialog");
        dialogObject.transform.SetParent(hud.transform);
        SkillDialogUI dialog = dialogObject.AddComponent<SkillDialogUI>();
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(dialog.transform);
        TestUtil.SetField(dialog, "panel", panel);
        CharacterHudView view = hud.AddComponent<CharacterHudView>();
        TestUtil.SetField(view, "skillDialog", dialog);
        hud.SetActive(true);
        yield return null;

        view.Apply(profile);
        Assert.AreEqual("時，出動。", dialog.BurstLine);

        TestUtil.SetField(profile, "burstLine", "");
        view.Apply(profile);
        Assert.AreEqual("時，出動。", dialog.BurstLine, "empty line in the profile keeps the current one");
    }
}
