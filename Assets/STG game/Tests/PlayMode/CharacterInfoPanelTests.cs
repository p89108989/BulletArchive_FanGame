using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 選角畫面的角色資訊面板 (使用者 2026-12-11)：選角色後在另一側跳出技能影片、武器種類、射速方塊、F / Q 技能；
// Wakamo 預設上鎖：模型壓暗、面板壓黑並提示去標題畫面找解鎖方法，不能出擊
public class CharacterInfoPanelTests
{
    private const string TestUnlockId = "TEST_CH_LOCK";
    private readonly List<Object> created = new List<Object>();

    // 只有載入真實選角場景的測試會設定：結束後還原成空場景 (見 SceneSnapshot)，避免污染後面的測試
    private SceneSnapshot sceneSnapshot;

    [UnityTearDown]
    public IEnumerator RestoreScene()
    {
        if (sceneSnapshot != null) yield return sceneSnapshot.Restore();
        sceneSnapshot = null;
    }

    [TearDown]
    public void TearDown()
    {
        CharacterUnlocks.Lock(TestUnlockId);
        foreach (Object o in created)
        {
            if (o != null) Object.Destroy(o);
        }
        created.Clear();
    }

    private T Track<T>(T o) where T : Object
    {
        created.Add(o);
        return o;
    }

    private CharacterProfile CreateProfile(string id, WeaponType weapon, CharacterWeaponStats stats)
    {
        CharacterProfile profile = Track(ScriptableObject.CreateInstance<CharacterProfile>());
        TestUtil.SetField(profile, "characterId", id);
        TestUtil.SetField(profile, "weapon", stats);
        TestUtil.SetField(profile, "weaponType", weapon);
        TestUtil.SetField(profile, "burstName", "Burst");
        TestUtil.SetField(profile, "specialName", "Armor");
        TestUtil.SetField(profile, "burstDescription", "F skill text");
        TestUtil.SetField(profile, "specialDescription", "Q skill text");
        return profile;
    }

    // CreatePanel 建出來的射速 / 火力方塊
    private Image[] blocks;
    private Image[] powerBlocks;

    private static CharacterWeaponStats TokiStats() => new CharacterWeaponStats
    {
        shotMode = PlayerShotMode.Volley, shotsPerSecond = 4f, shotDamage = 3, volleyCount = 3, volleyShotInterval = 0.1f, volleyCooldown = 0.9f,
    };

    private static Text NewText(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<Text>();
    }

