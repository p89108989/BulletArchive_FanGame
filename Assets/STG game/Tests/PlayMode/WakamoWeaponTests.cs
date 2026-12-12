#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// Wakamo 的一般射擊 (使用者 2026-12-07 指定)：彈匣 4 發 (第 4 發 ×1.5)，間隔固定，射完換彈；子彈綠色、貫穿。
// F：花任意顏色合計 4 格能量立刻補 4 發 (可溢補，最多 8)，接下來 4 發間隔縮短；第 4 發 (強化) 槍口噴火光
public class WakamoWeaponTests : InputTestFixture
{
    private const float OriginHeight = 5.8f;
    private const float ShotInterval = 0.4f;
    private const float FastInterval = 0.1f;
    private const float ReloadTime = 0.6f;

    private readonly List<GameObject> created = new List<GameObject>();
    private GameObject playerObject;
    private PlayerLaser laser;
    private PlayerEnergy energy;
    private PlayerMagazine magazine;
    private GameObject flashTemplate;
    private GameObject trailTemplate;
    private int shots;

    public override void Setup()
    {
        base.Setup();
        shots = 0;
        GameObject shotTemplate = Track(new GameObject("ShotTemplate"));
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

        magazine = playerObject.AddComponent<PlayerMagazine>();
        TestUtil.SetField(magazine, "shotInterval", ShotInterval);
        TestUtil.SetField(magazine, "fastShotInterval", FastInterval);
        TestUtil.SetField(magazine, "reloadTime", ReloadTime);
        flashTemplate = Track(new GameObject("FlashTemplate"));
        flashTemplate.AddComponent<ParticleSystem>();
        TestUtil.SetField(magazine, "muzzleFlashPrefab", flashTemplate);
        trailTemplate = Track(new GameObject("TrailTemplate"));
        trailTemplate.AddComponent<ParticleSystem>();
        TestUtil.SetField(magazine, "empoweredTrailPrefab", trailTemplate);
        laser.OnShotFired += () => shots++;
        laser.ApplyWeapon(WakamoWeapon());
    }

