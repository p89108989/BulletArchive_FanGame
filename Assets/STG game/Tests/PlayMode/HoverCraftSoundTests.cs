using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// HoverCraft 音效 (使用者 2026-12-11)：砲台發射 Poof、ex01 蓄力 / 電網嗡嗡聲、ex02 開艙 / 爆炸、
// 誘導裝置出現後警報一直響到機制結束 (被飛彈打中就停)、爆炸類用 SFX_Obstacles 系列
public class HoverCraftSoundTests
{
    private readonly List<GameObject> created = new List<GameObject>();
    private readonly List<AudioClip> played = new List<AudioClip>();

    [SetUp]
    public void SetUp()
    {
        played.Clear();
        GameAudio.OnSfxPlayed += Record;
    }

    [TearDown]
    public void TearDown()
    {
        GameAudio.OnSfxPlayed -= Record;
        foreach (GameObject go in created)
        {
            if (go != null) Object.Destroy(go);
        }
        created.Clear();
        foreach (HoverShipElectricNet net in Object.FindObjectsByType<HoverShipElectricNet>(FindObjectsSortMode.None)) Object.Destroy(net.gameObject);
        foreach (EnemyHealth node in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) Object.Destroy(node.gameObject);
    }

    private void Record(AudioClip clip) => played.Add(clip);

    private int Count(AudioClip clip) => played.FindAll(c => c == clip).Count;

    private static AudioClip Clip(string name) => AudioClip.Create(name, 441, 1, 44100, false);

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    private PlayerHealth CreatePlayer(Vector3 position)
    {
        GameObject player = Track(new GameObject("Player"));
        player.SetActive(false);
        player.transform.position = position;
        PlayerHealth health = player.AddComponent<PlayerHealth>();
        TestUtil.SetField(health, "maxHealth", 30);
        TestUtil.SetField(health, "invincibilityDuration", 0f);
        player.AddComponent<PlayerStatModifiers>();
        player.SetActive(true);
        return health;
    }

