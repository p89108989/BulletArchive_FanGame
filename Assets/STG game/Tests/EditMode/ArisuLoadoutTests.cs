using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Arisu (CH0334) 放進戰鬥場景：一般射擊慢、痛、粗；F = 五發拋物線能量球 (Public01)；Q = 全彈發射 (Exs01 光束砲段落 + 飛彈 + 翅膀火焰增強)；
// 技能圖示 F = SELECTEXSKILL、Q = EXTRAPASSIVESKILL；Q 特寫天藍色 (Toki 靛色)
public class ArisuLoadoutTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string ControllerPath = "Assets/STG game/resources/model/animation/Arisu_BA.controller";

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }

        return null;
    }

    private static AnimatorState State(AnimatorController controller, int layer, string name)
    {
        foreach (ChildAnimatorState child in controller.layers[layer].stateMachine.states)
        {
            if (child.state.name == name) return child.state;
        }

        Assert.Fail("missing state " + name);
        return null;
    }

    [Test]
    public void BattleScene_HasArisu_WithHerSkills()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            SerializedProperty characters = new SerializedObject(FindInScene<PlayerLoadout>(scene)).FindProperty("characters");
            Assert.AreEqual(3, characters.arraySize, "Rio + Toki + Arisu");
            SerializedProperty rig = characters.GetArrayElementAtIndex(2);
            CharacterProfile profile = (CharacterProfile)rig.FindPropertyRelative("profile").objectReferenceValue;
            Assert.AreEqual("CH0334", profile.CharacterId);
            Assert.AreEqual("Arisu_BA", profile.AnimatorController.name);
            GameObject model = (GameObject)rig.FindPropertyRelative("model").objectReferenceValue;
            Assert.AreEqual("CH0334", model.name);
            // glb 帶著 BA 的 EX 特寫相機與燈光，不能留在戰鬥場景
            Assert.AreEqual(0, model.GetComponentsInChildren<Camera>(true).Length, "no cut-in camera");
            Assert.AreEqual(0, model.GetComponentsInChildren<Light>(true).Length, "no cut-in light");

            // 一般射擊：一發一發 (每組 1 發)、間隔比 Rio / Toki 長，單發傷害高、子彈粗
            CharacterWeaponStats weapon = profile.Weapon;
            Assert.AreEqual(PlayerShotMode.Volley, weapon.shotMode);
            Assert.AreEqual(1, weapon.volleyCount);
            Assert.Greater(weapon.volleyCooldown, 0.5f, "slow");
            Assert.Greater(weapon.shotDamage, 3, "hits harder than Rio (2) / Toki (3)");
            Assert.Greater(weapon.shotScale, 1.5f, "thick shots");
            Assert.AreEqual(PlayerBurstMode.LobbedOrbs, weapon.burstMode);
            // 粗子彈用一般混合 (加亮的黃色疊在淺藍場地上會變白)
            Assert.IsNotNull(weapon.shotMaterial, "own shot material");
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, weapon.shotMaterial.GetFloat("_DstBlend"), "alpha blended, not additive");

            Assert.AreEqual("SKILLICON_CH0334_SELECTEXSKILL", profile.BurstIcon.name, "F icon");
            Assert.AreEqual("SKILLICON_CH0334_EXTRAPASSIVESKILL", profile.SpecialIcon.name, "Q icon");
            Assert.IsNotNull(profile.CutInTexture, "eye close-up");
            Assert.Greater(profile.CutInTint.b, profile.CutInTint.r, "sky blue");
            Assert.Greater(profile.CutInTint.g, 0.5f, "sky blue, not indigo");
            CharacterProfile toki = (CharacterProfile)characters.GetArrayElementAtIndex(1).FindPropertyRelative("profile").objectReferenceValue;
            Assert.Greater(toki.CutInTint.b, toki.CutInTint.g, "Toki indigo");
            Assert.Less(toki.CutInTint.g, 0.4f, "Toki indigo");

            SerializedProperty skills = rig.FindPropertyRelative("skills");
            PlayerFullBurst burst = null;
            PlayerOrbLauncher launcher = null;
            ThrusterFlames thrusters = null;
            for (int i = 0; i < skills.arraySize; i++)
            {
                Object skill = skills.GetArrayElementAtIndex(i).objectReferenceValue;
                if (skill is PlayerFullBurst b) burst = b;
                if (skill is PlayerOrbLauncher l) launcher = l;
                if (skill is ThrusterFlames t) thrusters = t;
            }

            Assert.IsNotNull(burst, "Arisu's Q");
            Assert.IsNotNull(launcher, "Arisu's F orbs");
            Assert.IsNotNull(thrusters, "wing jets");

            SerializedObject q = new SerializedObject(burst);
            Assert.AreEqual(5f, q.FindProperty("duration").floatValue, 0.001f);
            // 光束每秒 20 傷 (每 0.25 秒 5)
            Assert.AreEqual(20f, q.FindProperty("beamDamagePerTick").intValue / q.FindProperty("beamTickInterval").floatValue, 0.01f);
            Assert.AreEqual(2f, q.FindProperty("chargeTime").floatValue, 0.001f, "2 s charge before the beam");
            Assert.IsNotNull(q.FindProperty("chargeOrbPrefab").objectReferenceValue, "charge orb at the muzzle");
            Assert.AreEqual(1f, q.FindProperty("missileInterval").floatValue, 0.001f);
            Assert.AreEqual(10, q.FindProperty("healAmount").intValue, "heals like Toki's Q");
            Assert.AreEqual(3, q.FindProperty("missileTargets").intValue);
            Assert.AreEqual(5, q.FindProperty("missileDamage").intValue);
            Assert.IsNotNull(((GameObject)q.FindProperty("beamPrefab").objectReferenceValue).GetComponent<BossBeamVisual>());
            Assert.IsNotNull(((GameObject)q.FindProperty("missilePrefab").objectReferenceValue).GetComponent<StrikeMissile>());
            Assert.AreSame(thrusters, q.FindProperty("thrusters").objectReferenceValue);
            Assert.IsNotNull(q.FindProperty("cutIn").objectReferenceValue);
            SerializedProperty pods = q.FindProperty("missileMuzzles");
            Assert.AreEqual(2, pods.arraySize, "left and right missile pods");
            for (int i = 0; i < pods.arraySize; i++) StringAssert.StartsWith("bone_missilepod_", ((Transform)pods.GetArrayElementAtIndex(i).objectReferenceValue).name);

            // Exs01 架砲時身體退到根節點後方約 8.6 m；起點 0.25 m → 球離身體約 9.6 m，和 Toki 砲口前的蓄力球一樣遠
            Assert.AreEqual(0.25f, q.FindProperty("beamOriginForward").floatValue, 0.01f, "charge orb as far from her as Toki's");

            // 玩家子彈的藍 / 黃調淡 (偏白)，和敵方子彈的飽和色區分
            SerializedObject laserSettings = new SerializedObject(FindInScene<PlayerLaser>(scene));
            Color blue = laserSettings.FindProperty("blueColor").colorValue;
            Color yellow = laserSettings.FindProperty("yellowColor").colorValue;
            Assert.GreaterOrEqual(Mathf.Min(blue.r, blue.g), 0.5f, "pale blue");
            Assert.Greater(blue.b, blue.r, "still blue");
            Assert.GreaterOrEqual(yellow.b, 0.45f, "pale yellow");
            Assert.Greater(yellow.r, yellow.b, "still yellow");

            SerializedObject f = new SerializedObject(launcher);
            Assert.AreEqual(5, f.FindProperty("orbCount").intValue);
            Assert.AreEqual(30f, f.FindProperty("waveRadius").floatValue, 0.001f, "half of the first version's 60 m");
            Assert.IsNotNull(f.FindProperty("orbPrefab").objectReferenceValue);
            Assert.IsNotNull(((GameObject)f.FindProperty("wavePrefab").objectReferenceValue).GetComponent<ShockwaveRing>());

            // 翅膀兩個 + 腳兩個噴口，火焰掛在 BA 原本放噴射特效的節點底下
            SerializedProperty flames = new SerializedObject(thrusters).FindProperty("flames");
            Assert.AreEqual(4, flames.arraySize);
            for (int i = 0; i < flames.arraySize; i++)
            {
                Transform flame = (Transform)flames.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsTrue(flame.IsChildOf(model.transform), "flame " + i + " rides on Arisu");
                StringAssert.Contains("Boost", flame.parent.parent.name, "flame " + i + " sits on a BA boost node");
                // BA 噴口節點的 +Z 朝向機身，火焰要反過來往外噴
                Assert.Less(Vector3.Dot(flame.forward, flame.parent.forward), -0.99f, "flame " + i + " jets away from the body");
            }

            CharacterHudView view = FindInScene<CharacterHudView>(scene);
            Assert.IsNotNull(view);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 一般射擊每發播一次只剩一下後座力的 Normal_Attack_Ing；F 能量球期間播 Public01；Q 從 Exs01 的光束砲段落開始 (去掉前面的普通攻擊動作)
    [Test]
    public void ArisuController_UsesTheRightActions()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        Assert.IsNotNull(controller, ControllerPath);

        Assert.AreEqual("CH0334_Normal_Idle", State(controller, 0, "Idle").motion.name);
        // 移動照常播移動動作；攻擊時整個身體播攻擊動作 (飄在空中，不用上半身射擊、下半身移動)
        Assert.AreEqual("CH0334_Move_Ing", State(controller, 0, "Run").motion.name);
        Assert.AreEqual("CH0334_Move_Ing", State(controller, 0, "Dash").motion.name);
        Assert.IsNull(controller.layers[1].avatarMask, "attack animations play on the whole body");
        // 這遊戲邊移動邊射擊：一放開射擊就直接回移動 / 待機，不播 BA 的收槍動作 (AttackEnd)
        foreach (ChildAnimatorState child in controller.layers[1].stateMachine.states)
        {
            foreach (AnimatorStateTransition transition in child.state.transitions)
            {
                Assert.AreNotEqual("AttackEnd", transition.destinationState != null ? transition.destinationState.name : "", child.state.name + " skips AttackEnd");
            }
        }
        Assert.AreEqual("CH0334_Normal_Attack_Volley", State(controller, 1, "Volley").motion.name);
        AnimationClip single = (AnimationClip)State(controller, 1, "Volley").motion;
        Assert.Less(single.length, 1.0f, "one recoil instead of four");
        Assert.AreEqual("CH0334_Normal_Attack_Delay", State(controller, 1, "AttackDelay").motion.name);

        Assert.AreEqual("CH0334_Public01", State(controller, 1, "Lob").motion.name);
        Assert.IsTrue(((AnimationClip)State(controller, 1, "LobHold").motion).isLooping);

        AnimationClip beamStart = (AnimationClip)State(controller, 1, "FullBurstStart").motion;
        Assert.AreEqual("CH0334_Exs01_BeamStart", beamStart.name);
        Assert.Less(beamStart.length, 1.5f, "the normal-attack part (0~1.6 s) is cut");
        AnimationClip beamHold = (AnimationClip)State(controller, 1, "FullBurstHold").motion;
        Assert.IsTrue(beamHold.isLooping, "holds the beam pose for the whole skill");

        foreach (string parameter in new[] { "BurstLob", "FullBurst", "FullBurstStart" })
        {
            bool found = false;
            foreach (AnimatorControllerParameter p in controller.parameters) found |= p.name == parameter;
            Assert.IsTrue(found, parameter);
        }
    }
}
