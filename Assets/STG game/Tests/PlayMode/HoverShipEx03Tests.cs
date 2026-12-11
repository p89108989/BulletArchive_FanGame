using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 第二輪 (使用者 2026-12-10)：出發前 0.5 秒路線警示、加速衝出畫面；裝置在整個場地正中央、有血條、5 秒換色並閃爍提醒；
// 四個角落各 1 個彈藥箱；飛彈從很遠的地方飛 20 秒才進到畫面邊緣。
// HoverCraft 氣墊船 ex03 (使用者 2026-12-10)：船往前開、從畫面下方開出場地 (撞到玩家扣 3 血並推到左右牆邊)；
// 場中央出現導彈誘導裝置 (護盾 50 每 3 秒隨機換色 藍 37.5% / 黃 37.5% / 綠 25%，本體 30 血)，四個角落各 2 個彈藥箱；
// 10 顆打不掉的飛彈從上方慢慢飛進來，10 秒後加速追蹤玩家 (每顆 2 血)。
// 打掉裝置 → 飛彈全毀、Wakamo 從上方開回來扣 100 血；整段沒被飛彈打到 → 攻擊 buff 30 秒
public class HoverShipEx03Tests
{
    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.Destroy(go);
        }
        created.Clear();
        foreach (GuidedMissile missile in Object.FindObjectsByType<GuidedMissile>(FindObjectsSortMode.None)) Object.Destroy(missile.gameObject);
        foreach (ArcProjectile shell in Object.FindObjectsByType<ArcProjectile>(FindObjectsSortMode.None)) Object.Destroy(shell.gameObject);
        foreach (EnergyBox box in Object.FindObjectsByType<EnergyBox>(FindObjectsSortMode.None)) Object.Destroy(box.gameObject);
        foreach (ShieldColorCycler device in Object.FindObjectsByType<ShieldColorCycler>(FindObjectsSortMode.None)) Object.Destroy(device.gameObject);
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private PlayerHealth CreatePlayer(Vector3 position, out PlayerStatModifiers stats)
    {
        GameObject player = Track(new GameObject("Player"));
        player.SetActive(false);
        player.transform.position = position;
        PlayerHealth health = player.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 30);
        TestUtil.SetField(health, "invincibilityDuration", 0f);
        stats = player.AddComponent<PlayerStatModifiers>();
        player.SetActive(true);
        return health;
    }

    // ---- 誘導裝置的護盾 ----

    [Test]
    public void ShieldColour_IsBlueYellowOrGreen_ByWeight()
    {
        Assert.AreEqual(AttackColor.Blue, ShieldColorCycler.Pick(0f, 0.375f, 0.375f));
        Assert.AreEqual(AttackColor.Blue, ShieldColorCycler.Pick(0.37f, 0.375f, 0.375f));
        Assert.AreEqual(AttackColor.Yellow, ShieldColorCycler.Pick(0.38f, 0.375f, 0.375f));
        Assert.AreEqual(AttackColor.Yellow, ShieldColorCycler.Pick(0.74f, 0.375f, 0.375f));
        Assert.AreEqual(AttackColor.Green, ShieldColorCycler.Pick(0.76f, 0.375f, 0.375f));
        Assert.AreEqual(AttackColor.Green, ShieldColorCycler.Pick(0.999f, 0.375f, 0.375f));
    }

    private static EnemyHealth CreateDevice(GameObject root, int health, int shield)
    {
        root.SetActive(false);
        EnemyHealth device = root.AddComponent<EnemyHealth>();
        TestUtil.SetField(device, "maxHealth", health);
        ColorShield colorShield = root.AddComponent<ColorShield>();
        TestUtil.SetField(colorShield, "shieldHealth", shield);
        root.SetActive(true);
        return device;
    }

    [Test]
    public void ChangingTheShieldColour_KeepsTheDamageAlreadyDone()
    {
        GameObject root = Track(new GameObject("Device"));
        EnemyHealth device = CreateDevice(root, 30, 50);
        ColorShield shield = root.GetComponent<ColorShield>();
        shield.ChangeColor(AttackColor.Blue);

        device.TakeDamage(20, AttackColor.Yellow);
        shield.ChangeColor(AttackColor.Yellow);
        device.TakeDamage(29, AttackColor.Blue);
        Assert.IsFalse(shield.IsBroken, "20 + 29 < 50");
        device.TakeDamage(1, AttackColor.Blue);
        Assert.IsTrue(shield.IsBroken, "the 20 from before the colour change still counts");
        Assert.AreEqual(30, device.CurrentHealth, "the shield took it all");

        device.TakeDamage(30, AttackColor.Blue);
        Assert.IsTrue(device.IsDead);
    }

    [UnityTest]
    public IEnumerator Cycler_ChangesTheColourEveryInterval_UntilTheShieldBreaks()
    {
        GameObject root = Track(new GameObject("Device"));
        root.SetActive(false);
        root.AddComponent<EnemyHealth>();
        root.AddComponent<ColorShield>();
        ShieldColorCycler cycler = root.AddComponent<ShieldColorCycler>();
        TestUtil.SetField(cycler, "interval", 0.1f);
        root.SetActive(true);

        yield return new WaitForSeconds(0.35f);
        Assert.GreaterOrEqual(cycler.CycleCount, 3);
        Assert.IsTrue(root.GetComponent<ColorShield>().IsBlinking, "flashes right after a change to warn the player");
    }

    [Test]
    public void Blink_EndsAfterItsTime()
    {
        GameObject root = Track(new GameObject("Device"));
        CreateDevice(root, 30, 50);
        ColorShield shield = root.GetComponent<ColorShield>();
        shield.Blink(0.5f);
        Assert.IsTrue(shield.IsBlinking);
        shield.Blink(0f);
        Assert.IsFalse(shield.IsBlinking);
    }

    // ---- 追蹤飛彈 ----

    [UnityTest]
    public IEnumerator Missile_DriftsSlowly_ThenHomesIn_AndHitsForTwo()
    {
        PlayerHealth player = CreatePlayer(new Vector3(30f, 0.31f, 40f), out _);
        GameObject missileObject = Track(new GameObject("Missile"));
        GuidedMissile missile = missileObject.AddComponent<GuidedMissile>();
        missileObject.transform.position = new Vector3(0f, 20f, 0f);
        bool? result = null;
        missile.Launch(player, new Vector3(0f, 0f, 3f), 0.3f, (_, hit) => result = hit);

        yield return new WaitForSeconds(0.2f);
        Assert.Less(Vector3.Distance(missileObject.transform.position, new Vector3(0f, 20f, 0f)), 2f, "slow drift first");
        Assert.IsNull(result);

        float deadline = Time.time + 5f;
        while (result == null && Time.time < deadline) yield return null;
        Assert.AreEqual(true, result, "homes in and hits");
        Assert.AreEqual(28, player.CurrentHealth);
        yield return null;
        Assert.IsTrue(missileObject == null);
    }

    // 第九輪 (使用者 2026-12-11)：巨大飛彈 — 追蹤時間到沒追到也會引爆，爆炸範圍很大 (基本躲不掉)
    [UnityTest]
    public IEnumerator BigMissile_BlowsUpWhenHomingRunsOut_AndTheBlastStillReachesThePlayer()
    {
        PlayerHealth player = CreatePlayer(new Vector3(30f, 0.31f, 0f), out _);
        GuidedMissile missile = CreateBigMissile(new Vector3(0f, 20f, 0f), 50f);
        bool? result = null;
        missile.Launch(player, Vector3.zero, 0f, (_, hit) => result = hit);

        float deadline = Time.time + 2f;
        while (result == null && Time.time < deadline) yield return null;
        Assert.AreEqual(true, result, "caught in the blast");
        Assert.AreEqual(15, player.CurrentHealth, "30 - 15");
    }

    [UnityTest]
    public IEnumerator BigMissile_BlastMissesAPlayerOutsideTheRadius()
    {
        PlayerHealth player = CreatePlayer(new Vector3(40f, 0.31f, 0f), out _);
        GuidedMissile missile = CreateBigMissile(new Vector3(0f, 20f, 0f), 10f);
        bool? result = null;
        missile.Launch(player, Vector3.zero, 0f, (_, hit) => result = hit);

        float deadline = Time.time + 2f;
        while (result == null && Time.time < deadline) yield return null;
        Assert.AreEqual(false, result);
        Assert.AreEqual(30, player.CurrentHealth);
    }

    // 不會動 (速度 0)、追 0.2 秒就引爆
    private GuidedMissile CreateBigMissile(Vector3 position, float blastRadius)
    {
        GameObject missileObject = Track(new GameObject("BigMissile"));
        missileObject.SetActive(false);
        missileObject.transform.position = position;
        GuidedMissile missile = missileObject.AddComponent<GuidedMissile>();
        TestUtil.SetField(missile, "startSpeed", 0f);
        TestUtil.SetField(missile, "maxSpeed", 0f);
        TestUtil.SetField(missile, "homingLifetime", 0.2f);
        TestUtil.SetField(missile, "damage", 15);
        TestUtil.SetField(missile, "blastRadius", blastRadius);
        missileObject.SetActive(true);
        return missile;
    }

    // ---- 四面八方的拋物線轟炸 ----

    private HoverShipMissileBarrage CreateBarrage(GameObject owner, float interval)
    {
        GameObject shellPrefab = Track(new GameObject("BarrageShell"));
        shellPrefab.SetActive(false);
        shellPrefab.AddComponent<ArcProjectile>();
        HoverShipMissileBarrage barrage = owner.AddComponent<HoverShipMissileBarrage>();
        TestUtil.SetField(barrage, "missilePrefabs", new[] { shellPrefab.GetComponent<ArcProjectile>() });
        TestUtil.SetField(barrage, "volleyInterval", interval);
        TestUtil.SetField(barrage, "firstVolleyDelay", 0f);
        TestUtil.SetField(barrage, "flightTime", 0.2f);
        return barrage;
    }

    [UnityTest]
    public IEnumerator Barrage_FourMissilesFromDifferentDirections_EveryInterval_TheFirstOnThePlayer_UntilStopped()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 40f), out _);
        HoverShipMissileBarrage barrage = CreateBarrage(Track(new GameObject("Ship")), 0.5f);
        List<Vector3> launches = new List<Vector3>();
        barrage.OnMissileLaunched += (from, to) => launches.Add(from);

        barrage.Begin(player);
        yield return null;
        Assert.IsTrue(barrage.IsRunning);
        Assert.AreEqual(4, launches.Count, "four at once");
        Vector3 centre = new Vector3(-50.85f, 0f, 39.75f);
        for (int i = 0; i < launches.Count; i++)
        {
            Vector3 a = launches[i] - centre;
            a.y = 0f;
            Assert.Greater(a.magnitude, 60f, "from far outside the field");
            for (int j = i + 1; j < launches.Count; j++)
            {
                Vector3 b = launches[j] - centre;
                b.y = 0f;
                Assert.Greater(Vector3.Angle(a, b), 45f, "from all around, not one side");
            }
        }

        yield return new WaitForSeconds(0.35f);
        Assert.AreEqual(28, player.CurrentHealth, "the one aimed at the player hits for 2, the rest land around");
        Assert.IsNull(Object.FindFirstObjectByType<GroundFireZone>(), "no burning ground");

        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(8, launches.Count, "next volley after the interval");

        barrage.Stop();
        Assert.IsFalse(barrage.IsRunning);
        yield return new WaitForSeconds(0.7f);
        Assert.AreEqual(8, launches.Count, "stopped");
    }

    [UnityTest]
    public IEnumerator Missile_Defused_ExplodesWithoutHurting()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 5f), out _);
        GameObject missileObject = Track(new GameObject("Missile"));
        GuidedMissile missile = missileObject.AddComponent<GuidedMissile>();
        bool? result = null;
        missile.Launch(player, Vector3.zero, 5f, (_, hit) => result = hit);
        missile.Defuse();
        yield return null;
        Assert.AreEqual(false, result);
        Assert.AreEqual(30, player.CurrentHealth);
        Assert.IsTrue(missileObject == null);
    }

    // ---- 撞到玩家推到左右牆 ----

    [Test]
    public void ShipContact_PushesTheWayTheShipIsNot()
    {
        Vector2 min = new Vector2(-109f, 49f);
        Vector2 max = new Vector2(7.3f, 88.5f);
        Vector3 left = HoverShipGuidedAttack.SideWallDestination(new Vector3(-60f, 0.31f, 70f), -50f, min, max, 4f);
        Assert.AreEqual(-105f, left.x, 0.001f);
        Assert.AreEqual(70f, left.z, 0.001f);
        Vector3 right = HoverShipGuidedAttack.SideWallDestination(new Vector3(-40f, 0.31f, 70f), -50f, min, max, 4f);
        Assert.AreEqual(3.3f, right.x, 0.001f);
    }

    // ---- 整招 ----

    private HoverShipGuidedAttack CreateShip(out EnemyHealth shipHealth, out Collider hitbox, float approachTime)
    {
        GameObject devicePrefab = Track(new GameObject("DevicePrefab"));
        CreateDevice(devicePrefab, 30, 50);
        devicePrefab.AddComponent<ShieldColorCycler>();
        devicePrefab.SetActive(false);

        GameObject missilePrefab = Track(new GameObject("MissilePrefab"));
        missilePrefab.SetActive(false);
        missilePrefab.AddComponent<GuidedMissile>();

        GameObject boxPrefab = Track(new GameObject("EnergyBox"));
        boxPrefab.SetActive(false);
        boxPrefab.AddComponent<BoxCollider>();
        boxPrefab.AddComponent<EnergyBox>();

        GameObject ship = Track(new GameObject("Ship"));
        ship.SetActive(false);
        ship.transform.position = new Vector3(-50f, 0f, -4f);
        shipHealth = ship.AddComponent<EnemyHealth>();
        TestUtil.SetField(shipHealth, "maxHealth", 1000);
        GameObject hitboxObject = new GameObject("Hitbox");
        hitboxObject.transform.SetParent(ship.transform, false);
        hitbox = hitboxObject.AddComponent<BoxCollider>();
        HoverShipGuidedAttack attack = ship.AddComponent<HoverShipGuidedAttack>();
        TestUtil.SetField(attack, "hitboxes", new[] { hitbox });
        TestUtil.SetField(attack, "footprint", new Vector2(49f, 95f));
        TestUtil.SetField(attack, "departDelay", 0.1f);
        TestUtil.SetField(attack, "warningTime", 0.05f);
        TestUtil.SetField(attack, "exitDuration", 0.3f);
        TestUtil.SetField(attack, "returnAnimationTime", 0f);
        TestUtil.SetField(attack, "returnDuration", 0.2f);
        TestUtil.SetField(attack, "devicePrefab", devicePrefab.GetComponent<EnemyHealth>());
        TestUtil.SetField(attack, "bigMissilePrefab", missilePrefab.GetComponent<GuidedMissile>());
        TestUtil.SetField(attack, "approachTime", approachTime);
        TestUtil.SetField(attack, "ammoBoxPrefab", boxPrefab);
        ship.SetActive(true);
        return attack;
    }

    [UnityTest]
    public IEnumerator Ex03_DestroyTheDevice_MissilesGone_ShipReturnsAndLoses100_PlayerGetsAttackBuff()
    {
        // 角落、離船的路線遠
        PlayerHealth player = CreatePlayer(new Vector3(-100f, 0.31f, 85f), out PlayerStatModifiers stats);
        HoverShipGuidedAttack attack = CreateShip(out EnemyHealth shipHealth, out Collider hitbox, 30f);
        bool done = false;
        attack.StartCoroutine(Run(attack.Fire(player, stats), () => done = true));

        yield return new WaitForSeconds(0.1f);
        Assert.IsFalse(hitbox.enabled, "the ship cannot be shot while it is away");
        shipHealth.TakeDamage(50);
        Assert.AreEqual(1000, shipHealth.CurrentHealth, "nor hit by skills");

        float deadline = Time.time + 3f;
        ShieldColorCycler device = null;
        while (device == null && Time.time < deadline)
        {
            device = Object.FindFirstObjectByType<ShieldColorCycler>();
            yield return null;
        }
        Assert.IsNotNull(device, "the guided device appears");
        Assert.Greater(attack.transform.position.z, 120f, "the ship has driven off the bottom of the screen");
        Vector3 d = device.transform.position;
        Assert.AreEqual(-50.85f, d.x, 0.1f, "centre of the whole field");
        Assert.AreEqual(39.75f, d.z, 0.1f, "centre of the whole field");
        EnergyBox[] boxes = Object.FindObjectsByType<EnergyBox>(FindObjectsSortMode.None);
        Assert.AreEqual(4, boxes.Length, "1 ammo box in each corner");
        foreach (EnergyBox box in boxes)
        {
            Vector3 p = box.transform.position;
            Assert.IsTrue(p.x < -95f || p.x > -6f, "near the left or right edge " + p);
            Assert.IsTrue(p.z < 5f || p.z > 75f, "near the top or bottom edge " + p);
        }
        yield return null;
        GuidedMissile[] missiles = Object.FindObjectsByType<GuidedMissile>(FindObjectsSortMode.None);
        Assert.AreEqual(1, missiles.Length, "one big missile");
        Vector3 m = missiles[0].transform.position;
        Assert.AreEqual(-50.85f, m.x, 0.1f, "straight above: centred");
        Assert.Less(m.z, -60f, "starts outside the top of the screen");
        Assert.Greater(missiles[0].transform.forward.z, 0.9f, "nose pointing down the screen at the player");
        // 使用者 2026-12-11：不是停在原地，是慢慢飛進場 (approachTime 30 s 飛 80 m ≈ 2.7 m/s)
        yield return new WaitForSeconds(0.5f);
        float moved = missiles[0].transform.position.z - m.z;
        Assert.Greater(moved, 0.8f, "drifting in");
        Assert.Less(moved, 2.5f, "slowly");
        Assert.AreEqual(-50.85f, missiles[0].transform.position.x, 0.1f, "straight down the middle");

        EnemyHealth deviceHealth = device.GetComponent<EnemyHealth>();
        // 綠色打藍黃盾只吃一半；盾破那一下多出來的傷害不會穿到本體
        for (int i = 0; i < 5 && !deviceHealth.IsDead; i++) deviceHealth.TakeDamage(100, AttackColor.Green);
        Assert.IsTrue(deviceHealth.IsDead);
        deadline = Time.time + 3f;
        while (!done && Time.time < deadline) yield return null;

        Assert.IsTrue(done);
        Assert.AreEqual(0, Object.FindObjectsByType<GuidedMissile>(FindObjectsSortMode.None).Length, "the big missile is gone");
        Assert.AreEqual(-4f, attack.transform.position.z, 0.01f, "back where it was");
        Assert.AreEqual(900, shipHealth.CurrentHealth, "loses 100");
        Assert.IsTrue(hitbox.enabled);
        Assert.IsTrue(stats.Has(PlayerStatKind.Damage, true), "no missile hit: attack buff");
        Assert.AreEqual(30, player.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator Ex03_MissilesHitThePlayer_NoBuff_AndTheShipIsUnharmed()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-100f, 0.31f, 85f), out PlayerStatModifiers stats);
        HoverShipGuidedAttack attack = CreateShip(out EnemyHealth shipHealth, out _, 0.05f);
        bool done = false;
        attack.StartCoroutine(Run(attack.Fire(player, stats), () => done = true));

        float deadline = Time.time + 15f;
        while (!done && Time.time < deadline) yield return null;

        Assert.IsTrue(done);
        Assert.Less(player.CurrentHealth, 30, "the missiles hit");
        Assert.AreEqual(1000, shipHealth.CurrentHealth);
        Assert.IsFalse(stats.Has(PlayerStatKind.Damage, true));
        Assert.IsNull(Object.FindFirstObjectByType<ShieldColorCycler>(), "the device leaves with the missiles");
    }

    [UnityTest]
    public IEnumerator Ex03_TheBarrageRainsWhileTheDeviceStands_AndStopsWithIt()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-100f, 0.31f, 85f), out PlayerStatModifiers stats);
        HoverShipGuidedAttack attack = CreateShip(out _, out _, 30f);
        HoverShipMissileBarrage barrage = CreateBarrage(attack.gameObject, 0.2f);
        TestUtil.SetField(attack, "barrage", barrage);
        int launched = 0;
        barrage.OnMissileLaunched += (from, to) => launched++;
        bool done = false;
        attack.StartCoroutine(Run(attack.Fire(player, stats), () => done = true));

        yield return new WaitForSeconds(0.1f);
        Assert.IsFalse(barrage.IsRunning, "not while the ship drives off");
        float deadline = Time.time + 3f;
        ShieldColorCycler device = null;
        while (device == null && Time.time < deadline)
        {
            device = Object.FindFirstObjectByType<ShieldColorCycler>();
            yield return null;
        }
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(barrage.IsRunning);
        Assert.GreaterOrEqual(launched, 8, "a volley of 4 every interval");

        EnemyHealth deviceHealth = device.GetComponent<EnemyHealth>();
        for (int i = 0; i < 5 && !deviceHealth.IsDead; i++) deviceHealth.TakeDamage(100, AttackColor.Green);
        yield return null;
        Assert.IsFalse(barrage.IsRunning, "the device is down: the barrage stops");
        deadline = Time.time + 3f;
        while (!done && Time.time < deadline) yield return null;
        Assert.IsTrue(stats.Has(PlayerStatKind.Damage, true), "barrage hits do not cost the buff; only the big missile does");
    }

    // 音效 (使用者 2026-12-11)：誘導裝置出現後警報一直響，機制結束就停；裝置被打掉有爆炸聲
    [UnityTest]
    public IEnumerator Ex03_AlarmRingsFromTheDeviceUntilTheMechanicEnds()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-100f, 0.31f, 85f), out PlayerStatModifiers stats);
        HoverShipGuidedAttack attack = CreateShip(out _, out _, 30f);
        LoopingSound alarm = AddAlarm(attack);
        AudioClip pop = AudioClip.Create("DeviceBreak", 441, 1, 44100, false);
        TestUtil.SetField(attack, "deviceBreakSound", new SoundEffect(pop, 1f));
        int pops = 0;
        System.Action<AudioClip> record = clip => { if (clip == pop) pops++; };
        GameAudio.OnSfxPlayed += record;
        try
        {
            bool done = false;
            attack.StartCoroutine(Run(attack.Fire(player, stats), () => done = true));
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(alarm.IsPlaying, "quiet while the ship drives off");

            float deadline = Time.time + 3f;
            ShieldColorCycler device = null;
            while (device == null && Time.time < deadline)
            {
                device = Object.FindFirstObjectByType<ShieldColorCycler>();
                yield return null;
            }
            Assert.IsTrue(alarm.IsPlaying, "the alarm starts with the device");

            EnemyHealth deviceHealth = device.GetComponent<EnemyHealth>();
            for (int i = 0; i < 5 && !deviceHealth.IsDead; i++) deviceHealth.TakeDamage(100, AttackColor.Green);
            yield return null;
            Assert.IsFalse(alarm.IsPlaying, "and stops when the mechanic is over");
            Assert.AreEqual(1, pops, "the device blows up with a sound");
            deadline = Time.time + 3f;
            while (!done && Time.time < deadline) yield return null;
        }
        finally
        {
            GameAudio.OnSfxPlayed -= record;
        }
    }

    [UnityTest]
    public IEnumerator Ex03_AlarmStopsOnceAMissileHitsThePlayer()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-100f, 0.31f, 85f), out PlayerStatModifiers stats);
        HoverShipGuidedAttack attack = CreateShip(out _, out _, 0.05f);
        LoopingSound alarm = AddAlarm(attack);
        attack.StartCoroutine(attack.Fire(player, stats));

        float deadline = Time.time + 15f;
        while (player.CurrentHealth == 30 && Time.time < deadline) yield return null;
        Assert.Less(player.CurrentHealth, 30);
        yield return null;
        Assert.IsFalse(alarm.IsPlaying, "hit: the alarm has done its job");
    }

    private static LoopingSound AddAlarm(HoverShipGuidedAttack attack)
    {
        LoopingSound alarm = attack.gameObject.AddComponent<LoopingSound>();
        TestUtil.SetField(alarm, "clip", AudioClip.Create("Alarm", 4410, 1, 44100, false));
        TestUtil.SetField(attack, "alarm", alarm);
        return alarm;
    }

    // 回場時船從畫面下方瞬移到上方：浪花粒子不能沿著瞬移的路線一路噴過整個場地
    [UnityTest]
    public IEnumerator Ex03_Return_WaterEffectsDoNotSprayAlongTheJumpBack()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-100f, 0.31f, 85f), out PlayerStatModifiers stats);
        HoverShipGuidedAttack attack = CreateShip(out _, out _, 30f);
        GameObject sprayObject = new GameObject("WaterSpray");
        sprayObject.transform.SetParent(attack.transform, false);
        ParticleSystem spray = sprayObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = spray.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = 0.5f;
        main.startSpeed = 0f;
        ParticleSystem.EmissionModule emission = spray.emission;
        emission.rateOverTime = 300f;
        ParticleSystem.ShapeModule shape = spray.shape;
        shape.enabled = false;
        TestUtil.SetField(attack, "waterEffects", new[] { spray });
        bool done = false;
        attack.StartCoroutine(Run(attack.Fire(player, stats), () => done = true));

        float deadline = Time.time + 3f;
        ShieldColorCycler device = null;
        while (device == null && Time.time < deadline)
        {
            device = Object.FindFirstObjectByType<ShieldColorCycler>();
            yield return null;
        }
        // 開出去時留下的浪花先散掉
        yield return new WaitForSeconds(0.7f);
        EnemyHealth deviceHealth = device.GetComponent<EnemyHealth>();
        for (int i = 0; i < 5 && !deviceHealth.IsDead; i++) deviceHealth.TakeDamage(100, AttackColor.Green);

        var particles = new ParticleSystem.Particle[2000];
        float furthest = float.MinValue;
        deadline = Time.time + 3f;
        while (!done && Time.time < deadline)
        {
            int count = spray.GetParticles(particles);
            for (int i = 0; i < count; i++) furthest = Mathf.Max(furthest, particles[i].position.z);
            yield return null;
        }

        Assert.IsTrue(done);
        Assert.Less(furthest, 10f, "only along the way back in (from the top down to Z -4), never across the field below");
        Assert.IsTrue(spray.isEmitting, "spraying again once it is back");
    }

    [UnityTest]
    public IEnumerator Ex03_TheShipRunsOverThePlayerOnce_ForThree()
    {
        // 正在船的路線上 (船頭前方)
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 70f), out PlayerStatModifiers stats);
        HoverShipGuidedAttack attack = CreateShip(out _, out _, 30f);
        attack.StartCoroutine(attack.Fire(player, stats));

        float deadline = Time.time + 2f;
        while (Object.FindFirstObjectByType<ShieldColorCycler>() == null && Time.time < deadline) yield return null;
        Assert.AreEqual(27, player.CurrentHealth, "3 damage, only once");
    }

    [UnityTest]
    public IEnumerator Ex03_WarnsHalfASecond_ThenAcceleratesOffTheScreen()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-100f, 0.31f, 85f), out PlayerStatModifiers stats);
        HoverShipGuidedAttack attack = CreateShip(out _, out _, 30f);
        GameObject warningPrefab = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
        warningPrefab.name = "LaneWarningPrefab";
        warningPrefab.SetActive(false);
        TestUtil.SetField(attack, "laneWarningPrefab", warningPrefab.transform);
        TestUtil.SetField(attack, "departDelay", 0.3f);
        TestUtil.SetField(attack, "warningTime", 0.2f);
        TestUtil.SetField(attack, "exitDuration", 0.6f);
        attack.StartCoroutine(attack.Fire(player, stats));

        yield return new WaitForSeconds(0.05f);
        Assert.IsNull(GameObject.Find("LaneWarning"), "Wakamo's lead-in comes first");
        yield return new WaitForSeconds(0.15f);
        GameObject warning = GameObject.Find("LaneWarning");
        Assert.IsNotNull(warning, "the path is marked just before it moves");
        Assert.Greater(warning.transform.position.z, -4f, "in front of the bow (toward the bottom of the screen)");
        Assert.AreEqual(-4f, attack.transform.position.z, 0.01f, "not moving yet");

        yield return new WaitForSeconds(0.2f);
        Assert.IsNull(GameObject.Find("LaneWarning"));
        float z1 = attack.transform.position.z;
        yield return new WaitForSeconds(0.15f);
        float z2 = attack.transform.position.z;
        yield return new WaitForSeconds(0.15f);
        float z3 = attack.transform.position.z;
        Assert.Greater(z2 - z1, 0f);
        Assert.Greater(z3 - z2, (z2 - z1) * 1.3f, "faster and faster");
    }

    // ---- ex02 飛彈艙 (使用者 2026-12-10：艙門打開時裡面要有兩顆飛彈，升上來後往上射出) ----

    [UnityTest]
    public IEnumerator MissileBay_EachBayRaisesAMissileWhenItsDoorOpens_ThenLaunchesItUp()
    {
        GameObject ship = Track(new GameObject("Ship"));
        Transform left = new GameObject("BayL").transform;
        left.SetParent(ship.transform, false);
        left.localPosition = new Vector3(-8f, 16f, 34f);
        Transform right = new GameObject("BayR").transform;
        right.SetParent(ship.transform, false);
        right.localPosition = new Vector3(8f, 16f, 34f);
        GameObject missilePrefab = Track(new GameObject("BayMissilePrefab"));
        missilePrefab.SetActive(false);

        HoverShipMissileBay bay = ship.AddComponent<HoverShipMissileBay>();
        TestUtil.SetField(bay, "bays", new[] { right, left });
        TestUtil.SetField(bay, "openTimes", new[] { 0.1f, 0.4f });
        TestUtil.SetField(bay, "missilePrefab", missilePrefab.transform);
        TestUtil.SetField(bay, "riseTime", 0.1f);
        TestUtil.SetField(bay, "holdTime", 0.1f);
        TestUtil.SetField(bay, "launchTime", 0.4f);
        bool done = false;
        bay.StartCoroutine(Run(bay.Play(), () => done = true));

        yield return new WaitForSeconds(0.05f);
        Assert.AreEqual(0, CountBayMissiles(), "doors still shut");
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(1, CountBayMissiles(), "the first door is open");
        GameObject first = GameObject.Find("BayMissile");
        Assert.AreEqual(8f, first.transform.position.x, 0.01f, "in the first bay");
        Assert.Greater(Vector3.Dot(first.transform.forward, Vector3.up), 0.99f, "standing upright, nose up");
        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(2, CountBayMissiles(), "both bays loaded");

        float deadline = Time.time + 3f;
        float highest = 0f;
        while (!done && Time.time < deadline)
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == "BayMissile") highest = Mathf.Max(highest, t.position.y);
            }
            yield return null;
        }
        Assert.IsTrue(done);
        Assert.Greater(highest, 60f, "launched up into the sky");
        Assert.AreEqual(0, CountBayMissiles(), "gone after launching");
    }

    private static int CountBayMissiles()
    {
        int count = 0;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name == "BayMissile") count++;
        }
        return count;
    }

    // ---- 大腦：血量門檻觸發 ex03 (一場約 2~3 次) ----

    [Test]
    public void Brain_Ex03ComesFirst_AndIsDueAtHealthThresholds()
    {
        Assert.AreEqual(HoverShipBrain.Move.Ex03, HoverShipBrain.Choose(true, true, true, true));
        Assert.AreEqual(HoverShipBrain.Move.Ex01, HoverShipBrain.Choose(false, true, true, true));
        float[] thresholds = { 0.75f, 0.5f, 0.25f };
        Assert.AreEqual(0, HoverShipBrain.ThresholdsPassed(0.8f, thresholds));
        Assert.AreEqual(1, HoverShipBrain.ThresholdsPassed(0.75f, thresholds));
        Assert.AreEqual(2, HoverShipBrain.ThresholdsPassed(0.3f, thresholds));
        Assert.AreEqual(3, HoverShipBrain.ThresholdsPassed(0.1f, thresholds));
    }

    private static IEnumerator Run(IEnumerator routine, System.Action finished)
    {
        yield return routine;
        finished();
    }
}
