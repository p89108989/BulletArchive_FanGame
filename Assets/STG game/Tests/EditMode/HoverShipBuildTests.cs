using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// HoverCraft 第二階段 (氣墊船，Tools/STG/Build Boss HoverCraft 一起產生) 的 Prefab 設定 (使用者 2026-12-10)
public class HoverShipBuildTests
{
    private const string ShipPath = "Assets/STG game/resources/prefab/Boss_HoverShip.prefab";
    private const string Phase1Path = "Assets/STG game/resources/prefab/Boss_HoverCraft.prefab";
    private const string EnergyBoxPath = "Assets/STG game/resources/prefab/Perorozilla/EnergyBox.prefab";
    // 場地最上緣 (畫面上方)
    private const float FieldTopZ = -9f;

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

    // 蒙皮網格的 Renderer.bounds 比實際大，用烘出來的頂點量
    private static Bounds BakedBounds(GameObject root)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(root);
        try
        {
            instance.transform.position = Vector3.zero;
            bool found = false;
            Bounds bounds = new Bounds();
            foreach (SkinnedMeshRenderer skinned in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh baked = new Mesh();
                // 烘出來的頂點已經帶著骨骼的縮放，只再套位置與旋轉
                skinned.BakeMesh(baked, false);
                Matrix4x4 pose = Matrix4x4.TRS(skinned.transform.position, skinned.transform.rotation, Vector3.one);
                foreach (Vector3 v in baked.vertices)
                {
                    Vector3 world = pose.MultiplyPoint3x4(v);
                    if (!found) { bounds = new Bounds(world, Vector3.zero); found = true; }
                    else bounds.Encapsulate(world);
                }
                Object.DestroyImmediate(baked);
            }
            Assert.IsTrue(found, "ship has a mesh");
            return bounds;
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    [Test]
    public void Ship_HasAThousandHealth_AndEveryAttack()
    {
        GameObject ship = Load(ShipPath);
        Assert.AreEqual(1000, Serialized<EnemyHealth>(ship).FindProperty("maxHealth").intValue);
        foreach (System.Type type in new[]
        {
            typeof(HoverShipBrain), typeof(HoverShipMortar), typeof(HoverShipEmpOrbs), typeof(HoverShipRingMissiles),
            typeof(BossDeathPerformance), typeof(EnemyHitFlash),
        })
        {
            Assert.IsNotNull(ship.GetComponent(type), type.Name);
        }
        Assert.IsTrue(ship.GetComponentsInChildren<Collider>(true).Any(c => c.gameObject.layer == LayerMask.NameToLayer("Enemy")), "player shots can hit it");
    }

    [Test]
    public void Ship_AttacksAreWired()
    {
        GameObject ship = Load(ShipPath);
        SerializedObject brain = Serialized<HoverShipBrain>(ship);
        Assert.IsNotNull(brain.FindProperty("mortar").objectReferenceValue);
        Assert.IsNotNull(brain.FindProperty("empOrbs").objectReferenceValue);
        Assert.IsNotNull(brain.FindProperty("ringMissiles").objectReferenceValue);
        Assert.IsNotNull(brain.FindProperty("animator").objectReferenceValue);
        Assert.IsNotNull(brain.FindProperty("statusArrowsPrefab").objectReferenceValue);

        SerializedObject mortar = Serialized<HoverShipMortar>(ship);
        Assert.AreEqual(Load(EnergyBoxPath), mortar.FindProperty("itemBoxPrefab").objectReferenceValue, "shells can drop ammo boxes");
        Assert.IsNotNull(mortar.FindProperty("warningPrefab").objectReferenceValue);
        Assert.IsNotNull(mortar.FindProperty("muzzle").objectReferenceValue);

        SerializedObject orbs = Serialized<HoverShipEmpOrbs>(ship);
        Assert.IsNotNull(orbs.FindProperty("nodePrefab").objectReferenceValue);
        Assert.AreEqual(2, orbs.FindProperty("muzzles").arraySize, "two cannons");

        SerializedObject missiles = Serialized<HoverShipRingMissiles>(ship);
        Assert.IsNotNull(missiles.FindProperty("discWarningPrefab").objectReferenceValue);
        Assert.IsNotNull(missiles.FindProperty("ringWarningPrefab").objectReferenceValue);
    }

    [Test]
    public void Ship_ControllerHasEveryMove_AndADeathTrigger()
    {
        Animator animator = Load(ShipPath).GetComponentInChildren<Animator>(true);
        AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
        Assert.IsNotNull(controller);
        string[] states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
        foreach (string state in new[] { "Normal_Idle", "Normal_Attack_Start", "Normal_Attack_Ing", "Normal_Attack_End", "Exs_01", "Exs_02", "Death" })
        {
            CollectionAssert.Contains(states, state);
        }
        Assert.IsTrue(controller.parameters.Any(p => p.name == "Death"));
    }

    // 使用者 2026-12-10：氣墊船和 Binah 不同，至少一半的船身在場地上
    [Test]
    public void Phase1_HandsOverToTheShip_StoppingWithAtLeastHalfTheHullOnTheField()
    {
        GameObject phase1 = Load(Phase1Path);
        SerializedObject transition = Serialized<HoverCraftTransition>(phase1);
        Assert.AreEqual(Load(ShipPath).GetComponent<HoverShipBrain>(), transition.FindProperty("shipPrefab").objectReferenceValue);
        Assert.IsNotNull(transition.FindProperty("apachePrefab").objectReferenceValue, "the Apache");
        Assert.IsNotNull(transition.FindProperty("ropePrefab").objectReferenceValue, "the rope ladder");

        Bounds hull = BakedBounds(Load(ShipPath));
        float stopZ = transition.FindProperty("shipStopPosition").vector3Value.z;
        float onField = Mathf.Clamp(hull.max.z + stopZ - FieldTopZ, 0f, hull.size.z);
        Assert.GreaterOrEqual(onField / hull.size.z, 0.5f, "at least half the hull is on the field");
        // 使用者 2026-12-10 第二輪放大：船上的 Wakamo 約玩家大小 → 船身約 95 m
        Assert.That(hull.size.z, Is.InRange(85f, 110f), "about 95 m long");
    }

    // 外圈環形警示要看得到：沒有 UV 的環形網格不能用圓形貼圖，紅色在淺藍地板上要夠濃
    [Test]
    public void RingWarning_IsSolidRed_NotATexturedQuadMaterial()
    {
        GroundRingWarning warning = Load("Assets/STG game/resources/prefab/HoverCraft/HoverShip_RingWarning.prefab").GetComponent<GroundRingWarning>();
        Assert.IsNotNull(warning);
        foreach (MeshRenderer renderer in warning.GetComponentsInChildren<MeshRenderer>(true))
        {
            Material material = renderer.sharedMaterial;
            Assert.IsNull(material.GetTexture("_BaseMap"), material.name);
            Assert.GreaterOrEqual(material.GetColor("_BaseColor").a, 0.3f, material.name);
        }
    }

    // ---- 使用者 2026-12-10 第二輪回饋 ----

    private static Bounds BakedBounds(GameObject root, string rendererName)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(root);
        try
        {
            instance.transform.position = Vector3.zero;
            SkinnedMeshRenderer skinned = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == rendererName);
            Mesh baked = new Mesh();
            skinned.BakeMesh(baked, false);
            Matrix4x4 pose = Matrix4x4.TRS(skinned.transform.position, skinned.transform.rotation, Vector3.one);
            Bounds bounds = new Bounds(pose.MultiplyPoint3x4(baked.vertices[0]), Vector3.zero);
            foreach (Vector3 v in baked.vertices) bounds.Encapsulate(pose.MultiplyPoint3x4(v));
            Object.DestroyImmediate(baked);
            return bounds;
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    [Test]
    public void WakamoOnTheShip_WearsHerRealMaterials()
    {
        foreach (SkinnedMeshRenderer renderer in Load(ShipPath).GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith("CH0175_")))
        {
            Assert.AreEqual(renderer.sharedMesh.subMeshCount, renderer.sharedMaterials.Length, renderer.name);
            foreach (Material material in renderer.sharedMaterials)
            {
                Assert.IsNotNull(material, renderer.name);
                StringAssert.StartsWith("CH0175_", material.name, renderer.name + " has a blank glb material");
            }
        }
        Assert.AreEqual(5, Load(ShipPath).GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "CH0175_Body").sharedMaterials.Length);
    }

    // 船上的 Wakamo 要和玩家 (約 10.5 m) 差不多大，可以小一點 (0.8~0.9)
    [Test]
    public void WakamoOnTheShip_IsAboutPlayerSize()
    {
        float height = BakedBounds(Load(ShipPath), "CH0175_Body").size.y;
        Assert.That(height, Is.InRange(8f, 10f));
    }

    [Test]
    public void MortarShell_FliesNoseFirst_LikeAMissile()
    {
        SerializedObject shell = Serialized<ArcProjectile>(Load("Assets/STG game/resources/prefab/HoverCraft/HoverShip_MortarShell.prefab"));
        Assert.IsTrue(shell.FindProperty("alignToPath").boolValue);
        Assert.IsTrue(shell.FindProperty("vanishOnLanding").boolValue);
    }

    // ---- ex03 (使用者 2026-12-10)：開出畫面下方、誘導裝置、10 顆追蹤飛彈 ----

    [Test]
    public void Ex03_IsWired_DeviceShield50_Body50_FiveMissileModels()
    {
        GameObject ship = Load(ShipPath);
        SerializedObject brain = Serialized<HoverShipBrain>(ship);
        Assert.AreEqual(ship.GetComponent<HoverShipGuidedAttack>(), brain.FindProperty("guidedAttack").objectReferenceValue);

        SerializedObject attack = Serialized<HoverShipGuidedAttack>(ship);
        Assert.AreEqual(Load(EnergyBoxPath), attack.FindProperty("ammoBoxPrefab").objectReferenceValue);
        Assert.Greater(attack.FindProperty("hitboxes").arraySize, 0);
        Assert.AreEqual(100, attack.FindProperty("shipDamageOnDeviceDestroyed").intValue);
        Assert.AreEqual(30f, attack.FindProperty("attackBuffDuration").floatValue);

        // 使用者 2026-12-11 第九輪：只剩一顆巨大的 missile02 (15 傷害、大範圍爆炸)，其他飛彈改成四面八方的拋物線轟炸
        GuidedMissile big = (GuidedMissile)attack.FindProperty("bigMissilePrefab").objectReferenceValue;
        Assert.IsNotNull(big);
        Assert.Greater(big.GetComponentsInChildren<Renderer>(true).Length, 0);
        Assert.IsNull(big.GetComponentInChildren<Collider>(true), "cannot be shot down");
        SerializedObject bigSettings = new SerializedObject(big);
        Assert.AreEqual(15, bigSettings.FindProperty("damage").intValue);
        Assert.GreaterOrEqual(bigSettings.FindProperty("blastRadius").floatValue, 50f, "a blast you basically cannot outrun");
        Assert.IsNull(attack.FindProperty("missilePrefabs"), "the ten-missile version is gone");

        HoverShipMissileBarrage barrage = ship.GetComponent<HoverShipMissileBarrage>();
        Assert.IsNotNull(barrage);
        Assert.AreEqual(barrage, attack.FindProperty("barrage").objectReferenceValue);
        SerializedObject rain = new SerializedObject(barrage);
        Assert.AreEqual(3f, rain.FindProperty("volleyInterval").floatValue);
        Assert.AreEqual(4, rain.FindProperty("missilesPerVolley").intValue);
        Assert.AreEqual(2, rain.FindProperty("damage").intValue);
        Assert.IsNotNull(rain.FindProperty("warningPrefab").objectReferenceValue);
        Assert.IsNull(rain.FindProperty("fireZonePrefab"), "no burning ground, unlike the mortar");
        SerializedProperty shells = rain.FindProperty("missilePrefabs");
        Assert.AreEqual(5, shells.arraySize, "the five hovercraft missile models");
        for (int i = 0; i < shells.arraySize; i++)
        {
            ArcProjectile shell = (ArcProjectile)shells.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.IsNotNull(shell);
            Assert.Greater(shell.GetComponentsInChildren<Renderer>(true).Length, 0);
            Assert.IsTrue(new SerializedObject(shell).FindProperty("alignToPath").boolValue, "nose first along the arc");
        }

        EnemyHealth device = (EnemyHealth)attack.FindProperty("devicePrefab").objectReferenceValue;
        Assert.IsNotNull(device);
        Assert.AreEqual(50, new SerializedObject(device).FindProperty("maxHealth").intValue);
        Assert.AreEqual(50, Serialized<ColorShield>(device.gameObject).FindProperty("shieldHealth").intValue);
        SerializedObject cycler = Serialized<ShieldColorCycler>(device.gameObject);
        Assert.AreEqual(5f, cycler.FindProperty("interval").floatValue, "second round: every 5 s");
        Assert.AreEqual(0.375f, cycler.FindProperty("blueChance").floatValue);
        Assert.AreEqual(0.375f, cycler.FindProperty("yellowChance").floatValue);
        Assert.IsTrue(device.GetComponentsInChildren<Collider>(true).Any(c => c.gameObject.layer == LayerMask.NameToLayer("Enemy")), "player shots can hit it");
    }

    // 第二輪：裝置頭上有血條、一個角落一箱、有路線警示
    [Test]
    public void Ex03_Device_HasAHealthBar_OneBoxPerCorner_AndAPathWarning()
    {
        SerializedObject attack = Serialized<HoverShipGuidedAttack>(Load(ShipPath));
        EnemyHealth device = (EnemyHealth)attack.FindProperty("devicePrefab").objectReferenceValue;
        Assert.IsNotNull(device.GetComponentInChildren<WorldHealthBar>(true));
        Assert.AreEqual(1, attack.FindProperty("boxesPerCorner").intValue);
        Assert.IsNotNull(attack.FindProperty("laneWarningPrefab").objectReferenceValue);
        Assert.IsNotNull(attack.FindProperty("animator").objectReferenceValue);
    }

    // 第三輪：飛彈 20 s 版太晚來、玩家被打到 → 回到第一版 (畫面上方 70 m 出現、漂 10 s 後追蹤)；
    // 裝置血條包含護盾、頭上有電波特效
    [Test]
    public void Ex03_MissilesAreBackToTheFirstVersion_DeviceBarCountsTheShield_AndSendsSignalWaves()
    {
        SerializedObject attack = Serialized<HoverShipGuidedAttack>(Load(ShipPath));
        // 第五輪 (2026-12-11)：出現位置維持第一版，但漂 20 s 才開始追蹤
        Assert.AreEqual(20f, attack.FindProperty("approachTime").floatValue);

        EnemyHealth device = (EnemyHealth)attack.FindProperty("devicePrefab").objectReferenceValue;
        WorldHealthBar bar = device.GetComponentInChildren<WorldHealthBar>(true);
        Assert.AreEqual(device.GetComponent<ColorShield>(), new SerializedObject(bar).FindProperty("shield").objectReferenceValue);
        Assert.IsNotNull(new SerializedObject(bar).FindProperty("shieldFill").objectReferenceValue, "white shield bar");
        Assert.AreEqual(50, new SerializedObject(device).FindProperty("maxHealth").intValue, "body 50, same as the shield");
        ParticleSystem waves = device.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == "SignalWaves");
        Assert.IsNotNull(waves, "wifi-like signal waves above the device");
        Assert.IsTrue(waves.main.loop);
        Assert.IsNotNull(waves.GetComponent<ParticleSystemRenderer>().sharedMaterial.mainTexture);
    }

    // 第三輪：迫擊砲普攻時 Wakamo 用六連射朝玩家開槍 —— 只動 Wakamo 的骨頭 (遮罩層)，不丟傘
    [Test]
    public void WakamoGunner_IsWired_AndItsLayerOnlyMovesWakamoWithoutTheUmbrella()
    {
        GameObject ship = Load(ShipPath);
        HoverShipWakamoGunner gunner = ship.GetComponent<HoverShipWakamoGunner>();
        Assert.IsNotNull(gunner);
        Assert.AreEqual(gunner, Serialized<HoverShipBrain>(ship).FindProperty("gunner").objectReferenceValue);
        SerializedObject g = new SerializedObject(gunner);
        Transform muzzle = (Transform)g.FindProperty("muzzle").objectReferenceValue;
        Assert.IsNotNull(muzzle);
        Assert.AreEqual("Bip001_Weapon", muzzle.parent.name, "on the gun");
        Assert.AreEqual("Bip001", ((Transform)g.FindProperty("aimBone").objectReferenceValue).name);
        Assert.IsTrue(new SerializedObject(ship.GetComponent<BossLineShooter>()).FindProperty("keepVertical").boolValue);
        Assert.IsNotNull(new SerializedObject(ship.GetComponent<BossLineShooter>()).FindProperty("shotPrefab").objectReferenceValue);

        Animator animator = (Animator)g.FindProperty("animator").objectReferenceValue;
        var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
        var layer = controller.layers.FirstOrDefault(l => l.name == g.FindProperty("layerName").stringValue);
        Assert.IsNotNull(layer.avatarMask, "only Wakamo's bones");
        Assert.AreEqual(0f, layer.defaultWeight);
        var state = layer.stateMachine.states.FirstOrDefault(c => c.state.name == g.FindProperty("stateName").stringValue).state;
        AnimationClip clip = (AnimationClip)state.motion;
        Assert.IsNotNull(clip);
        var bindings = UnityEditor.AnimationUtility.GetCurveBindings(clip);
        Assert.Greater(bindings.Length, 500);
        Assert.IsTrue(bindings.All(b => b.path.Contains("/character_root/Bip001")), "Wakamo only");
        Assert.IsFalse(bindings.Any(b => b.path.Contains("/Point020")), "the umbrella stays in her hand");
        Assert.AreEqual(g.FindProperty("clipLength").floatValue, clip.length, 0.05f);
    }

    // 第五輪 (2026-12-11)：船上 Wakamo 的子彈改深紅；尾光改一般透明混合 (加亮混合在淺藍地板上會變白)
    [Test]
    public void WakamoGunner_ShotsAreDarkRed_WithANonAdditiveTrail()
    {
        SerializedObject shooter = new SerializedObject(Load(ShipPath).GetComponent<BossLineShooter>());
        Color color = shooter.FindProperty("color").colorValue;
        Assert.Less(color.r, 0.7f, "dark red, not bright red");
        Assert.Greater(color.r, color.g * 4f, "still red");
        GameObject trail = (GameObject)shooter.FindProperty("trailPrefab").objectReferenceValue;
        Assert.IsNotNull(trail);
        foreach (ParticleSystemRenderer renderer in trail.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, renderer.sharedMaterial.GetFloat("_DstBlend"), renderer.name);
        }
    }

    // 第五輪 (2026-12-11) 加壓 A：迫擊砲落點留下會燒人的火 (逼玩家換位置)
    [Test]
    public void Mortar_LeavesBurningGround()
    {
        SerializedObject mortar = Serialized<HoverShipMortar>(Load(ShipPath));
        GroundFireZone fire = (GroundFireZone)mortar.FindProperty("fireZonePrefab").objectReferenceValue;
        Assert.IsNotNull(fire);
        // 圓形火焰 (2026-12-11)：火舌從圓盤範圍冒出
        foreach (ParticleSystem flames in fire.GetComponentsInChildren<ParticleSystem>(true))
        {
            Assert.AreEqual(ParticleSystemShapeType.Circle, flames.shape.shapeType, flames.name);
        }
    }

    // 2026-12-11：兩座砲台獨立出來 (像 Wakamo)：迫擊砲不管船在播哪個動作，射擊時砲台都播射擊動作 (只動砲台骨頭的遮罩層)
    [Test]
    public void TurretLayer_PlaysTheFiringAnimation_OnlyOnTheGuns()
    {
        GameObject ship = Load(ShipPath);
        SerializedObject brain = Serialized<HoverShipMortar>(ship);
        string layerName = brain.FindProperty("turretLayer").stringValue;
        Assert.IsNotEmpty(layerName);
        Animator animator = (Animator)brain.FindProperty("animator").objectReferenceValue;
        Assert.IsNotNull(animator);
        var controller = (AnimatorController)animator.runtimeAnimatorController;
        var layer = controller.layers.FirstOrDefault(l => l.name == layerName);
        Assert.IsNotNull(layer);
        Assert.AreEqual(0f, layer.defaultWeight);
        AvatarMask mask = layer.avatarMask;
        Assert.IsNotNull(mask);
        int active = 0;
        for (int i = 0; i < mask.transformCount; i++)
        {
            if (!mask.GetTransformActive(i)) continue;
            active++;
            Assert.IsTrue(mask.GetTransformPath(i).Contains("bone_gun_"), mask.GetTransformPath(i));
        }
        Assert.Greater(active, 4);
        var state = layer.stateMachine.states.FirstOrDefault(c => c.state.name == brain.FindProperty("turretState").stringValue).state;
        Assert.IsNotNull(state);
        StringAssert.Contains("Normal_Attack_Ing", state.motion.name);
    }

    // 2026-12-11：迫擊砲的火太密不像燃燒 → 火舌變稀疏、加往上飄的火星
    [Test]
    public void MortarFire_IsSparse_WithRisingEmbers()
    {
        GroundFireZone fire = (GroundFireZone)Serialized<HoverShipMortar>(Load(ShipPath)).FindProperty("fireZonePrefab").objectReferenceValue;
        ParticleSystem flames = fire.GetComponentsInChildren<ParticleSystem>(true).First(p => p.name == "Flames");
        Assert.LessOrEqual(flames.emission.rateOverTime.constantMax, 60f);
        Assert.IsNotNull(fire.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == "Embers"));
    }

    // 2026-12-11：ex01 改成電網：落地的電球可以打 (會連成網)
    [Test]
    public void EmpOrbs_LandAsBreakableNodes_ThatFormANet()
    {
        SerializedObject orbs = Serialized<HoverShipEmpOrbs>(Load(ShipPath));
        EnemyHealth node = (EnemyHealth)orbs.FindProperty("nodePrefab").objectReferenceValue;
        Assert.IsNotNull(node);
        Assert.IsNotNull(node.GetComponentInChildren<Collider>(true), "player shots can hit it");
        Assert.AreEqual(LayerMask.NameToLayer("Enemy"), node.GetComponentInChildren<Collider>(true).gameObject.layer);
        Assert.IsFalse(new SerializedObject(node).FindProperty("countsAsKill").boolValue);
        HoverShipElectricNet net = (HoverShipElectricNet)orbs.FindProperty("netPrefab").objectReferenceValue;
        Assert.IsNotNull(net);
        Assert.IsNotNull(new SerializedObject(net).FindProperty("lineMaterial").objectReferenceValue);
        Assert.AreEqual(5f, new SerializedObject(net).FindProperty("duration").floatValue, "5 seconds, same as the old fields");

        // 砲台蓄力特效 (含所有子粒子) 不可自動播放，只在 Exs_01 施放時開啟
        SerializedProperty charges = orbs.FindProperty("chargeEffects");
        Assert.Greater(charges.arraySize, 0);
        for (int i = 0; i < charges.arraySize; i++)
        {
            ParticleSystem chargeRoot = (ParticleSystem)charges.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.IsNotNull(chargeRoot);
            foreach (ParticleSystem ps in chargeRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                Assert.IsFalse(ps.main.playOnAwake, ps.name + " must not play during Idle or Normal Attack");
            }
        }
    }

    // 2026-12-11：轟炸飛彈維持 14 m；第九輪的巨大飛彈是 missile02 再放大 5 倍 (70 m)
    [Test]
    public void Ex03_BarrageMissilesAre14m_TheBigOneIsFiveTimesThat()
    {
        GameObject ship = Load(ShipPath);
        SerializedProperty shells = Serialized<HoverShipMissileBarrage>(ship).FindProperty("missilePrefabs");
        for (int i = 0; i < shells.arraySize; i++)
        {
            Component shell = (Component)shells.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.AreEqual(14f, ModelLength(shell.gameObject), 1f, shell.name);
        }
        GuidedMissile big = (GuidedMissile)Serialized<HoverShipGuidedAttack>(ship).FindProperty("bigMissilePrefab").objectReferenceValue;
        Assert.AreEqual(70f, ModelLength(big.gameObject), 3f, big.name);
        StringAssert.Contains("02", big.name, "missile02");
        Assert.GreaterOrEqual(new SerializedObject(big).FindProperty("hitRadius").floatValue, 15f);
    }

    private static float ModelLength(GameObject prefab)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            Bounds bounds = new Bounds();
            bool found = false;
            foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!found) bounds = renderer.bounds;
                else bounds.Encapsulate(renderer.bounds);
                found = true;
            }
            Assert.IsTrue(found, prefab.name);
            return Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    // 音效 (使用者 2026-12-11 指定)：素材在 resources/Audio/HoverCraft
    private static string ClipName(Object component, string field)
    {
        SerializedProperty sound = new SerializedObject(component).FindProperty(field);
        Assert.IsNotNull(sound, component.GetType().Name + "." + field);
        Object clip = sound.FindPropertyRelative("clip") != null ? sound.FindPropertyRelative("clip").objectReferenceValue : sound.objectReferenceValue;
        return clip != null ? clip.name : null;
    }

    [Test]
    public void Ship_SoundsAreTheOnesTheUserPicked()
    {
        GameObject ship = Load(ShipPath);
        HoverShipMortar mortar = ship.GetComponent<HoverShipMortar>();
        Assert.AreEqual("SFX_Explosion_Poof_S_01", ClipName(mortar, "launchSound"));
        StringAssert.StartsWith("SFX_Obstacles_Explosion_S", ClipName(mortar, "landSound"));
        HoverShipEmpOrbs orbs = ship.GetComponent<HoverShipEmpOrbs>();
        Assert.AreEqual("SFX_Explosion_Poof_S_01", ClipName(orbs, "launchSound"));
        Assert.AreEqual("SFX_Electric_JSD_Shock_01", ClipName(orbs, "chargeSound"));
        HoverShipElectricNet net = (HoverShipElectricNet)new SerializedObject(orbs).FindProperty("netPrefab").objectReferenceValue;
        LoopingSound hum = (LoopingSound)new SerializedObject(net).FindProperty("hum").objectReferenceValue;
        Assert.IsNotNull(hum);
        Assert.AreEqual("SFX_Electric_JSD_Shock_03", ClipName(hum, "clip"));
        Assert.Less(new SerializedObject(hum).FindProperty("volume").floatValue, 0.5f, "quieter");
        StringAssert.StartsWith("SFX_Obstacles_prop_Electronic_Explosion", ClipName(net, "breakSound"));
        Assert.AreEqual("SFX_NitroBomb_Explosion_01", ClipName(ship.GetComponent<HoverShipMissileBay>(), "openSound"));
        Assert.AreEqual("SFX_NitroBomb_Explosion_02", ClipName(ship.GetComponent<HoverShipRingMissiles>(), "explosionSound"));

        SerializedObject attack = Serialized<HoverShipGuidedAttack>(ship);
        LoopingSound alarm = (LoopingSound)attack.FindProperty("alarm").objectReferenceValue;
        Assert.IsNotNull(alarm);
        Assert.AreEqual("SE_Alarm_02", ClipName(alarm, "clip"));
        Assert.AreEqual(0.5f, new SerializedObject(alarm).FindProperty("volume").floatValue, 0.001f, "使用者 2026-12-11 調到 0.5");
        StringAssert.StartsWith("SFX_Obstacles_prop_Electronic_Explosion", ClipName(ship.GetComponent<HoverShipGuidedAttack>(), "deviceBreakSound"));
        GuidedMissile missile = (GuidedMissile)attack.FindProperty("bigMissilePrefab").objectReferenceValue;
        StringAssert.StartsWith("SFX_Obstacles_Explosion", ClipName(missile, "explosionSound"));
        StringAssert.StartsWith("SFX_Obstacles_Explosion", ClipName(ship.GetComponent<HoverShipMissileBarrage>(), "landSound"));
        Assert.AreEqual("SFX_Obstacles_Explosion_L_04b", ClipName(ship.GetComponent<EnemyHealth>(), "deathSound"));
    }

    // 第三輪：回場時船從畫面下方瞬移到上方，浪花不能沿著瞬移路線噴滿整個場地
    [Test]
    public void Ex03_KnowsTheShipsWaterEffects()
    {
        SerializedObject attack = Serialized<HoverShipGuidedAttack>(Load(ShipPath));
        SerializedProperty effects = attack.FindProperty("waterEffects");
        Assert.Greater(effects.arraySize, 0);
        Assert.AreEqual("WaterSpray", effects.GetArrayElementAtIndex(0).objectReferenceValue.name);
    }

    // 第二輪：ex03 用原本的 Exs_03 動作 (Wakamo 有額外動作)，倒船的位移拿掉改由程式往前開；回場用原本往前開回來那段
    [Test]
    public void Ex03_Animation_KeepsWakamosActions_WithoutTheHullMovingBackward()
    {
        AnimatorController controller = Load(ShipPath).GetComponentInChildren<Animator>(true).runtimeAnimatorController as AnimatorController;
        AnimatorState[] states = controller.layers[0].stateMachine.states.Select(s => s.state).ToArray();
        foreach (string name in new[] { "Exs_03_Out", "Exs_03_Back" })
        {
            AnimatorState state = states.FirstOrDefault(s => s.name == name);
            Assert.IsNotNull(state, name);
            AnimationClip clip = (AnimationClip)state.motion;
            Assert.IsNotNull(clip, name);
            Assert.That(clip.length, Is.InRange(9f, 11f), name);
            Assert.Greater(AnimationUtility.GetCurveBindings(clip).Length, 1000, name + " keeps every bone (Wakamo's actions)");
            AnimationCurve hull = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(
                "Wakamo_HoverCraft_Original/bone_root/bone_HoverCraft_00", typeof(Transform), "m_LocalPosition.y"));
            Assert.IsNotNull(hull, name);
            float min = float.MaxValue, max = float.MinValue;
            for (float t = 0f; t <= clip.length; t += 0.1f)
            {
                min = Mathf.Min(min, hull.Evaluate(t));
                max = Mathf.Max(max, hull.Evaluate(t));
            }
            Assert.Less(max - min, 1f, name + ": the hull stays in place (the code drives the ship)");
            Assert.IsFalse(clip.isLooping, name);
        }
    }

    // ex02 的飛彈艙：Wakamo 兩側的艙門 (左右各一) 打開時升起飛彈
    [Test]
    public void Ex02_HasTwoBayMissiles_BesideWakamo()
    {
        GameObject ship = Load(ShipPath);
        SerializedObject brain = Serialized<HoverShipBrain>(ship);
        Assert.AreEqual(ship.GetComponent<HoverShipMissileBay>(), brain.FindProperty("missileBay").objectReferenceValue);
        SerializedObject bay = Serialized<HoverShipMissileBay>(ship);
        Assert.IsNotNull(bay.FindProperty("missilePrefab").objectReferenceValue);
        SerializedProperty bays = bay.FindProperty("bays");
        Assert.AreEqual(2, bays.arraySize);
        Assert.AreEqual(2, bay.FindProperty("openTimes").arraySize);
        float[] xs = new float[2];
        for (int i = 0; i < 2; i++)
        {
            Transform t = (Transform)bays.GetArrayElementAtIndex(i).objectReferenceValue;
            Vector3 local = ship.transform.InverseTransformPoint(t.position);
            xs[i] = local.x;
            Assert.That(Mathf.Abs(local.x), Is.InRange(6f, 10f), "beside Wakamo");
            Assert.That(local.z, Is.InRange(30f, 38f), "on the front deck");
            Assert.That(local.y, Is.InRange(14f, 19f), "deck height");
        }
        Assert.Less(xs[0] * xs[1], 0f, "one on each side");
    }

    // 待機動作裡船身骨骼比綁定姿勢往後 (-Z) 約 14 m：受擊判定、浪花要對齊實際播動作時的船身，不是綁定姿勢
    [Test]
    public void Hitbox_And_WaterSpray_LineUpWithTheHullInItsIdlePose()
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(Load(ShipPath));
        try
        {
            instance.transform.position = Vector3.zero;
            Animator animator = instance.GetComponentInChildren<Animator>(true);
            AnimationClip idle = ((AnimatorController)animator.runtimeAnimatorController).layers[0].stateMachine.states
                .First(s => s.state.name == "Normal_Idle").state.motion as AnimationClip;
            idle.SampleAnimation(animator.gameObject, 0f);

            SkinnedMeshRenderer hull = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(r => !r.name.StartsWith("CH0175_")).OrderByDescending(r => r.sharedMesh.vertexCount).First();
            Mesh baked = new Mesh();
            hull.BakeMesh(baked, false);
            Matrix4x4 pose = Matrix4x4.TRS(hull.transform.position, hull.transform.rotation, Vector3.one);
            Bounds visual = new Bounds(pose.MultiplyPoint3x4(baked.vertices[0]), Vector3.zero);
            foreach (Vector3 v in baked.vertices) visual.Encapsulate(pose.MultiplyPoint3x4(v));
            Object.DestroyImmediate(baked);

            BoxCollider hitbox = instance.GetComponentInChildren<BoxCollider>(true);
            Assert.AreEqual(visual.center.z, hitbox.transform.TransformPoint(hitbox.center).z, 3f, "hitbox on the hull");
            ParticleSystem spray = instance.GetComponentsInChildren<ParticleSystem>(true).First(p => p.name == "WaterSpray");
            Assert.AreEqual(visual.center.z, spray.transform.position.z, 3f, "spray around the hull");
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    // 第二輪：船和水面接觸的地方有浪花 (跟著船身移動)
    [Test]
    public void Ship_HasWaterSprayAroundTheHull()
    {
        GameObject ship = Load(ShipPath);
        ParticleSystem spray = ship.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == "WaterSpray");
        Assert.IsNotNull(spray);
        Assert.AreEqual(ParticleSystemSimulationSpace.World, spray.main.simulationSpace, "the wake stays behind when moving");
        Assert.IsTrue(spray.main.loop);
    }

    [Test]
    public void Phase1_PlaysRetreat_WhenTheApachePicksHerUp()
    {
        GameObject phase1 = Load(Phase1Path);
        SerializedObject transition = Serialized<HoverCraftTransition>(phase1);
        Assert.IsNotNull(transition.FindProperty("animator").objectReferenceValue);
        Assert.AreEqual("Retreat", transition.FindProperty("retreatState").stringValue);
        AnimatorController controller = phase1.GetComponentInChildren<Animator>(true).runtimeAnimatorController as AnimatorController;
        AnimatorState retreat = controller.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Retreat");
        Assert.IsNotNull(retreat);
        StringAssert.Contains("Vital_Retreat", retreat.motion.name);
    }
}
