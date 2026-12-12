using System.Linq;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Binah 第二版關卡設計 (使用者 2026-12-09)：
// 普通攻擊落地散開一圈子彈 (瞄準玩家的那顆不散)、長條光炮三條間隔 30 度且火焰不出場地、
// 換位改成地底三~四段龍車 (覆蓋八成場地)、光炮後觸發換位、尾巴攻擊
public class BinahRedesignTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created) Object.Destroy(go);
        created.Clear();
        foreach (EnemyBullet bullet in Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None)) Object.Destroy(bullet.gameObject);
        foreach (GroundFireZone zone in Object.FindObjectsByType<GroundFireZone>(FindObjectsSortMode.None)) Object.Destroy(zone.gameObject);
        foreach (ArcProjectile debris in Object.FindObjectsByType<ArcProjectile>(FindObjectsSortMode.None)) Object.Destroy(debris.gameObject);
        foreach (BinahTail tail in Object.FindObjectsByType<BinahTail>(FindObjectsSortMode.None)) Object.Destroy(tail.gameObject);
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private static IEnumerator WaitUntil(System.Func<bool> condition, float timeout = 3f)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
    }

    private PlayerHealth CreatePlayer(Vector3 position, int maxHealth = 20)
    {
        GameObject player = Track(new GameObject("Player"));
        player.SetActive(false);
        player.transform.position = position;
        PlayerHealth health = player.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", maxHealth);
        TestUtil.SetField(health, "invincibilityDuration", 0f);
        player.SetActive(true);
        return health;
    }

    private GameObject CreateBulletPrefab()
    {
        GameObject bullet = Track(new GameObject("Bullet"));
        bullet.SetActive(false);
        bullet.AddComponent<SphereCollider>().isTrigger = true;
        bullet.AddComponent<EnemyBullet>();
        return bullet;
    }

    // ---- 落地散彈 ----

    [UnityTest]
    public IEnumerator LandingBurst_FiresAnEvenRingOfSixToEightBullets()
    {
        GameObject root = Track(new GameObject("Burst"));
        root.SetActive(false);
        LandingBurst burst = root.AddComponent<LandingBurst>();
        TestUtil.SetField(burst, "bulletPrefab", CreateBulletPrefab());
        TestUtil.SetField(burst, "bulletCount", new Vector2Int(6, 8));
        TestUtil.SetField(burst, "height", 3f);
        root.SetActive(true);

        for (int round = 0; round < 5; round++)
        {
            foreach (EnemyBullet old in Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None)) old.gameObject.SetActive(false);
            burst.Fire(new Vector3(10f, 0f, 20f));
            yield return null;

            EnemyBullet[] bullets = Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None);
            Assert.That(bullets.Length, Is.InRange(6, 8));
            float expectedGap = 360f / bullets.Length;
            List<float> angles = new List<float>();
            foreach (EnemyBullet bullet in bullets)
            {
                Assert.AreEqual(0f, bullet.transform.forward.y, 0.001f, "flies flat along the ground");
                Assert.AreEqual(3f, bullet.transform.position.y, 0.5f);
                angles.Add(Mathf.Atan2(bullet.transform.forward.x, bullet.transform.forward.z) * Mathf.Rad2Deg);
            }

            angles.Sort();
            for (int i = 1; i < angles.Count; i++) Assert.AreEqual(expectedGap, angles[i] - angles[i - 1], 0.5f, "evenly spaced ring");
        }
    }

    [UnityTest]
    public IEnumerator Debris_TheAimedBallDoesNotBurst_TheOtherTwoDo()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 30f));
        GameObject boss = Track(new GameObject("Binah"));
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        boss.AddComponent<BossAttackGate>();
        LandingBurst burst = boss.AddComponent<LandingBurst>();
        TestUtil.SetField(burst, "bulletPrefab", CreateBulletPrefab());

        GameObject debrisPrefab = Track(new GameObject("Ball"));
        // 碎塊直接 Instantiate、不會另外啟用，所以範本要是啟用的 (沒有 Launch 時不會動)
        debrisPrefab.transform.position = new Vector3(0f, -500f, 0f);
        debrisPrefab.AddComponent<ArcProjectile>();
        GameObject strikePrefab = Track(new GameObject("Strike"));
        strikePrefab.SetActive(false);
        AreaStrike strike = strikePrefab.AddComponent<AreaStrike>();
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.transform.SetParent(strikePrefab.transform);
        TestUtil.SetField(strike, "ringRenderer", quad.GetComponent<Renderer>());
        TestUtil.SetField(strike, "fillRenderer", quad.GetComponent<Renderer>());
        TestUtil.SetField(strike, "fillDisc", quad.transform);

        BossDebrisAttack attack = boss.AddComponent<BossDebrisAttack>();
        TestUtil.SetField(attack, "animator", boss.AddComponent<Animator>());
        TestUtil.SetField(attack, "mouth", boss.transform);
        TestUtil.SetField(attack, "debrisPrefabs", new[] { debrisPrefab });
        TestUtil.SetField(attack, "strikePrefab", strikePrefab);
        TestUtil.SetField(attack, "target", player.transform);
        TestUtil.SetField(attack, "firstAttackDelay", 0f);
        TestUtil.SetField(attack, "attackInterval", 30f);
        TestUtil.SetField(attack, "spitDelay", 0f);
        TestUtil.SetField(attack, "attackDuration", 0.5f);
        TestUtil.SetField(attack, "flightTime", 0.2f);
        TestUtil.SetField(attack, "debrisPerAttack", 3);
        TestUtil.SetField(attack, "landingBurst", burst);
        boss.SetActive(true);

        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(2, burst.BurstsFired, "only the two scattered balls burst into bullets");
    }

    // ---- 長條光炮三條 ----

    private BinahLaneBeamAttack CreateLaneBeam(PlayerHealth player, out GroundFireZone zonePrefab)
    {
        GameObject prefab = Track(new GameObject("FireZone"));
        prefab.SetActive(false);
        zonePrefab = prefab.AddComponent<GroundFireZone>();
        TestUtil.SetField(zonePrefab, "duration", 5f);

        GameObject boss = Track(new GameObject("Binah"));
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        boss.AddComponent<BossAttackGate>();
        BinahLaneBeamAttack attack = boss.AddComponent<BinahLaneBeamAttack>();
        TestUtil.SetField(attack, "target", player.transform);
        TestUtil.SetField(attack, "playerHealth", player);
        TestUtil.SetField(attack, "firstDelay", 0f);
        TestUtil.SetField(attack, "interval", 30f);
        TestUtil.SetField(attack, "warningDuration", 0.1f);
        TestUtil.SetField(attack, "fireDuration", 0.1f);
        TestUtil.SetField(attack, "damage", 2);
        TestUtil.SetField(attack, "laneWidth", 6f);
        TestUtil.SetField(attack, "laneLength", 100f);
        TestUtil.SetField(attack, "beamCount", 3);
        TestUtil.SetField(attack, "beamSpread", 30f);
        TestUtil.SetField(attack, "fireZonePrefab", zonePrefab);
        TestUtil.SetField(attack, "fieldMin", new Vector2(-200f, -200f));
        TestUtil.SetField(attack, "fieldMax", new Vector2(200f, 200f));
        return attack;
    }

    [UnityTest]
    public IEnumerator LaneBeam_FiresThreeLanes30DegreesApart()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 40f));
        BinahLaneBeamAttack attack = CreateLaneBeam(player, out _);
        attack.gameObject.SetActive(true);
        yield return WaitUntil(() => attack.IsWarning);
        // 方向在警示開始時鎖定 (中間那條 = +Z)；走到右邊 30 度那條上
        player.transform.position = Quaternion.Euler(0f, 30f, 0f) * Vector3.forward * 40f;

        yield return WaitUntil(() => !attack.IsAttacking);
        Assert.AreEqual(18, player.CurrentHealth, "the 30° side lane hits");
        Assert.AreEqual(3, Object.FindObjectsByType<GroundFireZone>(FindObjectsSortMode.None).Length, "one fire zone per lane");
    }

    [UnityTest]
    public IEnumerator LaneBeam_GapBetweenLanesIsSafe()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 40f));
        BinahLaneBeamAttack attack = CreateLaneBeam(player, out _);
        attack.gameObject.SetActive(true);
        yield return WaitUntil(() => attack.IsWarning);
        player.transform.position = Quaternion.Euler(0f, -15f, 0f) * Vector3.forward * 40f;

        yield return WaitUntil(() => !attack.IsAttacking);
        Assert.AreEqual(20, player.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator LaneBeam_FireOutsideTheFieldIsCutOff()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 40f));
        BinahLaneBeamAttack attack = CreateLaneBeam(player, out _);
        attack.transform.position = new Vector3(0f, 0f, -10f);
        TestUtil.SetField(attack, "beamCount", 1);
        TestUtil.SetField(attack, "fieldMin", new Vector2(-50f, 0f));
        TestUtil.SetField(attack, "fieldMax", new Vector2(50f, 60f));
        attack.gameObject.SetActive(true);
        yield return WaitUntil(() => Object.FindAnyObjectByType<GroundFireZone>() != null);

        GroundFireZone zone = Object.FindAnyObjectByType<GroundFireZone>();
        Assert.IsTrue(zone.Contains(new Vector3(0f, 0f, 1f)), "inside the field near the edge");
        Assert.IsTrue(zone.Contains(new Vector3(0f, 0f, 59f)));
        Assert.IsFalse(zone.Contains(new Vector3(0f, 0f, -5f)), "between Binah and the field edge");
        Assert.IsFalse(zone.Contains(new Vector3(0f, 0f, 70f)), "past the far edge");
    }

    [Test]
    public void ClipToRect_ReturnsTheSegmentInsideTheRectangle()
    {
        Assert.IsTrue(LaneGeometry.ClipToRect(new Vector3(0f, 0f, -10f), Vector3.forward, 100f, new Vector2(-5f, 0f), new Vector2(5f, 60f), out float enter, out float exit));
        Assert.AreEqual(10f, enter, 0.001f);
        Assert.AreEqual(70f, exit, 0.001f);
        Assert.IsFalse(LaneGeometry.ClipToRect(new Vector3(20f, 0f, -10f), Vector3.forward, 100f, new Vector2(-5f, 0f), new Vector2(5f, 60f), out _, out _), "misses the rectangle");
    }

    // ---- 龍車 ----

    private BinahDragonCharge CreateCharge(GameObject boss, PlayerHealth player)
    {
        BinahDragonCharge charge = boss.AddComponent<BinahDragonCharge>();
        TestUtil.SetField(charge, "playerHealth", player);
        TestUtil.SetField(charge, "fieldMin", new Vector2(-100f, 0f));
        TestUtil.SetField(charge, "fieldMax", new Vector2(0f, 80f));
        TestUtil.SetField(charge, "laneWidth", 26f);
        TestUtil.SetField(charge, "warningStagger", 0.05f);
        TestUtil.SetField(charge, "warningHold", 0.05f);
        TestUtil.SetField(charge, "chargeSpeed", 2000f);
        TestUtil.SetField(charge, "bodyLength", 40f);
        TestUtil.SetField(charge, "damage", 4);
        return charge;
    }

    [Test]
    public void DragonCharge_PlannedLanesCoverAtLeast80PercentOfTheField_WithThreeOrFourCharges()
    {
        GameObject boss = Track(new GameObject("Binah"));
        BinahDragonCharge charge = CreateCharge(boss, null);
        for (int i = 0; i < 30; i++)
        {
            charge.PlanLanes();
            Assert.That(charge.LaneCount, Is.InRange(3, 4));
            Assert.GreaterOrEqual(charge.PlannedCoverage, 0.8f);
        }
    }

    [Test]
    public void DragonCharge_LanesAreRandom_NotCenteredOnThePlayer()
    {
        GameObject boss = Track(new GameObject("Binah"));
        BinahDragonCharge charge = CreateCharge(boss, null);
        HashSet<string> layouts = new HashSet<string>();
        for (int i = 0; i < 10; i++)
        {
            charge.PlanLanes();
            Vector3 lane = charge.GetLaneStart(0);
            layouts.Add(Mathf.RoundToInt(lane.x) + "," + Mathf.RoundToInt(lane.z));
        }

        Assert.Greater(layouts.Count, 3, "different layouts each time");
    }

    [UnityTest]
    public IEnumerator DragonCharge_PlayerInALaneTakesFourDamage_ThenBinahIsBack()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0f, 40f));
        GameObject boss = Track(new GameObject("Binah"));
        Transform model = new GameObject("Model").transform;
        model.SetParent(boss.transform, false);
        BinahDragonCharge charge = CreateCharge(boss, player);
        TestUtil.SetField(charge, "model", model);
        TestUtil.SetField(charge, "chargeModelEuler", new Vector3(90f, 0f, 0f));
        TestUtil.SetField(charge, "swimYaw", 0f);
        TestUtil.SetField(charge, "swimRoll", 0f);
        TestUtil.SetField(charge, "swimBob", 0f);
        TestUtil.SetField(charge, "buriedPitch", 0f);
        charge.PlanLanes();
        // 把玩家放在第一條龍車的中線上
        player.transform.position = charge.GetLaneStart(0) + charge.GetLaneDirection(0) * 60f;

        bool done = false;
        boss.GetComponent<MonoBehaviour>().StartCoroutine(RunAndFlag(charge, () => done = true));
        yield return WaitUntil(() => charge.IsCharging);
        Assert.Less(Quaternion.Angle(Quaternion.Euler(90f, 0f, 0f), model.localRotation), 0.01f, "the body is laid along the lane while charging");

        yield return WaitUntil(() => done, 5f);
        int lost = 20 - player.CurrentHealth;
        Assert.Greater(lost, 0, "hit by the charge through it");
        Assert.AreEqual(0, lost % 4, "4 per hit, at most once per lane (lanes may overlap)");
        Assert.Less(Quaternion.Angle(Quaternion.identity, model.localRotation), 0.01f, "the model pose is restored afterwards");
    }

    // 龍車的表演 (使用者 2026-12-09 第二輪)：Binah 潛入後先消失，警示框一條一條出現，再依出現順序衝；
    // 只有衝刺當下看得到 Binah，兩次衝刺之間又消失；每條警示在自己開始衝的那一刻剛好塗滿
    private BinahDragonCharge CreateStagedCharge(GameObject boss, out Renderer body, out Transform[] warnings, out WarningFill[] fills)
    {
        Transform model = new GameObject("Model").transform;
        model.SetParent(boss.transform, false);
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(cube.GetComponent<Collider>());
        cube.transform.SetParent(model, false);
        body = cube.GetComponent<Renderer>();

        warnings = new Transform[4];
        fills = new WarningFill[4];
        for (int i = 0; i < 4; i++)
        {
            warnings[i] = new GameObject("Warning" + i).transform;
            warnings[i].SetParent(boss.transform, false);
            fills[i] = new GameObject("Fill").AddComponent<WarningFill>();
            fills[i].transform.SetParent(warnings[i], false);
            Track(warnings[i].gameObject);
            warnings[i].gameObject.SetActive(false);
        }

        BinahDragonCharge charge = CreateCharge(boss, null);
        TestUtil.SetField(charge, "model", model);
        TestUtil.SetField(charge, "warnings", warnings);
        TestUtil.SetField(charge, "warningFills", fills);
        TestUtil.SetField(charge, "warningStagger", 0.25f);
        TestUtil.SetField(charge, "warningHold", 0.2f);
        TestUtil.SetField(charge, "chargeSpeed", 600f);
        TestUtil.SetField(charge, "chargeGap", 0.2f);
        return charge;
    }

    [UnityTest]
    public IEnumerator DragonCharge_BinahHidden_WarningsOneByOne_VisibleOnlyWhileCharging()
    {
        GameObject boss = Track(new GameObject("Binah"));
        BinahDragonCharge charge = CreateStagedCharge(boss, out Renderer body, out Transform[] warnings, out _);
        charge.PlanLanes();
        Assert.GreaterOrEqual(charge.LaneCount, 3);

        bool done = false;
        boss.GetComponent<MonoBehaviour>().StartCoroutine(RunAndFlag(charge, () => done = true));
        yield return null;
        Assert.IsFalse(body.enabled, "Binah has vanished underground");
        Assert.IsTrue(warnings[0].gameObject.activeSelf, "first warning shows");
        Assert.IsFalse(warnings[1].gameObject.activeSelf, "the next one waits its turn");

        yield return WaitUntil(() => warnings[1].gameObject.activeSelf);
        Assert.IsFalse(warnings[2].gameObject.activeSelf);
        Assert.IsFalse(body.enabled);
        Assert.IsFalse(charge.IsCharging, "no charge until every warning is out");

        yield return WaitUntil(() => charge.IsCharging);
        for (int i = 0; i < charge.LaneCount; i++) Assert.IsTrue(warnings[i].gameObject.activeSelf, "all warnings are out before the first charge");
        yield return WaitUntil(() => body.enabled || !charge.IsCharging);
        Assert.IsTrue(body.enabled && charge.IsCharging, "visible while charging");

        yield return WaitUntil(() => !charge.IsCharging);
        Assert.IsFalse(body.enabled, "gone again between charges");
        Assert.IsFalse(warnings[0].gameObject.activeSelf, "lane 1 is done");
        Assert.IsTrue(warnings[1].gameObject.activeSelf, "lane 2 is next, in the order shown");

        yield return WaitUntil(() => done, 5f);
        Assert.IsTrue(body.enabled, "back for the emerge");
    }

    [UnityTest]
    public IEnumerator DragonCharge_EachWarningFillsUpExactlyWhenItsChargeStarts()
    {
        GameObject boss = Track(new GameObject("Binah"));
        BinahDragonCharge charge = CreateStagedCharge(boss, out _, out _, out WarningFill[] fills);
        charge.PlanLanes();

        bool done = false;
        boss.GetComponent<MonoBehaviour>().StartCoroutine(RunAndFlag(charge, () => done = true));
        for (int lane = 0; lane < charge.LaneCount; lane++)
        {
            int index = lane;
            yield return WaitUntil(() => charge.IsCharging && charge.CurrentLane == index, 5f);
            Assert.Greater(fills[lane].transform.localScale.z, 0.97f, "lane " + lane + " is full as it charges");
            if (lane + 1 < charge.LaneCount) Assert.Less(fills[lane + 1].transform.localScale.z, 0.9f, "the next lane is still filling");
            yield return WaitUntil(() => !charge.IsCharging || charge.CurrentLane != index, 5f);
        }

        yield return WaitUntil(() => done, 5f);
    }

    // 龍車頭部從畫面邊緣外滑進來會破圖 (使用者 2026-12-09 第三輪)：改成進到場地內才從沙裡竄出，
    // 到對面邊緣前潛回沙裡 (最後一條衝完就是潛下去的動作)，場地外完全看不到
    [UnityTest]
    public IEnumerator DragonCharge_RisesFromTheSandInsideTheField_AndDivesBackBeforeLeaving()
    {
        GameObject boss = Track(new GameObject("Binah"));
        BinahDragonCharge charge = CreateStagedCharge(boss, out Renderer body, out Transform[] warnings, out _);
        Transform model = body.transform.parent;
        TestUtil.SetField(charge, "chargeSpeed", 150f);
        TestUtil.SetField(charge, "swimYaw", 0f);
        TestUtil.SetField(charge, "swimRoll", 0f);
        TestUtil.SetField(charge, "swimBob", 0f);
        TestUtil.SetField(charge, "surfaceDistance", 20f);
        TestUtil.SetField(charge, "diveDistance", 20f);
        TestUtil.SetField(charge, "buriedDepth", 30f);
        charge.PlanLanes();

        bool done = false;
        boss.GetComponent<MonoBehaviour>().StartCoroutine(RunAndFlag(charge, () => done = true));
        yield return WaitUntil(() => charge.IsCharging, 10f);
        // 斜角路線可能很短 (來不及完全竄出)，挑場內最長的那條檢查
        int last = 0;
        for (int i = 1; i < charge.LaneCount; i++) if (warnings[i].localScale.z > warnings[last].localScale.z) last = i;
        int target = last;
        yield return WaitUntil(() => charge.IsCharging && charge.CurrentLane == target, 10f);

        Vector3 start = charge.GetLaneStart(last);
        Vector3 direction = charge.GetLaneDirection(last);
        const float startMargin = 15f;
        float exit = startMargin + warnings[last].localScale.z;
        bool shownOutside = false;
        float entryDepth = 0f;
        float middleDepth = float.MaxValue;
        float lastVisibleDepth = 0f;
        while (charge.IsCharging)
        {
            float travelled = Vector3.Dot(boss.transform.position - start, direction);
            float depth = -model.localPosition.y;
            if (body.enabled && (travelled < startMargin - 0.5f || travelled > exit + 0.5f)) shownOutside = true;
            if (body.enabled && travelled > startMargin && travelled < startMargin + 6f) entryDepth = Mathf.Max(entryDepth, depth);
            if (Mathf.Abs(travelled - (startMargin + exit) * 0.5f) < 3f) middleDepth = Mathf.Min(middleDepth, depth);
            if (body.enabled) lastVisibleDepth = depth;
            yield return null;
        }

        Assert.IsFalse(shownOutside, "never visible outside the field (that's where it glitched)");
        Assert.Greater(entryDepth, 20f, "just inside the edge the head is still coming up out of the sand");
        Assert.Less(middleDepth, 1f, "fully surfaced in the middle of the field");
        Assert.Greater(lastVisibleDepth, 20f, "dives back under before reaching the far edge");
        yield return WaitUntil(() => done, 5f);
    }

    // 潛回沙裡太快 (150 m/s 衝 30 m 只要 0.2 秒) 不自然 (使用者 2026-12-09 第四輪)：潛入時減速，
    // 花 diveDuration 秒順順地沉下去 (深度只增不減)，警示的時間表也要算進這段
    [UnityTest]
    public IEnumerator DragonCharge_DivesBackSmoothly_SlowingDownInsteadOfVanishingInAnInstant()
    {
        GameObject boss = Track(new GameObject("Binah"));
        BinahDragonCharge charge = CreateStagedCharge(boss, out Renderer body, out Transform[] warnings, out _);
        Transform model = body.transform.parent;
        TestUtil.SetField(charge, "chargeSpeed", 150f);
        TestUtil.SetField(charge, "swimYaw", 0f);
        TestUtil.SetField(charge, "swimRoll", 0f);
        TestUtil.SetField(charge, "swimBob", 0f);
        TestUtil.SetField(charge, "diveDistance", 30f);
        TestUtil.SetField(charge, "diveDuration", 0.6f);
        TestUtil.SetField(charge, "buriedDepth", 30f);
        charge.PlanLanes();

        bool done = false;
        boss.GetComponent<MonoBehaviour>().StartCoroutine(RunAndFlag(charge, () => done = true));
        yield return WaitUntil(() => charge.IsCharging, 10f);
        int lane = 0;
        for (int i = 1; i < charge.LaneCount; i++) if (warnings[i].localScale.z > warnings[lane].localScale.z) lane = i;
        int target = lane;
        yield return WaitUntil(() => charge.IsCharging && charge.CurrentLane == target, 10f);

        Vector3 start = charge.GetLaneStart(lane);
        Vector3 direction = charge.GetLaneDirection(lane);
        float diveStart = 15f + warnings[lane].localScale.z - 30f;
        float diveBegan = -1f;
        float previousDepth = 0f;
        bool deepened = true;
        // 從開始潛入量到模型被藏起來 (整個沒入) 為止
        while (charge.IsCharging && (diveBegan < 0f || body.enabled))
        {
            float travelled = Vector3.Dot(boss.transform.position - start, direction);
            float depth = -model.localPosition.y;
            if (body.enabled && travelled >= diveStart)
            {
                if (diveBegan < 0f) diveBegan = Time.time;
                else if (depth < previousDepth - 0.01f) deepened = false;
                previousDepth = depth;
            }

            yield return null;
        }

        Assert.Greater(diveBegan, 0f, "saw the dive");
        Assert.Greater(Time.time - diveBegan, 0.5f, "takes its time going under");
        Assert.IsTrue(deepened, "goes down smoothly, never bobbing back up");
        yield return WaitUntil(() => done, 10f);
    }

    // 使用者 2026-12-12：Binah 龍車潛入地底後，紅區應立刻收起，玩家走進紅區不再受到殘留傷害
    [UnityTest]
    public IEnumerator DragonCharge_OnceSubmerged_WarningHidesAndWalkingIntoLaneDealsNoDamage()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-500f, 0f, -500f)); // 先站在場外避開衝刺
        GameObject boss = Track(new GameObject("Binah"));
        BinahDragonCharge charge = CreateStagedCharge(boss, out Renderer body, out Transform[] warnings, out _);
        TestUtil.SetField(charge, "playerHealth", player);
        TestUtil.SetField(charge, "chargeSpeed", 150f);
        TestUtil.SetField(charge, "bodyLength", 110f);
        TestUtil.SetField(charge, "diveDuration", 0.3f);
        TestUtil.SetField(charge, "chargeGap", 0.25f);
        charge.PlanLanes();

        bool done = false;
        boss.GetComponent<MonoBehaviour>().StartCoroutine(RunAndFlag(charge, () => done = true));
        yield return WaitUntil(() => charge.IsCharging && body.enabled, 10f);

        // 等第一條衝刺潛下去隱藏模型
        yield return WaitUntil(() => !body.enabled, 10f);

        // 立刻把玩家移回第一條路線中央（模擬玩家看到 Binah 潛下去就走回紅區）
        Vector3 midLane0 = charge.GetLaneStart(0) + charge.GetLaneDirection(0) * 55f;
        player.transform.position = midLane0;
        int hpBefore = player.CurrentHealth;
        yield return null;
        yield return null;

        Assert.IsFalse(warnings[0].gameObject.activeSelf, "red warning clears immediately once Binah submerges");
        Assert.AreEqual(hpBefore, player.CurrentHealth, "no ghost damage after Binah already submerged");
        yield return WaitUntil(() => done, 10f);
    }

    // Move_Ing 很短，衝刺時一直重播看起來像抽筋 (使用者 2026-12-09)：衝刺時把動畫定格，改用程式做緩慢的游動擺動
    [UnityTest]
    public IEnumerator DragonCharge_FreezesTheShortLoop_AndSwimsSmoothlyInstead()
    {
        GameObject boss = Track(new GameObject("Binah"));
        Transform model = new GameObject("Model").transform;
        model.SetParent(boss.transform, false);
        Animator animator = model.gameObject.AddComponent<Animator>();
        BinahDragonCharge charge = CreateCharge(boss, null);
        TestUtil.SetField(charge, "model", model);
        TestUtil.SetField(charge, "animator", animator);
        TestUtil.SetField(charge, "chargeSpeed", 120f);
        TestUtil.SetField(charge, "swimFrequency", 2f);
        TestUtil.SetField(charge, "buriedPitch", 0f);
        charge.PlanLanes();

        bool done = false;
        boss.GetComponent<MonoBehaviour>().StartCoroutine(RunAndFlag(charge, () => done = true));
        yield return WaitUntil(() => charge.IsCharging);
        Assert.AreEqual(0f, animator.speed, "the short Move_Ing loop is frozen while charging");
        Quaternion first = model.localRotation;
        float maxSwing = 0f;
        for (float end = Time.time + 0.4f; Time.time < end && charge.IsCharging;)
        {
            yield return null;
            maxSwing = Mathf.Max(maxSwing, Quaternion.Angle(first, model.localRotation));
        }

        Assert.Greater(maxSwing, 1f, "the body sways as it swims");
        Assert.Less(maxSwing, 15f, "but only gently");

        yield return WaitUntil(() => done, 10f);
        Assert.AreEqual(1f, animator.speed, "the animator runs again for the emerge");
    }

    private static IEnumerator RunAndFlag(BinahDragonCharge charge, System.Action onDone)
    {
        yield return charge.RunPlanned();
        onDone();
    }

    // ---- 換位：光炮打完幾次就換位，換位不堆沙堆 ----

    [UnityTest]
    public IEnumerator Relocation_TriggersAfterTheLaneBeam_AndNoLongerPilesADune()
    {
        PlayerHealth player = CreatePlayer(new Vector3(50f, 0f, 40f));
        GameObject dunePrefab = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        dunePrefab.SetActive(false);
        dunePrefab.AddComponent<BinahDune>();

        GameObject boss = Track(new GameObject("Binah"));
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        BossAttackGate gate = boss.AddComponent<BossAttackGate>();
        BinahReposition reposition = boss.AddComponent<BinahReposition>();
        TestUtil.SetField(reposition, "diveDuration", 0.05f);
        TestUtil.SetField(reposition, "emergeDelay", 0.05f);
        TestUtil.SetField(reposition, "settleDuration", 0.05f);
        BinahDuneField dunes = boss.AddComponent<BinahDuneField>();
        TestUtil.SetField(dunes, "dunePrefab", dunePrefab);

        BinahLaneBeamAttack lane = boss.AddComponent<BinahLaneBeamAttack>();
        TestUtil.SetField(lane, "target", player.transform);
        TestUtil.SetField(lane, "playerHealth", player);
        TestUtil.SetField(lane, "firstDelay", 0f);
        TestUtil.SetField(lane, "interval", 30f);
        TestUtil.SetField(lane, "warningDuration", 0.05f);
        TestUtil.SetField(lane, "fireDuration", 0.05f);

        BinahSplashAttack relocation = boss.AddComponent<BinahSplashAttack>();
        TestUtil.SetField(relocation, "reposition", reposition);
        TestUtil.SetField(relocation, "attackGate", gate);
        TestUtil.SetField(relocation, "laneBeam", lane);
        TestUtil.SetField(relocation, "beamsPerRelocation", 1);
        TestUtil.SetField(relocation, "spots", new[]
        {
            new BinahSplashAttack.Spot { position = Vector3.zero, yaw = 0f },
            new BinahSplashAttack.Spot { position = new Vector3(50f, 0f, 0f), yaw = -90f },
        });
        boss.SetActive(true);

        yield return WaitUntil(() => boss.transform.position.x > 49f);
        Assert.AreEqual(50f, boss.transform.position.x, 0.01f, "relocated right after one lane beam");
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(0, dunes.ActiveCount, "relocating no longer piles a dune");
    }

    // ---- 尾巴 ----

    private BinahTail CreateTailPrefab()
    {
        GameObject root = Track(new GameObject("Tail"));
        root.SetActive(false);
        EnemyHealth health = root.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 30);
        GameObject waveObject = new GameObject("SandWave");
        waveObject.transform.SetParent(root.transform);
        BinahSandWave wave = waveObject.AddComponent<BinahSandWave>();
        BinahTail tail = root.AddComponent<BinahTail>();
        TestUtil.SetField(tail, "sandWave", wave);
        TestUtil.SetField(tail, "appearDuration", 0.1f);
        TestUtil.SetField(tail, "attackDelay", 0.4f);
        TestUtil.SetField(tail, "warningDuration", 0.2f);
        TestUtil.SetField(tail, "cooldown", 0.5f);
        TestUtil.SetField(tail, "deathDuration", 0.1f);
        TestUtil.SetField(tail, "waveDuration", 0.1f);
        TestUtil.SetField(tail, "waveRange", 40f);
        TestUtil.SetField(tail, "waveAngle", 60f);
        TestUtil.SetField(tail, "damage", 2);
        return tail;
    }

    [UnityTest]
    public IEnumerator Tail_SlamsASandWaveTowardThePlayer_TwoSecondsAfterAppearing_ThenEveryCooldown()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 20f));
        BinahTail prefab = CreateTailPrefab();
        BinahTail tail = Object.Instantiate(prefab);
        tail.Initialize(player, null);
        tail.gameObject.SetActive(true);

        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(20, player.CurrentHealth, "no hit before attackDelay");
        yield return WaitUntil(() => player.CurrentHealth < 20, 1f);
        Assert.AreEqual(18, player.CurrentHealth, "the sand wave hits for 2");

        yield return WaitUntil(() => player.CurrentHealth < 18, 1.5f);
        Assert.AreEqual(16, player.CurrentHealth, "attacks again after the cooldown");
    }

    [UnityTest]
    public IEnumerator Tail_WaveOnlyHitsInsideTheFan()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 20f));
        BinahTail tail = Object.Instantiate(CreateTailPrefab());
        tail.Initialize(player, null);
        tail.gameObject.SetActive(true);
        yield return WaitUntil(() => tail.IsWarning, 1f);
        // 方向鎖定後走到側面 (90 度，扇形只有 60 度)
        player.transform.position = new Vector3(20f, 0f, 0f);

        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(20, player.CurrentHealth);
    }

    [UnityTest]
    public IEnumerator Tail_HasAGreenShield_AndLeavesADuneWhenKilled()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 200f));
        BinahTail prefab = CreateTailPrefab();
        ColorShield shield = prefab.gameObject.AddComponent<ColorShield>();
        TestUtil.SetField(shield, "color", AttackColor.Green);
        BinahTail tail = Object.Instantiate(prefab, new Vector3(5f, 0f, 5f), Quaternion.identity);
        Vector3 buriedAt = Vector3.zero;
        int buried = 0;
        tail.Initialize(player, t => { buried++; buriedAt = t.transform.position; });
        tail.gameObject.SetActive(true);
        EnemyHealth health = tail.GetComponent<EnemyHealth>();
        yield return null;

        health.TakeDamage(50, AttackColor.Blue);
        Assert.AreEqual(30, health.CurrentHealth, "blue can't break the green shield");
        health.TakeDamage(10, AttackColor.Green);
        health.TakeDamage(30, AttackColor.Green);
        Assert.IsTrue(health.IsDead);

        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(1, buried, "reports once it has sunk (the spawner piles a dune there)");
        Assert.AreEqual(new Vector3(5f, 0f, 5f), buriedAt);
        Assert.IsTrue(tail == null, "removed after the death animation");
    }

    // Binah 死亡時，即使尾巴還帶著屬性護盾也必須立刻消滅，且不再留下新沙堆
    [UnityTest]
    public IEnumerator Tail_BossDeath_KillsShieldedTailAndLeavesNoDune()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 200f));
        GameObject boss = Track(new GameObject("Binah"));
        EnemyHealth bossHealth = boss.AddComponent<EnemyHealth>();
        BinahTail prefab = CreateTailPrefab();
        ColorShield shield = prefab.gameObject.AddComponent<ColorShield>();
        TestUtil.SetField(shield, "color", AttackColor.Green);

        BinahTail tail = Object.Instantiate(prefab, new Vector3(5f, 0f, 5f), Quaternion.identity);
        int buried = 0;
        tail.Initialize(player, _ => buried++, bossHealth);
        tail.gameObject.SetActive(true);
        EnemyHealth tailHealth = tail.GetComponent<EnemyHealth>();
        ColorShield tailShield = tail.GetComponent<ColorShield>();
        yield return null;

        bossHealth.TakeDamage(bossHealth.MaxHealth);

        Assert.IsTrue(tailHealth.IsDead, "tail should be demolished when Binah dies");
        Assert.IsTrue(tailShield.IsBroken, "tail color shield should be removed");
        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(0, buried, "dying with Binah should not pile a new dune");
        Assert.IsTrue(tail == null, "tail object should be removed after death animation");
    }

    [UnityTest]
    public IEnumerator TailSpawner_ChecksEveryInterval_SpawnsOnlyWhenNoTail_AndPilesADuneOnDeath()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0f, 70f));
        GameObject dunePrefab = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        dunePrefab.SetActive(false);
        dunePrefab.AddComponent<BinahDune>();

        GameObject boss = Track(new GameObject("Binah"));
        boss.SetActive(false);
        EnemyHealth bossHealth = boss.AddComponent<EnemyHealth>();
        BinahDuneField dunes = boss.AddComponent<BinahDuneField>();
        TestUtil.SetField(dunes, "dunePrefab", dunePrefab);
        TestUtil.SetField(dunes, "areaMin", new Vector2(-200f, -200f));
        TestUtil.SetField(dunes, "areaMax", new Vector2(200f, 200f));
        BinahTailSpawner spawner = boss.AddComponent<BinahTailSpawner>();
        TestUtil.SetField(spawner, "tailPrefab", CreateTailPrefab());
        TestUtil.SetField(spawner, "duneField", dunes);
        TestUtil.SetField(spawner, "playerHealth", player);
        TestUtil.SetField(spawner, "checkInterval", 0.3f);
        TestUtil.SetField(spawner, "warningDuration", 0.1f);
        TestUtil.SetField(spawner, "duneDelay", 0.1f);
        TestUtil.SetField(spawner, "areaMin", new Vector2(-100f, 0f));
        TestUtil.SetField(spawner, "areaMax", new Vector2(0f, 80f));
        boss.SetActive(true);

        yield return new WaitForSeconds(0.2f);
        Assert.IsNull(spawner.CurrentTail, "waits for the first check");
        yield return WaitUntil(() => spawner.CurrentTail != null, 1f);
        BinahTail first = spawner.CurrentTail;
        Vector3 spot = first.transform.position;
        Assert.That(spot.x, Is.InRange(-100f, 0f));
        Assert.That(spot.z, Is.InRange(0f, 80f));

        yield return new WaitForSeconds(0.7f);
        Assert.AreSame(first, spawner.CurrentTail, "no second tail while one is alive");

        first.GetComponent<EnemyHealth>().TakeDamage(100);
        yield return WaitUntil(() => dunes.ActiveCount > 0, 1f);
        Assert.AreEqual(1, dunes.ActiveCount, "a dune where the tail died");

        bossHealth.TakeDamage(bossHealth.MaxHealth);
        yield return new WaitForSeconds(0.8f);
        Assert.IsTrue(spawner.CurrentTail == null || spawner.CurrentTail.GetComponent<EnemyHealth>().IsDead, "no tail after Binah dies");
    }

    // 溢傷 (使用者 2026-12-09 第五輪，原理跟小雞一樣)：打尾巴實際扣掉的血同步扣在 Binah 身上；
    // 但打死尾巴沒有額外的擊殺獎勵 (小雞有)，最多就是尾巴的血量
    [UnityTest]
    public IEnumerator Tail_DamageCarriesOverToBinah_ButKillingItGivesNoBonus()
    {
        GameObject boss = Track(new GameObject("Binah"));
        boss.SetActive(false);
        EnemyHealth bossHealth = boss.AddComponent<EnemyHealth>();
        TestUtil.SetField(bossHealth, "maxHealth", 500);
        BinahTailSpawner spawner = boss.AddComponent<BinahTailSpawner>();
        TestUtil.SetField(spawner, "tailPrefab", CreateTailPrefab());
        TestUtil.SetField(spawner, "checkInterval", 0.1f);
        TestUtil.SetField(spawner, "warningDuration", 0f);
        boss.SetActive(true);
        yield return null;
        int full = bossHealth.CurrentHealth;

        yield return WaitUntil(() => spawner.CurrentTail != null, 1f);
        EnemyHealth tail = spawner.CurrentTail.GetComponent<EnemyHealth>();
        tail.TakeDamage(10);
        Assert.AreEqual(full - 10, bossHealth.CurrentHealth, "hitting the tail hurts Binah too");

        tail.TakeDamage(100);
        Assert.IsTrue(tail.IsDead);
        Assert.AreEqual(full - 30, bossHealth.CurrentHealth, "only the 20 it actually had left carries over; no kill bonus");
    }

    // 尾巴死掉縮回地底時揚起煙塵，煙塵散掉後才冒出沙堆 (使用者 2026-12-09 第三輪)
    [UnityTest]
    public IEnumerator TailDeath_RaisesDust_ThenTheDuneAppearsOnceItClears()
    {
        GameObject dunePrefab = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        dunePrefab.SetActive(false);
        dunePrefab.AddComponent<BinahDune>();

        GameObject boss = Track(new GameObject("Binah"));
        boss.SetActive(false);
        boss.AddComponent<EnemyHealth>();
        BinahDuneField dunes = boss.AddComponent<BinahDuneField>();
        TestUtil.SetField(dunes, "dunePrefab", dunePrefab);
        TestUtil.SetField(dunes, "areaMin", new Vector2(-200f, -200f));
        TestUtil.SetField(dunes, "areaMax", new Vector2(200f, 200f));

        BinahTail prefab = CreateTailPrefab();
        ParticleSystem dustPrefab = new GameObject("DeathDust").AddComponent<ParticleSystem>();
        dustPrefab.transform.SetParent(prefab.transform, false);
        ParticleSystem.MainModule main = dustPrefab.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = 0.3f;
        main.stopAction = ParticleSystemStopAction.Destroy;
        TestUtil.SetField(prefab, "deathDust", dustPrefab);

        BinahTailSpawner spawner = boss.AddComponent<BinahTailSpawner>();
        TestUtil.SetField(spawner, "tailPrefab", prefab);
        TestUtil.SetField(spawner, "duneField", dunes);
        TestUtil.SetField(spawner, "checkInterval", 0.1f);
        TestUtil.SetField(spawner, "warningDuration", 0f);
        TestUtil.SetField(spawner, "duneDelay", 0.4f);
        boss.SetActive(true);

        yield return WaitUntil(() => spawner.CurrentTail != null, 1f);
        BinahTail tail = spawner.CurrentTail;
        Vector3 spot = tail.transform.position;
        tail.GetComponent<EnemyHealth>().TakeDamage(100);

        // deathDuration 0.1 秒後縮回地底：煙塵留在原地 (尾巴本身被移除)
        yield return new WaitForSeconds(0.2f);
        ParticleSystem dust = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).FirstOrDefault(p => p.name == "DeathDust" && p.transform.parent == null);
        Assert.IsNotNull(dust, "the dust stays behind after the tail is gone");
        Assert.IsTrue(dust.isPlaying);
        Assert.Less(Vector3.Distance(spot, dust.transform.position), 0.1f, "where the tail sank");
        Assert.AreEqual(0, dunes.ActiveCount, "no dune while the dust is still up");

        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(1, dunes.ActiveCount, "the dune shows once the dust clears");
    }

    // ---- 道具箱 / 沙堆 ----

    [UnityTest]
    public IEnumerator EnergyBox_RestoresOneAndAHalfCellsOfEachColor()
    {
        GameObject player = Track(new GameObject("Player"));
        PlayerEnergy energy = player.AddComponent<PlayerEnergy>();
        GameObject boxObject = Track(new GameObject("Box"));
        boxObject.AddComponent<SphereCollider>();
        EnergyBox box = boxObject.AddComponent<EnergyBox>();
        yield return null;
        energy.Drain(BulletPolarity.Blue, energy.MaxEnergy);
        energy.Drain(BulletPolarity.Yellow, energy.MaxEnergy);
        float blue = energy.GetEnergy(BulletPolarity.Blue);
        float yellow = energy.GetEnergy(BulletPolarity.Yellow);

        Assert.IsTrue(box.Collect(energy));
        Assert.AreEqual(Mathf.Min(energy.MaxEnergy, blue + 15f), energy.GetEnergy(BulletPolarity.Blue), 0.01f);
        Assert.AreEqual(Mathf.Min(energy.MaxEnergy, yellow + 15f), energy.GetEnergy(BulletPolarity.Yellow), 0.01f);
    }
}
