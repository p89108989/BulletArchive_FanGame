using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 使用者 2026-12-11：標題畫面點 Wakamo 5 次解鎖 (每次點有語音 + 閃一下)，第 5 次播解鎖演出：
// 壓黑 → UNLOCK → 兩條白線 → 頭像 + 六角形閃光 → 下方「點擊任一處關閉」；解鎖永久保存
public class WakamoUnlockTests
{
    private const string TestUnlockId = "TEST_WAKAMO_UNLOCK";
    private readonly List<Object> created = new List<Object>();
    private readonly List<AudioClip> played = new List<AudioClip>();

    [SetUp]
    public void SetUp()
    {
        CharacterUnlocks.Lock(TestUnlockId);
        played.Clear();
        GameAudio.OnSfxPlayed += Record;
    }

    [TearDown]
    public void TearDown()
    {
        GameAudio.OnSfxPlayed -= Record;
        CharacterUnlocks.Lock(TestUnlockId);
        foreach (Object o in created)
        {
            if (o != null) Object.Destroy(o);
        }
        created.Clear();
    }

    private void Record(AudioClip clip) => played.Add(clip);

    private T Track<T>(T o) where T : Object
    {
        created.Add(o);
        return o;
    }

    [Test]
    public void Unlocks_ArePermanent_UntilReset()
    {
        Assert.IsFalse(CharacterUnlocks.IsUnlocked(TestUnlockId));
        Assert.IsTrue(CharacterUnlocks.IsUnlocked(""), "no requirement = always available");
        string heard = null;
        System.Action<string> listener = id => heard = id;
        CharacterUnlocks.OnUnlocked += listener;
        try
        {
            CharacterUnlocks.Unlock(TestUnlockId);
        }
        finally
        {
            CharacterUnlocks.OnUnlocked -= listener;
        }
        Assert.AreEqual(TestUnlockId, heard);
        Assert.IsTrue(CharacterUnlocks.IsUnlocked(TestUnlockId));
        Assert.AreEqual(1, PlayerPrefs.GetInt(CharacterUnlocks.Key(TestUnlockId)), "saved");
        CharacterUnlocks.Lock(TestUnlockId);
        Assert.IsFalse(CharacterUnlocks.IsUnlocked(TestUnlockId));
    }

    private UnlockCelebration CreateCelebration()
    {
        GameObject root = Track(new GameObject("UnlockCelebration", typeof(RectTransform)));
        root.AddComponent<Canvas>();
        UnlockCelebration celebration = root.AddComponent<UnlockCelebration>();
        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(root.transform, false);
        content.SetActive(false);
        GameObject hint = new GameObject("Hint", typeof(RectTransform));
        hint.transform.SetParent(content.transform, false);
        TestUtil.SetField(celebration, "content", content);
        TestUtil.SetField(celebration, "hint", hint.AddComponent<Text>());
        TestUtil.SetField(celebration, "playbackSpeed", 10f);
        return celebration;
    }

    [UnityTest]
    public IEnumerator Celebration_PlaysThrough_ThenAnyClickCloses()
    {
        UnlockCelebration celebration = CreateCelebration();
        yield return null;
        Assert.IsFalse(celebration.IsShowing);

        bool closed = false;
        celebration.OnClosed += () => closed = true;
        celebration.Play(null);
        Assert.IsTrue(celebration.IsShowing);
        Assert.IsFalse(celebration.IsReady, "still animating");
        celebration.RequestClose();
        Assert.IsTrue(celebration.IsShowing, "cannot skip before the hint shows");

        float deadline = Time.realtimeSinceStartup + 2f;
        while (!celebration.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(celebration.IsReady);
        Assert.Greater(((Text)TestUtil.GetField(celebration, "hint")).color.a, 0.5f, "「點擊任一處關閉」");

        celebration.RequestClose();
        deadline = Time.realtimeSinceStartup + 2f;
        while (celebration.IsShowing && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsFalse(celebration.IsShowing);
        Assert.IsTrue(closed);
    }

    private static AudioClip[] Monologs()
    {
        AudioClip[] clips = new AudioClip[5];
        for (int i = 0; i < clips.Length; i++) clips[i] = AudioClip.Create("Monolog" + (i + 1), 441, 1, 44100, false);
        return clips;
    }

    private TitleWakamoUnlock CreateTitleWakamo(UnlockCelebration celebration, AudioClip[] voices)
    {
        GameObject wakamo = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        wakamo.SetActive(false);
        TitleWakamoUnlock unlock = wakamo.AddComponent<TitleWakamoUnlock>();
        TestUtil.SetField(unlock, "characterId", TestUnlockId);
        SoundEffect[] sounds = new SoundEffect[voices.Length];
        for (int i = 0; i < voices.Length; i++) sounds[i] = new SoundEffect(voices[i], 1f);
        TestUtil.SetField(unlock, "clickVoices", sounds);
        TestUtil.SetField(unlock, "celebration", celebration);
        wakamo.SetActive(true);
        return unlock;
    }

    [UnityTest]
    public IEnumerator TitleWakamo_FifthClickUnlocks_EachClickTalksAndFlashes()
    {
        UnlockCelebration celebration = CreateCelebration();
        AudioClip[] voices = Monologs();
        TitleWakamoUnlock unlock = CreateTitleWakamo(celebration, voices);
        yield return null;

        for (int i = 0; i < 4; i++) unlock.RegisterClick();
        CollectionAssert.AreEqual(new[] { voices[0], voices[1], voices[2], voices[3] }, played, "monolog 1, 2, 3, 4 in order");
        Assert.IsTrue(unlock.IsFlashing, "and flashes");
        Assert.IsFalse(CharacterUnlocks.IsUnlocked(TestUnlockId));
        Assert.IsFalse(celebration.IsShowing);

        unlock.RegisterClick();
        Assert.AreEqual(voices[4], played[4], "monolog 5 on the fifth");
        Assert.IsTrue(CharacterUnlocks.IsUnlocked(TestUnlockId));
        Assert.IsTrue(celebration.IsShowing, "UNLOCK!");
    }

    [UnityTest]
    public IEnumerator TitleWakamo_AlreadyUnlocked_OnlyTalks()
    {
        CharacterUnlocks.Unlock(TestUnlockId);
        UnlockCelebration celebration = CreateCelebration();
        AudioClip[] voices = Monologs();
        TitleWakamoUnlock unlock = CreateTitleWakamo(celebration, voices);
        yield return null;

        for (int i = 0; i < 6; i++) unlock.RegisterClick();
        Assert.AreEqual(6, played.Count, "a line every click");
        Assert.AreEqual(voices[0], played[5], "loops back to monolog 1");
        Assert.IsFalse(celebration.IsShowing, "no second celebration");
    }
}
