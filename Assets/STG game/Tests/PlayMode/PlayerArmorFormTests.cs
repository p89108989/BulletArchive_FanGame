#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// Toki 的 Q「外骨骼裝甲」：每場 3 次 (道具可回復)。發動時光柱罩住 Toki、換成裝甲型態並回 10 血；
// 裝甲期間攻擊改成全自動綠色機槍 (消藍黃彈)，F、Q 不能用；時間到發射光束砲 (Boss 優先，期間無敵、不能操作)，
// 播完再用光柱變回原本型態
public class PlayerArmorFormTests : InputTestFixture
{
    private readonly System.Collections.Generic.List<GameObject> created = new System.Collections.Generic.List<GameObject>();
    private GameObject playerObject;
    private PlayerArmorForm armor;
    private PlayerLaser laser;
    private PlayerHealth health;
    private PlayerMovement movement;
    private Animator animator;
    private GameObject normalBody;
    private GameObject armorBody;
    private RuntimeAnimatorController normalController;
    private RuntimeAnimatorController armorController;

    public override void Setup()
    {
        base.Setup();
        GameObject shotTemplate = Track(new GameObject("ShotTemplate"));
        shotTemplate.AddComponent<LineRenderer>();

        playerObject = Track(new GameObject("Player"));
        playerObject.SetActive(false);
        playerObject.AddComponent<CapsuleCollider>();
        laser = playerObject.AddComponent<PlayerLaser>();
        playerObject.GetComponent<Rigidbody>().useGravity = false;
        health = playerObject.GetComponent<PlayerHealth>();
        movement = playerObject.GetComponent<PlayerMovement>();
        animator = playerObject.GetComponent<Animator>();
        TestUtil.SetField(laser, "shotPrefab", shotTemplate);
        TestUtil.SetField(laser, "beamPrefab", CreateBeam());
        TestUtil.SetField(laser, "enemyLayers", (LayerMask)LayerMask.GetMask("Enemy"));
        TestUtil.SetField(laser, "bulletLayers", (LayerMask)LayerMask.GetMask("EnemyBullet"));

        normalBody = new GameObject("A_Body");
        normalBody.transform.SetParent(playerObject.transform, false);
        armorBody = new GameObject("B_Body");
        armorBody.transform.SetParent(playerObject.transform, false);
        armorBody.SetActive(false);
        Transform gun = new GameObject("fire_02").transform;
        gun.SetParent(armorBody.transform, false);
        gun.localPosition = new Vector3(0f, 3f, 2f);

        normalController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/STG game/resources/model/animation/Toki_BA.controller");
        armorController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/STG game/resources/model/animation/Toki_Armor_BA.controller");
        animator.runtimeAnimatorController = normalController;

        armor = playerObject.AddComponent<PlayerArmorForm>();
        TestUtil.SetField(armor, "normalObjects", new[] { normalBody });
        TestUtil.SetField(armor, "armorObjects", new[] { armorBody });
        TestUtil.SetField(armor, "armorController", armorController);
        TestUtil.SetField(armor, "gunMuzzles", new[] { gun });
        TestUtil.SetField(armor, "cannonMuzzle", gun);
        TestUtil.SetField(armor, "cannonBeamPrefab", CreateToonBeam());
        TestUtil.SetField(armor, "cannonChargeOrbPrefab", Track(new GameObject("ChargeOrbTemplate")));
        // 外骨骼出現的動作 (Exs01) 縮短，其他測試不用等
        TestUtil.SetField(armor, "formEnterLength", 0.05f);
    }

