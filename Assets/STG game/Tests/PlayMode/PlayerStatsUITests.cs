using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 使用者 2026-12-10：玩家的 buff / debuff 放在血條旁邊，只有數值有變化的才顯示圖示 (buff = 上升箭頭、debuff = 下降箭頭)，不顯示數字
public class PlayerStatsUITests
{
    private GameObject player;
    private GameObject panel;

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(player);
        Object.Destroy(panel);
    }

    private static Sprite NewSprite(string name)
    {
        Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.zero);
        sprite.name = name;
        return sprite;
    }

    [UnityTest]
    public IEnumerator OnlyChangedStats_ShowAnIcon_WithTheArrowVersion()
    {
        player = new GameObject("Player");
        PlayerStatModifiers stats = player.AddComponent<PlayerStatModifiers>();

        panel = new GameObject("Stats");
        panel.SetActive(false);
        PlayerStatsUI ui = panel.AddComponent<PlayerStatsUI>();
        Image[] icons = new Image[3];
        Sprite[] up = new Sprite[3];
        Sprite[] down = new Sprite[3];
        for (int i = 0; i < 3; i++)
        {
            icons[i] = new GameObject("Icon" + i).AddComponent<Image>();
            icons[i].transform.SetParent(panel.transform);
            up[i] = NewSprite("Up" + i);
            down[i] = NewSprite("Down" + i);
        }
        TestUtil.SetField(ui, "stats", stats);
        TestUtil.SetField(ui, "icons", icons);
        TestUtil.SetField(ui, "buffIcons", up);
        TestUtil.SetField(ui, "debuffIcons", down);
        panel.SetActive(true);
        yield return null;

        // 順序跟 PlayerStatKind 一樣：射速、移速、傷害
        foreach (Image icon in icons) Assert.IsFalse(icon.gameObject.activeSelf, "nothing shown without an effect");

        stats.Apply(PlayerStatKind.Damage, true);
        Assert.IsTrue(icons[(int)PlayerStatKind.Damage].gameObject.activeSelf);
        Assert.AreEqual(up[(int)PlayerStatKind.Damage], icons[(int)PlayerStatKind.Damage].sprite);
        Assert.IsFalse(icons[(int)PlayerStatKind.MoveSpeed].gameObject.activeSelf);

        stats.Apply(PlayerStatKind.MoveSpeed, false);
        Assert.IsTrue(icons[(int)PlayerStatKind.MoveSpeed].gameObject.activeSelf);
        Assert.AreEqual(down[(int)PlayerStatKind.MoveSpeed], icons[(int)PlayerStatKind.MoveSpeed].sprite);
        Assert.IsFalse(icons[(int)PlayerStatKind.FireRate].gameObject.activeSelf);
        Assert.AreEqual(0, panel.GetComponentsInChildren<Text>(true).Length, "no numbers");

        stats.ClearAll();
        foreach (Image icon in icons) Assert.IsFalse(icon.gameObject.activeSelf);
    }
}