    [UnityTest]
    public IEnumerator Mortar_PoofsOnEveryShell_AndExplodesWhereItLands()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 60f));
        HoverShipMortar mortar = Track(new GameObject("Ship")).AddComponent<HoverShipMortar>();
        TestUtil.SetField(mortar, "shellCount", 3);
        TestUtil.SetField(mortar, "shellInterval", 0.05f);
        TestUtil.SetField(mortar, "flightTime", 0.2f);
        AudioClip poof = Clip("Poof");
        AudioClip boom = Clip("Boom");
        TestUtil.SetField(mortar, "launchSound", new SoundEffect(poof, 1f));
        TestUtil.SetField(mortar, "landSound", new SoundEffect(boom, 1f));

        yield return null;
        IEnumerator fire = mortar.Fire(player);
        fire.MoveNext();
        Assert.AreEqual(1, Count(poof), "the first shell leaves the gun");
        Assert.AreEqual(0, Count(boom));
        while (fire.MoveNext()) yield return fire.Current;

        Assert.AreEqual(3, Count(poof));
        Assert.AreEqual(3, Count(boom), "every shell explodes on landing");
    }

    [UnityTest]
    public IEnumerator EmpOrbs_ChargeCrackles_ThenEachOrbPoofs_AndTheNetHumsUntilItIsGone()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 60f));
        GameObject nodeTemplate = Track(new GameObject("Node"));
        nodeTemplate.SetActive(false);
        nodeTemplate.AddComponent<EnemyHealth>();
        GameObject netTemplate = Track(new GameObject("Net"));
        netTemplate.SetActive(false);
        HoverShipElectricNet netPrefab = netTemplate.AddComponent<HoverShipElectricNet>();
        TestUtil.SetField(netPrefab, "duration", 0.4f);
        LoopingSound hum = netTemplate.AddComponent<LoopingSound>();
        TestUtil.SetField(hum, "clip", Clip("Hum"));
        TestUtil.SetField(netPrefab, "hum", hum);

        HoverShipEmpOrbs orbs = Track(new GameObject("Ship")).AddComponent<HoverShipEmpOrbs>();
        TestUtil.SetField(orbs, "nodePrefab", nodeTemplate.GetComponent<EnemyHealth>());
        TestUtil.SetField(orbs, "netPrefab", netPrefab);
        TestUtil.SetField(orbs, "chargeTime", 0.2f);
        TestUtil.SetField(orbs, "orbInterval", 0f);
        TestUtil.SetField(orbs, "flightTime", 0.1f);
        AudioClip charge = Clip("Charge");
        AudioClip poof = Clip("Poof");
        TestUtil.SetField(orbs, "chargeSound", new SoundEffect(charge, 1f));
        TestUtil.SetField(orbs, "launchSound", new SoundEffect(poof, 1f));

        bool done = false;
        orbs.StartCoroutine(Run(orbs.Fire(player), () => done = true));
        yield return null;
        Assert.AreEqual(1, Count(charge), "charging crackles");
        Assert.AreEqual(0, Count(poof), "nothing fired while charging");
        while (!done) yield return null;
        Assert.AreEqual(8, Count(poof), "one poof per orb");

        HoverShipElectricNet net = Object.FindAnyObjectByType<HoverShipElectricNet>();
        Assert.IsTrue(net.GetComponent<LoopingSound>().IsPlaying, "the net hums while it is up");
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(net == null, "gone, and its hum with it");
    }

    [UnityTest]
    public IEnumerator ElectricNet_ABrokenNodeMakesAnElectronicExplosion()
    {
        PlayerHealth player = CreatePlayer(Vector3.zero);
        HoverShipElectricNet net = Track(new GameObject("Net")).AddComponent<HoverShipElectricNet>();
        AudioClip pop = Clip("Pop");
        TestUtil.SetField(net, "breakSound", new SoundEffect(pop, 1f));
        EnemyHealth[] nodes = new EnemyHealth[3];
        for (int i = 0; i < nodes.Length; i++)
        {
            nodes[i] = Track(new GameObject("Node" + i)).AddComponent<EnemyHealth>();
            nodes[i].transform.position = new Vector3(10f * i, 0f, 10f);
        }
        net.Begin(nodes, player);
        yield return null;

        nodes[1].TakeDamage(9999);
        Assert.AreEqual(1, Count(pop));
    }

    [UnityTest]
    public IEnumerator RingMissiles_EachRingExplodesWithANitroBlast()
    {
        PlayerHealth player = CreatePlayer(new Vector3(-50f, 0.31f, 40f));
        HoverShipRingMissiles missiles = Track(new GameObject("Ship")).AddComponent<HoverShipRingMissiles>();
        TestUtil.SetField(missiles, "centre", new Vector3(-50f, 0.31f, 40f));
        TestUtil.SetField(missiles, "launchDelay", 0f);
        TestUtil.SetField(missiles, "warningTime", 0.1f);
        TestUtil.SetField(missiles, "gapBetween", 0.05f);
        AudioClip blast = Clip("Blast");
        TestUtil.SetField(missiles, "explosionSound", new SoundEffect(blast, 1f));

        yield return missiles.Fire(player, player.GetComponent<PlayerStatModifiers>());
        Assert.AreEqual(2, Count(blast), "inner, then outer");
    }

    [UnityTest]
    public IEnumerator MissileBay_EachDoorBlowsOpenWithANitroBlast()
    {
        GameObject ship = Track(new GameObject("Ship"));
        Transform right = new GameObject("BayR").transform;
        right.SetParent(ship.transform, false);
        Transform left = new GameObject("BayL").transform;
        left.SetParent(ship.transform, false);
        HoverShipMissileBay bay = ship.AddComponent<HoverShipMissileBay>();
        TestUtil.SetField(bay, "bays", new[] { right, left });
        TestUtil.SetField(bay, "openTimes", new[] { 0.05f, 0.25f });
        TestUtil.SetField(bay, "riseTime", 0.05f);
        TestUtil.SetField(bay, "holdTime", 0.05f);
        TestUtil.SetField(bay, "launchTime", 0.1f);
        AudioClip open = Clip("Open");
        TestUtil.SetField(bay, "openSound", new SoundEffect(open, 1f));

        bay.StartCoroutine(bay.Play());
        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(1, Count(open), "the first door");
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(2, Count(open), "then the second");
    }

    [UnityTest]
    public IEnumerator GuidedMissile_ExplodesWithASound()
    {
        PlayerHealth player = CreatePlayer(new Vector3(0f, 0f, 3f));
        GameObject missileObject = Track(new GameObject("Missile"));
        missileObject.SetActive(false);
        GuidedMissile missile = missileObject.AddComponent<GuidedMissile>();
        AudioClip boom = Clip("Boom");
        TestUtil.SetField(missile, "explosionSound", new SoundEffect(boom, 1f));
        missileObject.SetActive(true);
        missile.Launch(player, Vector3.zero, 0f, null);

        float deadline = Time.time + 2f;
        while (missile != null && Time.time < deadline) yield return null;
        Assert.AreEqual(1, Count(boom));
    }

    private static IEnumerator Run(IEnumerator routine, System.Action finished)
    {
        yield return routine;
        finished();
    }
}
