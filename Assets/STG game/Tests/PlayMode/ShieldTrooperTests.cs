using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 盾兵：
// 能量盾 — 同色的玩家子彈打到會反彈一發紅色子彈 (傷害 ×2) 飛回玩家、盾不受傷；異色子彈削盾，盾破了才打得到本體；盾不算擊殺數
// 移動 — 往玩家靠近，保持一定距離並繞著玩家走
// 攻擊 — 每隔一段時間：面前扇形警示 → 開火，扇形內的玩家扣血 (方向在警示開始時鎖定，可以閃開)
// 生成 — 依機率決定這一輪生不生，生的話在時間範圍內隨機時間點於場地邊界對面各生一隻 (一藍一黃)；Boss 戰時撤掉
public class ShieldTrooperTests
{
    private readonly List<Object> spawned = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in spawned)
        {
            if (o != null) Object.Destroy(o);
        }

        spawned.Clear();
        foreach (ShieldTrooper trooper in Object.FindObjectsByType<ShieldTrooper>(FindObjectsSortMode.None)) Object.Destroy(trooper.gameObject);
        foreach (EnemyBullet bullet in Object.FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None)) Object.Destroy(bullet.gameObject);
    }

    private T Track<T>(T o) where T : Object
    {
        spawned.Add(o);
        return o;
    }

    private PlayerHealth CreatePlayer(Vector3 position)
    {
        GameObject go = Track(new GameObject("Player"));
        go.SetActive(false);
        go.tag = "Player";
        go.transform.position = position;
        Rigidbody body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        go.AddComponent<CapsuleCollider>();
        PlayerHealth health = go.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 20);
        TestUtil.SetField(health, "invincibilityDuration", 0f);
        go.SetActive(true);
        return health;
    }

    private GameObject BulletTemplate()
    {
        GameObject bullet = Track(new GameObject("BulletTemplate"));
        bullet.SetActive(false);
        bullet.AddComponent<SphereCollider>().isTrigger = true;
        bullet.AddComponent<EnemyBullet>();
        return bullet;
    }

    // 盾兵：本體 (血量 + 碰撞體) + 前方的能量盾 (自己的血量 + 碰撞體)
    private ShieldTrooper CreateTrooper(Vector3 position, Transform player, BulletPolarity polarity, bool active = true)
    {
        GameObject go = Track(new GameObject("Trooper"));
        go.SetActive(false);
        go.transform.position = position;
        go.AddComponent<BoxCollider>().size = new Vector3(2f, 4f, 2f);
        EnemyHealth health = go.AddComponent<EnemyHealth>();
        TestUtil.SetField(health, "maxHealth", 40);

        GameObject shieldObject = new GameObject("Shield");
        shieldObject.transform.SetParent(go.transform, false);
        shieldObject.transform.localPosition = new Vector3(0f, 0f, 2f);
        shieldObject.AddComponent<BoxCollider>().size = new Vector3(6f, 4f, 0.5f);
        EnemyHealth shieldHealth = shieldObject.AddComponent<EnemyHealth>();
        TestUtil.SetField(shieldHealth, "maxHealth", 40);
        TestUtil.SetField(shieldHealth, "countsAsKill", false);
        EnergyShield shield = shieldObject.AddComponent<EnergyShield>();
        TestUtil.SetField(shield, "reflectedBulletPrefab", BulletTemplate());

        ShieldTrooper trooper = go.AddComponent<ShieldTrooper>();
        TestUtil.SetField(trooper, "shield", shield);
        TestUtil.SetField(trooper, "moveSpeed", 0f);
        TestUtil.SetField(trooper, "orbitSpeed", 0f);
        TestUtil.SetField(trooper, "attackInterval", 100f);
        TestUtil.SetField(trooper, "groundHeight", position.y);
        trooper.Initialize(player, polarity, 1f, new Vector2(-200f, -200f), new Vector2(200f, 200f));
        if (active) go.SetActive(true);
        return trooper;
    }

    // 玩家從 (0,2,-10) 朝 +Z 開一槍，盾在 (0,0,10) 附近
    private static IEnumerator Shoot(BulletPolarity polarity, int damage = 2)
    {
        yield return new WaitForFixedUpdate();
        Physics.SyncTransforms();
        PlayerShotVolley volley = new PlayerShotVolley(null, 4, 0.3f, ~0);
        volley.Fire(new Vector3(0f, 2f, -10f), Vector3.forward, 200f, 100f, 2f, damage, Color.white, polarity);
        for (int i = 0; i < 10; i++) volley.Tick(0.02f);
    }

    [UnityTest]
    public IEnumerator Shield_SameColor_ReflectsADoubleDamageRedBullet_ShieldUnharmed()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, -10f));
        ShieldTrooper trooper = CreateTrooper(new Vector3(0f, 0f, 8f), player.transform, BulletPolarity.Blue);
        yield return null;

        yield return Shoot(BulletPolarity.Blue);

        Assert.AreEqual(40, trooper.Shield.Health.CurrentHealth);
        EnemyBullet reflected = Object.FindFirstObjectByType<EnemyBullet>();
        Assert.IsNotNull(reflected, "a bullet flies back");
        Assert.AreEqual(BulletPolarity.None, reflected.Polarity, "red: the player's own shield can't absorb it");
        Assert.AreEqual(2, reflected.Damage);
    }

    [UnityTest]
    public IEnumerator Shield_OtherColor_WearsTheShieldDown_ThenTheBodyTakesHits()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, -10f));
        ShieldTrooper trooper = CreateTrooper(new Vector3(0f, 0f, 8f), player.transform, BulletPolarity.Blue);
        EnemyHealth body = trooper.GetComponent<EnemyHealth>();
        yield return null;

        yield return Shoot(BulletPolarity.Yellow, 30);
        Assert.AreEqual(10, trooper.Shield.Health.CurrentHealth);
        Assert.AreEqual(40, body.CurrentHealth, "the shield is in the way");

        yield return Shoot(BulletPolarity.Yellow, 30);
        Assert.IsTrue(trooper.Shield.IsBroken);

        yield return Shoot(BulletPolarity.Blue, 5);
        Assert.AreEqual(35, body.CurrentHealth, "broken shield: any color hits the body, nothing reflects");
    }

    [UnityTest]
    public IEnumerator BreakingTheShield_IsNotAKill()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, -10f));
        ShieldTrooper trooper = CreateTrooper(new Vector3(0f, 0f, 8f), player.transform, BulletPolarity.Blue);
        int kills = 0;
        System.Action<EnemyHealth> count = _ => kills++;
        EnemyHealth.OnAnyKilled += count;
        yield return null;

        trooper.Shield.Health.TakeDamage(100);
        EnemyHealth.OnAnyKilled -= count;

        Assert.AreEqual(0, kills);
    }

    [UnityTest]
    public IEnumerator Trooper_ApproachesThePlayer_AndKeepsItsDistance()
    {
        PlayerHealth player = CreatePlayer(Vector3.zero);
        ShieldTrooper trooper = CreateTrooper(new Vector3(0f, 0f, 60f), player.transform, BulletPolarity.Blue, false);
        TestUtil.SetField(trooper, "moveSpeed", 40f);
        TestUtil.SetField(trooper, "keepDistance", 20f);
        trooper.gameObject.SetActive(true);
        yield return new WaitForSeconds(1.5f);

        Vector3 offset = trooper.transform.position - player.transform.position;
        offset.y = 0f;
        Assert.That(offset.magnitude, Is.InRange(17f, 23f));
        Assert.Greater(Vector3.Dot(trooper.transform.forward, -offset.normalized), 0.9f, "faces the player (shield in front)");
    }

