using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Binah 第二版關卡設計 (使用者 2026-12-09) 的 Prefab 設定 (Tools/STG/Build Boss Binah 產生)
public class BinahRedesignBuildTests
{
    private const string BossPath = "Assets/STG game/GameAssets/prefab/Boss_Binah.prefab";
    private const string TailPath = "Assets/STG game/GameAssets/prefab/BinahFX/Binah_Tail.prefab";
    private const string DunePath = "Assets/STG game/GameAssets/prefab/BinahFX/Binah_Dune.prefab";
    private const string FireZonePath = "Assets/STG game/GameAssets/prefab/BinahFX/Binah_FireZone.prefab";
    private const string EnergyBoxPath = "Assets/STG game/GameAssets/prefab/Perorozilla/EnergyBox.prefab";
    private const string BinahModelPath = "Assets/STG game/GameAssets/model/Boss_Binah/bundles/Assets/_MX/AddressableAsset/Character/Binah_Original/Binah_Original.glb";
    private const string ChickenPath = "Assets/STG game/GameAssets/prefab/Peroro_Minion.prefab";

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
    public void NormalAttack_ThreeBalls_ScatteredOnesBurstIntoBullets_AndDropEnergyBoxes()
    {
        GameObject boss = Load(BossPath);
        SerializedObject debris = Serialized<BossDebrisAttack>(boss);
        Assert.AreEqual(3, debris.FindProperty("debrisPerAttack").intValue);
        Assert.GreaterOrEqual(debris.FindProperty("spreadDistance").vector2Value.x, 25f, "the two scattered balls land farther from the player");
        Assert.IsTrue(debris.FindProperty("itemBoxPrefab").objectReferenceValue is GameObject box && box.GetComponent<EnergyBox>() != null);
        Assert.AreEqual(0.2f, debris.FindProperty("itemBoxChance").floatValue, 0.001f, "same chance as Perorozilla's rocks");
        Assert.AreSame(boss.GetComponent<LandingBurst>(), debris.FindProperty("landingBurst").objectReferenceValue);

        SerializedObject burst = Serialized<LandingBurst>(boss);
        Assert.AreEqual(new Vector2Int(10, 10), burst.FindProperty("bulletCount").vector2IntValue);
        Assert.IsTrue(burst.FindProperty("bulletPrefab").objectReferenceValue is GameObject bullet && bullet.GetComponent<EnemyBullet>() != null);
    }

    [Test]
    public void LaneBeam_ThreeLanes30DegreesApart_FireClippedToTheField()
    {
        SerializedObject lane = Serialized<BinahLaneBeamAttack>(Load(BossPath));
        Assert.AreEqual(3, lane.FindProperty("beamCount").intValue);
        Assert.AreEqual(30f, lane.FindProperty("beamSpread").floatValue, 0.001f);
        Assert.AreEqual(3, lane.FindProperty("laneWarnings").arraySize);
        Assert.AreEqual(3, lane.FindProperty("beamEffects").arraySize);
        for (int i = 0; i < 3; i++) Assert.IsNotNull(lane.FindProperty("beamEffects").GetArrayElementAtIndex(i).objectReferenceValue);
        Assert.AreEqual(new Vector2(-109f, -9f), lane.FindProperty("fieldMin").vector2Value);
        Assert.AreEqual(new Vector2(7.3f, 88.5f), lane.FindProperty("fieldMax").vector2Value);
        Assert.IsNotNull(lane.FindProperty("reposition").objectReferenceValue, "pauses its timer while Binah relocates");
    }

    [Test]
    public void FireZone_UsesCartoonFlames()
    {
        ParticleSystemRenderer flames = Load(FireZonePath).GetComponentsInChildren<ParticleSystemRenderer>(true).FirstOrDefault(r => r.name == "Flames");
        Assert.IsNotNull(flames);
        Texture texture = flames.sharedMaterial.GetTexture("_BaseMap");
        Assert.IsNotNull(texture);
        StringAssert.Contains("ToonFlame", texture.name, "a hard-edged cartoon flame sprite instead of the soft puff");
    }

