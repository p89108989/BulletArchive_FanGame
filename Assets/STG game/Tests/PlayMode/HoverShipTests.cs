using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// HoverCraft 第二階段 (氣墊船，使用者 2026-12-10)：Wakamo 倒地 → Apache 吊走 → 氣墊船開進場 (至少一半船身在場上) 接手血條；
// 普通攻擊 4 發迫擊砲 (可能掉彈藥箱，冷卻 3 秒)、ex01 8 顆電磁球留下 5 秒電場 (冷卻 15 秒，和普攻同時好時優先)、
// ex02 場中央內圈 / 外圈 (涵蓋 90% 場地) 依序炸：扣 3 血 + 移速下降 10 秒
public class HoverShipTests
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
        foreach (EnergyBox box in Object.FindObjectsByType<EnergyBox>(FindObjectsSortMode.None)) Object.Destroy(box.gameObject);
        foreach (GroundFireZone fire in Object.FindObjectsByType<GroundFireZone>(FindObjectsSortMode.None)) Object.Destroy(fire.gameObject);
        foreach (HoverShipElectricNet net in Object.FindObjectsByType<HoverShipElectricNet>(FindObjectsSortMode.None)) Object.Destroy(net.gameObject);
        foreach (HoverShipBrain ship in Object.FindObjectsByType<HoverShipBrain>(FindObjectsSortMode.None)) Object.Destroy(ship.gameObject);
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
        // 測試裡每一下都要算，不要受傷無敵時間
        TestUtil.SetField(health, "invincibilityDuration", 0f);
        stats = player.AddComponent<PlayerStatModifiers>();
        player.SetActive(true);
        return health;
    }

    // ---- 計時的 buff / debuff ----

    [UnityTest]
    public IEnumerator TimedDebuff_WearsOffByItself()
    {
        CreatePlayer(Vector3.zero, out PlayerStatModifiers stats);
        stats.ApplyFor(PlayerStatKind.MoveSpeed, false, 0.3f);
        Assert.IsTrue(stats.Has(PlayerStatKind.MoveSpeed, false));
        Assert.Less(stats.MoveSpeed, 1f);

        yield return new WaitForSeconds(0.45f);
        Assert.IsFalse(stats.Has(PlayerStatKind.MoveSpeed, false), "back to normal after the time");
        Assert.AreEqual(1f, stats.MoveSpeed);
    }

    // ---- 交棒：第一階段打倒後血條、死亡演出改接氣墊船 ----

    [UnityTest]
    public IEnumerator HandOver_TheEncounterFollowsTheNextBoss_AndOnlyItsDefeatEndsTheFight()
    {
        GameObject template = Track(new GameObject("Phase1"));
        template.SetActive(false);
        template.AddComponent<EnemyHealth>();
        template.AddComponent<BossHandOver>();
        template.transform.position = new Vector3(0f, -500f, 0f);

        GameObject controllerObject = Track(new GameObject("Phase"));
        controllerObject.SetActive(false);
        CombatPhaseController phases = controllerObject.AddComponent<CombatPhaseController>();
        TestUtil.SetField(phases, "bossStartDelay", 999f);
        controllerObject.SetActive(true);

        GameObject encounterObject = Track(new GameObject("Encounter"));
        encounterObject.SetActive(false);
        BossEncounter encounter = encounterObject.AddComponent<BossEncounter>();
        BossProfile profile = ScriptableObject.CreateInstance<BossProfile>();
        TestUtil.SetField(profile, "bossPrefab", template);
        TestUtil.SetField(encounter, "bossProfile", profile);
        TestUtil.SetField(encounter, "phaseController", phases);
        encounterObject.SetActive(true);
        LogAssert.ignoreFailingMessages = true;
        phases.EnterPhase(CombatPhase.Boss);
        encounter.OnCombatPhaseChanged(CombatPhase.Boss);
        yield return null;
        GameObject first = encounter.Boss;
        Track(first);
        first.SetActive(true);

        GameObject next = Track(new GameObject("Ship"));
        next.SetActive(false);
        next.AddComponent<EnemyHealth>();
        BossDeathPerformance performance = next.AddComponent<BossDeathPerformance>();
        TestUtil.SetField(performance, "deathAnimationDuration", 0.1f);
        TestUtil.SetField(performance, "sinkDuration", 0.1f);
        next.SetActive(true);

        first.GetComponent<BossHandOver>().HandOver(next);
        Assert.AreEqual(next, encounter.Boss, "the fight continues with the hovercraft");
        Assert.AreEqual(CombatPhase.Boss, phases.CurrentPhase);

        next.GetComponent<EnemyHealth>().TakeDamage(99999);
        float deadline = Time.realtimeSinceStartup + 5f;
        while (phases.CurrentPhase != CombatPhase.Normal && Time.realtimeSinceStartup < deadline) yield return null;
        LogAssert.ignoreFailingMessages = false;
        Assert.AreEqual(CombatPhase.Normal, phases.CurrentPhase, "beating the hovercraft ends the boss fight");
        Object.Destroy(profile);
    }

    // ---- 招式選擇 ----

    [Test]
    public void Choose_Ex01BeatsTheNormalAttack_WhenBothAreReady()
    {
        Assert.AreEqual(HoverShipBrain.Move.Ex01, HoverShipBrain.Choose(false, true, false, true));
        Assert.AreEqual(HoverShipBrain.Move.Ex01, HoverShipBrain.Choose(false, true, true, true));
        Assert.AreEqual(HoverShipBrain.Move.Ex02, HoverShipBrain.Choose(false, false, true, true));
        Assert.AreEqual(HoverShipBrain.Move.Normal, HoverShipBrain.Choose(false, false, false, true));
        Assert.AreEqual(HoverShipBrain.Move.None, HoverShipBrain.Choose(false, false, false, false));
    }

    // ---- 普通攻擊：迫擊砲 ----

    [UnityTest]
    public IEnumerator Mortar_FourShells_TheFirstLandsOnThePlayer_AndCanDropAmmoBoxes()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 40f), out _);
        GameObject boxPrefab = Track(new GameObject("EnergyBox"));
        boxPrefab.SetActive(false);
        // EnergyBox 要求 Collider (抽象型別)，要先加具體的碰撞體
        boxPrefab.AddComponent<BoxCollider>();
        boxPrefab.AddComponent<EnergyBox>();

        GameObject shipObject = Track(new GameObject("Ship"));
        HoverShipMortar mortar = shipObject.AddComponent<HoverShipMortar>();
        TestUtil.SetField(mortar, "flightTime", 0.2f);
        TestUtil.SetField(mortar, "shellInterval", 0f);
        TestUtil.SetField(mortar, "itemBoxPrefab", boxPrefab);
        TestUtil.SetField(mortar, "itemBoxChance", 1f);
        int before = player.CurrentHealth;

        yield return mortar.Fire(player);
        yield return new WaitForSeconds(0.1f);

        Assert.AreEqual(before - 2, player.CurrentHealth, "only the aimed shell hits, 2 damage");
        Assert.AreEqual(4, Object.FindObjectsByType<EnergyBox>(FindObjectsSortMode.None).Length, "every landed shell can drop a box");
    }

    // 加壓 A (2026-12-11)：砲彈落地後留下一塊火，站在上面會一直扣血，時間到熄滅
    [UnityTest]
    public IEnumerator Mortar_LandingLeavesBurningGround_ThatKeepsHurting_ThenGoesOut()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 40f), out _);
        HoverShipMortar mortar = CreateMortar(1);
        GroundFireZone fire = CreateFirePrefab(0.6f);
        TestUtil.SetField(mortar, "fireZonePrefab", fire);
        int before = player.CurrentHealth;

        yield return mortar.Fire(player);
        Assert.AreEqual(1, Object.FindObjectsByType<GroundFireZone>(FindObjectsSortMode.None).Length, "one fire per shell");
        yield return new WaitForSeconds(0.35f);
        Assert.Less(player.CurrentHealth, before - 2, "the shell (2) plus the fire it left");

        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(0, Object.FindObjectsByType<GroundFireZone>(FindObjectsSortMode.None).Length, "the fire goes out");
    }

    // 使用者 2026-12-11：火焰改圓形、和警示圈 (爆炸半徑) 一樣大：斜角在圓外就不燒
    [UnityTest]
    public IEnumerator Mortar_BurningGround_IsACircleAsBigAsTheWarning()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 40f), out _);
        HoverShipMortar mortar = CreateMortar(1);
        TestUtil.SetField(mortar, "strikeRadius", 7f);
        TestUtil.SetField(mortar, "fireZonePrefab", CreateFirePrefab(5f));

        yield return mortar.Fire(player);
        GroundFireZone fire = Object.FindAnyObjectByType<GroundFireZone>();
        Assert.IsNotNull(fire);
        Vector3 centre = new Vector3(-50f, 0.31f, 40f);
        Assert.IsTrue(fire.Contains(centre + new Vector3(6.5f, 0f, 0f)), "inside the radius");
        Assert.IsTrue(fire.Contains(centre + new Vector3(0f, 0f, -6.5f)), "inside the radius");
        Assert.IsFalse(fire.Contains(centre + new Vector3(5.5f, 0f, 5.5f)), "a square's corner is outside the circle");
        Assert.IsFalse(fire.Contains(centre + new Vector3(7.5f, 0f, 0f)), "outside the radius");
    }

    // 加壓 C (2026-12-11)：ex02 同心圓的同時，迫擊砲也朝玩家打
    [UnityTest]
    public IEnumerator Brain_Ex02_TheMortarFiresAtThePlayerDuringTheRings()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 40f), out PlayerStatModifiers stats);
        HoverShipMortar mortar = CreateMortar(1);
        GameObject ship = mortar.gameObject;
        ship.SetActive(false);
        EnemyHealth health = ship.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 1000);
        HoverShipBrain brain = ship.AddComponent<HoverShipBrain>();
        TestUtil.SetField(brain, "mortar", mortar);
        TestUtil.SetField(brain, "normalCooldown", 999f);
        TestUtil.SetField(brain, "firstEx01", 999f);
        TestUtil.SetField(brain, "firstEx02", 0f);
        TestUtil.SetField(brain, "ex02FireDelay", 0f);
        TestUtil.SetField(brain, "ex02Duration", 0.1f);
        TestUtil.SetField(brain, "ex03HealthThresholds", new float[0]);
        ship.SetActive(true);
        yield return null;
        int before = player.CurrentHealth;

        brain.StartFighting(player, stats);
        float deadline = Time.time + 2f;
        while (player.CurrentHealth == before && Time.time < deadline) yield return null;

        Assert.Less(player.CurrentHealth, before, "the mortar shells land on the player during ex02");
        Object.Destroy(brain);
    }

    private HoverShipMortar CreateMortar(int shells)
    {
        GameObject shipObject = Track(new GameObject("Ship"));
        HoverShipMortar mortar = shipObject.AddComponent<HoverShipMortar>();
        TestUtil.SetField(mortar, "shellCount", shells);
        TestUtil.SetField(mortar, "flightTime", 0.2f);
        TestUtil.SetField(mortar, "shellInterval", 0f);
        return mortar;
    }

    private GroundFireZone CreateFirePrefab(float duration)
    {
        GameObject template = Track(new GameObject("Fire"));
        template.SetActive(false);
        GroundFireZone fire = template.AddComponent<GroundFireZone>();
        TestUtil.SetField(fire, "duration", duration);
        TestUtil.SetField(fire, "tickInterval", 0.1f);
        return fire;
    }

    // ex01 改版 (2026-12-11)：8 顆電球落在玩家周圍一圈，相鄰的連成電網把玩家圍住
    [UnityTest]
    public IEnumerator EmpOrbs_EightNodesLandAroundThePlayer_AndLinkIntoANetThatSurroundsThem()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 40f), out _);
        HoverShipEmpOrbs orbs = CreateEmpOrbs();

        yield return orbs.Fire(player);
        yield return null;

        HoverShipElectricNet net = Object.FindAnyObjectByType<HoverShipElectricNet>();
        Assert.IsNotNull(net);
        Assert.AreEqual(8, net.NodeCount);
        Assert.AreEqual(8, net.IntactLinks, "a closed loop");
        Assert.IsTrue(net.Surrounds(player.transform.position), "the player is inside the net");
        Assert.IsFalse(net.Touches(player.transform.position), "but not on a line yet");
    }

    [UnityTest]
    public IEnumerator ElectricNet_TouchingALineHurts()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 0f), out _);
        HoverShipElectricNet net = CreateNet(player, 10f, 5f, 0f);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(30, player.CurrentHealth, "safe in the middle");

        player.transform.position = new Vector3(10f, 0.31f, 0f);
        yield return new WaitForSeconds(0.3f);
        Assert.Less(player.CurrentHealth, 30, "standing on a line hurts");
        Object.Destroy(net.gameObject);
    }

    // 玩家在兩個電球節點中間高速穿越連線（不在節點上、也避開舊版 0.5 秒取樣點）仍必須受到電網傷害
    [UnityTest]
    public IEnumerator ElectricNet_WalkingFastAcrossMidpointOfALine_AlwaysHurts()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 0f), out _);
        HoverShipElectricNet net = CreateNet(player, 10f, 5f, 0f);
        TestUtil.SetField(net, "tickInterval", 0.5f);
        yield return null;

        // 節點 0 在 (10, 0)、節點 1 在 (0, 10)，連線中點在 (5, 5)：以 25 m/s 斜向快速穿越中點，總歷時僅 0.25 秒
        Vector3 start = new Vector3(2f, 0.31f, 2f);
        Vector3 end = new Vector3(8f, 0.31f, 8f);
        player.transform.position = start;
        yield return null;
        Assert.AreEqual(30, player.CurrentHealth, "inside the net before crossing");

        float elapsed = 0f;
        const float travelTime = 0.25f;
        while (elapsed < travelTime)
        {
            elapsed += Time.deltaTime;
            player.transform.position = Vector3.Lerp(start, end, Mathf.Clamp01(elapsed / travelTime));
            yield return null;
        }

        Assert.Less(player.CurrentHealth, 30, "crossing the connecting wire midpoint between ticks must deal damage");
        Object.Destroy(net.gameObject);
    }

    // 打掉節點後，穿越斷開的缺口不會受傷
    [UnityTest]
    public IEnumerator ElectricNet_CrossingBrokenLinkGap_DealsNoDamage()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 0f), out _);
        HoverShipElectricNet net = CreateNet(player, 10f, 5f, 0f);
        yield return null;

        net.Node(0).TakeDamage(9999);
        yield return null;

        // 節點 0 (10, 0) 已打掉，原本連向 (0, 10) 的連線中點 (5, 5) 已經斷開
        player.transform.position = new Vector3(2f, 0.31f, 2f);
        yield return null;
        player.transform.position = new Vector3(8f, 0.31f, 8f);
        yield return null;

        Assert.AreEqual(30, player.CurrentHealth, "crossing a broken link deals no damage");
        Object.Destroy(net.gameObject);
    }

    [UnityTest]
    public IEnumerator ElectricNet_DestroyingANodeBreaksItsTwoLines()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 0f), out _);
        HoverShipElectricNet net = CreateNet(player, 10f, 5f, 0f);
        yield return null;
        EnemyHealth node = net.Node(0);
        Vector3 nodePoint = node.transform.position;
        node.TakeDamage(9999);
        yield return null;

        Assert.AreEqual(2, net.IntactLinks);
        Assert.IsFalse(net.Touches(nodePoint), "no line through the broken node");
        Object.Destroy(net.gameObject);
    }

    [UnityTest]
    public IEnumerator ElectricNet_CreepsTowardThePlayer_ThenDisappears()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0.31f, 0f), out _);
        HoverShipElectricNet net = CreateNet(player, 20f, 0.6f, 10f);
        EnemyHealth node = net.Node(0);
        float before = Vector3.Distance(node.transform.position, player.transform.position);
        yield return new WaitForSeconds(0.3f);
        Assert.Less(Vector3.Distance(node.transform.position, player.transform.position), before - 1f, "nodes move toward the player");

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(net == null, "the net is gone after its time");
        Assert.IsTrue(node == null, "and so are its nodes");
    }

    // 四顆節點在 (±r, 0) / (0, ±r) 的電網
    private HoverShipElectricNet CreateNet(PlayerHealth player, float radius, float duration, float creepSpeed)
    {
        GameObject netObject = Track(new GameObject("Net"));
        netObject.SetActive(false);
        HoverShipElectricNet net = netObject.AddComponent<HoverShipElectricNet>();
        TestUtil.SetField(net, "duration", duration);
        TestUtil.SetField(net, "creepSpeed", creepSpeed);
        TestUtil.SetField(net, "tickInterval", 0.1f);
        netObject.SetActive(true);
        EnemyHealth[] nodes = new EnemyHealth[4];
        Vector3[] points = { new Vector3(radius, 0.31f, 0f), new Vector3(0f, 0.31f, radius), new Vector3(-radius, 0.31f, 0f), new Vector3(0f, 0.31f, -radius) };
        for (int i = 0; i < nodes.Length; i++)
        {
            nodes[i] = Object.Instantiate(CreateNodePrefab(), points[i], Quaternion.identity);
            nodes[i].gameObject.SetActive(true);
            Track(nodes[i].gameObject);
        }
        net.Begin(nodes, player);
        return net;
    }

    private EnemyHealth CreateNodePrefab()
    {
        GameObject template = Track(new GameObject("Node"));
        template.SetActive(false);
        EnemyHealth health = template.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 10);
        return health;
    }

    private HoverShipEmpOrbs CreateEmpOrbs()
    {
        GameObject shipObject = Track(new GameObject("Ship"));
        HoverShipEmpOrbs orbs = shipObject.AddComponent<HoverShipEmpOrbs>();
        TestUtil.SetField(orbs, "nodePrefab", CreateNodePrefab());
        TestUtil.SetField(orbs, "chargeTime", 0f);
        TestUtil.SetField(orbs, "flightTime", 0.2f);
        TestUtil.SetField(orbs, "orbInterval", 0f);
        TestUtil.SetField(orbs, "areaMin", new Vector2(-100f, 0f));
        TestUtil.SetField(orbs, "areaMax", new Vector2(0f, 80f));
        return orbs;
    }

    // 2026-12-11：砲台獨立的遮罩層：迫擊砲射擊時打開 (播 Normal_Attack_Ing)，最後一發落地後關掉；不管是普攻還是和 ex02 一起放
    [UnityTest]
    public IEnumerator Mortar_TurnsTheTurretLayerOnWhileFiring_ThenOff()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 40f), out _);
        HoverShipMortar mortar = CreateMortar(1);
        TestUtil.SetField(mortar, "flightTime", 0.6f);
        GameObject ship = mortar.gameObject;
        ship.SetActive(false);
        Animator animator = ship.AddComponent<Animator>();