#if UNITY_EDITOR
    // 實際 Prefab：移動時上半身舉盾層權重升到 1 (盾穩穩舉在面前、只有腳在走)，停下來就降回 0 (攻擊 / 死亡動畫完整播放)
    [UnityTest]
    public IEnumerator Trooper_Moving_HoldsTheShieldSteady_StoppingReleasesIt()
    {
        PlayerHealth player = CreatePlayer(Vector3.zero);
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/GameAssets/prefab/ShieldTrooper/ShieldTrooper.prefab");
        Assert.IsNotNull(prefab);
        GameObject go = Track(Object.Instantiate(prefab, new Vector3(0f, 0.31f, 60f), Quaternion.identity));
        ShieldTrooper trooper = go.GetComponent<ShieldTrooper>();
        TestUtil.SetField(trooper, "attackInterval", 100f);
        trooper.Initialize(player.transform, BulletPolarity.Blue, 1f, new Vector2(-200f, -200f), new Vector2(200f, 200f));
        go.SetActive(true);
        Animator animator = go.GetComponentInChildren<Animator>();
        int layer = animator.GetLayerIndex("UpperBody");
        Assert.Greater(layer, 0, "the controller has an upper-body layer");

        yield return new WaitForSeconds(0.6f);
        Assert.Greater(animator.GetLayerWeight(layer), 0.95f, "moving: shield held steady");
        Transform shieldBone = FindDeep(go.transform, "Bip001 Prop1");
        Vector3 shieldLocal = go.transform.InverseTransformPoint(shieldBone.position);
        Assert.Less(Mathf.Abs(shieldLocal.x), 1.5f, "shield centered in front of the body, not off to the side");
        Assert.Greater(shieldLocal.z, 3f, "shield in front");

        TestUtil.SetField(trooper, "moveSpeed", 0f);
        TestUtil.SetField(trooper, "orbitSpeed", 0f);
        yield return new WaitForSeconds(0.6f);
        Assert.Less(animator.GetLayerWeight(layer), 0.05f, "stopped: full-body animation again");
    }

    // 實際 Prefab：移動時是側併步 —— 腳沿著盾的方向 (盾兵前後) 跨步，不是朝身體側面擺腿
    [UnityTest]
    public IEnumerator Trooper_Moving_CrabStepsAlongTheShieldAxis()
    {
        PlayerHealth player = CreatePlayer(Vector3.zero);
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/GameAssets/prefab/ShieldTrooper/ShieldTrooper.prefab");
        GameObject go = Track(Object.Instantiate(prefab, new Vector3(0f, 0.31f, 60f), Quaternion.identity));
        ShieldTrooper trooper = go.GetComponent<ShieldTrooper>();
        TestUtil.SetField(trooper, "attackInterval", 100f);
        trooper.Initialize(player.transform, BulletPolarity.Blue, 1f, new Vector2(-200f, -200f), new Vector2(200f, 200f));
        go.SetActive(true);
        Transform foot = FindDeep(go.transform, "Bip001 L Foot");
        yield return new WaitForSeconds(0.5f);

        Vector2 xRange = new Vector2(float.MaxValue, float.MinValue);
        Vector2 zRange = xRange;
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            Vector3 local = go.transform.InverseTransformPoint(foot.position);
            xRange = new Vector2(Mathf.Min(xRange.x, local.x), Mathf.Max(xRange.y, local.x));
            zRange = new Vector2(Mathf.Min(zRange.x, local.z), Mathf.Max(zRange.y, local.z));
            yield return null;
        }

        float sideways = xRange.y - xRange.x;
        float alongShield = zRange.y - zRange.x;
        Assert.Greater(alongShield, 1f, "the foot steps");
        Assert.Greater(alongShield, sideways * 2f, $"steps along the shield axis (z {alongShield:F2}) not sideways (x {sideways:F2})");
    }

    // 實際 Prefab：反彈的子彈沿用砲台的子彈 (SM05 彈體 + 光暈 + 光源)，顏色是紅色
    [UnityTest]
    public IEnumerator Trooper_ReflectedBullet_IsTheTurretBulletInRed()
    {
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/GameAssets/prefab/ShieldTrooper/ShieldTrooper.prefab");
        EnergyShield shield = prefab.GetComponentInChildren<EnergyShield>(true);
        GameObject bulletPrefab = (GameObject)typeof(EnergyShield)
            .GetField("reflectedBulletPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(shield);
        Assert.IsNotNull(FindDeep(bulletPrefab.transform, "SM_Bullet_05"), "turret bullet model");

        GameObject bullet = Track(Object.Instantiate(bulletPrefab));
        bullet.GetComponent<EnemyBullet>().Launch(Vector3.forward, 10f, BulletPolarity.None, 2, null);
        yield return null;

        Color body = FindDeep(bullet.transform, "SM_Bullet_05").GetComponent<Renderer>().sharedMaterial.GetColor("_BaseColor");
        Color glow = bullet.GetComponentInChildren<ParticleSystem>().main.startColor.color;
        Color light = bullet.GetComponentInChildren<Light>(true).color;
        foreach (Color c in new[] { body, glow, light })
        {
            Assert.Greater(c.r, 0.8f, $"red: {c}");
            Assert.Less(c.g, 0.3f, $"red: {c}");
            Assert.Less(c.b, 0.3f, $"red: {c}");
        }
    }

    // 實際 Prefab：能量盾有厚度，背面貼著實體盾 (頂盾姿勢) 的正面，不會往前凸出去
    [UnityTest]
    public IEnumerator Trooper_EnergyShield_IsThickAndSitsOnThePhysicalShield()
    {
        GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/STG game/GameAssets/prefab/ShieldTrooper/ShieldTrooper.prefab");
        GameObject go = Track(Object.Instantiate(prefab, new Vector3(0f, 0.31f, 300f), Quaternion.identity));
        go.SetActive(true);
        yield return new WaitForSeconds(0.3f);

        SkinnedMeshRenderer skin = go.GetComponentInChildren<SkinnedMeshRenderer>();
        Mesh baked = new Mesh();
        skin.BakeMesh(baked, true);
        Vector3[] vertices = baked.vertices;
        BoneWeight[] weights = skin.sharedMesh.boneWeights;
        float shieldFront = float.MinValue;
        for (int i = 0; i < vertices.Length; i++)
        {
            if (weights[i].weight0 < 0.5f || skin.bones[weights[i].boneIndex0].name != "Bip001 Prop1") continue;

            shieldFront = Mathf.Max(shieldFront, go.transform.InverseTransformPoint(skin.transform.TransformPoint(vertices[i])).z);
        }

        Object.Destroy(baked);
        Bounds panel = go.GetComponent<ShieldTrooper>().Shield.GetComponentInChildren<MeshRenderer>().bounds;
        float back = go.transform.InverseTransformPoint(panel.center).z - panel.extents.z;
        Assert.GreaterOrEqual(panel.size.z, 0.5f, "thick, not a sheet of paper");
        Assert.That(back - shieldFront, Is.InRange(-0.3f, 0.3f), $"back face {back:F2} sits on the physical shield front {shieldFront:F2}");
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name) return t;
        }

        return null;
    }
