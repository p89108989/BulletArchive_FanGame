using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 戰鬥場景裡「HUD 以外的物件」和 HUD 之間的連結：HUD 每次重建都會換成新的實例，這些連結必須跟著接到新的 HUD，
// 否則暫停選單一開場就顯示、按繼續沒反應，左上角也不會顯示 Boss 名稱
public class BattleSceneHudWiringTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }

        return null;
    }

    private static Object Field(Object target, string name) => new SerializedObject(target).FindProperty(name).objectReferenceValue;

    [Test]
    public void PauseMenu_StageLabel_CutIn_AndTimer_AreWiredToTheHud()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            PauseController controller = FindInScene<PauseController>(scene);
            PauseMenu menu = FindInScene<PauseMenu>(scene);
            BattleFlow flow = FindInScene<BattleFlow>(scene);
            PlayerDroneStrike strike = FindInScene<PlayerDroneStrike>(scene);
            Assert.IsNotNull(controller, "HUD PauseController");
            Assert.IsNotNull(menu, "PauseMenu");
            Assert.IsNotNull(flow, "BattleFlow");

            Assert.IsNotNull(Field(controller, "menu"), "PauseController.menu (the pause panel)");
            Assert.AreSame(controller, Field(menu, "pauseController"), "PauseMenu.pauseController");
            Text stage = Field(flow, "stageLabel") as Text;
            Assert.IsNotNull(stage, "BattleFlow.stageLabel");
            Assert.AreSame(controller.transform.root, stage.transform.root, "stage label lives in the current HUD");
            if (strike != null) Assert.IsNotNull(Field(strike, "cutIn"), "PlayerDroneStrike.cutIn");

            // 計時器要接上階段控制才會倒數到 Boss 戰 (沒接就只會往上數)
            BattleTimerUI timer = FindInScene<BattleTimerUI>(scene);
            Assert.IsNotNull(timer, "HUD BattleTimerUI");
            Assert.AreSame(FindInScene<CombatPhaseController>(scene), Field(timer, "phaseController"), "BattleTimerUI.phaseController");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 玩家可以換成 Rio 或 Toki (各自的設定檔、模型、骨頭)，HUD 依選到的角色換圖
    [Test]
    public void PlayerLoadout_HasRioAndToki_AndTheHudFollowsTheCharacter()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            PlayerLoadout loadout = FindInScene<PlayerLoadout>(scene);
            Assert.IsNotNull(loadout, "PlayerLoadout on the player");
            SerializedObject serialized = new SerializedObject(loadout);
            Assert.IsNotNull(serialized.FindProperty("animator").objectReferenceValue, "animator");
            Assert.IsNotNull(serialized.FindProperty("laser").objectReferenceValue, "laser");
            Assert.IsNotNull(serialized.FindProperty("weaponAim").objectReferenceValue, "weaponAim");
            Assert.IsNotNull(serialized.FindProperty("gameSelection").objectReferenceValue, "gameSelection");

            SerializedProperty characters = serialized.FindProperty("characters");
            Assert.AreEqual(4, characters.arraySize, "Rio + Toki + Arisu + Wakamo (WakamoLoadoutTests)");
            string[] ids = { "CH0331", "CH0187" };
            for (int i = 0; i < ids.Length; i++)
            {
                SerializedProperty rig = characters.GetArrayElementAtIndex(i);
                CharacterProfile profile = rig.FindPropertyRelative("profile").objectReferenceValue as CharacterProfile;
                Assert.IsNotNull(profile, ids[i] + " profile");
                Assert.AreEqual(ids[i], profile.CharacterId);
                Assert.IsNotNull(profile.AnimatorController, ids[i] + " controller");
                Assert.IsNotNull(profile.GripClip, ids[i] + " grip clip");
                GameObject model = rig.FindPropertyRelative("model").objectReferenceValue as GameObject;
                Assert.IsNotNull(model, ids[i] + " model");
                Assert.AreEqual(ids[i], model.name);
                Assert.AreSame(loadout.transform, model.transform.parent, ids[i] + " model sits under the player (animation paths start at it)");
                // 護盾外皮 (藍、黃各一份) 用這個角色自己的網格
                SerializedProperty extras = rig.FindPropertyRelative("extraObjects");
                Assert.AreEqual(4, extras.arraySize, ids[i] + " body + weapon rims for blue and yellow shields");
                for (int e = 0; e < extras.arraySize; e++)
                {
                    GameObject rim = extras.GetArrayElementAtIndex(e).objectReferenceValue as GameObject;
                    Assert.IsNotNull(rim, ids[i] + " rim " + e);
                    StringAssert.StartsWith("Rim_" + ids[i], rim.name);
                }

                foreach (string bone in new[] { "hand", "weapon", "muzzle" })
                {
                    Transform t = rig.FindPropertyRelative(bone).objectReferenceValue as Transform;
                    Assert.IsNotNull(t, ids[i] + " " + bone);
                    Assert.IsTrue(t.IsChildOf(model.transform), ids[i] + " " + bone + " belongs to its own model");
                }
            }

            // Toki 平常是女僕裝：緊身戰鬥服 (B_Body) 與外骨骼 (Machine) 只在 Q 裝甲型態顯示
            GameObject tokiModel = characters.GetArrayElementAtIndex(1).FindPropertyRelative("model").objectReferenceValue as GameObject;
            Assert.IsTrue(tokiModel.transform.Find("CH0187_A_Body").gameObject.activeSelf, "maid outfit");
            Assert.IsFalse(tokiModel.transform.Find("CH0187_B_Body").gameObject.activeSelf, "bodysuit hidden");
            Assert.IsFalse(tokiModel.transform.Find("CH0187_Machine").gameObject.activeSelf, "exoskeleton hidden");
            // glb 材質預設全金屬會整個發暗：戰鬥中換成非金屬複本，嘴巴烘上自己的預設嘴型 (與 Rio 相同處理)
            foreach (Renderer renderer in tokiModel.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || !material.HasProperty("metallicFactor")) continue;
                    Assert.AreEqual(0f, material.GetFloat("metallicFactor"), renderer.name + " / " + material.name + " is non-metal");
                    if (material.name.Contains("EyeMouth")) StringAssert.EndsWith("_Mouth103", material.name, "Toki's own default mouth");
                }
            }

            SerializedProperty rioSkills = characters.GetArrayElementAtIndex(0).FindPropertyRelative("skills");
            Assert.AreEqual(1, rioSkills.arraySize);
            Assert.IsInstanceOf<PlayerDroneStrike>(rioSkills.GetArrayElementAtIndex(0).objectReferenceValue, "Rio's Q");

            // Toki 的 Q：外骨骼裝甲，換裝的網格、裝甲 Controller、槍管與砲口都要接好
            SerializedProperty tokiSkills = characters.GetArrayElementAtIndex(1).FindPropertyRelative("skills");
            Assert.AreEqual(1, tokiSkills.arraySize);
            PlayerArmorForm armor = tokiSkills.GetArrayElementAtIndex(0).objectReferenceValue as PlayerArmorForm;
            Assert.IsNotNull(armor, "Toki's Q");
            SerializedObject armorSettings = new SerializedObject(armor);
            Assert.AreEqual("CH0187_A_Body", armorSettings.FindProperty("normalObjects").GetArrayElementAtIndex(0).objectReferenceValue.name);
            Assert.AreEqual(2, armorSettings.FindProperty("armorObjects").arraySize, "bodysuit + exoskeleton");
            Assert.AreEqual("Toki_Armor_BA", armorSettings.FindProperty("armorController").objectReferenceValue.name);
            // 左右兩挺機槍：左臂 fire_02、右臂的槍口 (glb 沒有，builder 照 BA 原始位置補上)
            SerializedProperty muzzles = armorSettings.FindProperty("gunMuzzles");
            Assert.AreEqual(2, muzzles.arraySize, "twin guns");
            Assert.AreEqual("bone_Machine_Arm_L_05", ((Transform)muzzles.GetArrayElementAtIndex(0).objectReferenceValue).parent.name);
            Assert.AreEqual("bone_Machine_Arm_R_05", ((Transform)muzzles.GetArrayElementAtIndex(1).objectReferenceValue).parent.name);
            // 光束砲只用 Exs02 的 0~0.25 秒 (砲管甩上來)，接著馬上發射，不等原作的蓄力；光束完就光柱變回，不收砲
            Assert.AreEqual(0.25f, armorSettings.FindProperty("cannonFireTime").floatValue, 0.001f, "beam fires right after the cannon swings up");
            Assert.AreEqual(16f, armorSettings.FindProperty("gunShotsPerSecond").floatValue, 0.001f, "machine gun twice as fast");
            // 使用者指定：Q 機槍每發 2、F 綠色全自動每發 3
            Assert.AreEqual(2, armorSettings.FindProperty("gunDamage").intValue, "Q machine gun damage");
            CharacterProfile tokiProfile = (CharacterProfile)characters.GetArrayElementAtIndex(1).FindPropertyRelative("profile").objectReferenceValue;
            Assert.AreEqual(3, new SerializedObject(tokiProfile).FindProperty("weapon.burstShotDamage").intValue, "F green shot damage");
            // 光束砲：卡通光束 (BossBeamVisual，和 Binah 同一套 shader) + 蓄力光球
            Assert.IsNotNull(((GameObject)armorSettings.FindProperty("cannonBeamPrefab").objectReferenceValue).GetComponent<BossBeamVisual>(), "toon cannon beam");
            foreach (string field in new[] { "cannonMuzzle", "cannonBeamPrefab", "cannonChargeOrbPrefab", "cutIn", "transformEffectPrefab", "releaseShellPrefab" })
            {
                Assert.IsNotNull(armorSettings.FindProperty(field).objectReferenceValue, "PlayerArmorForm." + field);
            }

            // 變回時留下的外骨骼空殼：原作掛在 bone_root (Z 軸朝上的骨頭)，空殼用可淡出的透明材質
            Transform shellAnchor = (Transform)armorSettings.FindProperty("releaseShellAnchor").objectReferenceValue;
            Assert.AreEqual("bone_root", shellAnchor.name);
            Assert.IsTrue(shellAnchor.IsChildOf(tokiModel.transform));
            GameObject shellPrefab = (GameObject)armorSettings.FindProperty("releaseShellPrefab").objectReferenceValue;
            Renderer shellRenderer = shellPrefab.GetComponentInChildren<MeshRenderer>(true);
            Assert.AreEqual("CH0187_Machine123", shellRenderer.GetComponent<MeshFilter>().sharedMesh.name);
            // 空殼材質由使用者換成新美術 (2026-12-13，STG/BAAnimeCharacter)
            Assert.IsNotNull(shellRenderer.sharedMaterial);

            CharacterHudView view = FindInScene<CharacterHudView>(scene);
            Assert.IsNotNull(view, "CharacterHudView in the HUD");
            Assert.AreSame(FindInScene<PauseController>(scene).transform.root, view.transform.root, "lives in the current HUD");
            SerializedObject hud = new SerializedObject(view);
            SerializedProperty portraits = hud.FindProperty("portraits");
            Assert.AreEqual(2, portraits.arraySize, "bottom-left portrait + dialog portrait");
            for (int i = 0; i < portraits.arraySize; i++) Assert.IsNotNull(portraits.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (string field in new[] { "burstIcon", "burstName", "specialIcon", "specialName", "cutIn" })
            {
                Assert.IsNotNull(hud.FindProperty(field).objectReferenceValue, "CharacterHudView." + field);
            }
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
