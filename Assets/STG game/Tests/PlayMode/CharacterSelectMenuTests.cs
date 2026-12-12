using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 選角畫面左上角的齒輪 (使用者 2026-12-11)：點開下拉選單 → 返回大廳 (標題) / 設定；點選單外面收起來
public class CharacterSelectMenuTests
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

    private CharacterSelectMenu CreateMenu(SettingsPanel settings, out Button gear, out GameObject dropdown, out Button lobby, out Button settingsButton, out Button outside)
    {
        GameObject root = new GameObject("Menu", typeof(RectTransform));
        spawned.Add(root);
        root.SetActive(false);
        gear = SettingsPanelTests.NewButton("Gear", root.transform);
        dropdown = new GameObject("Dropdown", typeof(RectTransform));
        dropdown.transform.SetParent(root.transform, false);
        outside = SettingsPanelTests.NewButton("Blocker", dropdown.transform);
        lobby = SettingsPanelTests.NewButton("Lobby", dropdown.transform);
        settingsButton = SettingsPanelTests.NewButton("Settings", dropdown.transform);
        CharacterSelectMenu menu = root.AddComponent<CharacterSelectMenu>();
        TestUtil.SetField(menu, "gearButton", gear);
        TestUtil.SetField(menu, "dropdown", dropdown);
        TestUtil.SetField(menu, "closeArea", outside);
        TestUtil.SetField(menu, "lobbyButton", lobby);
        TestUtil.SetField(menu, "settingsButton", settingsButton);
        TestUtil.SetField(menu, "settingsPanel", settings);
        TestUtil.SetField(menu, "lobbySceneName", "");
        root.SetActive(true);
        return menu;
    }

    [UnityTest]
    public IEnumerator Gear_TogglesTheDropdown_ClickingOutsideClosesIt()
    {
        CreateMenu(null, out Button gear, out GameObject dropdown, out _, out _, out Button outside);
        yield return null;
        Assert.IsFalse(dropdown.activeSelf, "closed at first");

        gear.onClick.Invoke();
        Assert.IsTrue(dropdown.activeSelf);
        gear.onClick.Invoke();
        Assert.IsFalse(dropdown.activeSelf);

        gear.onClick.Invoke();
        outside.onClick.Invoke();
        Assert.IsFalse(dropdown.activeSelf);
    }

    [UnityTest]
    public IEnumerator Settings_OpensThePanel_AndFoldsTheDropdown()
    {
        SettingsPanel settings = SettingsPanelTests.CreatePanel(spawned, out GameObject body, out _, out _);
        CreateMenu(settings, out Button gear, out GameObject dropdown, out _, out Button settingsButton, out _);
        yield return null;

        gear.onClick.Invoke();
        settingsButton.onClick.Invoke();

        Assert.IsTrue(body.activeSelf);
        Assert.IsFalse(dropdown.activeSelf);
    }

    [UnityTest]
    public IEnumerator Lobby_AsksToGoBackToTheTitle()
    {
        CharacterSelectMenu menu = CreateMenu(null, out Button gear, out _, out Button lobby, out _, out _);
        int requests = 0;
        menu.OnLobbyRequested += () => requests++;
        yield return null;

        gear.onClick.Invoke();
        lobby.onClick.Invoke();

        Assert.AreEqual(1, requests);
    }

    [UnityTest]
    public IEnumerator Escape_TogglesDropdown_AndClosesSettingsFirst()
    {
        SettingsPanel settings = SettingsPanelTests.CreatePanel(spawned, out GameObject body, out _, out _);
        CharacterSelectMenu menu = CreateMenu(settings, out _, out GameObject dropdown, out _, out Button settingsButton, out _);
        yield return null;
        Assert.IsFalse(dropdown.activeSelf);

        menu.HandleEscape();
        Assert.IsTrue(dropdown.activeSelf, "Esc opens gear menu");

        settingsButton.onClick.Invoke();
        Assert.IsTrue(body.activeSelf);
        Assert.IsFalse(dropdown.activeSelf);

        menu.HandleEscape();
        Assert.IsFalse(body.activeSelf, "Esc closes settings first");
        Assert.IsFalse(dropdown.activeSelf);

        menu.HandleEscape();
        Assert.IsTrue(dropdown.activeSelf);
        menu.HandleEscape();
        Assert.IsFalse(dropdown.activeSelf, "Esc closes gear menu");
    }
}