#endif

    // 繞圈時撞到場地邊界 (空氣牆)：不會卡住，沿著牆繼續繞
    [UnityTest]
    public IEnumerator Trooper_HittingTheArenaWall_SlidesAlongIt()
    {
        // 玩家在下緣牆上；盾兵也在下緣，往玩家的方向 = +X，逆時針繞圈的切線 = -Z 正好撞牆
        PlayerHealth player = CreatePlayer(new Vector3(-20f, 0f, 0f));
        ShieldTrooper trooper = CreateTrooper(new Vector3(-60f, 0f, 0f), player.transform, BulletPolarity.Blue, false);
        trooper.Initialize(player.transform, BulletPolarity.Blue, 1f, new Vector2(-100f, 0f), new Vector2(0f, 80f));
        TestUtil.SetField(trooper, "keepDistance", 40f);
        TestUtil.SetField(trooper, "orbitSpeed", 10f);
        trooper.gameObject.SetActive(true);
        Vector3 start = trooper.transform.position;
        yield return new WaitForSeconds(0.5f);

        Vector3 moved = trooper.transform.position - start;
        Assert.Greater(moved.magnitude, 2f, "keeps moving along the wall at about orbit speed");
        Assert.GreaterOrEqual(trooper.transform.position.z, -0.01f, "never leaves the arena");
    }

    [UnityTest]
    public IEnumerator Trooper_ShotgunHitsThePlayerInsideTheCone()
    {
        PlayerHealth player = CreatePlayer(Vector3.zero);
        ShieldTrooper trooper = CreateTrooper(new Vector3(0f, 0f, 20f), player.transform, BulletPolarity.Blue, false);
        TestUtil.SetField(trooper, "attackInterval", 0.2f);
        TestUtil.SetField(trooper, "warningTime", 0.1f);
        trooper.gameObject.SetActive(true);
        yield return new WaitForSeconds(0.45f);

        Assert.AreEqual(18, player.CurrentHealth);
    }

    // 方向在警示開始時鎖定：警示期間跑出扇形就打不到
    [UnityTest]
    public IEnumerator Trooper_PlayerLeavesTheConeDuringTheWarning_Misses()
    {
        PlayerHealth player = CreatePlayer(Vector3.zero);
        ShieldTrooper trooper = CreateTrooper(new Vector3(0f, 0f, 20f), player.transform, BulletPolarity.Blue, false);
        TestUtil.SetField(trooper, "attackInterval", 0.2f);
        TestUtil.SetField(trooper, "warningTime", 0.3f);
        trooper.gameObject.SetActive(true);
        float end = Time.time + 1f;
        while (!trooper.IsWarning && Time.time < end) yield return null;
        Assert.IsTrue(trooper.IsWarning);

        player.transform.position = new Vector3(20f, 0f, 20f);
        yield return new WaitForSeconds(0.35f);

        Assert.AreEqual(20, player.CurrentHealth);
    }

    // ---- 生成 ----

    private ShieldTrooperSpawner CreateSpawner(float chance, Transform player)
    {
        ShieldTrooper template = CreateTrooper(Vector3.zero, player, BulletPolarity.Blue, false);
        GameObject go = Track(new GameObject("Spawner"));
        go.SetActive(false);
        ShieldTrooperSpawner spawner = go.AddComponent<ShieldTrooperSpawner>();
        TestUtil.SetField(spawner, "trooperPrefab", template.gameObject);
        TestUtil.SetField(spawner, "spawnChance", chance);
        TestUtil.SetField(spawner, "spawnTimeRange", new Vector2(0.1f, 0.1f));
        TestUtil.SetField(spawner, "areaMin", new Vector2(-100f, 0f));
        TestUtil.SetField(spawner, "areaMax", new Vector2(0f, 80f));
        TestUtil.SetField(spawner, "player", player);
        go.SetActive(true);
        return spawner;
    }

    private static List<ShieldTrooper> ActiveTroopers()
    {
        var list = new List<ShieldTrooper>();
        foreach (ShieldTrooper trooper in Object.FindObjectsByType<ShieldTrooper>(FindObjectsSortMode.None)) list.Add(trooper);
        return list;
    }

    [UnityTest]
    public IEnumerator Spawner_SpawnsABlueAndAYellowTrooper_OnOppositeSides()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0f, 40f));
        CreateSpawner(1f, player.transform);
        yield return null;
        Assert.AreEqual(0, ActiveTroopers().Count, "waits for the random time");

        yield return new WaitForSeconds(0.2f);
        List<ShieldTrooper> troopers = ActiveTroopers();
        Assert.AreEqual(2, troopers.Count);
        Assert.AreNotEqual(troopers[0].Shield.Polarity, troopers[1].Shield.Polarity, "one blue, one yellow");
        Assert.AreEqual(troopers[0].OrbitSign, troopers[1].OrbitSign, "same direction: they stay on opposite sides and never overlap");
        Vector3 sum = troopers[0].transform.position + troopers[1].transform.position;
        Assert.AreEqual(-100f, sum.x, 0.5f, "mirrored through the arena center");
        Assert.AreEqual(80f, sum.z, 0.5f);
    }

    [UnityTest]
    public IEnumerator Spawner_ZeroChance_SpawnsNothing()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0f, 40f));
        CreateSpawner(0f, player.transform);
        yield return new WaitForSeconds(0.3f);

        Assert.AreEqual(0, ActiveTroopers().Count);
    }

    [UnityTest]
    public IEnumerator Spawner_BossPhase_RemovesTheTroopers()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0f, 40f));
        ShieldTrooperSpawner spawner = CreateSpawner(1f, player.transform);
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(2, ActiveTroopers().Count);

        spawner.OnCombatPhaseChanged(CombatPhase.Boss);
        yield return null;

        Assert.AreEqual(0, ActiveTroopers().Count);
    }
}
