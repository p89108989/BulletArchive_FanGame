using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Endless Nightmare (使用者 2026-12-11)：無盡模式依階段加強一般戰鬥，第 2 回合起 Boss 變強
public class EndlessNightmareTests
{
    private readonly List<Object> created = new List<Object>();

    private T Track<T>(T obj) where T : Object
    {
        created.Add(obj);
        return obj;
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null) Object.Destroy(created[i]);
        }
        created.Clear();
        foreach (PeroroMinion minion in Object.FindObjectsByType<PeroroMinion>(FindObjectsSortMode.None)) Object.Destroy(minion.gameObject);
        foreach (BinahTail tail in Object.FindObjectsByType<BinahTail>(FindObjectsSortMode.None)) Object.Destroy(tail.gameObject);
        foreach (ArcProjectile arc in Object.FindObjectsByType<ArcProjectile>(FindObjectsSortMode.None)) Object.Destroy(arc.gameObject);
        foreach (AreaStrike strike in Object.FindObjectsByType<AreaStrike>(FindObjectsSortMode.None)) Object.Destroy(strike.gameObject);
        foreach (EnemyBullet bullet in Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None)) Object.Destroy(bullet.gameObject);
    }

    private PlayerHealth NewPlayer()
    {
        GameObject go = Track(new GameObject("Player"));
        go.SetActive(false);
        go.tag = "Player";
        PlayerHealth health = go.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        go.SetActive(true);
        return health;
    }

    // 無盡模式的選擇 (GameSelection loop = true)
    private EndlessNightmare NewDirector(bool endless, PlayerHealth player)
    {
        GameSelection selection = Track(ScriptableObject.CreateInstance<GameSelection>());
        selection.Select("CH0331", new[] { Track(ScriptableObject.CreateInstance<BossProfile>()) }, endless);
        GameObject go = Track(new GameObject("Endless"));
        go.SetActive(false);
        EndlessNightmare director = go.AddComponent<EndlessNightmare>();
        TestUtil.SetField(director, "gameSelection", selection);
        TestUtil.SetField(director, "playerHealth", player);
        go.SetActive(true);
        return director;
    }

    private static void ClearBoss(EndlessNightmare director)
    {
        director.OnCombatPhaseChanged(CombatPhase.Boss);
        director.OnCombatPhaseChanged(CombatPhase.Normal);
    }

    [UnityTest]
    public IEnumerator NotEndless_HasNoStageSettings()
    {
        NewDirector(false, NewPlayer());
        yield return null;

        Assert.IsNull(EndlessNightmare.Settings);
        Assert.AreEqual(1f, EndlessNightmare.BossIntervalScale);
        Assert.AreEqual(1f, EndlessNightmare.TurretRespawnScale);
    }

    [UnityTest]
    public IEnumerator Endless_EachBossClearedAdvancesTheStage()
    {
        EndlessNightmare director = NewDirector(true, NewPlayer());
        yield return null;

        Assert.AreEqual(1, director.Stage);
        Assert.IsFalse(EndlessNightmare.Settings.energyBallShot);
        ClearBoss(director);
        Assert.AreEqual(2, director.Stage);
        Assert.IsTrue(EndlessNightmare.Settings.energyBallShot);
        ClearBoss(director);
        ClearBoss(director);
        Assert.AreEqual(4, director.Stage);
        Assert.AreEqual(2, director.Round);
        Assert.AreEqual(0.8f, EndlessNightmare.TurretRespawnScale, 0.0001f);
    }

    // 第 2 回合的 Boss 戰：傷害 ×1.2 (小數累積，不會被捨去)、攻擊間隔 ×0.9；回到一般戰鬥恢復
    [UnityTest]
    public IEnumerator RoundTwoBoss_HitsHarderAndFaster_OnlyDuringTheBossFight()
    {
        PlayerHealth player = NewPlayer();
        EndlessNightmare director = NewDirector(true, player);
        yield return null;
        ClearBoss(director);
        ClearBoss(director);
        ClearBoss(director);

        director.OnCombatPhaseChanged(CombatPhase.Boss);
        Assert.AreEqual(0.9f, EndlessNightmare.BossIntervalScale, 0.0001f);
        Assert.AreEqual(9f, BossPower.Scale(null, 10f), 0.0001f);
        int before = player.CurrentHealth;
        for (int i = 0; i < 5; i++) player.TakeUnavoidableDamage(1);
        Assert.AreEqual(6, before - player.CurrentHealth, "5 hits of 1 at x1.2 = 6");

        director.OnCombatPhaseChanged(CombatPhase.Normal);
        Assert.AreEqual(1f, EndlessNightmare.BossIntervalScale);
        before = player.CurrentHealth;
        player.TakeUnavoidableDamage(1);
        Assert.AreEqual(1, before - player.CurrentHealth);
    }

    // 第 1 回合的 Boss 不加強
    [UnityTest]
    public IEnumerator RoundOneBoss_IsNotBuffed()
    {
        PlayerHealth player = NewPlayer();
        EndlessNightmare director = NewDirector(true, player);
        yield return null;
        ClearBoss(director);

        director.OnCombatPhaseChanged(CombatPhase.Boss);
        Assert.AreEqual(1f, EndlessNightmare.BossIntervalScale);
        int before = player.CurrentHealth;
        for (int i = 0; i < 5; i++) player.TakeUnavoidableDamage(1);
        Assert.AreEqual(5, before - player.CurrentHealth);
    }

    // 測試用快捷鍵的 API：直接跳到某個進度 (不是無盡模式也會啟用)
    [UnityTest]
    public IEnumerator SetProgress_JumpsToTheStage_EvenOutsideEndless()
    {
        EndlessNightmare director = NewDirector(false, NewPlayer());
        yield return null;

        director.SetProgress(3);
        Assert.AreEqual(4, director.Stage);
        Assert.IsNotNull(EndlessNightmare.Settings);
        Assert.AreEqual(0.8f, EndlessNightmare.Settings.ringMissileChance, 0.0001f);
    }

    // 盾兵：階段 3 必定出現 (元件自己的機率是 0 也一樣)
    [UnityTest]
    public IEnumerator Trooper_StageThree_AlwaysAppears()
    {
        EndlessNightmare director = NewDirector(true, NewPlayer());
        director.SetProgress(2);
        GameObject trooperPrefab = Track(new GameObject("TrooperPrefab"));
        trooperPrefab.SetActive(false);
        trooperPrefab.AddComponent<ShieldTrooper>();
        GameObject go = Track(new GameObject("Troopers"));
        go.SetActive(false);
        ShieldTrooperSpawner spawner = go.AddComponent<ShieldTrooperSpawner>();
        TestUtil.SetField(spawner, "trooperPrefab", trooperPrefab);
        TestUtil.SetField(spawner, "spawnChance", 0f);
        TestUtil.SetField(spawner, "spawnTimeRange", Vector2.zero);
        go.SetActive(true);
        yield return null;
        yield return null;

        Assert.Greater(Object.FindObjectsByType<ShieldTrooper>(FindObjectsSortMode.None).Length, 0);
        foreach (ShieldTrooper trooper in Object.FindObjectsByType<ShieldTrooper>(FindObjectsSortMode.None))
        {
            if (trooper.gameObject != trooperPrefab) Object.Destroy(trooper.gameObject);
        }
    }

    // 階段 4：砲台重生時間減少 20%
    [UnityTest]
    public IEnumerator Turret_StageFour_RespawnsTwentyPercentSooner()
    {
        EndlessNightmare director = NewDirector(true, NewPlayer());
        director.SetProgress(3);
        GameObject root = Track(new GameObject("Turret"));
        root.SetActive(false);
        GameObject body = new GameObject("Pivot");
        body.transform.SetParent(root.transform);
        EnemyHealth health = root.AddComponent<EnemyHealth>();
        DisableOnDeath death = root.AddComponent<DisableOnDeath>();
        TestUtil.SetField(death, "disableTarget", body);
        TestUtil.SetField(death, "respawnDelay", 1f);
        root.SetActive(true);
        yield return null;

        health.TakeDamage(health.MaxHealth);
        yield return new WaitForSeconds(0.9f);
        Assert.IsTrue(body.activeSelf, "1 s x 0.8 = respawned by 0.9 s");
    }

    // 砲台的護盾：每次出現 / 重生都重骰，機率 0 = 沒有盾 (可直接打)，機率 1 = 藍或黃盾 10 點
    [UnityTest]
    public IEnumerator TurretShield_RolledOnRespawn_BlueOrYellow()
    {
        EndlessNightmare director = NewDirector(true, NewPlayer());
        GameObject root = Track(new GameObject("Turret"));
        root.SetActive(false);
        GameObject body = new GameObject("Pivot");
        body.transform.SetParent(root.transform);
        EnemyHealth health = root.AddComponent<EnemyHealth>();
        ColorShield shield = root.AddComponent<ColorShield>();
        DisableOnDeath death = root.AddComponent<DisableOnDeath>();
        TestUtil.SetField(death, "disableTarget", body);
        TestUtil.SetField(death, "respawnDelay", 0.1f);
        root.AddComponent<TurretShieldRoll>();
        root.SetActive(true);
        yield return null;

        Assert.IsTrue(shield.IsBroken, "stage 1: no shield");

        TestUtil.SetField(director.StageTable[0], "turretShieldChance", 1f);
        health.TakeDamage(health.MaxHealth);
        yield return new WaitForSeconds(0.3f);

        Assert.IsTrue(body.activeSelf);
        Assert.IsFalse(shield.IsBroken, "rolled a shield on respawn");
        Assert.AreEqual(10f, shield.Remaining, 0.0001f);
        Assert.IsTrue(shield.Color == AttackColor.Blue || shield.Color == AttackColor.Yellow);
    }

    // 不是無盡模式：砲台不會有盾
    [UnityTest]
    public IEnumerator TurretShield_NotEndless_NoShield()
    {
        NewDirector(false, NewPlayer());
        GameObject root = Track(new GameObject("Turret"));
        root.SetActive(false);
        root.AddComponent<EnemyHealth>();
        ColorShield shield = root.AddComponent<ColorShield>();
        root.AddComponent<TurretShieldRoll>();
        root.SetActive(true);
        yield return null;

        Assert.IsTrue(shield.IsBroken);
    }

    // 階段 2 起每隔幾秒隨機一座活著的砲台丟出 Binah 的能量球，落地散開一圈子彈；一般戰鬥以外不丟
    [UnityTest]
    public IEnumerator Mortar_StageTwo_RandomAliveTurretLobsAnEnergyBall_ThatBursts()
    {
        PlayerHealth player = NewPlayer();
        player.transform.position = new Vector3(-50f, 0f, 40f);
        EndlessNightmare director = NewDirector(true, player);
        director.SetProgress(1);

        GameObject turret = Track(new GameObject("Turret"));
        EnemyHealth turretHealth = turret.AddComponent<EnemyHealth>();
        turret.transform.position = new Vector3(-90f, 0f, 70f);

        GameObject ballPrefab = Track(new GameObject("Ball"));
        ballPrefab.SetActive(false);
        ballPrefab.AddComponent<ArcProjectile>();
        GameObject bulletPrefab = Track(new GameObject("Bullet"));
        bulletPrefab.SetActive(false);
        bulletPrefab.AddComponent<EnemyBullet>();

        GameObject go = Track(new GameObject("Mortar"));
        go.SetActive(false);
        LandingBurst burst = go.AddComponent<LandingBurst>();
        TestUtil.SetField(burst, "bulletPrefab", bulletPrefab);
        EndlessTurretMortar mortar = go.AddComponent<EndlessTurretMortar>();
        TestUtil.SetField(mortar, "turrets", new[] { turretHealth });
        TestUtil.SetField(mortar, "ballPrefab", ballPrefab);
        TestUtil.SetField(mortar, "landingBurst", burst);
        TestUtil.SetField(mortar, "interval", 0.2f);
        TestUtil.SetField(mortar, "flightTime", 0.2f);
        go.SetActive(true);

        yield return new WaitForSeconds(0.6f);
        Assert.Greater(mortar.BallsLaunched, 0);
        Assert.Greater(burst.BurstsFired, 0, "the ball bursts on landing");

        mortar.OnCombatPhaseChanged(CombatPhase.Boss);
        int launched = mortar.BallsLaunched;
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(launched, mortar.BallsLaunched, "no balls during the boss fight");
    }

    // 階段 1 不丟；砲台都死光也不丟
    [UnityTest]
    public IEnumerator Mortar_StageOne_OrNoTurretAlive_DoesNothing()
    {
        EndlessNightmare director = NewDirector(true, NewPlayer());
        GameObject turret = Track(new GameObject("Turret"));
        EnemyHealth turretHealth = turret.AddComponent<EnemyHealth>();
        GameObject ballPrefab = Track(new GameObject("Ball"));
        ballPrefab.SetActive(false);
        ballPrefab.AddComponent<ArcProjectile>();

        GameObject go = Track(new GameObject("Mortar"));
        go.SetActive(false);
        EndlessTurretMortar mortar = go.AddComponent<EndlessTurretMortar>();
        TestUtil.SetField(mortar, "turrets", new[] { turretHealth });
        TestUtil.SetField(mortar, "ballPrefab", ballPrefab);
        TestUtil.SetField(mortar, "interval", 0.1f);
        go.SetActive(true);
        yield return new WaitForSeconds(0.35f);
        Assert.AreEqual(0, mortar.BallsLaunched, "stage 1");

        director.SetProgress(1);
        turretHealth.TakeDamage(turretHealth.MaxHealth);
        yield return new WaitForSeconds(0.35f);
        Assert.AreEqual(0, mortar.BallsLaunched, "no turret alive");
    }

    // 測試用的雞 / 尾巴沒有接子彈等引用，會印缺少引用的錯誤；這裡只看生成數量
    private EndlessMinionSpawner NewMinionSpawner(out GameObject chickenPrefab, out GameObject tailPrefab)
    {
        LogAssert.ignoreFailingMessages = true;
        chickenPrefab = Track(new GameObject("Chicken"));
        chickenPrefab.SetActive(false);
        chickenPrefab.AddComponent<EnemyHealth>();
        chickenPrefab.AddComponent<ColorShield>();
        chickenPrefab.AddComponent<PeroroMinion>();
        tailPrefab = Track(new GameObject("Tail"));
        tailPrefab.SetActive(false);
        tailPrefab.AddComponent<EnemyHealth>();
        tailPrefab.AddComponent<BinahTail>();

        GameObject go = Track(new GameObject("Minions"));
        go.SetActive(false);
        EndlessMinionSpawner spawner = go.AddComponent<EndlessMinionSpawner>();
        TestUtil.SetField(spawner, "chickenPrefab", chickenPrefab.GetComponent<PeroroMinion>());
        TestUtil.SetField(spawner, "tailPrefab", tailPrefab.GetComponent<BinahTail>());
        TestUtil.SetField(spawner, "spawnTimeRange", Vector2.zero);
        TestUtil.SetField(spawner, "tailWarningTime", 0f);
        return spawner;
    }

    private static int CountLive<T>(GameObject prefab) where T : Component
    {
        int count = 0;
        foreach (T found in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
        {
            if (found.gameObject != prefab) count++;
        }
        return count;
    }

    // 階段 2：一段一般戰鬥骰一次 (60%)，出現時一次兩隻雞，屬性盾藍黃綠隨機；Boss 戰開始時移除
    [UnityTest]
    public IEnumerator Minions_StageTwo_TwoShieldedChickens_RemovedForTheBoss()
    {
        EndlessNightmare director = NewDirector(true, NewPlayer());
        director.SetProgress(1);
        TestUtil.SetField(director.StageTable[1], "minionChance", 1f);
        EndlessMinionSpawner spawner = NewMinionSpawner(out GameObject chickenPrefab, out GameObject tailPrefab);
        spawner.gameObject.SetActive(true);
        yield return null;
        yield return null;

        Assert.AreEqual(2, CountLive<PeroroMinion>(chickenPrefab));
        Assert.AreEqual(0, CountLive<BinahTail>(tailPrefab));
        foreach (PeroroMinion minion in Object.FindObjectsByType<PeroroMinion>(FindObjectsSortMode.None))
        {
            if (minion.gameObject == chickenPrefab) continue;
            ColorShield shield = minion.GetComponent<ColorShield>();
            Assert.IsFalse(shield.IsBroken);
            Assert.AreNotEqual(AttackColor.Red, shield.Color);
        }

        spawner.OnCombatPhaseChanged(CombatPhase.Boss);
        yield return null;
        Assert.AreEqual(0, CountLive<PeroroMinion>(chickenPrefab));
    }

    // 階段 1 沒有小怪
    [UnityTest]
    public IEnumerator Minions_StageOne_None()
    {
        NewDirector(true, NewPlayer());
        EndlessMinionSpawner spawner = NewMinionSpawner(out GameObject chickenPrefab, out GameObject tailPrefab);
        spawner.gameObject.SetActive(true);
        yield return null;
        yield return null;

        Assert.AreEqual(0, CountLive<PeroroMinion>(chickenPrefab));
        Assert.AreEqual(0, CountLive<BinahTail>(tailPrefab));
    }

    // 階段 3 起：雞和 Binah 尾巴隨機一種
    [UnityTest]
    public IEnumerator Minions_StageThree_ChickensOrATail()
    {
        EndlessNightmare director = NewDirector(true, NewPlayer());
        director.SetProgress(2);
        TestUtil.SetField(director.StageTable[2], "minionChance", 1f);
        EndlessMinionSpawner spawner = NewMinionSpawner(out GameObject chickenPrefab, out GameObject tailPrefab);
        spawner.gameObject.SetActive(true);

        bool sawChickens = false;
        bool sawTail = false;
        for (int i = 0; i < 30 && !(sawChickens && sawTail); i++)
        {
            spawner.OnCombatPhaseChanged(CombatPhase.Boss);
            yield return null;
            spawner.OnCombatPhaseChanged(CombatPhase.Normal);
            yield return null;
            yield return null;
            int chickens = CountLive<PeroroMinion>(chickenPrefab);
            int tails = CountLive<BinahTail>(tailPrefab);
            Assert.IsTrue((chickens == 2 && tails == 0) || (chickens == 0 && tails == 1), "chickens=" + chickens + " tails=" + tails);
            sawChickens |= chickens == 2;
            sawTail |= tails == 1;
        }

        Assert.IsTrue(sawChickens && sawTail);
    }

    // 階段 4：一段一般戰鬥骰一次 (80%)，出現內外圈導彈
    [UnityTest]
    public IEnumerator RingMissiles_StageFour_FireOncePerSegment()
    {
        PlayerHealth player = NewPlayer();
        EndlessNightmare director = NewDirector(true, player);
        GameObject go = Track(new GameObject("Rings"));
        go.SetActive(false);
        go.AddComponent<HoverShipRingMissiles>();
        EndlessRingMissiles rings = go.AddComponent<EndlessRingMissiles>();
        TestUtil.SetField(rings, "fireTimeRange", Vector2.zero);
        go.SetActive(true);
        yield return null;
        yield return null;
        Assert.AreEqual(0, rings.TimesFired, "stage 1");

        director.SetProgress(3);
        TestUtil.SetField(director.StageTable[3], "ringMissileChance", 1f);
        rings.OnCombatPhaseChanged(CombatPhase.Boss);
        rings.OnCombatPhaseChanged(CombatPhase.Normal);
        yield return null;
        yield return null;
        Assert.AreEqual(1, rings.TimesFired);
    }

    // 測試用快捷鍵跳階段後重新宣告目前的一般戰鬥：這一段的盾兵 / 小怪 / 導彈立刻依新階段重骰
    [UnityTest]
    public IEnumerator ReannouncePhase_RerollsTheCurrentNormalSegment()
    {
        EndlessNightmare director = NewDirector(true, NewPlayer());
        GameObject go = Track(new GameObject("Rings"));
        go.SetActive(false);
        go.AddComponent<HoverShipRingMissiles>();
        EndlessRingMissiles rings = go.AddComponent<EndlessRingMissiles>();
        TestUtil.SetField(rings, "fireTimeRange", Vector2.zero);
        GameObject controllerObject = Track(new GameObject("Phase"));
        controllerObject.SetActive(false);
        CombatPhaseController controller = controllerObject.AddComponent<CombatPhaseController>();
        TestUtil.SetField(controller, "phaseListeners", new MonoBehaviour[] { director, rings });
        go.SetActive(true);
        controllerObject.SetActive(true);
        yield return null;

        director.SetProgress(3);
        TestUtil.SetField(director.StageTable[3], "ringMissileChance", 1f);
        controller.ReannouncePhase();
        yield return null;
        yield return null;

        Assert.AreEqual(4, director.Stage, "re-announcing Normal does not count as a boss cleared");
        Assert.AreEqual(1, rings.TimesFired);
    }
}