    public override void TearDown()
    {
        foreach (GameObject go in created) Object.Destroy(go);
        foreach (LaserBeamVisual beam in Object.FindObjectsByType<LaserBeamVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(beam.gameObject);
        foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(line.gameObject);
        base.TearDown();
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    // 光束外觀範本 (同 PlayerWeaponTests)
    private GameObject CreateBeam()
    {
        GameObject root = Track(new GameObject("BeamTemplate"));
        root.SetActive(false);
        GameObject lineObject = new GameObject("Line", typeof(MeshFilter), typeof(MeshRenderer));
        lineObject.transform.SetParent(root.transform, false);
        VolumetricLines.VolumetricLineBehavior line = lineObject.AddComponent<VolumetricLines.VolumetricLineBehavior>();
        ParticleSystem muzzle = new GameObject("Muzzle").AddComponent<ParticleSystem>();
        muzzle.transform.SetParent(root.transform, false);
        ParticleSystem impact = new GameObject("Impact").AddComponent<ParticleSystem>();
        impact.transform.SetParent(root.transform, false);
        LaserBeamVisual visual = root.AddComponent<LaserBeamVisual>();
        TestUtil.SetField(visual, "line", line);
        TestUtil.SetField(visual, "muzzleParticles", muzzle);
        TestUtil.SetField(visual, "impactParticles", impact);
        TestUtil.SetField(visual, "tintedParticles", new[] { muzzle, impact });
        root.SetActive(true);
        return root;
    }

    // 光束砲的卡通光束範本 (BossBeamVisual，和 Binah / Perorozilla 同一套)
    private GameObject CreateToonBeam()
    {
        GameObject root = Track(new GameObject("ToonBeamTemplate"));
        root.AddComponent<BossBeamVisual>();
        return root;
    }

    private EnemyHealth CreateEnemy(string name, Vector3 position, bool boss)
    {
        GameObject enemy = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        enemy.name = name;
        enemy.layer = LayerMask.NameToLayer("Enemy");
        enemy.transform.position = position;
        enemy.transform.localScale = Vector3.one * 3f;
        // BossDeathPerformance 會自動帶上 EnemyHealth (Boss 判定 = 身上有它)
        return boss ? enemy.AddComponent<BossDeathPerformance>().GetComponent<EnemyHealth>() : enemy.AddComponent<EnemyHealth>();
    }

    // 倒數從換裝動作結束 (可操作) 才開始：光柱 0.05 + Exs01 鎖定 0.05 = 按 Q 後 0.1 秒開始倒數
    private void Shorten(float armorDuration, float cannonFireTime, float cannonBeamDuration, float cannonChargeTime = 0f)
    {
        TestUtil.SetField(armor, "armorDuration", armorDuration);
        TestUtil.SetField(armor, "cannonFireTime", cannonFireTime);
        TestUtil.SetField(armor, "cannonChargeTime", cannonChargeTime);
        TestUtil.SetField(armor, "cannonBeamDuration", cannonBeamDuration);
        TestUtil.SetField(armor, "transformTime", 0.05f);
    }

    [UnityTest]
    public IEnumerator Q_TurnsIntoArmor_AndHeals()
    {
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(0f, 3f, 30f), false);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;

        Press(keyboard.qKey);
        yield return new WaitForSeconds(0.6f);

        Assert.AreEqual(armor.MaxCharges - 1, armor.Charges, "uses a charge");
        Assert.IsTrue(armor.IsArmored);
        Assert.IsFalse(normalBody.activeSelf, "maid outfit hidden");
        Assert.IsTrue(armorBody.activeSelf, "armor shown");
        Assert.AreSame(armorController, animator.runtimeAnimatorController, "armor animations");
        Assert.AreEqual(health.MaxHealth + 10, health.CurrentHealth, "heals 10 (overheal allowed)");
        Assert.IsTrue(laser.IsArmorGunActive, "machine gun");
    }

    [UnityTest]
    public IEnumerator WhileArmored_QAndFDoNothing()
    {
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(0f, 3f, 30f), false);
        TestUtil.SetField(playerObject.GetComponent<PlayerEnergy>(), "startingEnergy", 100f);
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        yield return new WaitForSeconds(0.6f);

        Assert.IsFalse(armor.TryActivate(), "Q again");
        Assert.AreEqual(armor.MaxCharges - 1, armor.Charges);
        Assert.IsFalse(laser.CanStartBurst, "F");
    }