    [Test]
    public void Relocation_AfterEachLaneBeam_WithDragonCharges_AndNoDune()
    {
        GameObject boss = Load(BossPath);
        SerializedObject relocation = Serialized<BinahSplashAttack>(boss);
        Assert.AreSame(boss.GetComponent<BinahLaneBeamAttack>(), relocation.FindProperty("laneBeam").objectReferenceValue);
        Assert.AreEqual(1, relocation.FindProperty("beamsPerRelocation").intValue);
        Assert.AreSame(boss.GetComponent<BinahDragonCharge>(), relocation.FindProperty("dragonCharge").objectReferenceValue);
        Assert.IsNull(relocation.FindProperty("duneField"), "relocating no longer piles a dune");

        SerializedObject charge = Serialized<BinahDragonCharge>(boss);
        Assert.AreEqual(3, charge.FindProperty("minCharges").intValue);
        Assert.AreEqual(4, charge.FindProperty("maxCharges").intValue);
        Assert.AreEqual(0.8f, charge.FindProperty("targetCoverage").floatValue, 0.001f);
        Assert.AreEqual(4, charge.FindProperty("damage").intValue);
        Assert.AreEqual(4, charge.FindProperty("warnings").arraySize);
        Assert.IsNotNull(charge.FindProperty("model").objectReferenceValue);
        Assert.AreNotEqual(Vector3.zero, charge.FindProperty("chargeModelEuler").vector3Value, "the Move_Ing dive pose is laid flat");
    }

    [Test]
    public void Dune_HasTenHealth()
    {
        Assert.AreEqual(10, Serialized<BinahDune>(Load(DunePath)).FindProperty("maxHealth").intValue);
    }

    [Test]
    public void EnergyBox_RestoresOneAndAHalfCells()
    {
        Assert.AreEqual(15f, Serialized<EnergyBox>(Load(EnergyBoxPath)).FindProperty("energyPerColor").floatValue, 0.001f);
    }

    [Test]
    public void TailSpawner_ChecksEveryTwentySeconds()
    {
        GameObject boss = Load(BossPath);
        SerializedObject spawner = Serialized<BinahTailSpawner>(boss);
        Assert.AreEqual(20f, spawner.FindProperty("checkInterval").floatValue, 0.001f);
        Assert.IsTrue(spawner.FindProperty("tailPrefab").objectReferenceValue is BinahTail);
        Assert.IsNotNull(spawner.FindProperty("warningPrefab").objectReferenceValue);
        Assert.AreSame(boss.GetComponent<BinahDuneField>(), spawner.FindProperty("duneField").objectReferenceValue);
    }

    [Test]
    public void Tail_GreenShield_ChickenHealth_AttackTiming()
    {
        GameObject tail = Load(TailPath);
        int chickenHealth = Serialized<EnemyHealth>(Load(ChickenPath)).FindProperty("maxHealth").intValue;
        Assert.AreEqual(chickenHealth, Serialized<EnemyHealth>(tail).FindProperty("maxHealth").intValue);
        SerializedObject shield = Serialized<ColorShield>(tail);
        Assert.AreEqual((int)AttackColor.Green, shield.FindProperty("color").enumValueIndex);
        Assert.IsNotNull(shield.FindProperty("sphere").objectReferenceValue);

        SerializedObject behaviour = Serialized<BinahTail>(tail);
        Assert.AreEqual(2f, behaviour.FindProperty("attackDelay").floatValue, 0.001f);
        Assert.AreEqual(5f, behaviour.FindProperty("cooldown").floatValue, 0.001f);
        Assert.AreEqual(2, behaviour.FindProperty("damage").intValue);
        Assert.IsNotNull(behaviour.FindProperty("sandWave").objectReferenceValue);
        Assert.IsNotNull(behaviour.FindProperty("coneWarning").objectReferenceValue);

        Collider hitBox = tail.GetComponentInChildren<Collider>();
        Assert.IsNotNull(hitBox);
        Assert.AreEqual(LayerMask.NameToLayer("Enemy"), hitBox.gameObject.layer, "player shots can hit it");
    }

    [Test]
    public void Tail_IsASkinnedTailModel_WithBinahsTexture()
    {
        SkinnedMeshRenderer skin = Load(TailPath).GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.IsNotNull(skin);
        Assert.GreaterOrEqual(skin.bones.Length, 10, "a bone chain so it can curl, straighten, sway and slam");
        Assert.AreEqual(skin.bones.Length, skin.sharedMesh.bindposes.Length);
        Assert.AreEqual(skin.sharedMesh.vertexCount, skin.sharedMesh.boneWeights.Length);
        Assert.IsNotNull(skin.sharedMaterial.mainTexture, "uses Binah's body texture");
    }

