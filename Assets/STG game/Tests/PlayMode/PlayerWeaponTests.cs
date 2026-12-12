using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VolumetricLines;

// Rio 的武器：平常按住射擊是一小段一小段的光束子彈 (不消除敵方子彈、不耗能量)；
// 按 F 花藍黃能量各 30% 開啟 5 秒的綠色粗光束 (同時消除藍、黃子彈)，時間到回到一般射擊。
// 使用 InputTestFixture 的虛擬滑鼠/鍵盤，不受 Editor 視窗焦點影響
public class PlayerWeaponTests : InputTestFixture
{
    private const float OriginHeight = 5.8f;

    private GameObject beamTemplate;
    private GameObject shotTemplate;
    private GameObject playerObject;
    private PlayerLaser laser;
    private PlayerEnergy energy;
    private readonly System.Collections.Generic.List<GameObject> created = new System.Collections.Generic.List<GameObject>();
    private int enemyLayer;
    private int bulletLayer;

    public override void Setup()
    {
        base.Setup();
        enemyLayer = LayerMask.NameToLayer("Enemy");
        bulletLayer = LayerMask.NameToLayer("EnemyBullet");

        beamTemplate = CreateBeamTemplate();
        shotTemplate = new GameObject("ShotTemplate");
        shotTemplate.AddComponent<LineRenderer>();

        playerObject = new GameObject("Player");
        playerObject.SetActive(false);
        playerObject.AddComponent<CapsuleCollider>();
        laser = playerObject.AddComponent<PlayerLaser>();
        energy = playerObject.GetComponent<PlayerEnergy>();
        playerObject.GetComponent<Rigidbody>().useGravity = false;
        TestUtil.SetField(laser, "beamPrefab", beamTemplate);
        TestUtil.SetField(laser, "shotPrefab", shotTemplate);
        TestUtil.SetField(laser, "originHeight", OriginHeight);
        TestUtil.SetField(laser, "enemyLayers", (LayerMask)LayerMask.GetMask("Enemy"));
        TestUtil.SetField(laser, "bulletLayers", (LayerMask)LayerMask.GetMask("EnemyBullet"));
        TestUtil.SetField(energy, "startingEnergy", 50f);
        TestUtil.SetField(energy, "passiveRegen", 0f);
    }

    public override void TearDown()
    {
        Object.Destroy(playerObject);
        Object.Destroy(beamTemplate);
        Object.Destroy(shotTemplate);
        foreach (GameObject go in created) Object.Destroy(go);
        foreach (LaserBeamVisual beam in Object.FindObjectsByType<LaserBeamVisual>(FindObjectsSortMode.None)) Object.Destroy(beam.gameObject);
        foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(line.gameObject);
        base.TearDown();
    }

    private static GameObject CreateBeamTemplate()
    {
        GameObject root = new GameObject("BeamTemplate");
        root.SetActive(false);
        GameObject lineObject = new GameObject("Line", typeof(MeshFilter), typeof(MeshRenderer));
        lineObject.transform.SetParent(root.transform, false);
        VolumetricLineBehavior line = lineObject.AddComponent<VolumetricLineBehavior>();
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

    // 範本本身也帶 LaserBeamVisual (且光束是隱藏的)，要排除範本、只看武器生成的那個
    private LaserBeamVisual WeaponBeam()
    {
        foreach (LaserBeamVisual beam in Object.FindObjectsByType<LaserBeamVisual>(FindObjectsSortMode.None))
        {
            if (beam.gameObject != beamTemplate) return beam;
        }

        return null;
    }

    private bool BeamVisible()
    {
        LaserBeamVisual beam = WeaponBeam();
        return beam != null && beam.transform.Find("Line").gameObject.activeSelf;
    }

    private EnemyHealth CreateEnemy(Vector3 position)
    {
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Cube);
        enemy.layer = enemyLayer;
        enemy.transform.position = position;
        enemy.transform.localScale = Vector3.one * 4f;
        created.Add(enemy);
        return enemy.AddComponent<EnemyHealth>();
    }

    private void CreateBullet(Vector3 position, BulletPolarity polarity, System.Action<EnemyBullet> onDespawn)
    {
        GameObject bullet = new GameObject("Bullet");
        bullet.layer = bulletLayer;
        bullet.transform.position = position;
        bullet.AddComponent<SphereCollider>().isTrigger = true;
        bullet.AddComponent<EnemyBullet>().Launch(Vector3.forward, 0f, polarity, onDespawn);
        created.Add(bullet);
    }

    [UnityTest]
    public IEnumerator HoldingFire_ShootsSegmentsInsteadOfBeam()
    {
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.3f);