    [UnityTest]
    public IEnumerator ArmorGun_FiresGreenShotsThatCancelBullets()
    {
        // 外骨骼的槍管舉得比敵人高 (BA 動作 Attack_Ing02 約 9 m)：子彈仍要打在一般射擊的高度 (沒指定槍口 = originHeight 5.8)
        armorBody.transform.Find("fire_02").localPosition = new Vector3(0f, 12f, 2f);
        playerObject.SetActive(true);
        EnemyHealth enemy = CreateEnemy("Enemy", new Vector3(0f, 6f, 30f), false);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        yield return new WaitForSeconds(0.6f);
        int fired = 0;
        laser.OnShotFired += () => fired++;
        Press(mouse.leftButton);
        yield return new WaitForSeconds(1f);

        Assert.That(fired, Is.InRange(13, 19), "16 shots per second");
        Assert.Less(enemy.CurrentHealth, enemy.MaxHealth, "hits");
        Assert.AreEqual(PlayerShotKind.Armor, laser.LastShotKind);
    }

    // 機槍聲 (一段連射的音檔) 按住射擊時循環、放開就停
    [UnityTest]
    public IEnumerator ArmorGun_LoopsTheGunSoundWhileFiring()
    {
        LoopingSound gun = new GameObject("GunLoop").AddComponent<LoopingSound>();
        gun.transform.SetParent(playerObject.transform, false);
        TestUtil.SetField(gun, "clip", AudioClip.Create("MG", 4410, 1, 44100, false));
        TestUtil.SetField(armor, "gunLoop", gun);
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(0f, 6f, 30f), false);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(gun.IsPlaying, "not firing yet");

        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(gun.IsPlaying, "firing");

