using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 設定面板的三種音量 (使用者 2026-12-11)：BGM / 語音 / 特效音，存在 PlayerPrefs，
// GameAudio 和循環音效都乘上對應的設定
public class AudioVolumeSettingsTests
{
    private float music;
    private float voice;
    private float sfx;
    private GameObject looping;

    [SetUp]
    public void SetUp()
    {
        music = AudioVolumeSettings.Get(AudioCategory.Music);
        voice = AudioVolumeSettings.Get(AudioCategory.Voice);
        sfx = AudioVolumeSettings.Get(AudioCategory.Sfx);
    }

    [TearDown]
    public void TearDown()
    {
        AudioVolumeSettings.Set(AudioCategory.Music, music);
        AudioVolumeSettings.Set(AudioCategory.Voice, voice);
        AudioVolumeSettings.Set(AudioCategory.Sfx, sfx);
        GameAudio.StopMusic();
        if (looping != null) Object.Destroy(looping);
    }

    // GameAudio 的三個 AudioSource 依序是 BGM、音效、語音
    private static AudioSource Source(int index)
    {
        GameAudio audio = Object.FindAnyObjectByType<GameAudio>();
        return audio.GetComponents<AudioSource>()[index];
    }

    [Test]
    public void Volumes_AreClamped_AndRemembered()
    {
        AudioVolumeSettings.Set(AudioCategory.Voice, 1.7f);
        Assert.AreEqual(1f, AudioVolumeSettings.Get(AudioCategory.Voice));
        AudioVolumeSettings.Set(AudioCategory.Voice, 0.3f);
        Assert.AreEqual(0.3f, PlayerPrefs.GetFloat(AudioVolumeSettings.Key(AudioCategory.Voice)), 0.0001f, "saved");
        Assert.AreEqual(0.3f, AudioVolumeSettings.Get(AudioCategory.Voice), 0.0001f);
    }

    [UnityTest]
    public IEnumerator Music_FollowsTheBgmSetting()
    {
        AudioVolumeSettings.Set(AudioCategory.Music, 1f);
        GameAudio.PlayMusic(AudioClip.Create("Bgm", 44100, 1, 44100, false));
        yield return new WaitForSecondsRealtime(1f);
        float full = Source(0).volume;
        Assert.Greater(full, 0f);

        AudioVolumeSettings.Set(AudioCategory.Music, 0.5f);
        yield return null;
        Assert.AreEqual(full * 0.5f, Source(0).volume, 0.001f);
    }

    [Test]
    public void SfxAndVoice_FollowTheirOwnSettings()
    {
        AudioClip clip = AudioClip.Create("Line", 4410, 1, 44100, false);
        GameAudio.PlaySfx(clip);
        AudioVolumeSettings.Set(AudioCategory.Sfx, 1f);
        AudioVolumeSettings.Set(AudioCategory.Voice, 1f);
        float sfxFull = Source(1).volume;
        GameAudio.PlayVoice(clip, 0.8f);
        float voiceFull = Source(2).volume;

        AudioVolumeSettings.Set(AudioCategory.Sfx, 0.25f);
        Assert.AreEqual(sfxFull * 0.25f, Source(1).volume, 0.001f);
        Assert.AreEqual(voiceFull, Source(2).volume, 0.001f, "the voice slider is separate");

        AudioVolumeSettings.Set(AudioCategory.Voice, 0.5f);
        Assert.AreEqual(voiceFull * 0.5f, Source(2).volume, 0.001f, "even a line already playing");
        GameAudio.PlayVoice(clip, 0.8f);
        Assert.AreEqual(voiceFull * 0.5f, Source(2).volume, 0.001f);
    }

    // 直升機旋翼、電網、警報這類循環音效算特效音
    [UnityTest]
    public IEnumerator LoopingSounds_FollowTheSfxSetting()
    {
        AudioVolumeSettings.Set(AudioCategory.Sfx, 1f);
        looping = new GameObject("Loop");
        LoopingSound sound = looping.AddComponent<LoopingSound>();
        TestUtil.SetField(sound, "clip", AudioClip.Create("Loop", 44100, 1, 44100, false));
        TestUtil.SetField(sound, "volume", 0.4f);
        sound.SetPlaying(true);
        yield return null;
        AudioSource source = looping.GetComponent<AudioSource>();
        Assert.AreEqual(0.4f, source.volume, 0.001f);

        AudioVolumeSettings.Set(AudioCategory.Sfx, 0.5f);
        yield return null;
        Assert.AreEqual(0.2f, source.volume, 0.001f);
    }
}
