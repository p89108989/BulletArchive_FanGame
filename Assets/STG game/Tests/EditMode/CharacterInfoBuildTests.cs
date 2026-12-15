using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// 使用者 2026-12-11：選角資訊面板 + Wakamo 上鎖 (標題畫面點她 5 次解鎖)
public class CharacterInfoBuildTests
{
    private const string ProfileFolder = "Assets/STG game/GameAssets/prefab/CharacterS/";
    private const string SelectScenePath = "Assets/STG game/Scenes/CharacterSelect.unity";
    private const string TitleScenePath = "Assets/STG game/Scenes/Title.unity";

    private static CharacterProfile Profile(string name)
    {
        CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfileFolder + "CharacterProfile_" + name + ".asset");
        Assert.IsNotNull(profile, name);
        return profile;
    }

    [Test]
    public void Profiles_HaveTheirWeaponTypes_AndSkillTexts()
    {
        Assert.AreEqual(WeaponType.HG, Profile("Rio").WeaponType);
        Assert.AreEqual(WeaponType.AR, Profile("Toki").WeaponType);
        Assert.AreEqual(WeaponType.RL, Profile("Arisu").WeaponType);
        Assert.AreEqual(WeaponType.SR, Profile("Wakamo").WeaponType);
        foreach (string name in new[] { "Rio", "Toki", "Arisu", "Wakamo" })
        {
            Assert.IsFalse(string.IsNullOrEmpty(Profile(name).BurstDescription), name + " F");
            Assert.IsFalse(string.IsNullOrEmpty(Profile(name).SpecialDescription), name + " Q");
        }
    }

    [Test]
    public void FireRateBlocks_RioIsFastest_WakamoAndArisuSlowest()
    {
        int Blocks(string name) => CharacterInfoPanel.FireRateBlocks(CharacterInfoPanel.EffectiveShotsPerSecond(Profile(name).Weapon), 0.8f, 5);
        Assert.AreEqual(5, Blocks("Rio"));
        Assert.AreEqual(3, Blocks("Toki"));
        Assert.AreEqual(2, Blocks("Arisu"));
        Assert.AreEqual(2, Blocks("Wakamo"));
    }

    // 使用者 2026-12-11：新增火力 (每發傷害)：Rio 最低、Wakamo 最高
    [Test]
    public void PowerBlocks_RioIsWeakest_WakamoHitsHardest()
    {
        int Blocks(string name) => CharacterInfoPanel.FireRateBlocks(Profile(name).Weapon.shotDamage, 1.6f, 5);
        Assert.AreEqual(1, Blocks("Rio"));
        Assert.AreEqual(2, Blocks("Toki"));
        Assert.AreEqual(4, Blocks("Arisu"));
        Assert.AreEqual(5, Blocks("Wakamo"));
    }

    private static T FindInScene<T>(string path, out Scene scene, out bool wasOpen) where T : Component
    {
        scene = SceneManager.GetSceneByPath(path);
        wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    [Test]
    public void SelectScene_HasTheInfoPanel_AndWakamoStartsLocked()
    {
        CharacterSelectScreen screen = FindInScene<CharacterSelectScreen>(SelectScenePath, out Scene scene, out bool wasOpen);
        try
        {
            Assert.IsNotNull(screen);
            SerializedObject serialized = new SerializedObject(screen);
            CharacterInfoPanel panel = (CharacterInfoPanel)serialized.FindProperty("infoPanel").objectReferenceValue;
            Assert.IsNotNull(panel);
            Assert.AreEqual(4, serialized.FindProperty("profiles").arraySize);
            Assert.IsFalse(panel.gameObject.activeSelf, "hidden until a character is picked");
            SerializedObject panelSettings = new SerializedObject(panel);
            Assert.AreEqual(5, panelSettings.FindProperty("powerBlocks").arraySize, "火力 blocks");
            Assert.AreEqual(1.6f, panelSettings.FindProperty("damagePerBlock").floatValue, 0.001f);
            for (int i = 0; i < 5; i++) Assert.IsNotNull(panelSettings.FindProperty("powerBlocks").GetArrayElementAtIndex(i).objectReferenceValue);
            UnityEngine.Video.VideoPlayer video = (UnityEngine.Video.VideoPlayer)new SerializedObject(panel).FindProperty("videoPlayer").objectReferenceValue;
            Assert.IsNotNull(video);
            // 使用者 2026-12-11：技能展示影片靜音
            Assert.AreEqual(UnityEngine.Video.VideoAudioOutputMode.None, video.audioOutputMode, "skill videos are muted");

            SerializedProperty characters = serialized.FindProperty("characters");
            for (int i = 0; i < characters.arraySize; i++)
            {
                SelectableCharacter character = (SelectableCharacter)characters.GetArrayElementAtIndex(i).objectReferenceValue;
                string unlockId = new SerializedObject(character).FindProperty("unlockId").stringValue;
                Assert.AreEqual(character.CharacterId == "CH0175" ? "CH0175" : "", unlockId, character.CharacterId);
            }
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void TitleScene_WakamoCanBeClicked_AndHasTheCelebration()
    {
        TitleWakamoUnlock unlock = FindInScene<TitleWakamoUnlock>(TitleScenePath, out Scene scene, out bool wasOpen);
        try
        {
            Assert.IsNotNull(unlock);
            Assert.IsNotNull(unlock.GetComponent<Collider>(), "clickable");
            SerializedObject serialized = new SerializedObject(unlock);
            Assert.AreEqual("CH0175", serialized.FindProperty("characterId").stringValue);
            Assert.AreEqual(5, serialized.FindProperty("clicksNeeded").intValue);
            SerializedProperty voices = serialized.FindProperty("clickVoices");
            Assert.AreEqual(5, voices.arraySize);
            for (int i = 0; i < 5; i++)
            {
                Object clip = voices.GetArrayElementAtIndex(i).FindPropertyRelative("clip").objectReferenceValue;
                Assert.IsNotNull(clip);
                Assert.AreEqual("wakamo_cafe_monolog_" + (i + 1), clip.name);
            }
            UnlockCelebration celebration = (UnlockCelebration)serialized.FindProperty("celebration").objectReferenceValue;
            Assert.IsNotNull(celebration);
            Assert.IsNotNull(new SerializedObject(celebration).FindProperty("portrait").objectReferenceValue);

            Camera camera = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (camera == null) camera = root.GetComponentInChildren<Camera>(true);
            }
            Assert.IsNotNull(camera.GetComponent<PhysicsRaycaster>(), "clicks reach 3D objects");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