    private CharacterInfoPanel CreatePanel()
    {
        GameObject canvas = Track(new GameObject("Canvas", typeof(RectTransform)));
        canvas.AddComponent<Canvas>();
        GameObject root = new GameObject("InfoPanel", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        root.SetActive(false);
        CharacterInfoPanel panel = root.AddComponent<CharacterInfoPanel>();

        GameObject normal = new GameObject("Content", typeof(RectTransform));
        normal.transform.SetParent(root.transform, false);
        GameObject locked = new GameObject("Locked", typeof(RectTransform));
        locked.transform.SetParent(root.transform, false);
        GameObject placeholder = new GameObject("Placeholder", typeof(RectTransform));
        placeholder.transform.SetParent(normal.transform, false);

        blocks = new Image[5];
        for (int i = 0; i < blocks.Length; i++)
        {
            GameObject block = new GameObject("Block" + i, typeof(RectTransform));
            block.transform.SetParent(normal.transform, false);
            blocks[i] = block.AddComponent<Image>();
        }
        powerBlocks = new Image[5];
        for (int i = 0; i < powerBlocks.Length; i++)
        {
            GameObject block = new GameObject("Power" + i, typeof(RectTransform));
            block.transform.SetParent(normal.transform, false);
            powerBlocks[i] = block.AddComponent<Image>();
        }

        Button[] buttons = new Button[2];
        Text[] names = new Text[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject skill = new GameObject("Skill" + i, typeof(RectTransform));
            skill.transform.SetParent(normal.transform, false);
            skill.AddComponent<Image>();
            buttons[i] = skill.AddComponent<Button>();
            names[i] = NewText(skill.transform, "Name");
        }

        TestUtil.SetField(panel, "normalContent", normal);
        TestUtil.SetField(panel, "lockedCover", locked);
        TestUtil.SetField(panel, "placeholder", placeholder);
        TestUtil.SetField(panel, "weaponText", NewText(normal.transform, "Weapon"));
        TestUtil.SetField(panel, "rateBlocks", blocks);
        TestUtil.SetField(panel, "powerBlocks", powerBlocks);
        TestUtil.SetField(panel, "skillButtons", buttons);
        TestUtil.SetField(panel, "skillNames", names);
        TestUtil.SetField(panel, "descriptionText", NewText(normal.transform, "Description"));
        return panel;
    }

    [Test]
    public void FireRate_CountsShotsPerSecond_AndTurnsThemIntoBlocks()
    {
        Assert.AreEqual(4f, CharacterInfoPanel.EffectiveShotsPerSecond(new CharacterWeaponStats { shotMode = PlayerShotMode.FullAuto, shotsPerSecond = 4f }), 0.001f);
        Assert.AreEqual(3f / 1.1f, CharacterInfoPanel.EffectiveShotsPerSecond(TokiStats()), 0.001f, "a volley of 3 every 0.2 + 0.9 s");
        Assert.AreEqual(1.25f, CharacterInfoPanel.EffectiveShotsPerSecond(new CharacterWeaponStats { shotMode = PlayerShotMode.Magazine, shotsPerSecond = 1.25f }), 0.001f);

        Assert.AreEqual(5, CharacterInfoPanel.FireRateBlocks(4f, 0.8f, 5));
        Assert.AreEqual(3, CharacterInfoPanel.FireRateBlocks(2.73f, 0.8f, 5));
        Assert.AreEqual(5, CharacterInfoPanel.FireRateBlocks(99f, 0.8f, 5), "capped");
        Assert.AreEqual(1, CharacterInfoPanel.FireRateBlocks(0.1f, 0.8f, 5), "at least one");
        Assert.AreEqual(5, CharacterInfoPanel.FireRateBlocks(8f, 1.6f, 5), "the same rounding turns damage into power blocks");
    }

    [UnityTest]
    public IEnumerator Show_FillsInTheWeapon_FireRate_AndSkills_ThenSwitchesSkill()
    {
        CharacterInfoPanel panel = CreatePanel();
        panel.Show(CreateProfile("CH0187", WeaponType.AR, TokiStats()), false, true);
        yield return null;

        Assert.IsTrue(panel.gameObject.activeSelf);
        Assert.AreEqual("AR", panel.WeaponLabel);
        Assert.AreEqual(3, panel.LitBlocks);
        // 使用者 2026-12-11：新增火力 (每發傷害)，一樣用方塊表示
        Assert.AreEqual(2, panel.LitPowerBlocks, "3 damage a shot");
        Assert.AreEqual(blocks[0].color, powerBlocks[1].color, "lit like the fire-rate blocks");
        Assert.AreNotEqual(powerBlocks[1].color, powerBlocks[2].color, "the rest stay dim");
        Assert.AreEqual(0, panel.SelectedSkill, "F first");
        Assert.AreEqual("F skill text", panel.Description);
        Assert.IsTrue(panel.IsShowingPlaceholder, "no video recorded yet");
        Assert.IsFalse(panel.IsShowingLockedCover);

        panel.SelectSkill(1);
        Assert.AreEqual(1, panel.SelectedSkill);
        Assert.AreEqual("Q skill text", panel.Description);
    }

    [UnityTest]
    public IEnumerator Show_OppositeSideOfThePickedCharacter()
    {
        CharacterInfoPanel panel = CreatePanel();
        CharacterProfile profile = CreateProfile("CH0187", WeaponType.AR, TokiStats());
        panel.Show(profile, false, true);
        yield return null;
        RectTransform rect = (RectTransform)panel.transform;
        Assert.Greater(rect.anchorMin.x, 0.5f, "picked on the left: the panel is on the right");

        panel.Show(profile, false, false);
        yield return null;
        Assert.Less(rect.anchorMax.x, 0.6f, "picked on the right: the panel is on the left");
    }

    [UnityTest]
    public IEnumerator Show_Locked_BlacksOutTheInfo_AndShowsTheHint()
    {
        CharacterInfoPanel panel = CreatePanel();
        panel.Show(CreateProfile("CH0175", WeaponType.SR, TokiStats()), true, false);
        yield return null;
        Assert.IsTrue(panel.IsShowingLockedCover);
        Assert.IsFalse(((GameObject)TestUtil.GetField(panel, "normalContent")).activeSelf, "nothing about her yet");
    }

    private SelectableCharacter CreateCharacter(string id, string unlockId, out Renderer body)
    {
        GameObject root = Track(new GameObject("Character_" + id));
        root.SetActive(false);
        GameObject model = GameObject.CreatePrimitive(PrimitiveType.Cube);
        model.transform.SetParent(root.transform, false);
        body = model.GetComponent<Renderer>();
        SelectableCharacter character = root.AddComponent<SelectableCharacter>();
        TestUtil.SetField(character, "characterId", id);
        TestUtil.SetField(character, "unlockId", unlockId);
        root.SetActive(true);
        return character;
    }

    [UnityTest]
    public IEnumerator LockedCharacter_IsDarkened_UntilUnlocked()
    {
        SelectableCharacter character = CreateCharacter("CH9999", TestUnlockId, out Renderer body);
        yield return null;
        Assert.IsTrue(character.IsLocked);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        body.GetPropertyBlock(block);
        Assert.Less(block.GetColor("_BaseColor").r, 0.5f, "darkened");

        CharacterUnlocks.Unlock(TestUnlockId);
        yield return null;
        Assert.IsFalse(character.IsLocked);
        body.GetPropertyBlock(block);
        Assert.IsTrue(block.isEmpty, "back to normal");
    }

    [UnityTest]
    public IEnumerator Screen_PickingALockedCharacter_ShowsTheLockedPanel_AndCannotMobilize()
    {
        CharacterInfoPanel panel = CreatePanel();
        SelectableCharacter first = CreateCharacter("CH0187", "", out _);
        SelectableCharacter locked = CreateCharacter("CH9999", TestUnlockId, out _);
        GameObject screenObject = Track(new GameObject("Screen"));
        screenObject.SetActive(false);
        CharacterSelectScreen screen = screenObject.AddComponent<CharacterSelectScreen>();
        TestUtil.SetField(screen, "characters", new[] { first, locked });
        TestUtil.SetField(screen, "profiles", new[] { CreateProfile("CH0187", WeaponType.AR, TokiStats()), CreateProfile("CH9999", WeaponType.SR, TokiStats()) });
        TestUtil.SetField(screen, "infoPanel", panel);
        TestUtil.SetField(screen, "bossOptions", new[] { new CharacterSelectScreen.BossOption { bosses = new[] { Track(ScriptableObject.CreateInstance<BossProfile>()) } } });
        TestUtil.SetField(screen, "gameSceneName", "");
        screenObject.SetActive(true);
        yield return null;
        Assert.IsFalse(panel.gameObject.activeSelf, "nothing picked yet");

        screen.PickCharacter(locked);
        Assert.IsTrue(panel.IsShowingLockedCover);
        Assert.IsFalse(screen.CanMobilize, "locked characters cannot fight");

        screen.PickCharacter(first);
        Assert.IsFalse(panel.IsShowingLockedCover);
        Assert.AreEqual("AR", panel.WeaponLabel);
        Assert.IsTrue(screen.CanMobilize);
    }

    [UnityTest]
    public IEnumerator CharacterSelectScene_PickingCharacter_AutoPlaysAndLoopsSkillVideo()
    {
        sceneSnapshot = SceneSnapshot.Capture();
        UnityEngine.SceneManagement.SceneManager.LoadScene("CharacterSelect");
        yield return null;
        yield return null;

        CharacterSelectScreen screen = Object.FindFirstObjectByType<CharacterSelectScreen>();
        Assert.IsNotNull(screen, "CharacterSelectScreen must exist");
        CharacterInfoPanel panel = (CharacterInfoPanel)TestUtil.GetField(screen, "infoPanel");
        Assert.IsNotNull(panel, "CharacterInfoPanel must be wired");
        UnityEngine.Video.VideoPlayer vp = (UnityEngine.Video.VideoPlayer)TestUtil.GetField(panel, "videoPlayer");
        Assert.IsNotNull(vp, "VideoPlayer must be wired");

        string vpError = null;
        vp.errorReceived += (src, msg) => vpError = msg;

        SelectableCharacter[] chars = (SelectableCharacter[])TestUtil.GetField(screen, "characters");
        Assert.Greater(chars.Length, 0);
        screen.PickCharacter(chars[0]);

        float deadline = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < deadline && (!vp.isPlaying || vp.frame < 10))
            yield return null;

        Debug.Log($"[VideoProbe] clip={(vp.clip != null ? vp.clip.name : "null")} isPrepared={vp.isPrepared} isPlaying={vp.isPlaying} frame={vp.frame}/{vp.frameCount} time={vp.time:F2} isLooping={vp.isLooping} error='{vpError}' rt={(vp.targetTexture != null ? vp.targetTexture.name + " created=" + vp.targetTexture.IsCreated() : "null")}");

        Assert.IsNull(vpError, "VideoPlayer error: " + vpError);
        Assert.IsTrue(vp.isLooping, "VideoPlayer must loop");
        Assert.IsTrue(vp.isPlaying, "VideoPlayer must auto-play when character is picked");
        Assert.GreaterOrEqual(vp.frame, 5, "VideoPlayer must advance frames");

        // Switch to Q skill and verify it also auto-plays and advances
        panel.SelectSkill(1);
        long prevFrame = -1;
        float deadline2 = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < deadline2 && (!vp.isPlaying || vp.frame < 5))
        {
            prevFrame = vp.frame;
            yield return null;
        }
        Debug.Log($"[VideoProbe-Q] clip={(vp.clip != null ? vp.clip.name : "null")} isPrepared={vp.isPrepared} isPlaying={vp.isPlaying} frame={vp.frame}/{vp.frameCount} time={vp.time:F2} isLooping={vp.isLooping} error='{vpError}'");
        Assert.IsTrue(vp.isPlaying, "Q skill video must auto-play");
        Assert.GreaterOrEqual(vp.frame, 5, "Q skill video must advance frames");
    }
}