    public override void TearDown()
    {
        foreach (GameObject go in created) Object.Destroy(go);
        foreach (LaserBeamVisual beam in Object.FindObjectsByType<LaserBeamVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(beam.gameObject);
        foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(line.gameObject);
        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(ps.gameObject);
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

    private EnemyHealth CreateEnemy(Vector3 position)
    {
        GameObject enemy = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        enemy.layer = LayerMask.NameToLayer("Enemy");
        enemy.transform.position = position;
        enemy.transform.localScale = Vector3.one * 2f;
        return enemy.AddComponent<EnemyHealth>();
    }

    private static CharacterWeaponStats WakamoWeapon()
    {
        return new CharacterWeaponStats
        {
            shotMode = PlayerShotMode.Magazine,
            shotsPerSecond = 1f,
            shotDamage = 8,
            volleyCount = 1,
            volleyShotInterval = 0.1f,
            volleyCooldown = 0.8f,
            burstMode = PlayerBurstMode.QuickReload,
            burstDuration = 5f,
            burstEnergyCost = 30f,
            burstDamagePerTick = 1,
            burstTickInterval = 0.1f,
            burstShotsPerSecond = 10f,
            burstShotDamage = 2,
        };
    }

    // ── 一般射擊 ──

    [UnityTest]
    public IEnumerator Shot_PiercesEveryEnemyInItsPath()
    {
        EnemyHealth front = CreateEnemy(new Vector3(0f, OriginHeight, 15f));
        EnemyHealth back = CreateEnemy(new Vector3(0f, OriginHeight, 30f));
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return null;
        Release(mouse.leftButton);
        yield return new WaitForSeconds(0.3f);

        Assert.AreEqual(1, shots);
        Assert.AreEqual(front.MaxHealth - 8, front.CurrentHealth, "front enemy takes 8");
        Assert.AreEqual(back.MaxHealth - 8, back.CurrentHealth, "the same shot goes through and hits the one behind");
    }

    [UnityTest]
    public IEnumerator Shot_IsGreen_AndCancelsBlueAndYellowBullets()
    {
        GameObject bullet = Track(new GameObject("Bullet"));
        bullet.layer = LayerMask.NameToLayer("EnemyBullet");
        bullet.transform.position = new Vector3(0f, OriginHeight, 12f);
        bullet.AddComponent<SphereCollider>().isTrigger = true;
        EnemyBullet enemyBullet = bullet.AddComponent<EnemyBullet>();
        enemyBullet.Launch(Vector3.forward, 0f, BulletPolarity.Blue, b => b.gameObject.SetActive(false));
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return null;
        Release(mouse.leftButton);
        yield return new WaitForSeconds(0.3f);

        Assert.IsFalse(bullet.activeSelf, "green shot cancels the blue bullet");
    }

    [UnityTest]
    public IEnumerator HoldingFire_ShootsOncePerInterval()
    {
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(ShotInterval * 2f + 0.15f);

        Assert.AreEqual(3, shots, "t = 0, 1 and 2 intervals");
        Assert.AreEqual(1, magazine.Count);
    }

    [UnityTest]
    public IEnumerator FourthShot_Deals1Point5x_ThenReloads()
    {
        playerObject.SetActive(true);
        EnemyHealth enemy = CreateEnemy(new Vector3(0f, OriginHeight, 15f));
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(ShotInterval * 3f + 0.2f);

        Assert.AreEqual(4, shots);
        Assert.AreEqual(enemy.MaxHealth - (8 * 3 + 12), enemy.CurrentHealth, "8 + 8 + 8 + 12");
        Assert.IsTrue(magazine.IsReloading, "empty magazine reloads");
        Assert.AreEqual(0, magazine.Count);

        yield return new WaitForSeconds(ReloadTime * 0.5f);
        Assert.AreEqual(4, shots, "can't shoot while reloading");

        yield return new WaitForSeconds(ReloadTime * 0.5f + 0.1f);
        Assert.IsFalse(magazine.IsReloading);
        Assert.Greater(shots, 4, "shoots again after the reload");
    }

    [UnityTest]
    public IEnumerator EmpoweredShot_FlashesTheMuzzle()
    {
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(ShotInterval * 2f + 0.15f);
        Assert.IsFalse(magazine.MuzzleFlashPlayed, "no flash for normal rounds");

        yield return new WaitForSeconds(ShotInterval);
        Assert.AreEqual(4, shots);
        Assert.IsTrue(magazine.MuzzleFlashPlayed, "flash on the 1.5x round");
    }

    // ── F：快速裝填 ──

    [UnityTest]
    public IEnumerator QuickReload_CostsFourSegmentsFromTheFullerColour_AndAddsFourRounds()
    {
        TestUtil.SetField(energy, "startingEnergy", 50f);
        TestUtil.SetField(energy, "passiveRegen", 0f);
        playerObject.SetActive(true);
        energy.Drain(BulletPolarity.Yellow, 20f);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;

        Press(keyboard.fKey);
        yield return null;
        Release(keyboard.fKey);

        Assert.AreEqual(8, magazine.Count, "4 + 4");
        Assert.AreEqual(20f, energy.GetEnergy(BulletPolarity.Blue), 0.001f);
        Assert.AreEqual(20f, energy.GetEnergy(BulletPolarity.Yellow), 0.001f);
        Assert.AreEqual(4, magazine.FastShotsRemaining);
    }

    [UnityTest]
    public IEnumerator QuickReload_WithoutEnoughEnergy_DoesNothing()
    {
        TestUtil.SetField(energy, "startingEnergy", 15f);
        TestUtil.SetField(energy, "passiveRegen", 0f);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;

        Assert.IsFalse(laser.CanStartBurst);
        Press(keyboard.fKey);
        yield return null;
        Release(keyboard.fKey);

        Assert.AreEqual(4, magazine.Count);
        Assert.AreEqual(15f, energy.GetEnergy(BulletPolarity.Blue), 0.001f);
    }

    [UnityTest]
    public IEnumerator QuickReload_NextFourShotsUseTheFastInterval()
    {
        TestUtil.SetField(energy, "startingEnergy", 50f);
        TestUtil.SetField(energy, "passiveRegen", 0f);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;
        Press(keyboard.fKey);
        yield return null;
        Release(keyboard.fKey);

        Press(mouse.leftButton);
        // 快速 4 發：0, 0.1, 0.2, 0.3；第 4 發之後回到一般間隔 (下一發 0.7)
        yield return new WaitForSeconds(FastInterval * 3f + 0.05f);
        Assert.AreEqual(4, shots, "four fast shots");
        Assert.AreEqual(0, magazine.FastShotsRemaining);

        yield return new WaitForSeconds(ShotInterval - 0.15f);
        Assert.AreEqual(4, shots, "back to the normal interval");
    }

    [UnityTest]
    public IEnumerator QuickReload_DuringReload_CancelsIt()
    {
        TestUtil.SetField(energy, "startingEnergy", 50f);
        TestUtil.SetField(energy, "passiveRegen", 0f);
        TestUtil.SetField(magazine, "shotInterval", 0.05f);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.3f);
        Release(mouse.leftButton);
        Assert.IsTrue(magazine.IsReloading);

        Press(keyboard.fKey);
        yield return null;
        Release(keyboard.fKey);

        Assert.IsFalse(magazine.IsReloading, "F finishes the reload at once");
        Assert.AreEqual(4, magazine.Count);
    }

    [UnityTest]
    public IEnumerator QuickReload_Overfill_CapsAtEight()
    {
        TestUtil.SetField(energy, "startingEnergy", 100f);
        TestUtil.SetField(energy, "passiveRegen", 0f);
        playerObject.SetActive(true);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;

        for (int i = 0; i < 2; i++)
        {
            Press(keyboard.fKey);
            yield return null;
            Release(keyboard.fKey);
            yield return null;
        }

        Assert.AreEqual(8, magazine.Count);
        Assert.IsFalse(laser.CanStartBurst, "full magazine: F would only waste energy");
    }

    // ── 使用者 2026-12-07 回饋 ──

    // 換彈中就算一直按著攻擊鍵，也要播換彈動作：握槍 / 對準修正 (WeaponAim) 不能蓋過去
    [UnityTest]
    public IEnumerator Reloading_WhileHoldingFire_StopsTheAimPose()
    {
        TestUtil.SetField(magazine, "shotInterval", 0.05f);
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.1f);
        Assert.IsTrue(((IAimSource)laser).IsAiming, "aiming while shooting");

        yield return new WaitForSeconds(0.25f);
        Assert.IsTrue(magazine.IsReloading);
        Assert.IsTrue(laser.IsReloading);
        Assert.IsFalse(((IAimSource)laser).IsAiming, "reload pose, not the aim pose, even with the trigger held");
    }

