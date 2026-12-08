#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Wakamo 血條上方的子彈條：由左到右依射出順序顯示剩下的子彈 (一般 = 綠、強化 = 紅)，每射一發少一顆；
// 換彈中顯示一次裝填的空位並跟著進度填滿；不是 Wakamo (彈匣停用) 時整條隱藏
public class MagazineBarUITests
{
    private readonly List<GameObject> created = new List<GameObject>();
    private PlayerMagazine magazine;
    private MagazineBarUI bar;
    private Image[] slots;

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created) Object.Destroy(go);
        created.Clear();
    }

    private void Create(bool magazineEnabled)
    {
        GameObject player = new GameObject("Player");
        created.Add(player);
        player.SetActive(false);
        magazine = player.AddComponent<PlayerMagazine>();
        TestUtil.SetField(magazine, "shotInterval", 0.01f);
        TestUtil.SetField(magazine, "reloadTime", 1f);
        magazine.enabled = magazineEnabled;
        player.SetActive(true);

        GameObject root = new GameObject("MagazineBar", typeof(RectTransform));
        created.Add(root);
        root.SetActive(false);
        slots = new Image[8];
        for (int i = 0; i < slots.Length; i++)
        {
            GameObject slot = new GameObject("Slot" + i, typeof(RectTransform), typeof(Image));
            slot.transform.SetParent(root.transform, false);
            slots[i] = slot.GetComponent<Image>();
        }

        bar = root.AddComponent<MagazineBarUI>();
        TestUtil.SetField(bar, "magazine", magazine);
        TestUtil.SetField(bar, "slots", slots);
        root.SetActive(true);
    }

    private int VisibleSlots()
    {
        int count = 0;
        foreach (Image slot in slots) if (slot.gameObject.activeSelf) count++;
        return count;
    }

    [UnityTest]
    public IEnumerator FullMagazine_ShowsThreeGreenThenOneRed()
    {
        Create(true);
        yield return null;

        Assert.AreEqual(4, VisibleSlots());
        Color normal = (Color)TestUtil.GetField(bar, "normalColor");
        Color empowered = (Color)TestUtil.GetField(bar, "empoweredColor");
        Assert.AreEqual(normal, slots[0].color);
        Assert.AreEqual(normal, slots[2].color);
        Assert.AreEqual(empowered, slots[3].color);
    }

    [UnityTest]
    public IEnumerator EachShot_RemovesOneRound()
    {
        Create(true);
        yield return null;

        magazine.TryFire(out _);
        yield return null;

        Assert.AreEqual(3, VisibleSlots());
        Assert.AreEqual((Color)TestUtil.GetField(bar, "empoweredColor"), slots[2].color, "the red round is still last");
    }

    [UnityTest]
    public IEnumerator Reloading_ShowsEmptySlotsFillingUp()
    {
        Create(true);
        yield return null;
        for (int i = 0; i < 4; i++)
        {
            magazine.TryFire(out _);
            yield return new WaitForSeconds(0.02f);
        }

        Assert.IsTrue(magazine.IsReloading);
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(4, VisibleSlots(), "one load worth of empty slots");
        Assert.AreEqual((Color)TestUtil.GetField(bar, "emptyColor"), slots[0].color);
        Assert.That(slots[0].fillAmount, Is.InRange(0.3f, 0.8f), "fills with the reload progress");
    }

    [UnityTest]
    public IEnumerator OtherCharacters_HideTheBar()
    {
        Create(false);
        yield return null;

        Assert.IsFalse(bar.gameObject.activeSelf);
    }
}
#endif