    [Test]
    public void Tail_Animator_HasAppearIdleAttackDeath()
    {
        Animator animator = Load(TailPath).GetComponentInChildren<Animator>();
        Assert.IsNotNull(animator);
        AnimatorController controller = (AnimatorController)animator.runtimeAnimatorController;
        string[] states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
        CollectionAssert.IsSupersetOf(states, new[] { "Appear", "Idle", "Attack", "Death" });
        Assert.AreEqual("Appear", controller.layers[0].stateMachine.defaultState.name);
        foreach (string state in new[] { "Appear", "Idle", "Attack", "Death" })
        {
            AnimationClip clip = controller.layers[0].stateMachine.states.First(s => s.state.name == state).state.motion as AnimationClip;
            Assert.IsNotNull(clip, state);
            Assert.Greater(AnimationUtility.GetCurveBindings(clip).Length, 10, state + " animates the bone chain");
        }

        Assert.IsTrue(controller.layers[0].stateMachine.states.First(s => s.state.name == "Idle").state.motion is AnimationClip idle && idle.isLooping, "idle sway loops");
    }

    // ---- 第二輪回饋 (使用者 2026-12-09) ----

    private static AnimationClip TailClip(GameObject tail, string state)
    {
        AnimatorController controller = (AnimatorController)tail.GetComponent<Animator>().runtimeAnimatorController;
        return (AnimationClip)controller.layers[0].stateMachine.states.First(s => s.state.name == state).state.motion;
    }

    // 在暫時的實例上取樣動畫，回傳 (實例, 根骨骼, 最後一根骨骼)
    private static GameObject SampleTail(AnimationClip clip, float time, GameObject instance)
    {
        clip.SampleAnimation(instance, time);
        return instance;
    }

    private static Transform Bone(GameObject tail, string name)
    {
        return tail.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
    }

    private static Transform LastBone(GameObject tail)
    {
        SkinnedMeshRenderer skin = tail.transform.Find("Model").GetComponent<SkinnedMeshRenderer>();
        return skin.bones.Last(b => b.name.StartsWith("Bone_"));
    }

    [Test]
    public void Tail_MatchesTheBossBodyScale()
    {
        Transform model = Load(TailPath).transform.Find("Model");
        Assert.GreaterOrEqual(model.localScale.x, 3f, "the tail is scaled up toward Binah's 5x body");
    }

    [Test]
    public void Tail_Shield_IsThePlayersRimSkin_InGreen_WrappingTheTail()
    {
        GameObject tail = Load(TailPath);
        SkinnedMeshRenderer body = tail.transform.Find("Model").GetComponent<SkinnedMeshRenderer>();
        SerializedObject shield = Serialized<ColorShield>(tail);
        SkinnedMeshRenderer rim = shield.FindProperty("sphere").objectReferenceValue as SkinnedMeshRenderer;
        Assert.IsNotNull(rim, "the shield is a skin around the tail, not a sphere");
        Assert.AreNotSame(body, rim);
        Assert.AreSame(body.sharedMesh, rim.sharedMesh);
        CollectionAssert.AreEqual(body.bones, rim.bones, "follows the tail's bones");
        Assert.AreEqual("STG/ShieldRim", rim.sharedMaterial.shader.name, "same effect as the player's shield");
        Color color = rim.sharedMaterial.GetColor("_Color");
        Assert.Greater(color.g, color.r);
        Assert.Greater(color.g, color.b);
        SerializedProperty materials = shield.FindProperty("colorMaterials");
        Assert.AreSame(rim.sharedMaterial, materials.GetArrayElementAtIndex((int)AttackColor.Green).objectReferenceValue);
        Assert.IsNull(tail.transform.Find("Model/Bone_0/ShieldSphere"));
    }