    // 第 4 發 (×1.5) 的槍聲和一般的不同
    [UnityTest]
    public IEnumerator EmpoweredShot_IsItsOwnShotKind()
    {
        List<PlayerShotKind> kinds = new List<PlayerShotKind>();
        laser.OnShotFired += () => kinds.Add(laser.LastShotKind);
        TestUtil.SetField(magazine, "shotInterval", 0.05f);
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.3f);

        CollectionAssert.AreEqual(new[] { PlayerShotKind.Normal, PlayerShotKind.Normal, PlayerShotKind.Normal, PlayerShotKind.Empowered }, kinds);
    }

    // 第 4 發 (×1.5) 帶紅光粒子：跟著子彈飛，子彈消失就停止噴出；一般子彈沒有
    [UnityTest]
    public IEnumerator EmpoweredShot_CarriesATrail_UntilItEnds()
    {
        TestUtil.SetField(magazine, "shotInterval", 0.05f);
        TestUtil.SetField(laser, "maxRange", 40f);
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.12f);
        Assert.AreEqual(0, EmittingTrails().Count, "normal shots have no trail");

        yield return new WaitForSeconds(0.12f);
        List<ParticleSystem> trails = EmittingTrails();
        Assert.AreEqual(1, trails.Count, "the 4th shot has a trail");
        Vector3 first = trails[0].transform.position;
        yield return new WaitForSeconds(0.05f);
        Assert.Greater(Vector3.Distance(first, trails[0].transform.position), 2f, "follows the shot");

        Release(mouse.leftButton);
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(0, EmittingTrails().Count, "stops when the shot is gone");
    }

    private List<ParticleSystem> EmittingTrails()
    {
        List<ParticleSystem> result = new List<ParticleSystem>();
        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
        {
            if (ps.gameObject != trailTemplate && ps.name.StartsWith("TrailTemplate") && ps.isEmitting) result.Add(ps);
        }

        return result;
    }

    // 子彈要明顯的線條：長度、材質跟著角色設定 (綠色消彈子彈也用角色的材質)
    [UnityTest]
    public IEnumerator Shot_UsesTheCharactersLengthAndMaterial()
    {
        Material solid = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        CharacterWeaponStats weapon = WakamoWeapon();
        weapon.shotMaterial = solid;
        weapon.shotLength = 20f;
        laser.ApplyWeapon(weapon);
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return new WaitForSeconds(0.25f);

        // 池裡的子彈會沿用範本的名字，所以用物件本身排除範本
        LineRenderer shot = null;
        foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
        {
            if (line.gameObject.activeInHierarchy && line.GetComponentInParent<LaserBeamVisual>() == null && !created.Contains(line.gameObject)) shot = line;
        }

        Assert.IsNotNull(shot, "a shot is flying");
        Assert.AreSame(solid, shot.sharedMaterial);
        Assert.AreEqual(20f, Vector3.Distance(shot.GetPosition(0), shot.GetPosition(1)), 0.5f, "20 m streak");
        Object.Destroy(solid);
    }

    // 後座力抬槍時槍口高度可升至 10~14 m，子彈仍必須壓回射擊平面命中地面/砲塔敵人
    [UnityTest]
    public IEnumerator HighRecoilMuzzle_StillHitsGroundEnemies()
    {
        Transform muzzle = Track(new GameObject("HighMuzzle")).transform;
        muzzle.SetParent(playerObject.transform, false);
        muzzle.localPosition = new Vector3(0f, 13f, 2f);
        laser.SetMuzzle(muzzle);

        EnemyHealth turret = CreateEnemy(new Vector3(0f, 3.8f, 18f));
        playerObject.SetActive(true);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        Press(mouse.leftButton);
        yield return null;
        Release(mouse.leftButton);
        yield return new WaitForSeconds(0.3f);

        Assert.AreEqual(turret.MaxHealth - 8, turret.CurrentHealth, "high recoil muzzle must still hit ground turret");
    }
}
#endif
