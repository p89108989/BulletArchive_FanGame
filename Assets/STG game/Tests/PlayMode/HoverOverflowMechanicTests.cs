using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// HoverCraft 第一階段的溢傷機制 (使用者 2026-12-10)：
// 開戰 15 秒、王血量 35% 各一次 (使用者 2026-12-10 第一輪回饋) → Wakamo 播 Callsign 爆氣 → 玩家掛定時炸彈 + 以王為中心的六角形頂點生成 3 紅 + 藍黃綠符文 (位置隨機)。
// 時間到：Wakamo 疊滿 3 層 (打破 3 個紅符文) → 引爆失敗，Wakamo 暈眩 (受傷 ×1.5)、玩家拿到撿過的 buff；
// 否則引爆成功，玩家扣 10 並隨機吃一種 debuff。效果持續到下一次機制或第一階段結束
public class HoverOverflowMechanicTests
{
    private readonly List<GameObject> created = new List<GameObject>();
    private static readonly Vector2 AreaMin = new Vector2(-100f, -10f);
    private static readonly Vector2 AreaMax = new Vector2(0f, 80f);

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null) Object.Destroy(go);
        }
        created.Clear();
        foreach (OverflowRune rune in Object.FindObjectsByType<OverflowRune>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(rune.gameObject);
        foreach (BuffPickup pickup in Object.FindObjectsByType<BuffPickup>(FindObjectsSortMode.None)) Object.Destroy(pickup.gameObject);
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private PlayerHealth CreatePlayer(out PlayerStatModifiers stats)
    {
        GameObject player = Track(new GameObject("Player"));
        player.SetActive(false);
        player.tag = "Player";
        player.transform.position = new Vector3(-50f, 0f, 70f);
        PlayerHealth health = player.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        stats = player.AddComponent<PlayerStatModifiers>();
        player.SetActive(true);
        return health;
    }

    private EnemyHealth CreateBoss()
    {
        GameObject boss = Track(new GameObject("Boss"));
        boss.SetActive(false);
        boss.transform.position = new Vector3(-50f, 0f, 35f);
        EnemyHealth health = boss.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 500);
        boss.SetActive(true);
        return health;
    }

    private OverflowRune CreateRunePrefab(string name)
    {
        GameObject go = Track(new GameObject(name));
        go.SetActive(false);
        EnemyHealth health = go.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        TestUtil.SetField(health, "countsAsKill", false);
        go.AddComponent<SphereCollider>();
        OverflowRune rune = go.AddComponent<OverflowRune>();
        GameObject pickup = Track(new GameObject("Pickup"));
        pickup.SetActive(false);
        pickup.AddComponent<SphereCollider>().isTrigger = true;
        BuffPickup pickupPrefab = pickup.AddComponent<BuffPickup>();
        TestUtil.SetField(rune, "pickupPrefabs", new[] { pickupPrefab, pickupPrefab, pickupPrefab });
        return rune;
    }

    private HoverOverflowMechanic CreateMechanic(EnemyHealth boss, PlayerHealth player, PlayerStatModifiers stats, float bombDuration = 0.5f)
    {
        HoverOverflowMechanic mechanic = boss.gameObject.AddComponent<HoverOverflowMechanic>();
        TestUtil.SetField(mechanic, "bombDuration", bombDuration);
        TestUtil.SetField(mechanic, "stunDuration", 0.5f);
        TestUtil.SetField(mechanic, "buffRunePrefab", CreateRunePrefab("BuffRune"));
        TestUtil.SetField(mechanic, "debuffRunePrefab", CreateRunePrefab("DebuffRune"));
        // 開場演出 (Callsign) 歸零，其他測試直接看判定
        TestUtil.SetField(mechanic, "castDuration", 0f);
        TestUtil.SetField(mechanic, "runeSpawnDelay", 0f);
        mechanic.Initialize(boss, player, stats, AreaMin, AreaMax);
        return mechanic;
    }

    [Test]
    public void Triggers_FifteenSecondsIn_ThenOnceAt35Percent_WithNoRepeatTimer()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats);

        Assert.IsFalse(mechanic.ShouldTrigger);
        Assert.AreEqual(Time.time + 15f, (float)TestUtil.GetField(mechanic, "openingTriggerAt"), 0.05f, "15 s into the fight");
        TestUtil.SetField(mechanic, "openingTriggerAt", Time.time - 0.01f);
        Assert.IsTrue(mechanic.ShouldTrigger);
        TestUtil.SetField(mechanic, "openingTriggerUsed", true);
        Assert.IsFalse(mechanic.ShouldTrigger, "the opening trigger happens once");

        boss.TakeDamage(324);
        Assert.IsFalse(mechanic.ShouldTrigger);
        boss.TakeDamage(1);
        Assert.IsTrue(mechanic.ShouldTrigger, "175 / 500 = 35%");
        TestUtil.SetField(mechanic, "thresholdUsed", true);
        Assert.IsFalse(mechanic.ShouldTrigger, "no 60 s repeat any more");
    }

    [UnityTest]
    public IEnumerator Begin_PlaysTheCallsignIntro_MarksThePlayer_ThenRunesRiseFromRedSmoke()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats, 5f);
        GameObject smoke = Track(new GameObject("RuneSmoke"));
        TestUtil.SetField(mechanic, "runeSmokePrefab", smoke);
        TestUtil.SetField(mechanic, "bombMarkPrefab", Track(new GameObject("Mark")));
        TestUtil.SetField(mechanic, "castDuration", 0.4f);
        TestUtil.SetField(mechanic, "runeSpawnDelay", 0.2f);
        // 場景裡的玩家根物件是 10 倍
        player.transform.localScale = Vector3.one * 10f;

        mechanic.Begin();
        yield return null;

        Assert.IsTrue(mechanic.IsRunning);
        Assert.IsTrue(mechanic.IsCasting, "Wakamo is performing");
        Assert.AreEqual(0, mechanic.Runes.Count, "runes appear after the cast delay");
        Transform mark = player.transform.Find("Mark");
        Assert.IsNotNull(mark);
        Assert.LessOrEqual(mark.position.y - player.transform.position.y, 1.5f, "the bomb sits near the floor, not on the head");
        Assert.AreEqual(2f / 9f, mark.localScale.x, 0.01f);
        Assert.AreEqual(5f, mechanic.BombRemaining, 0.05f, "the bomb waits for the performance");

        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(6, mechanic.Runes.Count);
        int smokes = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None)) if (go.name.StartsWith("RuneSmoke") && go != smoke) smokes++;
        Assert.AreEqual(6, smokes, "a puff of red smoke at every rune");

        yield return new WaitForSeconds(0.25f);
        Assert.IsFalse(mechanic.IsCasting);
        Assert.Less(mechanic.BombRemaining, 5f);
    }

    // 使用者 2026-12-11：原本氣墊船電場的紅色雷光改放在 Wakamo 腳下，機制期間一直在，結束收掉
    [UnityTest]
    public IEnumerator Begin_PutsRedLightningUnderHerFeet_UntilTheMechanicEnds()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        boss.transform.localScale = Vector3.one * 4f;
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats, 5f);
        TestUtil.SetField(mechanic, "footFieldPrefab", Track(new GameObject("FootLightning")));
        TestUtil.SetField(mechanic, "footFieldRadius", 9f);
        TestUtil.SetField(mechanic, "footFieldReferenceRadius", 6f);

        mechanic.Begin();
        yield return null;

        Transform field = boss.transform.Find("FootLightning");
        Assert.IsNotNull(field, "under Wakamo");
        Assert.AreEqual(boss.transform.position.y, field.position.y, 0.01f, "on the floor at her feet");
        Assert.AreEqual(1.5f, field.lossyScale.x, 0.01f, "9 m radius in world size, whatever her own scale");

        mechanic.EndPhase();
        yield return null;
        Assert.IsNull(boss.transform.Find("FootLightning"), "gone with the mechanic");
    }

    // 音效 (2026-12-11)：特殊機制開始時講 wakamo_exskill_level_3
    [UnityTest]
    public IEnumerator Begin_SheCallsOutTheMechanic()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        HoverOverflowMechanic mechanic = CreateMechanic(CreateBoss(), player, stats, 5f);
        AudioClip line = AudioClip.Create("MechanicLine", 441, 1, 44100, false);
        TestUtil.SetField(mechanic, "castVoice", new SoundEffect(line, 1f));
        bool spoke = false;
        System.Action<AudioClip> record = clip => spoke |= clip == line;
        GameAudio.OnSfxPlayed += record;
        try
        {
            mechanic.Begin();
            yield return null;
            Assert.IsTrue(spoke);
        }
        finally
        {
            GameAudio.OnSfxPlayed -= record;
        }
    }

    [UnityTest]
    public IEnumerator Runes_FaceTheBoss_AndLeaveRoomForThePlayerBeforeTheWall()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats, 5f);

        mechanic.Begin();
        yield return null;

        foreach (OverflowRune rune in mechanic.Runes)
        {
            Vector3 p = rune.transform.position;
            Vector3 toBoss = boss.transform.position - p;
            toBoss.y = 0f;
            Assert.Less(Vector3.Angle(rune.transform.forward, toBoss), 1f, "facing the boss");
            float toWall = Mathf.Min(p.x - AreaMin.x, AreaMax.x - p.x, p.z - AreaMin.y, AreaMax.y - p.z);
            Assert.GreaterOrEqual(toWall, 15f, "boss → rune → player → wall");
        }
    }

    [UnityTest]
    public IEnumerator Begin_PlacesThreeRedAndOneOfEachBuffColour_OnAHexagonInsideTheArea()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats, 5f);

        mechanic.Begin();
        yield return null;

        Assert.IsTrue(mechanic.IsRunning);
        IReadOnlyList<OverflowRune> runes = mechanic.Runes;
        Assert.AreEqual(6, runes.Count);
        int red = 0;
        var buffColours = new HashSet<AttackColor>();
        float radius = -1f;
        foreach (OverflowRune rune in runes)
        {
            if (rune.Kind == OverflowRune.RuneKind.Debuff) red++;
            else buffColours.Add(rune.Color);

            Vector3 p = rune.transform.position;
            Assert.That(p.x, Is.InRange(AreaMin.x, AreaMax.x));
            Assert.That(p.z, Is.InRange(AreaMin.y, AreaMax.y));
            float r = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(-50f, 35f));
            if (radius < 0f) radius = r;
            Assert.AreEqual(radius, r, 0.01f, "all on the same hexagon");
        }
        Assert.AreEqual(3, red);
        CollectionAssert.AreEquivalent(new[] { AttackColor.Blue, AttackColor.Yellow, AttackColor.Green }, buffColours);
        Assert.Greater(radius, 20f, "pushed out close to the walls");
        Assert.AreEqual(mechanic.Runes[0].transform.position.y, boss.transform.position.y, 0.01f);
    }

    [UnityTest]
    public IEnumerator ThreeRedRunesBroken_TheBombFails_BossIsStunned_AndCollectedBuffsApply()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats);
        GameObject bossDet = Track(new GameObject("BossQDetonation"));
        bossDet.SetActive(false);
        TestUtil.SetField(mechanic, "bossDetonationPrefab", bossDet);
        int stunned = 0;
        mechanic.OnStunStarted += () => stunned++;

        mechanic.Begin();
        yield return null;
        foreach (OverflowRune rune in mechanic.Runes)
        {
            if (rune.Kind != OverflowRune.RuneKind.Debuff) continue;
            rune.OnBossShotHit();
            rune.OnBossShotHit();
        }
        Assert.AreEqual(3, mechanic.DebuffStacks);
        mechanic.StoreBuff(PlayerStatKind.Damage);
        Assert.AreEqual(1f, stats.Damage, "stored buffs wait for the result");

        yield return new WaitForSeconds(0.6f);

        Assert.IsFalse(mechanic.IsRunning);
        Assert.IsTrue(mechanic.IsStunned);
        Assert.AreEqual(1, stunned);
        bool spawnedBossBlast = false;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go != bossDet && go.name.StartsWith("BossQDetonation")) spawnedBossBlast = true;
        }
        Assert.IsTrue(spawnedBossBlast, "spawns Wakamo Q explosion on Boss Wakamo on mechanic success");
        Assert.AreEqual(20, player.CurrentHealth);
        Assert.AreEqual(1.3f, stats.Damage, 0.001f);
        Assert.AreEqual(1.5f, boss.DamageMultiplier, 0.001f);
        foreach (OverflowRune rune in mechanic.Runes) Assert.IsFalse(rune != null && rune.gameObject.activeSelf, "leftover runes are cleared");

        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(mechanic.IsStunned);
        Assert.AreEqual(1f, boss.DamageMultiplier);
        Assert.AreEqual(1.3f, stats.Damage, 0.001f, "the buff lasts until the next mechanic");
    }

    [UnityTest]
    public IEnumerator FewerThanThreeStacks_TheBombGoesOff_TenDamageAndOneDebuff()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats);
        player.GrantInvincibility(5f);

        mechanic.Begin();
        yield return null;
        mechanic.StoreBuff(PlayerStatKind.Damage);
        yield return new WaitForSeconds(0.6f);

        Assert.AreEqual(10, player.CurrentHealth, "the bomb ignores invincibility");
        Assert.IsFalse(mechanic.IsStunned);
        int debuffs = 0;
        if (stats.FireRate < 1f) debuffs++;
        if (stats.MoveSpeed < 1f) debuffs++;
        if (stats.Damage < 1f) debuffs++;
        Assert.AreEqual(1, debuffs);
        Assert.AreEqual(0, mechanic.StoredBuffCount, "stored buffs are lost");
    }

    [UnityTest]
    public IEnumerator NextMechanic_ClearsTheLastEffects()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats, 5f);
        stats.Apply(PlayerStatKind.MoveSpeed, false);

        mechanic.Begin();
        yield return null;

        Assert.AreEqual(1f, stats.MoveSpeed);
    }

    [UnityTest]
    public IEnumerator EndPhase_MidMechanic_RemovesEverything_AndNeverDetonates()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats);
        mechanic.Begin();
        yield return null;
        stats.Apply(PlayerStatKind.Damage, true);

        mechanic.EndPhase();
        yield return new WaitForSeconds(0.7f);

        Assert.IsFalse(mechanic.IsRunning);
        Assert.AreEqual(20, player.CurrentHealth);
        Assert.AreEqual(1f, stats.Damage);
        Assert.AreEqual(0, Object.FindObjectsByType<OverflowRune>(FindObjectsSortMode.None).Length);
        Assert.IsFalse(mechanic.ShouldTrigger, "no more mechanics after the phase ends");
    }

    [UnityTest]
    public IEnumerator PlayerDiesBeforeTheBomb_NothingHappens()
    {
        PlayerHealth player = CreatePlayer(out PlayerStatModifiers stats);
        EnemyHealth boss = CreateBoss();
        HoverOverflowMechanic mechanic = CreateMechanic(boss, player, stats);
        mechanic.Begin();
        yield return null;

        player.TakeDamage(99);
        yield return new WaitForSeconds(0.6f);

        Assert.IsFalse(mechanic.IsRunning);
        Assert.AreEqual(1f, stats.Damage);
        Assert.AreEqual(1f, stats.FireRate);
        Assert.AreEqual(1f, stats.MoveSpeed);
    }
}