    [Test]
    public void Tail_EmergesWithADustBurst()
    {
        ParticleSystem dust = Load(TailPath).GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == "AppearDust");
        Assert.IsNotNull(dust);
        Assert.IsTrue(dust.main.playOnAwake);
        Assert.IsFalse(dust.main.loop);
    }

    // 死掉縮回地底時揚起煙塵 (播完自己清掉)，尾巴生成者等煙塵散掉才堆沙堆
    [Test]
    public void Tail_DeathDust_ThenTheDuneOnceItClears()
    {
        SerializedObject tail = Serialized<BinahTail>(Load(TailPath));
        ParticleSystem dust = tail.FindProperty("deathDust").objectReferenceValue as ParticleSystem;
        Assert.IsNotNull(dust);
        Assert.IsFalse(dust.main.playOnAwake, "only on death");
        Assert.IsFalse(dust.main.loop);
        Assert.AreEqual(ParticleSystemStopAction.Destroy, dust.main.stopAction);

        float delay = Serialized<BinahTailSpawner>(Load(BossPath)).FindProperty("duneDelay").floatValue;
        Assert.That(delay, Is.InRange(1f, 3f));
    }

    [Test]
    public void Tail_BladeFins_FoldedWhileEmerging_ThenOpen()
    {
        GameObject tail = (GameObject)PrefabUtility.InstantiatePrefab(Load(TailPath));
        try
        {
            SkinnedMeshRenderer skin = tail.transform.Find("Model").GetComponent<SkinnedMeshRenderer>();
            Vector3[] vertices = skin.sharedMesh.vertices;
            int outermost = 0;
            for (int i = 1; i < vertices.Length; i++) if (vertices[i].z > vertices[outermost].z) outermost = i;
            BoneWeight weight = skin.sharedMesh.boneWeights[outermost];
            Assert.AreEqual("Fin_L", skin.bones[weight.boneIndex0].name, "the blade tip moves with its fin bone");
            Assert.Greater(weight.weight0, 0.9f);

            AnimationClip appear = TailClip(tail, "Appear");
            Transform fin = Bone(tail, "Fin_L");
            SampleTail(appear, 0f, tail);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, fin.localRotation), 45f, "fins folded while coming out of the ground");
            SampleTail(appear, appear.length, tail);
            Assert.Less(Quaternion.Angle(Quaternion.identity, fin.localRotation), 5f, "fins spread at the end");
            SampleTail(TailClip(tail, "Idle"), 0.5f, tail);
            Assert.Less(Quaternion.Angle(Quaternion.identity, fin.localRotation), 10f, "fins stay open while idle");
        }
        finally
        {
            Object.DestroyImmediate(tail);
        }
    }

    [Test]
    public void Tail_Attack_IsAWhip_TipLandsAfterTheRoot_AtSlamTime()
    {
        GameObject tail = (GameObject)PrefabUtility.InstantiatePrefab(Load(TailPath));
        try
        {
            AnimationClip attack = TailClip(tail, "Attack");
            Transform root = Bone(tail, "Bone_0");
            Transform tip = LastBone(tail);
            float rootLowTime = 0f, tipLowTime = 0f, rootLow = float.MaxValue, tipLow = float.MaxValue;
            for (float t = 0f; t <= attack.length; t += 1f / 60f)
            {
                SampleTail(attack, t, tail);
                // 根骨骼朝向越水平 = 越接近拍到地面
                float rootRise = root.right.y;
                if (rootRise < rootLow) { rootLow = rootRise; rootLowTime = t; }
                if (tip.position.y < tipLow) { tipLow = tip.position.y; tipLowTime = t; }
            }

            Assert.Greater(tipLowTime - rootLowTime, 0.08f, "the tip lags behind the root and snaps down last, like a whip");
            float slamTime = Serialized<BinahTail>(Load(TailPath)).FindProperty("slamTime").floatValue;
            Assert.AreEqual(slamTime, tipLowTime, 0.06f, "the sand wave fires when the tip hits the ground");
        }
        finally
        {
            Object.DestroyImmediate(tail);
        }
    }

    // 死亡：先像 idle 一樣晃 (掙扎) → 蜷曲起來 (像冒出來時那樣捲著) → 捲著沉入地底 (使用者 2026-12-09 第四輪：蜷曲的動作不能少)
    [Test]
    public void Tail_Death_SwaysFirst_ThenCurlsUp_ThenSinks()
    {
        GameObject tail = (GameObject)PrefabUtility.InstantiatePrefab(Load(TailPath));
        try
        {
            AnimationClip death = TailClip(tail, "Death");
            Transform root = Bone(tail, "Bone_0");
            Transform tip = LastBone(tail);
            SampleTail(TailClip(tail, "Idle"), 0f, tail);
            float idleTip = tip.position.y - tail.transform.position.y;
            float idleReach = Vector3.Distance(root.position, tip.position);
            SampleTail(death, death.length * 0.25f, tail);
            float uprightTip = tip.position.y - tail.transform.position.y;
            Assert.Greater(root.right.y, 0.8f, "still standing (idle-like sway) early in the death");
            Assert.Greater(uprightTip, idleTip * 0.85f, "not curled up yet: it just sways first");

            SampleTail(death, death.length * 0.66f, tail);
            Assert.Less(Vector3.Distance(root.position, tip.position), idleReach * 0.5f, "then it curls up (tip rolls in toward the root)");
            float highest = tail.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Bone_")).Max(t => t.position.y);
            Assert.Greater(highest, 5f, "curled up above the sand, where the player can see it");

            SampleTail(death, death.length, tail);
            Assert.Less(tail.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Bone_")).Max(t => t.position.y), 0f, "and sinks under the ground, curled");
        }
        finally
        {
            Object.DestroyImmediate(tail);
        }
    }

    // 龍車像鯊魚：只有頭露出沙面，身體從頭往後斜斜潛進地底 (Move_Ing 末端破圖的部分藏在地下)，入土處噴沙
    [Test]
    public void DragonCharge_SharkPose_OnlyTheHeadAboveGround_DustWhereTheBodyEntersTheSand()
    {
        GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(Load(BossPath));
        try
        {
            boss.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            SerializedObject charge = Serialized<BinahDragonCharge>(boss);
            Transform model = (Transform)charge.FindProperty("model").objectReferenceValue;
            AnimationClip moveIng = AssetDatabase.LoadAllAssetsAtPath(BinahModelPath).OfType<AnimationClip>().First(c => c.name.StartsWith("Binah_Original_Move_Ing"));
            Transform head = model.GetComponentsInChildren<Transform>(true).First(t => t.name == "Bone_Head_End");
            Transform bodyEnd = model.GetComponentsInChildren<Transform>(true).First(t => t.name == "Bone_Body_End");
            AnimationMode.StartAnimationMode();
            try
            {
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(model.gameObject, moveIng, 0f);
                AnimationMode.EndSampling();
                model.localRotation = Quaternion.Euler(charge.FindProperty("chargeModelEuler").vector3Value);
                model.localPosition = charge.FindProperty("chargeModelOffset").vector3Value;
                Assert.Greater(head.position.y, 5f, "the head rides above the sand");
                Assert.Less(bodyEnd.position.y, -15f, "the body dives under (its broken end stays hidden)");
                Assert.Less(Mathf.Abs(head.position.z), 1f, "the head leads at the root");
            }
            finally
            {
                AnimationMode.StopAnimationMode();
            }

            Transform trail = ((GameObject)charge.FindProperty("trailEffect").objectReferenceValue).transform;
            Assert.Less(trail.localPosition.z, -15f, "sand dust where the body meets the ground, behind the head");
        }
        finally
        {
            Object.DestroyImmediate(boss);
        }
    }

    // 光炮機制：發射時場地冒煙；打完後破壞煙塵從 Binah 那側依序推過場地 (清場)
    [Test]
    public void CannonMechanic_HasSmoke_AndAClearingDustFront()
    {
        SerializedObject mechanic = Serialized<BinahCannonMechanic>(Load(BossPath));
        ParticleSystem smoke = mechanic.FindProperty("beamSmoke").objectReferenceValue as ParticleSystem;
        ParticleSystem dust = mechanic.FindProperty("clearingDust").objectReferenceValue as ParticleSystem;
        Assert.IsNotNull(smoke);
        Assert.IsNotNull(dust);
        Assert.AreEqual(ParticleSystemSimulationSpace.World, dust.main.simulationSpace, "the dust stays where the front passed");
        Assert.IsFalse(smoke.main.playOnAwake);
        Assert.IsFalse(dust.main.playOnAwake);
        Assert.Greater(mechanic.FindProperty("clearDuration").floatValue, 0.5f, "a visible sweep, not an instant clear");
    }

    // 使用者在 Play Mode 把尾巴往下埋了 37.2 m (尾巴太長，這樣才看得到刃尾)：idle 時根部在地下；
    // 拍擊時尾巴要竄出來貼地，不能整條拍在地底看不到
    [Test]
    public void Tail_RootIsBuried_ButTheSlamStillLandsOnTheSand()
    {
        GameObject tail = (GameObject)PrefabUtility.InstantiatePrefab(Load(TailPath));
        try
        {
            Transform root = Bone(tail, "Bone_0");
            Transform tip = LastBone(tail);
            SampleTail(TailClip(tail, "Idle"), 0.5f, tail);
            Assert.AreEqual(-37.2f, root.position.y, 0.5f, "idle root sits 37.2 m under the sand");

            AnimationClip attack = TailClip(tail, "Attack");
            float slamTime = Serialized<BinahTail>(Load(TailPath)).FindProperty("slamTime").floatValue;
            SampleTail(attack, slamTime, tail);
            Assert.AreEqual(0f, tip.position.y, 8f, "the tip hits the ground surface, not underground");

        }
        finally
        {
            Object.DestroyImmediate(tail);
        }
    }
}