        Release(mouse.leftButton);
        yield return new WaitForSeconds(0.1f);
        Assert.IsFalse(gun.IsPlaying, "released");
    }

    // 原作 Exs01 時間軸 1.5 秒外骨骼落地，這時播裝填聲
    [UnityTest]
    public IEnumerator ArmorAppearing_PlaysTheLandSoundAfterTheDelay()
    {
        AudioClip land = AudioClip.Create("Land", 4410, 1, 44100, false);
        List<AudioClip> played = new List<AudioClip>();
        GameAudio.OnSfxPlayed += played.Add;
        try
        {
            TestUtil.SetField(armor, "transformTime", 0.05f);
            TestUtil.SetField(armor, "landSound", new SoundEffect(land, 1f));
            TestUtil.SetField(armor, "landSoundDelay", 0.3f);
            playerObject.SetActive(true);
            CreateEnemy("Enemy", new Vector3(0f, 3f, 30f), false);
            yield return null;

            Assert.IsTrue(armor.TryActivate());
            yield return new WaitForSeconds(0.2f);
            CollectionAssert.DoesNotContain(played, land, "not landed yet");

            yield return new WaitForSeconds(0.3f);
            CollectionAssert.Contains(played, land);
        }
        finally
        {
            GameAudio.OnSfxPlayed -= played.Add;
        }
    }

    [UnityTest]
    public IEnumerator ArmorEnds_WithTheCannonOnTheBoss_ThenTurnsBack()
    {
        Shorten(0.5f, 0.2f, 0.6f);
        playerObject.SetActive(true);
        EnemyHealth near = CreateEnemy("Near", new Vector3(0f, 3f, 15f), false);
        EnemyHealth boss = CreateEnemy("Boss", new Vector3(20f, 3f, 40f), true);
        int cannons = 0;
        armor.OnCannonStarted += () => cannons++;
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        yield return new WaitForSeconds(0.7f);
        Assert.AreEqual(1, cannons, "cannon at the end");
        Assert.IsTrue(health.IsInvincible, "invincible while firing");
        Assert.IsTrue(movement.IsControlLocked, "cannot move while firing");

        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(boss.MaxHealth - 40, boss.CurrentHealth, "boss first");
        Assert.AreEqual(near.MaxHealth, near.CurrentHealth);

        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(armor.IsArmored, "turned back");
        Assert.IsTrue(normalBody.activeSelf);
        Assert.IsFalse(armorBody.activeSelf);
        Assert.AreSame(normalController, animator.runtimeAnimatorController);
        Assert.IsFalse(laser.IsArmorGunActive);
        Assert.IsFalse(movement.IsControlLocked);
    }

    // 光柱後外骨骼出現 → 播 Exs01 (期間無敵、不能操作)；Q 的倒數 (HUD) 等可以操作 (Exs01 鎖定結束) 才開始算
    [UnityTest]
    public IEnumerator AfterThePillar_PlaysTheArmorAppearing_CountdownStartsWhenFree()
    {
        TestUtil.SetField(armor, "transformTime", 0.05f);
        TestUtil.SetField(armor, "formEnterLength", 0.5f);
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(0f, 3f, 30f), false);
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        Assert.AreEqual(armor.ActiveDuration, armor.ActiveTimeRemaining, 0.001f, "full countdown shown");
        yield return new WaitForSeconds(0.25f);
        Assert.IsTrue(armorBody.activeSelf, "armor shown");
        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("FormChange"), "Exs01");
        Assert.IsTrue(movement.IsControlLocked);
        Assert.IsTrue(health.IsInvincible);
        Assert.AreEqual(armor.ActiveDuration, armor.ActiveTimeRemaining, 0.001f, "not counting while locked");

        yield return new WaitForSeconds(0.45f);
        Assert.IsFalse(movement.IsControlLocked, "free after the action");
        // 0.05 光柱 + 0.5 Exs01 = 0.55 開始倒數，現在 0.7
        Assert.That(armor.ActiveTimeRemaining, Is.EqualTo(armor.ActiveDuration - 0.15f).Within(0.1f));
    }

    // 光束砲：砲管甩上來後先蓄力 (轉向目標)，蓄力完才發射
    [UnityTest]
    public IEnumerator Cannon_ChargesFacingTheTarget_ThenFires()
    {
        Shorten(0.2f, 0.05f, 0.3f, 0.5f);
        playerObject.SetActive(true);
        EnemyHealth enemy = CreateEnemy("Enemy", new Vector3(30f, 3f, 0f), false);
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        // 0.1 換裝 + 0.2 倒數 = 0.3 光束砲；0.05 甩上來、0.35 ~ 0.85 蓄力
        yield return new WaitForSeconds(0.65f);
        Assert.IsTrue(armor.IsChargingCannon, "charging");
        Assert.AreEqual(enemy.MaxHealth, enemy.CurrentHealth, "not fired yet");
        Vector3 toEnemy = enemy.transform.position - playerObject.transform.position;
        toEnemy.y = 0f;
        Assert.Greater(Vector3.Dot(playerObject.transform.forward, toEnemy.normalized), 0.95f, "turned to the target");

        yield return new WaitForSeconds(0.35f);
        Assert.IsFalse(armor.IsChargingCannon);
        Assert.AreEqual(enemy.MaxHealth - 40, enemy.CurrentHealth, "fired after charging");
    }

    // 蓄力球放在砲口往面向前推一段 (砲口貼著外骨骼，球直接放砲口看起來黏在身上)
    [UnityTest]
    public IEnumerator Cannon_ChargeOrbSitsAheadOfTheMuzzle()
    {
        Shorten(0.2f, 0.05f, 0.3f, 0.5f);
        TestUtil.SetField(armor, "cannonChargeOrbForward", 3f);
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(30f, 3f, 0f), false);
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        yield return new WaitForSeconds(0.65f);
        Assert.IsTrue(armor.IsChargingCannon, "charging");

        Transform muzzle = armorBody.transform.Find("fire_02");
        Vector3 forward = playerObject.transform.forward;
        forward.y = 0f;
        Vector3 expected = muzzle.position + forward.normalized * 3f;
        GameObject orb = GameObject.Find("ChargeOrbTemplate (Charge)");
        Assert.IsNotNull(orb);
        Assert.Less(Vector3.Distance(expected, orb.transform.position), 0.05f);
        Assert.Less(Vector3.Distance(expected, armor.CannonChargePoint), 0.05f, "beam starts from the orb");
    }

    // 倒數到 0 直接進光束砲；光束打完馬上光柱變回 (不等 Exs02 播完)
    [UnityTest]
    public IEnumerator CountdownEnds_Cannon_ThenTurnsBackRightAfterTheBeam()
    {
        Shorten(0.3f, 0.1f, 0.2f);
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(0f, 3f, 30f), false);
        int cannons = 0;
        armor.OnCannonStarted += () => cannons++;
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        yield return new WaitForSeconds(0.48f);
        Assert.AreEqual(1, cannons, "cannon when the countdown ends");

        // 0.1 換裝 + 0.3 倒數 + 0.1 發射 + 0.2 光束 + 0.05 光柱 = 0.75
        yield return new WaitForSeconds(0.45f);
        Assert.IsFalse(armor.IsArmored, "no wait for the rest of the cannon action");
    }

    // 光柱後變回女僕裝 → 播 FormRelease；這時已經可以操作 (移動會打斷動作)
    [UnityTest]
    public IEnumerator AfterTheReturnPillar_PlaysTheRelease_WhileFree()
    {
        Shorten(0.2f, 0.05f, 0.1f);
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(0f, 3f, 30f), false);
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        // 0.1 換裝 + 0.2 倒數 + 0.05 發射 + 0.1 光束 + 0.05 光柱 = 0.5
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(armor.IsArmored);
        Assert.IsTrue(normalBody.activeSelf);
        Assert.AreSame(normalController, animator.runtimeAnimatorController);
        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("FormChange"), "FormRelease");
        Assert.IsFalse(movement.IsControlLocked, "free during the release");
        Assert.IsFalse(laser.IsWeaponLocked);
    }

    // 原作變回時外骨骼留在原地 (空殼滑開後淡出)：在 bone_root 的位置、方向、大小生成，不跟著角色走
    [UnityTest]
    public IEnumerator AfterTheReturnPillar_LeavesTheExoskeletonBehind()
    {
        Shorten(0.2f, 0.05f, 0.1f);
        Transform anchor = new GameObject("bone_root").transform;
        anchor.SetParent(playerObject.transform, false);
        anchor.localPosition = new Vector3(1f, 2f, 3f);
        anchor.localRotation = Quaternion.Euler(270f, 0f, 0f);
        playerObject.transform.localScale = Vector3.one * 2f;
        GameObject template = Track(new GameObject("ShellTemplate"));
        template.SetActive(false);
        template.AddComponent<ReleasedArmorShell>();
        TestUtil.SetField(armor, "releaseShellPrefab", template);
        TestUtil.SetField(armor, "releaseShellAnchor", anchor);
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(0f, 3f, 30f), false);
        yield return null;

        Assert.IsTrue(armor.TryActivate());
        yield return new WaitForSeconds(0.6f);

        ReleasedArmorShell[] shells = Object.FindObjectsByType<ReleasedArmorShell>(FindObjectsSortMode.None);
        Assert.AreEqual(1, shells.Length, "one shell left behind");
        Transform left = shells[0].transform;
        Track(left.gameObject);
        Assert.IsNull(left.parent, "stays where Toki stepped out");
        Assert.That(Vector3.Distance(anchor.position, left.position), Is.LessThan(0.01f));
        Assert.That(Quaternion.Angle(anchor.rotation, left.rotation), Is.LessThan(0.1f));
        Assert.AreEqual(2f, left.localScale.x, 0.001f, "same size as the model");
    }

    [UnityTest]
    public IEnumerator NoEnemies_DoesNotUseACharge()
    {
        playerObject.SetActive(true);
        yield return null;

        Assert.IsFalse(armor.TryActivate());
        Assert.AreEqual(armor.MaxCharges, armor.Charges);
    }

    [UnityTest]
    public IEnumerator Pickup_RestoresAChargeUpToTheMax()
    {
        playerObject.SetActive(true);
        CreateEnemy("Enemy", new Vector3(0f, 3f, 30f), false);
        yield return null;

        IChargedSkill skill = armor;
        Assert.IsFalse(skill.AddCharges(1), "already full");
        Assert.IsTrue(armor.TryActivate());
        Assert.IsTrue(skill.AddCharges(1));
        Assert.AreEqual(armor.MaxCharges, armor.Charges);
    }
}
#endif
