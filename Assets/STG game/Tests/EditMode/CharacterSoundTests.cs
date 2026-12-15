using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 角色專屬音效：每種子彈用各自的槍聲 (Toki 裝甲機槍是持續循環，不在這裡)；
// 戰鬥場景與語音資產接上使用者指定的 BA 音檔 (2026-12-05)
public class CharacterSoundTests
{
    private const string VoiceFolder = "Assets/STG game/GameAssets/Audio/Voices/Voice_";

    [Test]
    public void VoiceSet_PicksTheShotSoundByKind()
    {
        CharacterVoiceSet set = ScriptableObject.CreateInstance<CharacterVoiceSet>();
        try
        {
            Assert.AreSame(set.BasicAttack, set.ShotSound(PlayerShotKind.Normal));
            Assert.AreSame(set.BurstShot, set.ShotSound(PlayerShotKind.Burst));
            Assert.IsNull(set.ShotSound(PlayerShotKind.Armor), "armor gun uses its own looping sound");
        }
        finally
        {
            Object.DestroyImmediate(set);
        }
    }

    // Wakamo 第 4 發 (×1.5) 用另一個槍聲；沒設定的角色照一般槍聲
    [Test]
    public void VoiceSet_EmpoweredShot_FallsBackToTheBasicShot()
    {
        CharacterVoiceSet set = ScriptableObject.CreateInstance<CharacterVoiceSet>();
        try
        {
            Assert.AreSame(set.BasicAttack, set.ShotSound(PlayerShotKind.Empowered), "no empowered clip → basic shot");
            SerializedObject so = new SerializedObject(set);
            so.FindProperty("empoweredShot.clip").objectReferenceValue = AudioClip.Create("x", 10, 1, 44100, false);
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreSame(set.EmpoweredShot, set.ShotSound(PlayerShotKind.Empowered));
        }
        finally
        {
            Object.DestroyImmediate(set);
        }
    }

    // 使用者 2026-12-07 指定
    [Test]
    public void Wakamo_ShotSounds()
    {
        CharacterVoiceSet wakamo = Load("CH0175");
        Assert.AreEqual("SFX_Ch0175_Hit_Start_01", ClipName(wakamo.BasicAttack));
        Assert.AreEqual("SFX_CH0175_Public_Hit_01", ClipName(wakamo.EmpoweredShot), "4th (×1.5) shot");
    }

    [Test]
    public void VoiceSets_UseTheRequestedClips()
    {
        CharacterVoiceSet rio = Load("CH0331");
        CharacterVoiceSet toki = Load("CH0187");
        CharacterVoiceSet arisu = Load("CH0334");

        Assert.AreEqual("SE_Laser_02", ClipName(rio.BurstStart), "Rio F laser stays");
        Assert.AreEqual("SFX_Common_AR_One_01", ClipName(toki.BasicAttack));
        Assert.AreEqual("SFX_Common_AR_One_01", ClipName(toki.BurstShot), "Toki F rapid fire plays every shot");
        Assert.IsNull(toki.BurstStart.Clip, "no laser sound for Toki F");
        Assert.AreEqual("SFX_Common_AR_CH0334_Shot_01_Single", ClipName(arisu.BasicAttack), "Arisu shoots one bullet: only the first shot of the clip");
        Assert.IsNull(arisu.BurstStart.Clip);
        // 只剩一發又短，0.25 (Rio / Toki 的連射音量) 聽起來太小
        Assert.GreaterOrEqual(arisu.BasicAttack.Volume, 0.7f, "Arisu shot loud enough");
    }

    // BA 的音檔一次四發 (0.2 秒一發)，只留第一發
    [Test]
    public void ArisuSingleShotClip_IsOnlyTheFirstShot()
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/STG game/GameAssets/Audio/SFX_Common_AR_CH0334_Shot_01_Single.wav");
        Assert.IsNotNull(clip);
        Assert.Less(clip.length, 0.25f);
        Assert.Greater(clip.length, 0.1f);
    }

    [Test]
    public void BattleScene_SkillSounds()
    {
        const string scenePath = "Assets/STG game/Scenes/mian game.unity";
        UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);

        try
        {
            SerializedObject orbs = new SerializedObject(Find<PlayerOrbLauncher>(scene));
            Assert.AreEqual("SFX_Common_RG_aris_Attack", SoundClip(orbs, "launchSound"), "Arisu F each orb");

            SerializedObject burst = new SerializedObject(Find<PlayerFullBurst>(scene));
            Assert.AreEqual("SE_HODLaser_01", LoopClip(burst, "chargeLoop"), "Arisu Q charge");
            Assert.AreEqual("SE_Laser_05", LoopClip(burst, "beamLoop"), "Arisu Q beam");
            Assert.AreEqual("SFX_Common_AR_CH0334_AttackStart_03", SoundClip(burst, "missileSound"));

            SerializedObject armor = new SerializedObject(Find<PlayerArmorForm>(scene));
            Assert.AreEqual("SFX_Common_CH0187_B03_Reload_01", SoundClip(armor, "landSound"), "after the exoskeleton lands");
            Assert.AreEqual(1.5f, armor.FindProperty("landSoundDelay").floatValue, 0.01f, "BA Exs01 timeline drops the exoskeleton at 1.5 s");
            Assert.AreEqual("SE_MGShot_03", LoopClip(armor, "gunLoop"), "armor machine guns");
            Assert.AreEqual("SE_Laser_02", SoundClip(armor, "cannonSound"), "same laser as Rio's F");
        }
        finally
        {
            if (!wasOpen) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static T Find<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }

        Assert.Fail(typeof(T).Name + " missing");
        return null;
    }

    private static string SoundClip(SerializedObject owner, string field)
    {
        Object clip = owner.FindProperty(field + ".clip").objectReferenceValue;
        return clip != null ? clip.name : null;
    }

    private static string LoopClip(SerializedObject owner, string field)
    {
        LoopingSound loop = (LoopingSound)owner.FindProperty(field).objectReferenceValue;
        Assert.IsNotNull(loop, field);
        Object clip = new SerializedObject(loop).FindProperty("clip").objectReferenceValue;
        return clip != null ? clip.name : null;
    }

    private static CharacterVoiceSet Load(string id)
    {
        CharacterVoiceSet set = AssetDatabase.LoadAssetAtPath<CharacterVoiceSet>(VoiceFolder + id + ".asset");
        Assert.IsNotNull(set, id);
        return set;
    }

    private static string ClipName(SoundEffect sound) => sound.Clip != null ? sound.Clip.name : null;
}
