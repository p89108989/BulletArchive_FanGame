using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Perorozilla 重新設計 (使用者 2026-12-08) 的 Prefab / 場景設定：
// 石塊一次 3 個、機率掉道具箱；新增水球；召喚 4 隻 (兩藍兩黃) 帶四色屬性盾；雷射只剩追蹤；
// 落地光圈紅色；吸收 / 暈眩；玩家可以變成雞，HUD 有連打進度條
public class PerorozillaRedesignBuildTests
{
    private const string BossPath = "Assets/STG game/resources/prefab/Boss_Perorozilla.prefab";
    private const string MinionPath = "Assets/STG game/resources/prefab/Peroro_Minion.prefab";
    private const string BeamPath = "Assets/STG game/resources/prefab/Boss_Beam.prefab";
    private const string ControllerPath = "Assets/STG game/resources/prefab/Boss_Perorozilla.controller";
    private const string HudPath = "Assets/STG game/resources/prefab/UI/BattleHUD.prefab";
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    private static GameObject Load(string path)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab, path);
        return prefab;
    }

    private static SerializedObject Serialized(Object target)
    {
        Assert.IsNotNull(target);
        return new SerializedObject(target);
    }

    [Test]
    public void Debris_ThrowsThreeRocks_ThatSometimesDropAnEnergyBox()
    {
        SerializedObject debris = Serialized(Load(BossPath).GetComponent<BossDebrisAttack>());

        Assert.AreEqual(3, debris.FindProperty("debrisPerAttack").intValue);
        Object box = debris.FindProperty("itemBoxPrefab").objectReferenceValue;
        Assert.IsNotNull(box);
        Assert.IsNotNull(((GameObject)box).GetComponent<EnergyBox>());
        Assert.IsNotNull(((GameObject)box).GetComponentInChildren<Renderer>(), "Kotori box model");
        Assert.That(debris.FindProperty("itemBoxChance").floatValue, Is.InRange(0.05f, 0.95f));
        Assert.IsTrue(debris.FindProperty("waitForTurn").boolValue, "basic attacks never get skipped");
    }

    // Kotori 箱子的 glb 是躺著的：模型的 +Z 才是箱子的上方。繞 X 轉 -90 度立起來 = 蓋子直立在後、彈藥在前 (使用者 2026-12-09 附圖確認)；
    // 立起來後仍站在地面上
    private static Bounds BakedBounds(GameObject root)
    {
        Vector3 min = Vector3.one * float.MaxValue;
        Vector3 max = Vector3.one * float.MinValue;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
        {
            Mesh mesh;
            bool baked = renderer is SkinnedMeshRenderer;
            if (renderer is SkinnedMeshRenderer skinned)
            {
                mesh = new Mesh();
                skinned.BakeMesh(mesh, true);
            }
            else mesh = renderer.GetComponent<MeshFilter>().sharedMesh;

            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 world = renderer.transform.localToWorldMatrix.MultiplyPoint3x4(vertex);
                min = Vector3.Min(min, world);
                max = Vector3.Max(max, world);
            }
            if (baked) Object.DestroyImmediate(mesh);
        }
        Bounds bounds = new Bounds();
        bounds.SetMinMax(min, max);
        return bounds;
    }

    [Test]
    public void EnergyBox_Model_IsUpright()
    {
        GameObject box = Load("Assets/STG game/resources/prefab/Perorozilla/EnergyBox.prefab");
        Transform model = box.transform.Find("Model").GetChild(0);
        Assert.Greater(Vector3.Dot(model.forward, Vector3.up), 0.99f, "the model's +Z (top of the box) points up");
        Assert.Greater(Vector3.Dot(model.up, Vector3.back), 0.99f, "lid behind, ammo facing the camera");

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(box);
        try
        {
            // 骨架網格的 Renderer.bounds 比模型大，量實際的頂點 (使用者 2026-12-10：看起來比醫療包小)
            Bounds bounds = BakedBounds(instance);
            Assert.That(bounds.min.y, Is.InRange(0f, 0.5f), "resting on the ground");
            // 使用者 2026-12-10：放大到跟醫療包差不多 (醫療包約 3.3 × 3.65 × 2.7 m)
            Assert.AreEqual(3.6f, bounds.size.y, 0.1f, "about as tall as the heal pack");
            Assert.Greater(bounds.size.x, 3f, "about as wide as the heal pack");
            Assert.AreEqual(3.6f, box.GetComponent<SphereCollider>().radius, 0.01f, "pickup range grows with it");
            Assert.AreEqual(0f, bounds.center.x, 0.1f, "centred on the spin axis");
            Assert.AreEqual(0f, bounds.center.z, 0.1f, "centred on the spin axis");
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    [Test]
    public void WaterBall_IsLobbedAndSpreadsARipple()
    {
        SerializedObject water = Serialized(Load(BossPath).GetComponent<BossWaterBallAttack>());

        Assert.IsNotNull(water.FindProperty("animator").objectReferenceValue);
        Assert.IsNotNull(water.FindProperty("mouth").objectReferenceValue);
        Object ball = water.FindProperty("waterBallPrefab").objectReferenceValue;
        Assert.IsNotNull(ball);
        Assert.IsNotNull(((GameObject)ball).GetComponent<ArcProjectile>());
        Object ripple = water.FindProperty("ripplePrefab").objectReferenceValue;
        Assert.IsNotNull(ripple);
        Assert.IsNotNull(((GameObject)ripple).GetComponent<WaterRipple>());
        Assert.IsNotNull(water.FindProperty("warningPrefab").objectReferenceValue, "landing warning");
        Assert.AreEqual(9f, water.FindProperty("attackInterval").floatValue, 0.001f, "one water ball every 9 s");
    }

    [Test]
    public void Summon_FourChickens_TwoBlueTwoYellow_WithAllFourShieldColours()
    {
        SerializedObject summon = Serialized(Load(BossPath).GetComponent<BossSummonAttack>());

        Assert.AreEqual(4, summon.FindProperty("summonCount").intValue);
        SerializedProperty polarities = summon.FindProperty("minionPolarities");
        var counts = new Dictionary<int, int>();
        for (int i = 0; i < polarities.arraySize; i++)
        {
            int value = polarities.GetArrayElementAtIndex(i).enumValueIndex;
            counts[value] = counts.TryGetValue(value, out int n) ? n + 1 : 1;
        }
        Assert.AreEqual(2, counts[(int)BulletPolarity.Blue]);
        Assert.AreEqual(2, counts[(int)BulletPolarity.Yellow]);
        Assert.IsFalse(counts.ContainsKey((int)BulletPolarity.None), "no red chicken");

        SerializedProperty shields = summon.FindProperty("shieldColors");
        var colours = new HashSet<int>();
        for (int i = 0; i < shields.arraySize; i++) colours.Add(shields.GetArrayElementAtIndex(i).enumValueIndex);
        Assert.AreEqual(4, colours.Count);
    }

    [Test]
    public void Chicken_HasASphereShield_WithAMaterialPerColour()
    {
        ColorShield shield = Load(MinionPath).GetComponent<ColorShield>();
        SerializedObject serialized = Serialized(shield);

        Assert.IsNotNull(serialized.FindProperty("sphere").objectReferenceValue);
        SerializedProperty materials = serialized.FindProperty("colorMaterials");
        Assert.AreEqual(4, materials.arraySize);
        for (int i = 0; i < 4; i++) Assert.IsNotNull(materials.GetArrayElementAtIndex(i).objectReferenceValue, ((AttackColor)i).ToString());
    }

    [Test]
    public void Laser_OnlyTracksThePlayer_AndItsGroundRingIsRed()
    {
        SerializedObject laser = Serialized(Load(BossPath).GetComponent<BossLaserAttack>());
        Assert.AreEqual(1f, laser.FindProperty("trackingChance").floatValue, 0.001f);

        bool foundRipple = false;
        foreach (ParticleSystem system in Load(BeamPath).GetComponentsInChildren<ParticleSystem>(true))
        {
            if (!system.name.Contains("Ripple")) continue;

            foundRipple = true;
            Color color = system.main.startColor.color;
            Assert.Greater(color.r, color.g + 0.4f, system.name + " is red");
        }
        Assert.IsTrue(foundRipple);
    }

    // 召喚、雷射、吸收合併成一個波次事件 (使用者 2026-12-08)：雞在場 30~40 秒，中間約 20 秒有一次雷射
    [Test]
    public void WaveCycle_KeepsChickensOut30To40Seconds_WithALaserInTheMiddle()
    {
        GameObject boss = Load(BossPath);
        SerializedObject cycle = Serialized(boss.GetComponent<BossWaveCycle>());
        Assert.AreEqual(boss.GetComponent<BossSummonAttack>(), cycle.FindProperty("summonStep").objectReferenceValue);
        Assert.AreEqual(boss.GetComponent<BossLaserAttack>(), cycle.FindProperty("laserStep").objectReferenceValue);
        Assert.AreEqual(boss.GetComponent<BossAbsorbAttack>(), cycle.FindProperty("absorbStep").objectReferenceValue);

        // 時間都從召喚開始算；小雞約在召喚後 4~5 秒落地
        const float landing = 4.5f;
        SerializedObject laser = Serialized(boss.GetComponent<BossLaserAttack>());
        float beamStart = cycle.FindProperty("laserTime").floatValue + laser.FindProperty("beamStartTime").floatValue;
        float laserEnd = cycle.FindProperty("laserTime").floatValue + laser.FindProperty("animationDuration").floatValue;
        float absorbTime = cycle.FindProperty("absorbTime").floatValue;
        float swallow = absorbTime + Serialized(boss.GetComponent<BossAbsorbAttack>()).FindProperty("windup").floatValue;

        Assert.That(swallow - landing, Is.InRange(30f, 40f), "chickens on the field");
        Assert.That(beamStart - landing, Is.InRange(12f, 22f), "the beam is around the middle");
        Assert.LessOrEqual(laserEnd, absorbTime, "the laser is over before the absorb");
        // 預約要比最長的普通攻擊 (水球 4 秒) 早，事件才不會被擠後
        float waterBall = Serialized(boss.GetComponent<BossWaterBallAttack>()).FindProperty("attackDuration").floatValue;
        Assert.GreaterOrEqual(cycle.FindProperty("reserveLead").floatValue, waterBall);
    }

    [Test]
    public void WaterBall_HasAWaterRing_AndDropletTrail()
    {
        GameObject ball = (GameObject)Serialized(Load(BossPath).GetComponent<BossWaterBallAttack>()).FindProperty("waterBallPrefab").objectReferenceValue;
        Assert.IsNotNull(ball);

        Transform ring = ball.transform.Find("WaterRing");
        Assert.IsNotNull(ring, "water ring around the bubble");
        Assert.IsNotNull(ring.GetComponent<Renderer>());
        Assert.IsNotNull(ball.GetComponentInChildren<ParticleSystem>(true), "droplet trail");
        // 使用者 2026-12-09：護盾的 Hologram 有網格紋路，看起來像沒貼材質；要像水滴一樣微微透光
        Material water = ball.transform.Find("Bubble").GetComponent<Renderer>().sharedMaterial;
        Assert.AreEqual("STG/WaterDrop", water.shader.name, "no hologram grid");
        Assert.GreaterOrEqual(water.renderQueue, 3000, "see-through");
        Assert.That(water.GetColor("_Color").a, Is.InRange(0.3f, 0.75f), "centre lets a little light through");
        Assert.Greater(water.GetColor("_RimColor").a, water.GetColor("_Color").a, "edges more solid, like a droplet");
        Assert.AreEqual("STG/WaterDrop", ring.GetComponent<Renderer>().sharedMaterial.shader.name);
    }

    [Test]
    public void LaserEyes_AreSeeThrough_WithABlueFlame()
    {
        GameObject beam = Load(BeamPath);
        Material eyeBall = beam.transform.Find("Muzzle/EyeBall").GetComponent<Renderer>().sharedMaterial;
        // 保留卡通光球風格；周圍透明、往中間漸層到完全不透明，漸層集中在外圈 (使用者 2026-12-09：像 0/20/80/100)
        Assert.AreEqual("STG/ToonBeam", eyeBall.shader.name);
        Assert.GreaterOrEqual(eyeBall.renderQueue, 3000, "transparent rim, eyes show through there");
        Assert.AreEqual(1f, eyeBall.GetFloat("_Alpha"), 0.001f, "centre fully opaque");
        Assert.That(eyeBall.GetFloat("_EdgeFade"), Is.InRange(0.3f, 0.8f), "only the outer ring fades");
        Assert.AreEqual(0f, eyeBall.GetColor("_OutlineColor").a, 0.001f, "no dark outline around a see-through rim");
        Assert.AreNotEqual("Battle_LaserBall", eyeBall.name, "Toki / Arisu share that material");

        // 放在 MuzzleGlow 底下：BossBeamVisual 只播 muzzleParticles (含子物件)，放旁邊不會播
        Transform flame = beam.transform.Find("Muzzle/MuzzleGlow/BlueFlame");
        Assert.IsNotNull(flame);
        ParticleSystem system = flame.GetComponent<ParticleSystem>();
        Color color = system.main.startColor.color;
        Assert.Greater(color.b, color.r, "blue");
        Assert.GreaterOrEqual(color.a, 0.5f, "fairly solid");

        // 火焰圍著眼睛一圈 (不是推到光束射出去的方向)，用雜訊讓火舌像波一樣晃動
        ParticleSystem.ShapeModule shape = system.shape;
        Assert.That(shape.shapeType, Is.EqualTo(ParticleSystemShapeType.Circle).Or.EqualTo(ParticleSystemShapeType.Donut));
        Assert.LessOrEqual(Mathf.Abs(shape.position.z), 5f, "around the eye, not out along the beam");
        Assert.Greater(shape.radius, 8f, "ring around the eye ball");
        Assert.IsTrue(system.noise.enabled, "wavy flames");
    }

    // 砲台被打掉也有機率掉能量道具箱 (使用者 2026-12-09)
    [Test]
    public void Turret_SometimesDropsAnEnergyBox()
    {
        GameObject turret = Load("Assets/STG game/resources/prefab/EnemyTurret.prefab");
        HealPackDrop energyDrop = System.Array.Find(turret.GetComponents<HealPackDrop>(),
            d => Serialized(d).FindProperty("healPackPrefab").objectReferenceValue is GameObject item && item.GetComponent<EnergyBox>() != null);
        Assert.IsNotNull(energyDrop, "a drop that spawns the energy box");
        Assert.That(Serialized(energyDrop).FindProperty("dropChance").floatValue, Is.InRange(0.05f, 0.95f));
        Assert.IsTrue(System.Array.Exists(turret.GetComponents<HealPackDrop>(),
            d => Serialized(d).FindProperty("healPackPrefab").objectReferenceValue is GameObject item && item.GetComponent<HealPack>() != null), "still drops heal packs");
    }

    [Test]
    public void Boss_CanAbsorbAndBeStunned()
    {
        GameObject boss = Load(BossPath);
        Assert.IsNotNull(boss.GetComponent<BossPower>());
        SerializedObject absorb = Serialized(boss.GetComponent<BossAbsorbAttack>());
        Assert.IsNotNull(absorb.FindProperty("animator").objectReferenceValue);
        Assert.IsNotNull(absorb.FindProperty("mouth").objectReferenceValue);
        Assert.AreEqual(15, absorb.FindProperty("playerAbsorbDamage").intValue);
        Assert.AreEqual(1.5f, absorb.FindProperty("stunDamageMultiplier").floatValue, 0.001f);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var parameters = new Dictionary<string, AnimatorControllerParameterType>();
        foreach (AnimatorControllerParameter parameter in controller.parameters) parameters[parameter.name] = parameter.type;
        Assert.AreEqual(AnimatorControllerParameterType.Trigger, parameters["Absorb"]);
        Assert.AreEqual(AnimatorControllerParameterType.Trigger, parameters["WaterBall"]);
        Assert.AreEqual(AnimatorControllerParameterType.Bool, parameters["Groggy"]);
    }

    [Test]
    public void Absorb_HasSuctionWind_AndStunStars()
    {
        SerializedObject absorb = Serialized(Load(BossPath).GetComponent<BossAbsorbAttack>());

        foreach (string field in new[] { "suctionEffect", "stunEffect" })
        {
            GameObject effect = (GameObject)absorb.FindProperty(field).objectReferenceValue;
            Assert.IsNotNull(effect, field);
            Assert.IsNotNull(effect.GetComponentInChildren<ParticleSystem>(true), field);
        }
    }

    [Test]
    public void ChickenShield_WaitsForTheLandingAnimation()
    {
        GameObject minion = Load(MinionPath);
        float appear = Serialized(minion.GetComponent<PeroroMinion>()).FindProperty("appearDuration").floatValue;

        Assert.AreEqual(appear, Serialized(minion.GetComponent<ColorShield>()).FindProperty("appearDelay").floatValue, 0.001f);
    }

    [Test]
    public void Hud_HasTheChickenEscapeBar()
    {
        ChickenEscapeBarUI bar = Load(HudPath).GetComponentInChildren<ChickenEscapeBarUI>(true);
        Assert.IsNotNull(bar);
        SerializedObject serialized = Serialized(bar);
        Assert.IsNotNull(serialized.FindProperty("root").objectReferenceValue);
        Assert.IsNotNull(serialized.FindProperty("fill").objectReferenceValue);
    }

    [Test]
    public void Player_CanTurnIntoAChicken()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            PlayerChickenForm chicken = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (chicken == null) chicken = root.GetComponentInChildren<PlayerChickenForm>(true);
            }

            Assert.IsNotNull(chicken);
            Assert.IsNotNull(Serialized(chicken).FindProperty("chickenPrefab").objectReferenceValue);
            Assert.IsNotNull(chicken.GetComponent<PlayerActionLock>());
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
