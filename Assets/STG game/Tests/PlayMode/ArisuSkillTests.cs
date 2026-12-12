#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// Arisu：一般射擊射速慢、單發傷害高、子彈粗 (shotScale)；
// F = 接下來 5 發改成拋物線綠色能量球，落地擴散環形光波 (傷害 + 消藍黃彈)；
// Q = 全彈發射 5 秒：攻擊換成卡通光束 (每 tick 傷害)，每秒對最近 3 個敵人發射飛彈，翅膀噴射火焰增強
public class ArisuSkillTests : InputTestFixture
{
    private const float OriginHeight = 5.8f;

    private readonly List<GameObject> created = new List<GameObject>();
    private GameObject playerObject;
    private GameObject shotTemplate;
    private PlayerLaser laser;
    private PlayerEnergy energy;
    private PlayerOrbLauncher launcher;
    private int enemyLayer;
    private int bulletLayer;

    public override void Setup()
    {
        base.Setup();
        enemyLayer = LayerMask.NameToLayer("Enemy");
        bulletLayer = LayerMask.NameToLayer("EnemyBullet");
        shotTemplate = Track(new GameObject("ShotTemplate"));
        shotTemplate.AddComponent<LineRenderer>();

        playerObject = Track(new GameObject("Player"));
        playerObject.SetActive(false);
        playerObject.AddComponent<CapsuleCollider>();
        laser = playerObject.AddComponent<PlayerLaser>();
        energy = playerObject.GetComponent<PlayerEnergy>();
        playerObject.GetComponent<Rigidbody>().useGravity = false;
        TestUtil.SetField(laser, "shotPrefab", shotTemplate);
        TestUtil.SetField(laser, "beamPrefab", CreateBeamTemplate());
        TestUtil.SetField(laser, "originHeight", OriginHeight);
        TestUtil.SetField(laser, "enemyLayers", (LayerMask)LayerMask.GetMask("Enemy"));
        TestUtil.SetField(laser, "bulletLayers", (LayerMask)LayerMask.GetMask("EnemyBullet"));
        TestUtil.SetField(energy, "startingEnergy", 50f);
        TestUtil.SetField(energy, "passiveRegen", 0f);

        launcher = playerObject.AddComponent<PlayerOrbLauncher>();
        TestUtil.SetField(launcher, "orbPrefab", Track(new GameObject("OrbTemplate")));
        TestUtil.SetField(launcher, "wavePrefab", CreateWaveTemplate());
        TestUtil.SetField(launcher, "enemyLayers", (LayerMask)LayerMask.GetMask("Enemy"));
        TestUtil.SetField(launcher, "bulletLayers", (LayerMask)LayerMask.GetMask("EnemyBullet"));
        TestUtil.SetField(launcher, "flightTime", 0.3f);
        TestUtil.SetField(launcher, "launchInterval", 0.1f);
    }

