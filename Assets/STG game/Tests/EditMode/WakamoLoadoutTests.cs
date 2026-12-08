using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Wakamo (CH0175) 放進戰鬥場景 (使用者 2026-12-07 指定)：
// 一般射擊 = 彈匣 4 發 (3 + 1 發 ×1.5)，每發 8 傷、間隔 0.8 秒、換彈時間 = Normal_Reload 動畫長度；子彈綠色貫穿
// F = 快速裝填 (任意 4 格能量、溢補最多 8 發、之後 4 發間隔 0.3 秒)；Q = 全體印記 10 秒後引爆；Q 回 5 血
// 圖示 F = COMMON_SKILLICON_RELOAD、Q = SKILLICON_CH0175_PUBLICSKILL；HUD 血條上方多一條子彈條 (wakamo bullet)
public class WakamoLoadoutTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string ControllerPath = "Assets/STG game/resources/model/animation/Wakamo_BA.controller";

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

    private static Scene OpenScene(out bool wasOpen)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        return scene;
    }

    private static SerializedProperty WakamoRig(Scene scene)
    {
        SerializedProperty characters = new SerializedObject(FindInScene<PlayerLoadout>(scene)).FindProperty("characters");
        Assert.AreEqual(4, characters.arraySize, "Rio + Toki + Arisu + Wakamo");
        return characters.GetArrayElementAtIndex(3);
    }

    private static T Skill<T>(SerializedProperty rig) where T : Behaviour
    {
        SerializedProperty skills = rig.FindPropertyRelative("skills");
        for (int i = 0; i < skills.arraySize; i++)
        {
            if (skills.GetArrayElementAtIndex(i).objectReferenceValue is T found) return found;
        }

        Assert.Fail(typeof(T).Name + " not in Wakamo's skills");
        return null;
    }

    [Test]
    public void BattleScene_HasWakamo_WithHerWeaponAndIcons()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            SerializedProperty rig = WakamoRig(scene);
            CharacterProfile profile = (CharacterProfile)rig.FindPropertyRelative("profile").objectReferenceValue;
            Assert.AreEqual("CH0175", profile.CharacterId);
            Assert.AreEqual("Wakamo_BA", profile.AnimatorController.name);
            Assert.AreEqual("CH0175", ((GameObject)rig.FindPropertyRelative("model").objectReferenceValue).name);
            Assert.IsNotNull(rig.FindPropertyRelative("muzzle").objectReferenceValue, "fire_01");

            CharacterWeaponStats weapon = profile.Weapon;
            Assert.AreEqual(PlayerShotMode.Magazine, weapon.shotMode);
            Assert.AreEqual(8, weapon.shotDamage);
            Assert.AreEqual(PlayerBurstMode.QuickReload, weapon.burstMode);
            Assert.AreEqual("COMMON_SKILLICON_RELOAD", profile.BurstIcon.name, "F icon");
            Assert.AreEqual("SKILLICON_CH0175_PUBLICSKILL", profile.SpecialIcon.name, "Q icon");
            Assert.IsNotNull(profile.CutInTexture, "eye close-up");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 使用者 2026-12-07：子彈不明顯、要是線條不是球 → 長而細、一般混合 (加亮的綠疊在淺藍場地上會糊掉)
    [Test]
    public void Shots_LookLikeTokisGreenShots()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            CharacterWeaponStats weapon = ((CharacterProfile)WakamoRig(scene).FindPropertyRelative("profile").objectReferenceValue).Weapon;
            // 使用者 2026-12-07：20 m 太長，和 Rio / Toki 一樣 (0 = PlayerLaser 預設長度)
            Assert.AreEqual(0f, weapon.shotLength, "same length as Rio / Toki");
            // 使用者 2026-12-08：子彈粗 1.3 倍
            Assert.AreEqual(1.3f, weapon.shotScale, 0.001f, "1.3x thick");
            // 使用者 2026-12-08：顏色和 Toki F 的綠色子彈一樣 = 子彈 Prefab 原本加亮的光 (不另設材質)
            Assert.IsNull(weapon.shotMaterial, "same glowing material as Toki's F shots");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 特寫：Wakamo 和服、Arisu 戰損 (原本是 WebP，已轉成 PNG)。
    // 結算畫面 (使用者 2026-12-08)：Wakamo 泳裝、Arisu 一般戰鬥立繪
    [Test]
    public void CutInAndResultArt_UseTheRequestedImages()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            SerializedProperty characters = new SerializedObject(FindInScene<PlayerLoadout>(scene)).FindProperty("characters");
            CharacterProfile arisu = (CharacterProfile)characters.GetArrayElementAtIndex(2).FindPropertyRelative("profile").objectReferenceValue;
            CharacterProfile wakamo = (CharacterProfile)characters.GetArrayElementAtIndex(3).FindPropertyRelative("profile").objectReferenceValue;
            Assert.AreEqual(new Vector2Int(130, 50), arisu.CutInRect.size, "eyes cut from the wounded art");
            Assert.AreEqual(new Vector2Int(110, 44), wakamo.CutInRect.size, "eyes cut from the kimono art");

            SerializedProperty arts = new SerializedObject(FindInScene<ResultPanel>(scene)).FindProperty("characterArts");
            Assert.AreEqual("Arisu_(Battle)_00", ArtName(arts, "CH0334"));
            Assert.AreEqual("Wakamo_(Swimsuit)_diorama_00", ArtName(arts, "CH0175"));
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void ConvertedImages_ArePng()
    {
        foreach (string file in new[] { "Wakamo_(Kimono)_00.png", "Arisu_(Battle,_wounded)_00.png" })
        {
            byte[] head = new byte[4];
            using (System.IO.FileStream stream = System.IO.File.OpenRead("Assets/STG game/resources/model/BattleUI/charaterfullimg/" + file)) stream.Read(head, 0, 4);
            CollectionAssert.AreEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, head, file + " is a real PNG");
        }
    }

    // 引爆的煙霧太大 → 整體縮小，使用者 2026-12-07 兩次各縮一半 = 0.25
    [Test]
    public void Detonation_IsAQuarterOfTheEnemyExplosion()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/resources/prefab/EnemyExplosion.prefab");
        GameObject blast = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/resources/prefab/Characters/Wakamo_Detonation.prefab");
        ParticleSystem[] a = source.GetComponentsInChildren<ParticleSystem>(true);
        ParticleSystem[] b = blast.GetComponentsInChildren<ParticleSystem>(true);
        Assert.AreEqual(a.Length, b.Length);
        for (int i = 0; i < a.Length; i++)
        {
            // 整體炸開的範圍 = 粒子大小、噴出範圍、速度、重力一起縮
            Assert.AreEqual(a[i].main.startSizeMultiplier * 0.25f, b[i].main.startSizeMultiplier, 0.001f, b[i].name + " size");
            Assert.AreEqual(a[i].shape.radius * 0.25f, b[i].shape.radius, 0.001f, b[i].name + " spawn radius");
            Assert.AreEqual(a[i].main.startSpeedMultiplier * 0.25f, b[i].main.startSpeedMultiplier, 0.001f, b[i].name + " speed");
            Assert.AreEqual(a[i].main.gravityModifierMultiplier * 0.25f, b[i].main.gravityModifierMultiplier, 0.001f, b[i].name + " gravity");
        }
    }

    // 使用者 2026-12-07：特寫帶的顏色跟著角色 (Rio 紅、Toki 靛、Arisu 天藍、Wakamo 紫)。
    // 線條、瞄準框、閃光、帶子底色都要接到 SkillCutIn 上，換色才有作用
    [Test]
    public void CutIn_IsTintedPerCharacter_WakamoPurple()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            SkillCutIn cutIn = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (cutIn == null) cutIn = root.GetComponentInChildren<SkillCutIn>(true);
            }

            Assert.IsNotNull(cutIn);
            SerializedObject settings = new SerializedObject(cutIn);
            SerializedProperty accents = settings.FindProperty("accentGraphics");
            System.Collections.Generic.List<string> names = new System.Collections.Generic.List<string>();
            for (int i = 0; i < accents.arraySize; i++)
            {
                Object accent = accents.GetArrayElementAtIndex(i).objectReferenceValue;
                if (accent != null) names.Add(accent.name);
            }

            CollectionAssert.IsSupersetOf(names, new[] { "LineTop", "LineBottom", "Brackets", "Flash" });
            Object band = settings.FindProperty("bandBackground").objectReferenceValue;
            Assert.IsNotNull(band, "band background");
            Assert.AreEqual("BandBg", band.name);

            Color wakamo = ((CharacterProfile)WakamoRig(scene).FindPropertyRelative("profile").objectReferenceValue).CutInTint;
            Assert.Greater(wakamo.b, 0.6f, "purple");
            Assert.Greater(wakamo.r, 0.4f, "purple");
            Assert.Less(wakamo.g, 0.35f, "purple");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 使用者 2026-12-07：第 4 發 (×1.5) 帶紅光，粒子纏繞在子彈上
    [Test]
    public void EmpoweredShot_HasARedTrail()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            PlayerMagazine magazine = Skill<PlayerMagazine>(WakamoRig(scene));
            GameObject trail = (GameObject)new SerializedObject(magazine).FindProperty("empoweredTrailPrefab").objectReferenceValue;
            Assert.IsNotNull(trail, "trail prefab");
            ParticleSystem[] systems = trail.GetComponentsInChildren<ParticleSystem>(true);
            Assert.Greater(systems.Length, 0);
            foreach (ParticleSystem ps in systems)
            {
                Color color = ps.main.startColor.color;
                Assert.Greater(color.r, color.g + 0.3f, ps.name + " red");
                Assert.AreEqual(ParticleSystemSimulationSpace.World, ps.main.simulationSpace, ps.name + " leaves a trail behind the shot");
            }
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 使用者 2026-12-07：Apache 不能被技能指定 (各角色技能找目標時跳過)，一般射擊照樣打得到
    [Test]
    public void Apache_CannotBeTargetedBySkills()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            ApacheGunship apache = FindInScene<ApacheGunship>(scene);
            Assert.IsNotNull(apache);
            Assert.IsFalse(apache.GetComponent<EnemyHealth>().IsSkillTargetable);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 使用者 2026-12-08：Q 引爆的基礎傷害 10
    [Test]
    public void Detonation_HasABaseDamageOf10()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            PlayerDetonationMark mark = Skill<PlayerDetonationMark>(WakamoRig(scene));
            Assert.AreEqual(10, new SerializedObject(mark).FindProperty("baseDamage").intValue);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static string ArtName(SerializedProperty arts, string id)
    {
        for (int i = 0; i < arts.arraySize; i++)
        {
            SerializedProperty element = arts.GetArrayElementAtIndex(i);
            if (element.FindPropertyRelative("characterId").stringValue == id) return element.FindPropertyRelative("art").objectReferenceValue.name;
        }

        Assert.Fail("no art for " + id);
        return null;
    }

    [Test]
    public void Magazine_UsesTheAgreedNumbers()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            SerializedObject magazine = new SerializedObject(Skill<PlayerMagazine>(WakamoRig(scene)));
            Assert.AreEqual(0.8f, magazine.FindProperty("shotInterval").floatValue, 0.001f);
            Assert.AreEqual(0.3f, magazine.FindProperty("fastShotInterval").floatValue, 0.001f);
            Assert.AreEqual(4, magazine.FindProperty("fastShotCount").intValue);
            Assert.AreEqual(8, magazine.FindProperty("capacity").intValue);
            Assert.AreEqual(3, magazine.FindProperty("loadNormal").intValue);
            Assert.AreEqual(1, magazine.FindProperty("loadEmpowered").intValue);
            Assert.AreEqual(1.5f, magazine.FindProperty("empoweredMultiplier").floatValue, 0.001f);
            Assert.AreEqual(40f, magazine.FindProperty("quickReloadCost").floatValue, 0.001f, "4 segments");
            Assert.IsTrue(magazine.FindProperty("pierces").boolValue);

            AnimationClip reload = FindReloadClip();
            Assert.AreEqual(reload.length, magazine.FindProperty("reloadTime").floatValue, 0.01f, "reload time = Normal_Reload length");
            Assert.IsNotNull(magazine.FindProperty("muzzleFlashPrefab").objectReferenceValue, "muzzle flash");
            Assert.AreEqual("EnemyExplosion", magazine.FindProperty("muzzleFlashPrefab").objectReferenceValue.name, "Rio drone's blast, as asked");
            Assert.IsNotNull(magazine.FindProperty("muzzle").objectReferenceValue);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void Q_MarksForTenSeconds_WithSmokeAndBlast()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            SerializedObject mark = new SerializedObject(Skill<PlayerDetonationMark>(WakamoRig(scene)));
            Assert.AreEqual(10f, mark.FindProperty("markDuration").floatValue, 0.001f);
            Assert.AreEqual(5, mark.FindProperty("healAmount").intValue);
            Assert.IsNotNull(mark.FindProperty("markEffectPrefab").objectReferenceValue, "red smoke");
            Assert.IsNotNull(mark.FindProperty("detonationEffectPrefab").objectReferenceValue, "blast");
            Assert.IsNotNull(mark.FindProperty("cutIn").objectReferenceValue, "shares the HUD cut-in");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void Hud_HasABulletBarAboveTheHealthBar()
    {
        Scene scene = OpenScene(out bool wasOpen);
        try
        {
            MagazineBarUI bar = FindInScene<MagazineBarUI>(scene);
            Assert.IsNotNull(bar, "bullet bar in the HUD");
            SerializedProperty slots = new SerializedObject(bar).FindProperty("slots");
            Assert.AreEqual(8, slots.arraySize, "room for an overfilled magazine");
            Image first = (Image)slots.GetArrayElementAtIndex(0).objectReferenceValue;
            Assert.AreEqual("wakamo bullet", first.sprite.name);
            Assert.AreEqual(Image.Type.Filled, first.type, "reload progress fills it");
            // 使用者 2026-12-07：加黑框、放大一倍、順時鐘轉 45 度
            Outline outline = first.GetComponent<Outline>();
            Assert.IsNotNull(outline, "black frame");
            Assert.AreEqual(Color.black, outline.effectColor);
            Assert.AreEqual(new Vector2(80f, 120f), first.rectTransform.sizeDelta, "twice the first version (40 x 60)");
            Assert.AreEqual(-45f, Mathf.DeltaAngle(0f, first.rectTransform.localEulerAngles.z), 0.01f, "45° clockwise");

            PlayerHealthBarUI health = FindInScene<PlayerHealthBarUI>(scene);
            Vector3[] barCorners = new Vector3[4];
            Vector3[] healthCorners = new Vector3[4];
            ((RectTransform)bar.transform).GetWorldCorners(barCorners);
            ((RectTransform)health.transform).GetWorldCorners(healthCorners);
            Assert.GreaterOrEqual(barCorners[0].y, healthCorners[1].y - 0.5f, "sits on top of the health bar");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void Controller_ReloadsOnTheUpperBody_AndPlaysExOnQ()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        Assert.IsNotNull(controller, "Wakamo_BA.controller");
        bool hasReloading = false;
        foreach (AnimatorControllerParameter parameter in controller.parameters) hasReloading |= parameter.name == "Reloading";
        Assert.IsTrue(hasReloading, "Reloading parameter");

        AnimatorState reload = State(controller, 1, "Reload");
        Assert.AreEqual(FindReloadClip().length, ((AnimationClip)reload.motion).length, 0.01f);
        Assert.IsFalse(((AnimationClip)reload.motion).isLooping, "plays once");
        Assert.IsNotNull(State(controller, 1, "ExSkill").motion, "Q pose");
        Assert.IsNotNull(State(controller, 1, "Volley").motion, "one shot per trigger pull");
    }

    // 控制器實際播放的換彈片段 (Normal_Reload 的不循環副本)。
    // 不直接讀 glb：CH0175.glb 每次載入子資產都會讓 Unity 匯入器報 CompareApproximately 斷言 (測試會當成錯誤)
    private static AnimationClip FindReloadClip()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/STG game/resources/model/animation/CH0175_Normal_Reload_Once.anim");
        Assert.IsNotNull(clip, "CH0175_Normal_Reload_Once");
        return clip;
    }
}