        Assert.IsTrue(laser.IsFiring);
        Assert.Greater(laser.ActiveShotCount, 0, "short beam segments are flying");
        Assert.IsFalse(BeamVisible(), "the continuous beam is no longer the default attack");
        Assert.AreEqual(50f, energy.GetEnergy(BulletPolarity.Blue), 0.001f, "normal shots cost no energy");
    }

    [UnityTest]
    public IEnumerator Shot_DamagesEnemyInFront()
    {
        EnemyHealth enemy = CreateEnemy(new Vector3(0f, OriginHeight, 25f));
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.6f);

        Assert.Less(enemy.CurrentHealth, enemy.MaxHealth);
    }

    // 每個角色握槍的位置不同：有指定槍口 (fire_01) 時子彈從槍口出去，而不是固定的高度 + 前移
    [UnityTest]
    public IEnumerator Shot_StartsAtTheMuzzle_WhenOneIsSet()
    {
        Transform muzzle = new GameObject("Muzzle").transform;
        created.Add(muzzle.gameObject);
        muzzle.SetParent(playerObject.transform, false);
        muzzle.localPosition = new Vector3(8f, 3f, 1f);
        laser.SetMuzzle(muzzle);
        // 槍口正前方的敵人：從原本的起點 (x = 0) 射出去會打不到
        EnemyHealth enemy = CreateEnemy(new Vector3(8f, 3f, 25f));
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.6f);

        Assert.Less(enemy.CurrentHealth, enemy.MaxHealth);
    }

    [UnityTest]
    public IEnumerator Shot_DoesNotCancelEnemyBullets()
    {
        bool removed = false;
        CreateBullet(new Vector3(0f, OriginHeight, 12f), BulletPolarity.Yellow, b => removed = true);
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.4f);

        Assert.IsFalse(removed);
    }

    // 按 F 開大招時講角色的 F 技能語音 (Rio = ch0331_exskill_1；Q 技能是另一句)
    [UnityTest]
    public IEnumerator BurstKey_SaysTheBurstLine()
    {
        CharacterVoiceSet voices = ScriptableObject.CreateInstance<CharacterVoiceSet>();
        AudioClip burstLine = AudioClip.Create("burst_line", 4410, 1, 44100, false);
        AudioClip exLine = AudioClip.Create("ex_line", 4410, 1, 44100, false);
        TestUtil.SetField(voices, "burstSkill", new SoundEffect(burstLine, 1f));
        TestUtil.SetField(voices, "exSkill", new SoundEffect(exLine, 1f));
        PlayerVoice voice = playerObject.AddComponent<PlayerVoice>();
        TestUtil.SetField(voice, "voiceSets", new[] { voices });
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;

        PressAndRelease(keyboard.fKey);
        yield return null;

        Assert.IsTrue(laser.IsBurstActive);
        Assert.AreSame(burstLine, GameAudio.CurrentVoice);
        Object.Destroy(voices);
    }

    [UnityTest]
    public IEnumerator BurstKey_WithEnergy_FiresGreenBeamUntilTimeRunsOut()
    {
        TestUtil.SetField(laser, "burstDuration", 0.4f);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        PressAndRelease(keyboard.fKey);
        Press(mouse.leftButton);
        yield return null;
        yield return null;

        Assert.IsTrue(laser.IsBurstActive, "F starts the burst");
        Assert.AreEqual(20f, energy.GetEnergy(BulletPolarity.Blue), 0.001f, "costs 30% blue");
        Assert.AreEqual(20f, energy.GetEnergy(BulletPolarity.Yellow), 0.001f, "costs 30% yellow");
        Assert.IsTrue(BeamVisible(), "the beam is shown while firing during the burst");
        // 光束顏色同時套在發射點的粒子上 (測試用的光束沒有材質，讀粒子顏色比較可靠)
        Color beamColor = WeaponBeam().transform.Find("Muzzle").GetComponent<ParticleSystem>().main.startColor.color;
        Assert.Greater(beamColor.g, beamColor.r);
        Assert.Greater(beamColor.g, beamColor.b, "the merged beam is green");

        yield return new WaitForSeconds(0.5f);

        Assert.IsFalse(laser.IsBurstActive);
        Assert.IsFalse(BeamVisible(), "back to normal shots");
        Assert.IsTrue(laser.IsFiring, "still shooting normally");
    }

    [UnityTest]
    public IEnumerator BurstKey_WithoutEnoughEnergy_DoesNothing()
    {
        TestUtil.SetField(energy, "startingEnergy", 10f);
        TestUtil.SetField(energy, "passiveRegen", 0f);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;

        PressAndRelease(keyboard.fKey);
        yield return null;

        Assert.IsFalse(laser.IsBurstActive);
        Assert.AreEqual(10f, energy.GetEnergy(BulletPolarity.Blue), 0.001f);
    }

    // 技能卡用：藍黃都夠 30% 才能開；開啟中不能再開 (卡片顯示發動中而不是可用)
    [UnityTest]
    public IEnumerator CanStartBurst_NeedsEnergyAndNotAlreadyActive()
    {
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;
        Assert.IsTrue(laser.CanStartBurst, "50% blue and yellow is enough");

        PressAndRelease(keyboard.fKey);
        yield return null;

        Assert.IsTrue(laser.IsBurstActive);
        Assert.IsFalse(laser.CanStartBurst, "already active");
        Assert.AreEqual(5f, laser.BurstDuration, 0.001f);
    }

    // 對話框等外部系統靠這個事件得知大招開了
    [UnityTest]
    public IEnumerator BurstKey_RaisesBurstStartedOnce()
    {
        playerObject.SetActive(true);
        int started = 0;
        laser.OnBurstStarted += () => started++;
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;

        PressAndRelease(keyboard.fKey);
        yield return null;
        PressAndRelease(keyboard.fKey);
        yield return null;

        Assert.AreEqual(1, started, "pressing F again while active does not restart the burst");
    }

    [UnityTest]
    public IEnumerator CanStartBurst_FalseWithoutEnoughEnergy()
    {
        TestUtil.SetField(energy, "startingEnergy", 10f);
        TestUtil.SetField(energy, "passiveRegen", 0f);
        playerObject.SetActive(true);
        yield return null;

        Assert.IsFalse(laser.CanStartBurst);
    }

    [UnityTest]
    public IEnumerator BurstBeam_CancelsBothBlueAndYellowBullets()
    {
        bool yellowRemoved = false;
        bool blueRemoved = false;
        CreateBullet(new Vector3(0f, OriginHeight, 12f), BulletPolarity.Yellow, b => yellowRemoved = true);
        CreateBullet(new Vector3(0f, OriginHeight, 18f), BulletPolarity.Blue, b => blueRemoved = true);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        PressAndRelease(keyboard.fKey);
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.2f);

        Assert.IsTrue(yellowRemoved);
        Assert.IsTrue(blueRemoved);
    }

    // ── Toki：一般射擊是三連射 (半自動)，F 大招是綠色全自動子彈 ──

    private const float VolleyShotInterval = 0.07f;
    private const float VolleyCooldown = 0.9f;

    private void ApplyToki()
    {
        laser.ApplyWeapon(new CharacterWeaponStats
        {
            shotMode = PlayerShotMode.Volley,
            shotsPerSecond = 4f,
            shotDamage = 3,
            volleyCount = 3,
            volleyShotInterval = VolleyShotInterval,
            volleyCooldown = VolleyCooldown,
            burstMode = PlayerBurstMode.GreenShots,
            burstDuration = 5f,
            burstEnergyCost = 30f,
            burstDamagePerTick = 1,
            burstTickInterval = 0.1f,
            burstShotsPerSecond = 10f,
            burstShotDamage = 2,
        });
    }

    private System.Collections.Generic.List<float> RecordShotTimes()
    {
        System.Collections.Generic.List<float> times = new System.Collections.Generic.List<float>();
        laser.OnShotFired += () => times.Add(Time.time);
        return times;
    }

    // 扣一下板機就射完一組三發 (中途放開也會射完)，每發間隔 0.07 秒
    [UnityTest]
    public IEnumerator Volley_OneClick_FiresThreeShots_EvenWhenReleasedEarly()
    {
        ApplyToki();
        playerObject.SetActive(true);
        System.Collections.Generic.List<float> times = RecordShotTimes();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        Press(mouse.leftButton);
        yield return null;
        Release(mouse.leftButton);
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(3, times.Count, "one trigger pull = one group of three");
        Assert.AreEqual(VolleyShotInterval, times[1] - times[0], 0.035f);
        Assert.AreEqual(VolleyShotInterval, times[2] - times[1], 0.035f);
    }

    // 按住板機：一組射完後隔 0.9 秒才射下一組
    [UnityTest]
    public IEnumerator Volley_Holding_WaitsBetweenGroups()
    {
        ApplyToki();
        playerObject.SetActive(true);
        System.Collections.Generic.List<float> times = RecordShotTimes();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(3, times.Count, "still waiting for the next group");

        yield return new WaitForSeconds(0.8f);
        Assert.AreEqual(6, times.Count, "second group after the pause");
        Assert.AreEqual(VolleyCooldown, times[3] - times[2], 0.035f);
    }

    // 每一組開始時通知一次 (動畫每組播一次三連射)
    [UnityTest]
    public IEnumerator Volley_RaisesVolleyStartedOncePerGroup()
    {
        ApplyToki();
        playerObject.SetActive(true);
        int volleys = 0;
        laser.OnVolleyStarted += () => volleys++;
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(1, volleys, "first group");

        yield return new WaitForSeconds(0.8f);
        Assert.AreEqual(2, volleys, "second group");
    }

    // 三連射角色平常一組一組射 (動畫播三連射)；不是三連射的角色不是
    [Test]
    public void FiresInVolleys_FollowsTheCharactersShotMode()
    {
        Assert.IsFalse(laser.FiresInVolleys, "full auto");
        ApplyToki();
        Assert.IsTrue(laser.FiresInVolleys, "toki");
    }

    [UnityTest]
    public IEnumerator Volley_EachShotDealsTheCharactersDamage()
    {
        ApplyToki();
        EnemyHealth enemy = CreateEnemy(new Vector3(0f, OriginHeight, 25f));
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        PressAndRelease(mouse.leftButton);
        yield return new WaitForSeconds(0.6f);

        Assert.AreEqual(enemy.MaxHealth - 9, enemy.CurrentHealth, "three shots × 3 damage");
    }

    // F：5 秒內按住就連續射出綠色子彈 (不是光束)，射速比三連射快
    [UnityTest]
    public IEnumerator GreenBurst_Holding_FiresFullAutoGreenShotsInsteadOfABeam()
    {
        ApplyToki();
        playerObject.SetActive(true);
        System.Collections.Generic.List<float> times = RecordShotTimes();
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        PressAndRelease(keyboard.fKey);
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.55f);

        Assert.IsTrue(laser.IsBurstActive);
        Assert.IsFalse(BeamVisible(), "Toki's burst is bullets, not the beam");
        Assert.GreaterOrEqual(times.Count, 5, "full auto at 10 shots per second");
        LineRenderer green = null;
        foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
        {
            if (line.gameObject != shotTemplate && line.gameObject.activeSelf) green = line;
        }

        Assert.IsNotNull(green, "a shot is flying");
        Assert.Greater(green.endColor.g, green.endColor.r);
        Assert.Greater(green.endColor.g, green.endColor.b, "green shots");
    }

    // 綠色子彈穿過藍、黃子彈並把它們消掉；紅色 (無極性) 攻擊仍只能閃避
    [UnityTest]
    public IEnumerator GreenBurst_ShotsCancelBlueAndYellowBullets_NotRed()
    {
        ApplyToki();
        bool yellowRemoved = false;
        bool blueRemoved = false;
        bool redRemoved = false;
        CreateBullet(new Vector3(0f, OriginHeight, 12f), BulletPolarity.Yellow, b => yellowRemoved = true);
        CreateBullet(new Vector3(0f, OriginHeight, 18f), BulletPolarity.Blue, b => blueRemoved = true);
        CreateBullet(new Vector3(0f, OriginHeight, 24f), BulletPolarity.None, b => redRemoved = true);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        PressAndRelease(keyboard.fKey);
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.4f);

        Assert.IsTrue(yellowRemoved, "yellow cancelled");
        Assert.IsTrue(blueRemoved, "blue cancelled (the shot keeps flying after the first bullet)");
        Assert.IsFalse(redRemoved, "red attacks are not cancelled");
    }

    [UnityTest]
    public IEnumerator GreenBurst_ShotsDealBurstDamage()
    {
        ApplyToki();
        EnemyHealth enemy = CreateEnemy(new Vector3(0f, OriginHeight, 25f));
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        PressAndRelease(keyboard.fKey);
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.5f);

        int lost = enemy.MaxHealth - enemy.CurrentHealth;
        Assert.Greater(lost, 0);
        Assert.AreEqual(0, lost % 2, "every green shot deals 2");
    }

    // 開場 START 前 (Time.timeScale == 0)：射擊、F 大招、衝刺、切換護盾全都不應觸發
    [UnityTest]
    public IEnumerator WhileTimeStoppedBeforeStart_PlayerInputsAreIgnored()
    {
        playerObject.SetActive(true);
        PlayerMovement movement = playerObject.GetComponent<PlayerMovement>();
        PlayerPolarity polarity = playerObject.GetComponent<PlayerPolarity>();
        int shots = 0;
        int dashes = 0;
        laser.OnShotFired += () => shots++;
        movement.OnDashStarted += () => dashes++;
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        BulletPolarity startPolarity = polarity.CurrentPolarity;
        Time.timeScale = 0f;
        try
        {
            Press(mouse.leftButton);
            Press(keyboard.fKey);
            Press(keyboard.leftShiftKey);
            Press(keyboard.spaceKey);
            yield return null;
            yield return null;

            Assert.AreEqual(0, shots, "no shots before START");
            Assert.IsFalse(laser.IsFiring, "not firing before START");
            Assert.IsFalse(laser.IsBurstActive, "no F burst before START");
            Assert.AreEqual(0, dashes, "no dash before START");
            Assert.AreEqual(startPolarity, polarity.CurrentPolarity, "no polarity switch before START");
        }
        finally
        {
            Time.timeScale = 1f;
        }
    }
}