    public override void TearDown()
    {
        foreach (GameObject go in created) Object.Destroy(go);
        foreach (LaserBeamVisual beam in Object.FindObjectsByType<LaserBeamVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(beam.gameObject);
        foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(line.gameObject);
        foreach (ShockwaveRing ring in Object.FindObjectsByType<ShockwaveRing>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(ring.gameObject);
        foreach (BossBeamVisual beam in Object.FindObjectsByType<BossBeamVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(beam.gameObject);
        foreach (StrikeMissile missile in Object.FindObjectsByType<StrikeMissile>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(missile.gameObject);
        base.TearDown();
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private GameObject CreateBeamTemplate()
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

    private GameObject CreateWaveTemplate()
    {
        GameObject root = Track(new GameObject("WaveTemplate"));
        root.AddComponent<ShockwaveRing>();
        return root;
    }

    private EnemyHealth CreateEnemy(Vector3 position)
    {
        GameObject enemy = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        enemy.layer = enemyLayer;
        enemy.transform.position = position;
        enemy.transform.localScale = Vector3.one * 2f;
        return enemy.AddComponent<EnemyHealth>();
    }

    private EnemyBullet CreateBullet(Vector3 position, BulletPolarity polarity)
    {
        GameObject bullet = Track(new GameObject("Bullet"));
        bullet.layer = bulletLayer;
        bullet.transform.position = position;
        bullet.AddComponent<SphereCollider>().isTrigger = true;
        EnemyBullet component = bullet.AddComponent<EnemyBullet>();
        component.Launch(Vector3.forward, 0f, polarity, b => b.gameObject.SetActive(false));
        return component;
    }

    private static CharacterWeaponStats ArisuWeapon(float shotScale, PlayerBurstMode burstMode)
    {
        return new CharacterWeaponStats
        {
            shotMode = PlayerShotMode.FullAuto,
            shotsPerSecond = 2f,
            shotDamage = 6,
            shotScale = shotScale,
            volleyCount = 1,
            volleyShotInterval = 0.1f,
            volleyCooldown = 0.6f,
            burstMode = burstMode,
            burstDuration = 5f,
            burstEnergyCost = 30f,
            burstDamagePerTick = 1,
            burstTickInterval = 0.1f,
            burstShotsPerSecond = 10f,
            burstShotDamage = 2,
        };
    }

    // ── 一般射擊：子彈粗 (判定半徑跟著 shotScale 放大) ──

    [UnityTest]
    public IEnumerator BigShots_HitEnemiesANormalShotWouldMiss()
    {
        // 敵人中心偏離射線 1.9 m、半寬 0.5 m：一般判定 (0.8 m) 擦不到，放大兩倍 (1.6 m) 打得到
        EnemyHealth enemy = CreateEnemy(new Vector3(1.9f, OriginHeight, 20f));
        enemy.transform.localScale = new Vector3(1f, 1f, 1f);
        laser.ApplyWeapon(ArisuWeapon(2f, PlayerBurstMode.LobbedOrbs));
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.6f);

        Assert.Less(enemy.CurrentHealth, enemy.MaxHealth, "wide shot grazes the enemy");
    }

    // 粗子彈用自己的材質 (一般混合，不是加亮)：加亮的黃色疊在淺藍場地上會變白
    [UnityTest]
    public IEnumerator ShotMaterial_FromWeaponStats_IsUsedForNormalShots()
    {
        Material solid = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        CharacterWeaponStats weapon = ArisuWeapon(2f, PlayerBurstMode.LobbedOrbs);
        weapon.shotMaterial = solid;
        laser.ApplyWeapon(weapon);
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return null;
        yield return null;

        LineRenderer shot = null;
        foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
        {
            if (line.gameObject == shotTemplate || !line.gameObject.activeInHierarchy || line.GetComponentInParent<LaserBeamVisual>() != null) continue;
            shot = line;
        }

        Assert.IsNotNull(shot, "a shot is flying");
        Assert.AreSame(solid, shot.sharedMaterial);
        Object.Destroy(solid);
    }

    // ── F：五顆拋物線能量球 ──

    [UnityTest]
    public IEnumerator BurstKey_NextFiveShotsAreLobbedOrbs_ThenNormalShotsAgain()
    {
        laser.ApplyWeapon(ArisuWeapon(1f, PlayerBurstMode.LobbedOrbs));
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        int orbs = 0;
        launcher.OnOrbLaunched += () => orbs++;
        Press(keyboard.fKey);
        yield return null;
        Release(keyboard.fKey);
        Assert.IsTrue(laser.IsBurstActive, "F starts the lob burst");
        Assert.IsTrue(laser.IsLobbing, "Public01 pose");
        Assert.AreEqual(20f, energy.GetEnergy(BulletPolarity.Blue), 0.001f, "costs energy like other bursts");

        Press(mouse.leftButton);
        yield return new WaitForSeconds(1.2f);

        Assert.AreEqual(5, orbs, "exactly five orbs");
        Assert.IsFalse(laser.IsBurstActive, "burst ends after the fifth orb");
        Assert.IsFalse(laser.IsLobbing);
    }

    // Arisu 實際武器是 Volley 模式 (volleyCount=1, volleyCooldown=0.65)：
    // F 連射 5 發能量球期間與第 5 發剛射出時，絕不能立刻夾帶一般子彈；必須等冷卻過後才恢復一般射擊
    [UnityTest]
    public IEnumerator VolleyMode_HoldingFireDuringF_DoesNotLeakNormalShotOnFifthOrb()
    {
        CharacterWeaponStats arisu = ArisuWeapon(2.2f, PlayerBurstMode.LobbedOrbs);
        arisu.shotMode = PlayerShotMode.Volley;
        arisu.volleyCount = 1;
        arisu.volleyCooldown = 0.65f;
        laser.ApplyWeapon(arisu);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;

        int orbs = 0;
        int normalShots = 0;
        launcher.OnOrbLaunched += () => orbs++;
        laser.OnShotFired += () => normalShots++;

        Press(keyboard.fKey);
        yield return null;
        Release(keyboard.fKey);

        Press(mouse.leftButton);
        float deadline = Time.time + 2f;
        while (orbs < 5 && Time.time < deadline) yield return null;
        Assert.AreEqual(5, orbs, "all five orbs launched");

        // 第 5 發射完後的數幀與冷卻前段都不可偷跑一般子彈
        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(0, normalShots, "no normal bullet should fire right alongside the 5th orb");

        // 等滿 volleyCooldown 後按住射擊才恢復一般射擊
        yield return new WaitForSeconds(0.55f);
        Assert.GreaterOrEqual(normalShots, 1, "normal shots resume after cooldown");
    }

    [UnityTest]
    public IEnumerator Orb_LandsAndTheWaveHitsEveryEnemyInRangeOnce_AndCancelsBullets()
    {
        TestUtil.SetField(launcher, "waveRadius", 20f);
        TestUtil.SetField(launcher, "waveDuration", 0.3f);
        TestUtil.SetField(launcher, "waveDamage", 15);
        playerObject.SetActive(true);
        EnemyHealth near = CreateEnemy(new Vector3(5f, 1f, 30f));
        EnemyHealth edge = CreateEnemy(new Vector3(0f, 1f, 47f));
        EnemyHealth far = CreateEnemy(new Vector3(0f, 1f, 60f));
        EnemyBullet blue = CreateBullet(new Vector3(-8f, 1f, 32f), BulletPolarity.Blue);
        EnemyBullet red = CreateBullet(new Vector3(8f, 1f, 28f), BulletPolarity.None);
        yield return null;

        Vector3 landed = Vector3.zero;
        launcher.OnOrbLanded += point => landed = point;
        launcher.Launch(new Vector3(0f, OriginHeight, 0f), new Vector3(0f, 0f, 30f));
        yield return new WaitForSeconds(0.9f);

        Assert.AreEqual(30f, landed.z, 0.01f, "lands on the target point");
        Assert.AreEqual(near.MaxHealth - 15, near.CurrentHealth, "near enemy hit once");
        Assert.AreEqual(edge.MaxHealth - 15, edge.CurrentHealth, "enemy at 17 m hit once");
        Assert.AreEqual(far.MaxHealth, far.CurrentHealth, "outside the wave");
        Assert.IsFalse(blue.gameObject.activeSelf, "blue bullet cancelled");
        Assert.IsTrue(red.gameObject.activeSelf, "red attacks are only dodgeable");
    }

    // ── Q：全彈發射 ──

    private PlayerFullBurst AddFullBurst(out ThrusterFlames thrusters, out Transform flame)
    {
        thrusters = playerObject.AddComponent<ThrusterFlames>();
        flame = new GameObject("Flame").transform;
        flame.SetParent(playerObject.transform, false);
        TestUtil.SetField(thrusters, "flames", new[] { flame });
        TestUtil.SetField(thrusters, "flickerAmount", 0f);

        GameObject beam = Track(new GameObject("ToonBeamTemplate"));
        beam.AddComponent<BossBeamVisual>();
        GameObject missile = Track(new GameObject("MissileTemplate"));
        missile.AddComponent<StrikeMissile>();
        Transform pod = new GameObject("bone_missilepod_L").transform;
        pod.SetParent(playerObject.transform, false);
        pod.localPosition = new Vector3(0f, 6f, -1f);

        PlayerFullBurst burst = playerObject.AddComponent<PlayerFullBurst>();
        TestUtil.SetField(burst, "beamPrefab", beam);
        TestUtil.SetField(burst, "missilePrefab", missile);
        TestUtil.SetField(burst, "missileMuzzles", new[] { pod });
        TestUtil.SetField(burst, "missileFlightTime", 0.2f);
        TestUtil.SetField(burst, "thrusters", thrusters);
        TestUtil.SetField(burst, "chargeOrbPrefab", Track(new GameObject("ChargeOrbTemplate")));
        TestUtil.SetField(burst, "chargeTime", ChargeTime);
        return burst;
    }

    private const float ChargeTime = 0.4f;

    // 發動後先在槍口蓄力 (光球由小長大)，蓄力完才換成光束；光束時間 (5 秒) 從發射開始算
    [UnityTest]
    public IEnumerator Q_ChargesFirst_ThenBeamsForFiveSeconds_WithStrongerThrusters()
    {
        PlayerFullBurst burst = AddFullBurst(out ThrusterFlames thrusters, out Transform flame);
        playerObject.SetActive(true);
        CreateEnemy(new Vector3(0f, OriginHeight, 30f));
        yield return new WaitForSeconds(0.5f);
        float idleScale = flame.localScale.z;

        Assert.IsTrue(burst.TryActivate());
        Assert.AreEqual(2, burst.Charges);
        Assert.IsTrue(burst.IsActive);
        Assert.IsTrue(burst.IsCharging, "charges before firing");
        Assert.AreEqual(5f, burst.ActiveDuration, 0.001f);
        Assert.IsFalse(laser.IsBeamOverrideActive, "no beam while charging");
        Assert.IsFalse(laser.CanStartBurst, "no F during Q");
        Assert.IsFalse(burst.TryActivate(), "no stacking");
        yield return new WaitForSeconds(ChargeTime * 0.25f);
        float early = burst.ChargeOrbScale;
        yield return new WaitForSeconds(ChargeTime * 0.5f);

        Assert.Greater(early, 0f, "charge orb shows at the muzzle");
        Assert.Greater(burst.ChargeOrbScale, early, "charge orb grows");
        Assert.AreEqual(5f, burst.ActiveTimeRemaining, 0.01f, "countdown starts when the beam fires");
        yield return new WaitForSeconds(ChargeTime * 0.5f);

        Assert.IsFalse(burst.IsCharging);
        Assert.AreEqual(0f, burst.ChargeOrbScale, "orb gone once the beam fires");
        Assert.IsTrue(laser.IsBeamOverrideActive, "attacks become the beam");
        Assert.AreEqual(5f, burst.ActiveTimeRemaining, 0.2f);
        Assert.IsTrue(thrusters.IsBoosted);
        Assert.Greater(flame.localScale.z, idleScale * 1.4f, "jets flare up");

        // 不用等滿 5 秒：把結束時間提前
        TestUtil.SetField(burst, "endTime", Time.time + 0.1f);
        yield return new WaitForSeconds(0.8f);
        Assert.IsFalse(burst.IsActive);
        Assert.IsFalse(laser.IsBeamOverrideActive);
        Assert.IsFalse(thrusters.IsBoosted);
    }

    // 三個角色的 Q 都和 Toki 一樣回 10 血 (可超過上限)
    [UnityTest]
    public IEnumerator Q_HealsArisu()
    {
        PlayerFullBurst burst = AddFullBurst(out _, out _);
        PlayerHealth health = playerObject.GetComponent<PlayerHealth>();
        playerObject.SetActive(true);
        CreateEnemy(new Vector3(0f, OriginHeight, 30f));
        yield return null;
        int before = health.CurrentHealth;

        Assert.IsTrue(burst.TryActivate());

        Assert.AreEqual(before + 5, health.CurrentHealth);
    }

    // 蓄力聲只在蓄力時播 (原檔 4.7 秒比蓄力長，光束一出就切掉)；光束聲整段光束期間循環，結束就停
    [UnityTest]
    public IEnumerator Q_ChargeSound_ThenBeamSound_StopWhenDone()
    {
        PlayerFullBurst burst = AddFullBurst(out _, out _);
        LoopingSound charge = AddLoop("Charge");
        LoopingSound beam = AddLoop("Beam");
        TestUtil.SetField(burst, "chargeLoop", charge);
        TestUtil.SetField(burst, "beamLoop", beam);
        playerObject.SetActive(true);
        CreateEnemy(new Vector3(0f, OriginHeight, 30f));
        yield return null;

        Assert.IsTrue(burst.TryActivate());
        yield return null;
        Assert.IsTrue(charge.IsPlaying, "charging sound");
        Assert.IsFalse(beam.IsPlaying);

        yield return new WaitForSeconds(ChargeTime + 0.1f);
        Assert.IsFalse(charge.IsPlaying, "charging sound cut when the beam fires");
        Assert.IsTrue(beam.IsPlaying, "beam sound");

        TestUtil.SetField(burst, "endTime", Time.time);
        yield return null;
        yield return null;
        Assert.IsFalse(burst.IsActive);
        Assert.IsFalse(beam.IsPlaying, "beam sound stops with the beam");
    }

    private LoopingSound AddLoop(string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(playerObject.transform, false);
        LoopingSound loop = go.AddComponent<LoopingSound>();
        TestUtil.SetField(loop, "clip", AudioClip.Create(name, 4410, 1, 44100, false));
        return loop;
    }

    // 光束與蓄力光球在角色面向的正中線上、角色前方固定位置：不跟著槍口 (動作中電磁砲會甩到身側、身後)
    [UnityTest]
    public IEnumerator Q_BeamAndChargeOrb_StartOnTheCharactersCenterLine()
    {
        PlayerFullBurst burst = AddFullBurst(out _, out _);
        TestUtil.SetField(burst, "beamOriginForward", 3f);
        TestUtil.SetField(burst, "beamOriginHeight", 4f);
        Transform muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(playerObject.transform, false);
        muzzle.localPosition = new Vector3(2.5f, 6f, -4f);
        laser.SetMuzzle(muzzle);
        playerObject.SetActive(true);
        CreateEnemy(new Vector3(0f, OriginHeight, 30f));
        yield return null;

        Assert.IsTrue(burst.TryActivate());
        yield return null;
        yield return null;
        Vector3 orb = burst.ChargeOrbPosition;
        Assert.AreEqual(0f, orb.x, 0.001f, "orb on the center line");
        Assert.AreEqual(4f, orb.y, 0.001f, "orb height");
        Assert.AreEqual(3f, orb.z, 0.001f, "orb in front of her");

        yield return new WaitForSeconds(ChargeTime + 0.1f);
        Vector3 start = laser.OverrideBeamStart;
        Assert.AreEqual(0f, start.x, 0.001f, "beam on the center line");
        Assert.AreEqual(4f, start.y, 0.001f);
        Assert.AreEqual(3f, start.z, 0.001f);
    }

    // 光束不用按射擊：自動往角色面向照射，每秒 20 傷 (5 / 0.25 秒)
    [UnityTest]
    public IEnumerator Q_BeamFiresAlongFacingWithoutInput_TwentyDamagePerSecond()
    {
        PlayerFullBurst burst = AddFullBurst(out _, out _);
        TestUtil.SetField(burst, "beamDamagePerTick", 5);
        TestUtil.SetField(burst, "beamTickInterval", 0.25f);
        // 飛彈不要干擾計算 (發射瞬間會射第一輪，讓它飛不到)
        TestUtil.SetField(burst, "missileInterval", 100f);
        TestUtil.SetField(burst, "missileFlightTime", 100f);
        playerObject.SetActive(true);
        playerObject.GetComponent<Rigidbody>().rotation = Quaternion.LookRotation(Vector3.right);
        playerObject.transform.rotation = Quaternion.LookRotation(Vector3.right);
        EnemyHealth ahead = CreateEnemy(new Vector3(30f, OriginHeight, 0f));
        EnemyHealth aside = CreateEnemy(new Vector3(0f, OriginHeight, 30f));
        InputSystem.AddDevice<Mouse>();
        yield return null;

        Assert.IsTrue(burst.TryActivate());
        int shots = 0;
        laser.OnShotFired += () => shots++;
        yield return new WaitForSeconds(ChargeTime * 0.8f);
        Assert.AreEqual(ahead.MaxHealth, ahead.CurrentHealth, "no damage while charging");

        while (burst.IsCharging) yield return null;
        int start = ahead.CurrentHealth;
        yield return new WaitForSeconds(0.95f);
        int dealt = start - ahead.CurrentHealth;
        // 發射瞬間打一次，之後每 0.25 秒一次：0.95 秒內 4 次 (幀時間誤差可能多 1 次)
        Assert.That(dealt, Is.InRange(20, 25), "20 per second");
        Assert.AreEqual(aside.MaxHealth, aside.CurrentHealth, "beam goes where she faces");
        Assert.AreEqual(0, shots, "no normal bullets during the beam");
    }

    // 飛彈在光束開始發射後才射：蓄力中不射
    [UnityTest]
    public IEnumerator Q_EverySecond_MissilesHitTheThreeNearestEnemies()
    {
        PlayerFullBurst burst = AddFullBurst(out _, out _);
        TestUtil.SetField(burst, "missileDamage", 5);
        playerObject.SetActive(true);
        EnemyHealth[] enemies =
        {
            CreateEnemy(new Vector3(10f, 1f, 10f)),
            CreateEnemy(new Vector3(-10f, 1f, 12f)),
            CreateEnemy(new Vector3(0f, 1f, -14f)),
            CreateEnemy(new Vector3(0f, 1f, 80f)),
        };
        yield return null;

        Assert.IsTrue(burst.TryActivate());
        yield return new WaitForSeconds(ChargeTime * 0.8f);
        Assert.AreEqual(enemies[0].MaxHealth, enemies[0].CurrentHealth, "no missiles while charging");
        yield return new WaitForSeconds(ChargeTime * 0.2f + 0.5f);

        for (int i = 0; i < 3; i++) Assert.AreEqual(enemies[i].MaxHealth - 5, enemies[i].CurrentHealth, "near enemy " + i);
        Assert.AreEqual(enemies[3].MaxHealth, enemies[3].CurrentHealth, "fourth enemy is too far");

        yield return new WaitForSeconds(1f);
        Assert.AreEqual(enemies[0].MaxHealth - 10, enemies[0].CurrentHealth, "second salvo one second later");
    }

    [UnityTest]
    public IEnumerator Q_NoEnemies_DoesNotUseACharge()
    {
        PlayerFullBurst burst = AddFullBurst(out _, out _);
        playerObject.SetActive(true);
        yield return null;

        Assert.IsFalse(burst.TryActivate());
        Assert.AreEqual(3, burst.Charges);
    }
}
#endif
