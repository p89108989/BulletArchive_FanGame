using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Perorozilla 重新設計 (使用者 2026-12-08)：
// 石塊落地掉道具箱 (藍黃能量各回 1 格)；水球的水波把玩家變成雞 (自動亂走、不能攻擊、左右連打解除)；
// 小雞身上有四色屬性盾 (同色攻擊才破、紅盾要王的雷射碰到)；王定時吸收：沒吸到雞就暈眩 (受傷 ×1.5)，
// 吸到雞就回血並永久變強，變成雞的玩家被吸到扣 15 血
public class PerorozillaRedesignTests
{
    private readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in spawned)
        {
            if (go != null) Object.Destroy(go);
        }
        spawned.Clear();
    }

    private GameObject Track(GameObject go)
    {
        spawned.Add(go);
        return go;
    }

    // ---- 能量道具箱 ----

    private PlayerEnergy CreateEnergy()
    {
        GameObject player = Track(new GameObject("Player"));
        player.SetActive(false);
        player.AddComponent<PlayerPolarity>();
        PlayerEnergy energy = player.AddComponent<PlayerEnergy>();
        // 只看道具給的量，關掉被動回復
        TestUtil.SetField(energy, "passiveRegen", 0f);
        player.SetActive(true);
        return energy;
    }

    [Test]
    public void Energy_Add_FillsUpToTheCap()
    {
        PlayerEnergy energy = CreateEnergy();

        energy.Add(BulletPolarity.Blue, 10f);
        Assert.AreEqual(10f, energy.GetEnergy(BulletPolarity.Blue), 0.001f);
        Assert.AreEqual(0f, energy.GetEnergy(BulletPolarity.Yellow), 0.001f);

        energy.Add(BulletPolarity.Blue, 500f);
        Assert.AreEqual(energy.MaxEnergy, energy.GetEnergy(BulletPolarity.Blue), 0.001f);
    }

    [UnityTest]
    public IEnumerator EnergyBox_GivesOneAndAHalfSegmentsOfEachColour_ThenDisappears()
    {
        PlayerEnergy energy = CreateEnergy();
        GameObject boxObject = Track(new GameObject("Box"));
        boxObject.AddComponent<SphereCollider>();
        EnergyBox box = boxObject.AddComponent<EnergyBox>();

        Assert.IsTrue(box.Collect(energy));
        yield return null;

        Assert.AreEqual(15f, energy.GetEnergy(BulletPolarity.Blue), 0.001f, "一格半 = 15% (使用者 2026-12-09，原本一格)");
        Assert.AreEqual(15f, energy.GetEnergy(BulletPolarity.Yellow), 0.001f);
        Assert.IsTrue(boxObject == null);
    }

    // 使用者 2026-12-11：跟醫療包一樣，光柱打到地面 (landDelay) 前箱子看不到也撿不到
    [UnityTest]
    public IEnumerator EnergyBox_HiddenAndUncollectable_UntilTheBeamLands()
    {
        PlayerEnergy energy = CreateEnergy();
        GameObject boxObject = Track(new GameObject("Box"));
        boxObject.SetActive(false);
        boxObject.AddComponent<SphereCollider>();
        GameObject model = new GameObject("Model");
        model.transform.SetParent(boxObject.transform, false);
        EnergyBox box = boxObject.AddComponent<EnergyBox>();
        TestUtil.SetField(box, "model", model.transform);
        TestUtil.SetField(box, "landDelay", 0.3f);
        boxObject.SetActive(true);
        yield return null;

        Assert.IsFalse(model.activeSelf, "hidden while the beam is dropping");
        Assert.IsFalse(box.Collect(energy));
        Assert.AreEqual(0f, energy.GetEnergy(BulletPolarity.Blue));

        yield return new WaitForSeconds(0.4f);
        Assert.IsTrue(model.activeSelf);
        Assert.IsTrue(box.Collect(energy));
    }

    // 使用者 2026-12-11：增益道具 —— 攻擊 / 射速 / 移速隨機一種 buff，持續 buffDuration 秒；落地前撿不到
    [UnityTest]
    public IEnumerator BuffBox_GivesOneRandomBuff_ForItsDuration()
    {
        GameObject player = Track(new GameObject("Player"));
        PlayerStatModifiers stats = player.AddComponent<PlayerStatModifiers>();
        GameObject boxObject = Track(new GameObject("Buff"));
        boxObject.SetActive(false);
        boxObject.AddComponent<SphereCollider>();
        BuffBox box = boxObject.AddComponent<BuffBox>();
        TestUtil.SetField(box, "landDelay", 0.1f);
        TestUtil.SetField(box, "buffDuration", 0.3f);
        boxObject.SetActive(true);
        yield return null;

        Assert.IsFalse(box.Collect(stats), "not before it lands");
        Assert.IsFalse(stats.HasAny(true));
        yield return new WaitForSeconds(0.15f);

        Assert.IsTrue(box.Collect(stats));
        Assert.IsTrue(stats.HasAny(true));
        int kinds = 0;
        foreach (PlayerStatKind kind in new[] { PlayerStatKind.Damage, PlayerStatKind.FireRate, PlayerStatKind.MoveSpeed })
        {
            if (stats.Has(kind, true)) kinds++;
        }
        Assert.AreEqual(1, kinds, "exactly one random buff");
        yield return null;
        Assert.IsTrue(boxObject == null, "picked up");

        yield return new WaitForSeconds(0.4f);
        Assert.IsFalse(stats.HasAny(true), "wears off after the duration");
    }

    // ---- 小雞的四色屬性盾 ----

    private ColorShield CreateShieldedEnemy(AttackColor color, out EnemyHealth health)
    {
        GameObject enemy = Track(new GameObject("Chicken"));
        enemy.SetActive(false);
        health = enemy.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 100);
        ColorShield shield = enemy.AddComponent<ColorShield>();
        TestUtil.SetField(shield, "shieldHealth", 10);
        enemy.SetActive(true);
        shield.SetColor(color);
        return shield;
    }

    // 跟盾兵的能量盾一樣 (使用者 2026-12-09)：藍盾要黃色打、黃盾要藍色打；同色打不動
    [Test]
    public void BlueShield_BlocksEverything_UntilYellowShotsBreakIt()
    {
        ColorShield shield = CreateShieldedEnemy(AttackColor.Blue, out EnemyHealth health);

        health.TakeDamage(50, AttackColor.Blue);
        health.TakeDamage(50, AttackColor.Red);
        health.TakeDamage(4, AttackColor.Yellow);
        Assert.AreEqual(100, health.CurrentHealth, "shield up: no damage gets through");
        Assert.IsFalse(shield.IsBroken);

        health.TakeDamage(6, AttackColor.Yellow);
        Assert.IsTrue(shield.IsBroken);
        Assert.AreEqual(100, health.CurrentHealth, "the breaking hit is spent on the shield");

        health.TakeDamage(5, AttackColor.Blue);
        Assert.AreEqual(95, health.CurrentHealth, "broken: any attack hurts");
    }

    [Test]
    public void YellowShield_BreaksFromBlueShots_NotYellow()
    {
        ColorShield shield = CreateShieldedEnemy(AttackColor.Yellow, out _);

        shield.Absorbs(50, AttackColor.Yellow);
        Assert.IsFalse(shield.IsBroken);

        shield.Absorbs(10, AttackColor.Blue);
        Assert.IsTrue(shield.IsBroken);
    }

    // 綠色 (技能、無極性子彈) 也能削藍黃盾，但只吃一半 (使用者 2026-12-10)
    [Test]
    public void GreenAttacks_AlsoBreakBlueAndYellowShields()
    {
        ColorShield blue = CreateShieldedEnemy(AttackColor.Blue, out _);
        ColorShield yellow = CreateShieldedEnemy(AttackColor.Yellow, out _);

        blue.Absorbs(20, AttackColor.Green);
        yellow.Absorbs(20, AttackColor.Green);

        Assert.IsTrue(blue.IsBroken);
        Assert.IsTrue(yellow.IsBroken);
    }

    [Test]
    public void GreenShield_BreaksFromSkills()
    {
        ColorShield shield = CreateShieldedEnemy(AttackColor.Green, out EnemyHealth health);

        health.TakeDamage(10, AttackColor.Blue);
        Assert.IsFalse(shield.IsBroken);

        health.TakeDamage(10);
        Assert.IsTrue(shield.IsBroken, "skills / colourless shots count as green");
    }

    [Test]
    public void RedShield_IgnoresThePlayer_BreaksWhenTheBossLaserTouchesIt()
    {
        ColorShield near = CreateShieldedEnemy(AttackColor.Red, out EnemyHealth health);
        ColorShield far = CreateShieldedEnemy(AttackColor.Red, out _);
        far.transform.position = new Vector3(40f, 0f, 0f);

        health.TakeDamage(999, AttackColor.Blue);
        health.TakeDamage(999);
        Assert.IsFalse(near.IsBroken);
        Assert.AreEqual(100, health.CurrentHealth);

        ColorShield.BreakRedShieldsNear(new Vector3(3f, 0.3f, 0f), 5f);
        Assert.IsTrue(near.IsBroken);
        Assert.IsFalse(far.IsBroken);
    }

    // 盾等小雞落地的出場動畫播完才長出來 (使用者 2026-12-08)；出場期間照樣擋傷害，不能趁落地偷打
    [UnityTest]
    public IEnumerator Shield_AppearsAfterTheLandingAnimation_ButBlocksMeanwhile()
    {
        GameObject enemy = Track(new GameObject("Chicken"));
        enemy.SetActive(false);
        EnemyHealth health = enemy.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 100);
        GameObject sphereObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphereObject.transform.SetParent(enemy.transform, false);
        sphereObject.transform.localScale = Vector3.one * 4f;
        ColorShield shield = enemy.AddComponent<ColorShield>();
        TestUtil.SetField(shield, "sphere", sphereObject.GetComponent<Renderer>());
        TestUtil.SetField(shield, "appearDelay", 0.2f);
        TestUtil.SetField(shield, "popDuration", 0.1f);
        enemy.SetActive(true);
        shield.SetColor(AttackColor.Yellow);
        Renderer sphere = sphereObject.GetComponent<Renderer>();

        yield return null;
        Assert.IsFalse(sphere.enabled, "hidden while the chicken lands");
        health.TakeDamage(50, AttackColor.Yellow);
        Assert.AreEqual(100, health.CurrentHealth, "but already protecting it");

        yield return new WaitForSeconds(0.45f);
        Assert.IsTrue(sphere.enabled);
        Assert.AreEqual(4f, sphereObject.transform.localScale.x, 0.01f, "popped to full size");
    }

    // ---- 水球落地的水波 ----

    [UnityTest]
    public IEnumerator WaterRipple_HitsATargetOnce_WhenTheFrontPassesIt()
    {
        GameObject inside = Track(new GameObject("Inside"));
        inside.transform.position = new Vector3(10f, 0f, 0f);
        GameObject outside = Track(new GameObject("Outside"));
        outside.transform.position = new Vector3(30f, 0f, 0f);

        int insideHits = 0;
        int outsideHits = 0;
        bool finished = false;
        WaterRipple first = Track(new GameObject("Ripple")).AddComponent<WaterRipple>();
        WaterRipple second = Track(new GameObject("Ripple2")).AddComponent<WaterRipple>();
        first.Begin(Vector3.zero, 20f, 0.3f, inside.transform, t => insideHits++, r => finished = true);
        second.Begin(Vector3.zero, 20f, 0.3f, outside.transform, t => outsideHits++, null);
        yield return new WaitForSeconds(0.5f);

        Assert.AreEqual(1, insideHits);
        Assert.AreEqual(0, outsideHits);
        Assert.IsTrue(finished);
    }

    // ---- 玩家變成雞 ----

    private PlayerChickenForm CreatePlayer(out PlayerHealth health, out PlayerMovement movement)
    {
        GameObject player = Track(new GameObject("Player"));
        player.SetActive(false);
        player.AddComponent<Rigidbody>().useGravity = false;
        player.AddComponent<CapsuleCollider>();
        player.AddComponent<Animator>();
        health = player.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        movement = player.AddComponent<PlayerMovement>();
        PlayerChickenForm chicken = player.AddComponent<PlayerChickenForm>();
        player.SetActive(true);
        return chicken;
    }

    [UnityTest]
    public IEnumerator Chicken_CannotAttack_WandersByItself_AndMashingADFreesIt()
    {
        PlayerChickenForm chicken = CreatePlayer(out _, out PlayerMovement movement);
        PlayerActionLock actionLock = chicken.GetComponent<PlayerActionLock>();
        yield return null;

        chicken.Transform();
        Assert.IsTrue(chicken.IsChicken);
        Assert.IsTrue(actionLock.IsLocked, "no attacks or skills");
        Assert.IsTrue(movement.IsAutoMoving, "walks around by itself");

        // 預設左右各 20 下：要左右交替，同一邊連按不算
        for (int i = 0; i < 39; i++) chicken.RegisterEscapePress(i % 2 == 0);
        chicken.RegisterEscapePress(true);
        Assert.IsTrue(chicken.IsChicken, "same side twice does not count");
        Assert.AreEqual(39f / 40f, chicken.EscapeProgress, 0.001f);

        chicken.RegisterEscapePress(false);
        Assert.IsFalse(chicken.IsChicken);
        Assert.IsFalse(actionLock.IsLocked);
        Assert.IsFalse(movement.IsAutoMoving);
    }

    // 受傷閃爍 (PlayerHitFlash) 會改 renderer.enabled：變成雞時角色要一直藏著，不能被閃爍打開
    [UnityTest]
    public IEnumerator Chicken_KeepsTheCharacterHidden_EvenWhenTheHitFlashTurnsRenderersBackOn()
    {
        PlayerChickenForm chicken = CreatePlayer(out _, out _);
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(chicken.transform, false);
        Renderer renderer = body.GetComponent<Renderer>();
        yield return null;

        chicken.Transform();
        renderer.enabled = false;
        renderer.enabled = true;
        Assert.IsTrue(renderer.forceRenderingOff, "still hidden after the flash");

        chicken.Revert();
        Assert.IsFalse(renderer.forceRenderingOff);
        Assert.IsTrue(renderer.enabled);
    }

    [UnityTest]
    public IEnumerator Chicken_StillTakesDamage()
    {
        PlayerChickenForm chicken = CreatePlayer(out PlayerHealth health, out _);
        yield return null;

        chicken.Transform();
        health.TakeDamage(1);

        Assert.AreEqual(19, health.CurrentHealth);
    }

    // ---- 王的吸收 ----

    private BossAbsorbAttack CreateBoss(Transform player, out EnemyHealth health, out BossPower power)
    {
        GameObject boss = Track(new GameObject("Boss"));
        boss.SetActive(false);
        health = boss.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 1000);
        boss.AddComponent<BossAttackGate>();
        power = boss.AddComponent<BossPower>();
        BossAbsorbAttack absorb = boss.AddComponent<BossAbsorbAttack>();
        TestUtil.SetField(absorb, "target", player);
        TestUtil.SetField(absorb, "stunDuration", 0.2f);
        TestUtil.SetField(absorb, "pullDuration", 0.1f);
        boss.SetActive(true);
        return absorb;
    }

    private PeroroMinion CreateMinion(EnemyHealth boss)
    {
        GameObject bolt = Track(new GameObject("Bolt"));
        bolt.SetActive(false);
        bolt.AddComponent<EnemyBullet>();

        GameObject minionObject = Track(new GameObject("Minion"));
        minionObject.SetActive(false);
        minionObject.AddComponent<EnemyHealth>();
        PeroroMinion minion = minionObject.AddComponent<PeroroMinion>();
        TestUtil.SetField(minion, "boltPrefab", bolt);
        TestUtil.SetField(minion, "appearDuration", 0f);
        TestUtil.SetField(minion, "attackInterval", 60f);
        minion.Initialize(boss, BulletPolarity.Blue, -10f, 10f);
        minionObject.SetActive(true);
        return minion;
    }

    [UnityTest]
    public IEnumerator Absorb_WithNoChickens_StunsTheBoss_ForOneAndAHalfDamage()
    {
        BossAbsorbAttack absorb = CreateBoss(null, out EnemyHealth health, out BossPower power);
        yield return null;

        absorb.ResolveAbsorb();
        Assert.IsTrue(absorb.IsStunned);
        Assert.AreEqual(0, power.Stacks);

        health.TakeDamage(10);
        Assert.AreEqual(985, health.CurrentHealth, "×1.5 while stunned");

        yield return new WaitForSeconds(0.4f);
        Assert.IsFalse(absorb.IsStunned);
        Assert.AreEqual(1f, health.DamageMultiplier, 0.001f);
    }

    [UnityTest]
    public IEnumerator Absorb_EatsTheChickens_HealsTheBoss_AndPowersItUpForGood()
    {
        BossAbsorbAttack absorb = CreateBoss(null, out EnemyHealth health, out BossPower power);
        health.TakeDamage(300);
        PeroroMinion hurt = CreateMinion(health);
        PeroroMinion fresh = CreateMinion(health);
        yield return null;
        hurt.GetComponent<EnemyHealth>().TakeDamage(30);
        int before = health.CurrentHealth;
        int remaining = hurt.GetComponent<EnemyHealth>().CurrentHealth + fresh.GetComponent<EnemyHealth>().CurrentHealth;

        absorb.ResolveAbsorb();
        Assert.IsFalse(absorb.IsStunned);
        Assert.AreEqual(1, power.Stacks);
        Assert.Less(power.IntervalScale, 1f, "attacks come faster");
        Assert.Greater(power.DamageBonus, 0, "and hit harder");
        Assert.AreEqual(before + remaining, health.CurrentHealth, "heals the chickens' remaining health");

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(hurt == null && fresh == null, "absorbed chickens are gone");
        Assert.AreEqual(before + remaining, health.CurrentHealth, "being absorbed is not a kill (no bonus damage)");
    }

    [UnityTest]
    public IEnumerator Absorb_AChickenPlayer_Loses15Health_AndTurnsBack()
    {
        PlayerChickenForm chicken = CreatePlayer(out PlayerHealth playerHealth, out _);
        BossAbsorbAttack absorb = CreateBoss(chicken.transform, out _, out BossPower power);
        yield return null;
        chicken.Transform();

        absorb.ResolveAbsorb();

        Assert.AreEqual(5, playerHealth.CurrentHealth);
        Assert.IsFalse(chicken.IsChicken);
        Assert.IsFalse(absorb.IsStunned, "it did swallow a chicken");
    }

    [Test]
    public void BossPower_StacksForever()
    {
        BossPower power = Track(new GameObject("Boss")).AddComponent<BossPower>();
        TestUtil.SetField(power, "intervalScalePerStack", 0.8f);
        TestUtil.SetField(power, "damageBonusPerStack", 1);

        power.AddStack();
        power.AddStack();

        Assert.AreEqual(0.64f, power.IntervalScale, 0.001f);
        Assert.AreEqual(2, power.DamageBonus);
    }
}