#if UNITY_EDITOR
        animator.runtimeAnimatorController = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/STG game/GameAssets/prefab/Boss_HoverShip.controller");
#endif
        TestUtil.SetField(mortar, "animator", animator);
        ship.SetActive(true);
        yield return null;
        int layer = animator.GetLayerIndex("TurretFire");
        Assert.GreaterOrEqual(layer, 0);

        bool done = false;
        mortar.StartCoroutine(Run(mortar.Fire(player), () => done = true));
        yield return new WaitForSeconds(0.45f);
        Assert.Greater(animator.GetLayerWeight(layer), 0.9f, "the guns play their firing animation");

        while (!done) yield return null;
        yield return new WaitForSeconds(0.5f);
        Assert.Less(animator.GetLayerWeight(layer), 0.1f, "and stop after the volley");
    }

    private static IEnumerator Run(IEnumerator routine, System.Action onDone)
    {
        yield return routine;
        onDone();
    }

    // ---- ex02：同心圓雙圈導彈 ----

    [Test]
    public void Ring_IsBetweenTheRadii_OnTheGround()
    {
        Vector3 centre = new Vector3(-50f, 0f, 40f);
        Assert.IsTrue(HoverShipRingMissiles.InRing(new Vector3(-50f, 5f, 45f), centre, 0f, 20f), "height does not matter");
        Assert.IsFalse(HoverShipRingMissiles.InRing(new Vector3(-50f, 0f, 45f), centre, 20f, 50f));
        Assert.IsTrue(HoverShipRingMissiles.InRing(new Vector3(-50f, 0f, 75f), centre, 20f, 50f));
        Assert.IsFalse(HoverShipRingMissiles.InRing(new Vector3(-50f, 0f, 95f), centre, 20f, 50f));
    }

    [UnityTest]
    public IEnumerator RingMissiles_InnerAndOuterBothExplode_ThePlayerIsHitOnce_AndSlowed()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 75f), out PlayerStatModifiers stats);
        GameObject shipObject = Track(new GameObject("Ship"));
        HoverShipRingMissiles missiles = shipObject.AddComponent<HoverShipRingMissiles>();
        TestUtil.SetField(missiles, "centre", new Vector3(-50f, 0.31f, 40f));
        TestUtil.SetField(missiles, "innerRadius", 20f);
        TestUtil.SetField(missiles, "outerRadius", 50f);
        TestUtil.SetField(missiles, "launchDelay", 0f);
        TestUtil.SetField(missiles, "warningTime", 0.15f);
        TestUtil.SetField(missiles, "gapBetween", 0.05f);

        yield return missiles.Fire(player, stats);

        Assert.AreEqual(27, player.CurrentHealth, "3 damage from the outer ring only");
        Assert.IsTrue(stats.Has(PlayerStatKind.MoveSpeed, false), "slowed for 10 s");
    }

    // ---- 迫擊砲彈像飛彈一樣沿拋物線飛 (使用者 2026-12-10 第二輪：原本翻滾看起來像甩出來) ----

    [UnityTest]
    public IEnumerator AlignedShell_NoseFollowsTheArc_AndVanishesOnLanding()
    {
        GameObject shellObject = Track(new GameObject("Shell"));
        ArcProjectile shell = shellObject.AddComponent<ArcProjectile>();
        TestUtil.SetField(shell, "alignToPath", true);
        TestUtil.SetField(shell, "vanishOnLanding", true);
        bool landed = false;
        shell.Launch(Vector3.zero, new Vector3(40f, 0f, 0f), 0.5f, 20f, _ => landed = true);

        yield return new WaitForSeconds(0.08f);
        Assert.Greater(shellObject.transform.forward.x, 0.2f, "nose toward the target");
        Assert.Greater(shellObject.transform.forward.y, 0.2f, "nose up while rising");

        yield return new WaitForSeconds(0.32f);
        Assert.Less(shellObject.transform.forward.y, -0.2f, "nose down while falling");

        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(landed);
        Assert.IsTrue(shellObject == null, "explodes and is gone, no tumbling fade");
    }

    // ---- 轉場 (使用者 2026-12-10 第二輪：Apache 飛走後船才開進來，停好再播一次 WARNING) ----

    // 音效 (2026-12-11)：第一階段 Wakamo 倒下時講 wakamo_battle_retire
    [UnityTest]
    public IEnumerator Transition_WakamoSaysHerRetireLineWhenSheFalls()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 60f), out _);
        GameObject phase1 = Track(new GameObject("Wakamo"));
        phase1.SetActive(false);
        EnemyHealth wakamo = phase1.AddComponent<EnemyHealth>();
        phase1.AddComponent<BossHandOver>();
        HoverCraftTransition transition = phase1.AddComponent<HoverCraftTransition>();
        // 不接船和直升機：只看倒下那一刻
        TestUtil.SetField(transition, "deathDelay", 999f);
        AudioClip line = AudioClip.Create("Retire", 441, 1, 44100, false);
        TestUtil.SetField(transition, "retireVoice", new SoundEffect(line, 1f));
        phase1.SetActive(true);
        transition.SetPlayer(player);
        bool spoke = false;
        System.Action<AudioClip> record = clip => spoke |= clip == line;
        GameAudio.OnSfxPlayed += record;
        try
        {
            wakamo.TakeDamage(99999);
            yield return null;
            Assert.IsTrue(spoke);
        }
        finally
        {
            GameAudio.OnSfxPlayed -= record;
        }
    }

    // 第八輪 (使用者 2026-12-11)：WARNING 改成船開始開進來的同時就播，不等船停好
    [UnityTest]
    public IEnumerator Transition_TheWarningSoundsAsTheShipStartsDrivingIn()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 60f), out _);
        GameObject flowObject = Track(new GameObject("BattleFlow"));
        BattleFlow flow = flowObject.AddComponent<BattleFlow>();
        // 不跑開場 (Start 會暫停時間)：只用它的 ShowBossWarning
        flow.enabled = false;
        AudioClip warning = AudioClip.Create("Warning", 441, 1, 44100, false);
        TestUtil.SetField(flow, "warningSound", warning);

        GameObject shipPrefab = Track(new GameObject("ShipPrefab"));
        shipPrefab.SetActive(false);
        shipPrefab.AddComponent<EnemyHealth>();
        HoverShipBrain brainPrefab = shipPrefab.AddComponent<HoverShipBrain>();
        GameObject phase1 = Track(new GameObject("Wakamo"));
        phase1.SetActive(false);
        EnemyHealth wakamo = phase1.AddComponent<EnemyHealth>();
        phase1.AddComponent<BossHandOver>();
        HoverCraftTransition transition = phase1.AddComponent<HoverCraftTransition>();
        TestUtil.SetField(transition, "shipPrefab", brainPrefab);
        TestUtil.SetField(transition, "deathDelay", 0f);
        TestUtil.SetField(transition, "approachDuration", 0f);
        TestUtil.SetField(transition, "liftDuration", 0.05f);
        TestUtil.SetField(transition, "flyAwayDuration", 0.05f);
        TestUtil.SetField(transition, "driveDuration", 0.5f);
        TestUtil.SetField(transition, "shipStopPosition", new Vector3(-50f, 0f, 0f));
        TestUtil.SetField(transition, "shipEntryDistance", 60f);
        phase1.SetActive(true);
        transition.SetPlayer(player);
        bool warned = false;
        System.Action<AudioClip> record = clip => warned |= clip == warning;
        GameAudio.OnSfxPlayed += record;
        try
        {
            wakamo.TakeDamage(99999);
            float deadline = Time.time + 2f;
            HoverShipBrain ship = null;
            while (ship == null && Time.time < deadline)
            {
                yield return null;
                ship = Object.FindFirstObjectByType<HoverShipBrain>();
            }
            Assert.IsNotNull(ship);
            Track(ship.gameObject);
            yield return null;
            Assert.Less(ship.transform.position.z, -30f, "the ship has only just started driving in");
            Assert.IsTrue(warned, "WARNING already playing");
        }
        finally
        {
            GameAudio.OnSfxPlayed -= record;
        }
    }

    [UnityTest]
    public IEnumerator Transition_TheShipComesOnlyAfterTheApacheLeaves_ThenTakesOver()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 60f), out _);
        GameObject shipPrefab = Track(new GameObject("ShipPrefab"));
        shipPrefab.SetActive(false);
        shipPrefab.AddComponent<EnemyHealth>();
        HoverShipBrain brainPrefab = shipPrefab.AddComponent<HoverShipBrain>();
        GameObject apachePrefab = Track(new GameObject("Apache"));

        GameObject phase1 = Track(new GameObject("Wakamo"));
        phase1.SetActive(false);
        EnemyHealth wakamo = phase1.AddComponent<EnemyHealth>();
        BossHandOver handOver = phase1.AddComponent<BossHandOver>();
        HoverCraftTransition transition = phase1.AddComponent<HoverCraftTransition>();
        TestUtil.SetField(transition, "shipPrefab", brainPrefab);
        TestUtil.SetField(transition, "apachePrefab", apachePrefab);
        TestUtil.SetField(transition, "deathDelay", 0.05f);
        TestUtil.SetField(transition, "approachDuration", 0f);
        TestUtil.SetField(transition, "liftDuration", 0.1f);
        TestUtil.SetField(transition, "flyAwayDuration", 0.1f);
        TestUtil.SetField(transition, "driveDuration", 0.2f);
        TestUtil.SetField(transition, "shipStopPosition", new Vector3(-50f, 0f, 0f));
        TestUtil.SetField(transition, "shipEntryDistance", 60f);
        phase1.SetActive(true);
        GameObject handed = null;
        handOver.OnHandedOver += next => handed = next;
        transition.SetPlayer(player);

        wakamo.TakeDamage(99999);
        yield return new WaitForSeconds(0.12f);
        Assert.IsTrue(player.IsInvincible, "no damage during the cut-scene");
        Assert.IsNotNull(GameObject.Find("ApacheLift"), "the Apache is lifting her");
        Assert.IsNull(Object.FindFirstObjectByType<HoverShipBrain>(), "the ship waits for the Apache to leave");

        yield return new WaitForSeconds(0.18f);
        Assert.IsNull(GameObject.Find("ApacheLift"), "the Apache has flown away");
        HoverShipBrain ship = Object.FindFirstObjectByType<HoverShipBrain>();
        Assert.IsNotNull(ship, "now the ship drives in");
        Track(ship.gameObject);
        Assert.Less(ship.transform.position.z, -20f, "from the top of the field");
        Assert.IsNull(handed);
        Assert.IsTrue(player.IsInvincible, "still safe while the ship drives in");

        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(ship.gameObject, handed, "hands the fight over once it stops (no WARNING banner in this test)");
        Assert.AreEqual(0f, ship.transform.position.z, 0.01f);
        Assert.IsTrue(ship.IsFighting);
        Assert.IsTrue(phase1 == null, "Wakamo (phase 1) is gone");
    }
}
