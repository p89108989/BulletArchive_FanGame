using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Boss Wakamo HoverCraft 第一階段 (Tools/STG/Build Boss HoverCraft 產生) 的 Prefab 設定 (使用者 2026-12-10)
public class HoverWakamoBuildTests
{
    private const string BossPath = "Assets/STG game/resources/prefab/Boss_HoverCraft.prefab";
    private const string ControllerPath = "Assets/STG game/resources/prefab/Boss_HoverWakamo.controller";
    private const string ProfilePath = "Assets/STG game/resources/prefab/BossProfiles/Boss_HoverCraft.asset";
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    private static GameObject Load(string path)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab, path);
        return prefab;
    }

    private static SerializedObject Serialized<T>(GameObject root) where T : Component
    {
        T component = root.GetComponent<T>();
        Assert.IsNotNull(component, typeof(T).Name + " on " + root.name);
        return new SerializedObject(component);
    }

    [Test]
    public void Boss_HasFiveHundredHealth_AndEveryPhaseOnePart()
    {
        GameObject boss = Load(BossPath);
        Assert.AreEqual(500, Serialized<EnemyHealth>(boss).FindProperty("maxHealth").intValue);
        foreach (System.Type type in new[]
        {
            typeof(HoverWakamoBrain), typeof(HoverWakamoOpening), typeof(HoverWakamoNormalAttack), typeof(HoverWakamoSixShot),
            typeof(HoverOverflowMechanic), typeof(BossLineShooter), typeof(BossHandOver), typeof(HoverCraftTransition), typeof(HoverWakamoPhase), typeof(EnemyHitFlash),
        })
        {
            Assert.IsNotNull(boss.GetComponent(type), type.Name);
        }
        Assert.IsNotNull(boss.GetComponentInChildren<HoverMechanicHud>(true));
        Assert.IsTrue(boss.GetComponentsInChildren<Collider>(true).Any(c => c.gameObject.layer == LayerMask.NameToLayer("Enemy")), "player shots can hit her");
        // 第一階段打倒後不退場，交棒給氣墊船
        Assert.IsNull(boss.GetComponent<BossDeathPerformance>(), "phase 1 hands over instead of ending the fight");
    }

    [Test]
    public void BossModel_UsesNonMetalMaterials_LikeThePlayerWakamo()
    {
        GameObject boss = Load(BossPath);
        int checkedMaterials = 0;
        foreach (Renderer renderer in boss.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material == null || !material.HasProperty("metallicFactor")) continue;
                Assert.AreEqual(0f, material.GetFloat("metallicFactor"), 0.001f, renderer.name + " / " + material.name + " is too dark when metallic");
                checkedMaterials++;
            }
        }
        Assert.Greater(checkedMaterials, 0);
    }

    [Test]
    public void FireRatePickup_RamenBowl_StandsUpright()
    {
        BuffPickup pickup = AssetDatabase.LoadAssetAtPath<BuffPickup>("Assets/STG game/resources/prefab/HoverCraft/HoverBuff_FireRate.prefab");
        Assert.IsNotNull(pickup);
        Transform model = pickup.transform.Find("Model");
        Transform glb = model.GetChild(0);
        // glb 是 +Z 朝上 (和能量箱一樣)，要繞 X 轉 -90 度
        Assert.Less(Quaternion.Angle(glb.localRotation, Quaternion.Euler(-90f, 0f, 0f)), 0.5f);
    }

    [Test]
    public void Aura_IsFlameTongues_NotRibbonsOrSmoke()
    {
        SerializedObject mechanic = Serialized<HoverOverflowMechanic>(Load(BossPath));
        GameObject aura = (GameObject)mechanic.FindProperty("auraPrefab").objectReferenceValue;
        Assert.IsNotNull(aura);
        int flames = 0;
        bool loops = false;
        foreach (ParticleSystem ps in aura.GetComponentsInChildren<ParticleSystem>(true))
        {
            Assert.IsFalse(ps.trails.enabled, ps.name + ": no ribbons (third round)");
            Material material = ps.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            Assert.IsFalse(material != null && material.name == "Explosion_Smoke", ps.name + " should not be a smoke puff");
            Texture texture = material != null ? material.GetTexture("_BaseMap") : null;
            if (texture == null || texture.name != "Wakamo_FlameTongue") continue;
            flames++;
            Assert.IsTrue(ps.main.startSize3D, "flame tongues are taller than wide");
            Assert.Greater(ps.main.startSizeY.constantMin, ps.main.startSizeX.constantMax);
            loops |= ps.main.loop;
            // Unity 的 velocityOverLifetime 三軸要同一種模式，混用時整個速度不作用 (火舌不會往上竄)
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            if (velocity.enabled)
            {
                Assert.AreEqual(velocity.x.mode, velocity.y.mode, ps.name + ": velocity axes share one mode");
                Assert.AreEqual(velocity.y.mode, velocity.z.mode, ps.name + ": velocity axes share one mode");
                Assert.Greater(velocity.y.constantMin, 0f, ps.name + " rises");
            }
        }
        Assert.GreaterOrEqual(flames, 2, "a burst of flame tongues + the ongoing tail");
        Assert.IsTrue(loops, "the flame tail keeps burning during the mechanic");
    }

    [Test]
    public void Mechanic_HasTheDebuffOrb_AndStatusArrows()
    {
        SerializedObject mechanic = Serialized<HoverOverflowMechanic>(Load(BossPath));
        HomingOrb orb = (HomingOrb)mechanic.FindProperty("debuffOrbPrefab").objectReferenceValue;
        StatusArrows arrows = (StatusArrows)mechanic.FindProperty("statusArrowsPrefab").objectReferenceValue;
        Assert.IsNotNull(orb);
        Assert.IsNotNull(arrows);
        SerializedObject arrowSettings = new SerializedObject(arrows);
        GameObject rising = (GameObject)arrowSettings.FindProperty("rising").objectReferenceValue;
        GameObject falling = (GameObject)arrowSettings.FindProperty("falling").objectReferenceValue;
        Assert.IsNotNull(rising);
        Assert.IsNotNull(falling);
        Assert.Greater(rising.GetComponent<ParticleSystem>().velocityOverLifetime.y.constant, 0f, "buff arrows float up");
        Assert.Less(falling.GetComponent<ParticleSystem>().velocityOverLifetime.y.constant, 0f, "debuff arrows fall");
    }

    [Test]
    public void Controller_HasEveryState_WithDeathPlayingOnce()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        Assert.IsNotNull(controller);
        string[] states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
        CollectionAssert.IsSubsetOf(new[] { "Idle", "Attack", "Exs", "Panic", "Death", "Callsign" }, states);
        AnimatorState death = controller.layers[0].stateMachine.states.First(s => s.state.name == "Death").state;
        Assert.IsFalse(((AnimationClip)death.motion).isLooping);
        Assert.IsTrue(controller.parameters.Any(p => p.name == "Death"), "BossDeathPerformance fires the Death trigger");
    }

    [Test]
    public void Shots_AreTheRedEmpoweredLine_AtOneAndThreeQuarterSize()
    {
        GameObject boss = Load(BossPath);
        SerializedObject shooter = Serialized<BossLineShooter>(boss);
        Assert.IsNotNull(shooter.FindProperty("shotPrefab").objectReferenceValue);
        Assert.IsNotNull(shooter.FindProperty("trailPrefab").objectReferenceValue, "the empowered 4th-shot glow");
        Assert.AreEqual(1.75f, shooter.FindProperty("trailScale").floatValue, 0.001f);
        Color color = shooter.FindProperty("color").colorValue;
        Assert.Greater(color.r, 0.8f);
        Assert.Less(color.g, 0.3f);
        Assert.AreEqual(3, shooter.FindProperty("damage").intValue);
        Assert.IsNotNull(Serialized<HoverWakamoSixShot>(boss).FindProperty("muzzle").objectReferenceValue);
    }

    // 使用者 2026-12-11：舊氣墊船電場的紅色雷光搬到 Wakamo 施放特殊機制時的腳下，舊電場刪除
    [Test]
    public void Mechanic_HasTheRedLightningAtHerFeet_AndTheOldElectricFieldIsGone()
    {
        SerializedObject mechanic = Serialized<HoverOverflowMechanic>(Load(BossPath));
        GameObject field = (GameObject)mechanic.FindProperty("footFieldPrefab").objectReferenceValue;
        Assert.IsNotNull(field, "foot lightning");
        ParticleSystemRenderer[] particles = field.GetComponentsInChildren<ParticleSystemRenderer>(true);
        ParticleSystemRenderer bolts = particles.FirstOrDefault(r => r.renderMode == ParticleSystemRenderMode.Mesh);
        Assert.IsNotNull(bolts, "lightning bolt meshes");
        Assert.Greater(bolts.meshCount, 0);
        Color color = bolts.GetComponent<ParticleSystem>().main.startColor.color;
        Assert.Greater(color.r, color.g * 2f, "red");
        // 加亮混合的紅色疊在淺藍地板上會爆成白色：雷光與電花要用一般透明混合
        foreach (ParticleSystemRenderer renderer in particles)
        {
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, renderer.sharedMaterial.GetFloat("_DstBlend"), renderer.name + " is additive");
        }

        Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/resources/prefab/HoverCraft/HoverShip_ElectricField.prefab"), "old field prefab deleted");
        Assert.IsNull(System.Type.GetType("ElectricField, Assembly-CSharp"), "old field script deleted");
    }

    [Test]
    public void Mechanic_UsesTwentyHealthBuffRunes_RedRunes_AndThreePickups()
    {
        GameObject boss = Load(BossPath);
        SerializedObject mechanic = Serialized<HoverOverflowMechanic>(boss);
        Assert.IsNotNull(mechanic.FindProperty("bombMarkPrefab").objectReferenceValue);
        Assert.IsNotNull(mechanic.FindProperty("detonationPrefab").objectReferenceValue);
        Assert.IsNotNull(mechanic.FindProperty("animator").objectReferenceValue, "Callsign intro");
        Assert.IsNotNull(mechanic.FindProperty("auraPrefab").objectReferenceValue, "aura burst");
        Assert.IsNotNull(mechanic.FindProperty("runeSmokePrefab").objectReferenceValue, "red smoke where runes appear");
        foreach (string field in new[] { "buffRunePrefab", "debuffRunePrefab" })
        {
            OverflowRune rune = (OverflowRune)mechanic.FindProperty(field).objectReferenceValue;
            Assert.IsNotNull(rune, field);
            SerializedObject health = new SerializedObject(rune.GetComponent<EnemyHealth>());
            Assert.AreEqual(20, health.FindProperty("maxHealth").intValue);
            Assert.IsFalse(health.FindProperty("countsAsKill").boolValue, "runes are not kills");
            Assert.IsTrue(rune.GetComponentsInChildren<Renderer>(true).Length > 0, field + " has a model");
            Assert.AreEqual(LayerMask.NameToLayer("Enemy"), rune.GetComponentInChildren<Collider>(true).gameObject.layer);
            Assert.IsNull(rune.GetComponentInChildren<RotorSpin>(true), "runes stay still, facing the boss");
            Assert.AreEqual(rune.transform.Find("Model"), new SerializedObject(rune).FindProperty("floatingModel").objectReferenceValue, "the model bobs up and down");
            SerializedProperty pickups = new SerializedObject(rune).FindProperty("pickupPrefabs");
            Assert.AreEqual(3, pickups.arraySize);
            for (int i = 0; i < 3; i++)
            {
                BuffPickup pickup = (BuffPickup)pickups.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsNotNull(pickup);
                Assert.IsTrue(pickup.GetComponentsInChildren<Renderer>(true).Length > 0);
            }
        }
    }

    [Test]
    public void Opening_HasAMissile_AnExplosion_AndSmoke()
    {
        SerializedObject opening = Serialized<HoverWakamoOpening>(Load(BossPath));
        Assert.IsNotNull(opening.FindProperty("model").objectReferenceValue);
        Assert.IsNotNull(opening.FindProperty("missilePrefab").objectReferenceValue);
        Assert.IsNotNull(opening.FindProperty("explosionPrefab").objectReferenceValue);
        Assert.IsNotNull(opening.FindProperty("smokePrefab").objectReferenceValue);
    }

    [Test]
    public void Profile_PointsAtThePrefab_WithTheHoverCraftPortrait()
    {
        BossProfile profile = AssetDatabase.LoadAssetAtPath<BossProfile>(ProfilePath);
        Assert.IsNotNull(profile);
        Assert.AreEqual(Load(BossPath), profile.BossPrefab);
        Assert.IsNotNull(profile.Portrait);
        Assert.IsFalse(profile.LimitsPlayerArea, "the normal camera sees the whole field");
        Assert.AreEqual(0, profile.SkyPreset, "the Wakamo fight stays in daytime");
    }

    [Test]
    public void ScenePlayer_HasBuffModifiers()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            PlayerHealth player = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<PlayerHealth>(true)).FirstOrDefault(p => p != null);
            Assert.IsNotNull(player);
            Assert.IsNotNull(player.GetComponent<PlayerStatModifiers>());
        }
        finally
        {
            if (opened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 音效 (使用者 2026-12-11 指定)：開場 / 退場 / 六連射 / 特殊機制的 Wakamo 語音
    [Test]
    public void Wakamo_VoiceLinesAreTheOnesTheUserPicked()
    {
        GameObject boss = Load(BossPath);
        Assert.AreEqual("wakamo_battle_entrance_3", VoiceClip(boss.GetComponent<HoverWakamoOpening>(), "entranceVoice"));
        Assert.AreEqual("wakamo_battle_retire", VoiceClip(boss.GetComponent<HoverCraftTransition>(), "retireVoice"));
        Assert.AreEqual("wakamo_exskill_level_1", VoiceClip(boss.GetComponent<HoverWakamoSixShot>(), "voice"));
        Assert.AreEqual("wakamo_exskill_level_3", VoiceClip(boss.GetComponent<HoverOverflowMechanic>(), "castVoice"));
    }

    private static string VoiceClip(Component component, string field)
    {
        Assert.IsNotNull(component, field);
        SerializedProperty sound = new SerializedObject(component).FindProperty(field);
        Assert.IsNotNull(sound, component.GetType().Name + "." + field);
        Object clip = sound.FindPropertyRelative("clip").objectReferenceValue;
        return clip != null ? clip.name : null;
    }
}
