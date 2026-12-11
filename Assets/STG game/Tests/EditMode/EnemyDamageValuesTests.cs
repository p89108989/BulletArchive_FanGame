using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 使用者 2026-12-11：玩家回血手段太多、太簡單 → 所有敵方單位的基礎傷害各 +1 (特殊機制的傷害不變)
public class EnemyDamageValuesTests
{
    private const string Prefabs = "Assets/STG game/resources/prefab/";

    private static void AssertDamage<T>(string path, string field, int expected) where T : Component
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + path);
        Assert.IsNotNull(prefab, path);
        T component = prefab.GetComponentInChildren<T>(true);
        Assert.IsNotNull(component, typeof(T).Name + " on " + path);
        Assert.AreEqual(expected, new SerializedObject(component).FindProperty(field).intValue, path + " " + typeof(T).Name + "." + field);
    }

    [Test]
    public void Bullets_AndGroundStrikes_DealOneMore()
    {
        AssertDamage<EnemyBullet>("EnemyBullet_Round.prefab", "damage", 2);
        AssertDamage<EnemyBullet>("EnemyBullet_SM05.prefab", "damage", 2);
        AssertDamage<EnemyBullet>("Peroro_LaserBolt.prefab", "damage", 2);
        AssertDamage<EnemyBullet>("ShieldTrooper/ShieldTrooper_ReflectedBullet.prefab", "damage", 2);
        AssertDamage<AreaStrike>("AreaStrike.prefab", "damage", 2);
        AssertDamage<AreaStrike>("AreaStrike_Dust.prefab", "damage", 2);
        AssertDamage<TankCharge>("Tank.prefab", "damage", 2);
        AssertDamage<ShieldTrooper>("ShieldTrooper/ShieldTrooper.prefab", "damage", 3);
        AssertDamage<EnergyShield>("ShieldTrooper/ShieldTrooper.prefab", "reflectDamage", 3);
    }

    [Test]
    public void BossAttacks_DealOneMore()
    {
        AssertDamage<BossLaserAttack>("Boss_Perorozilla.prefab", "damage", 3);
        AssertDamage<BinahLaneBeamAttack>("Boss_Binah.prefab", "damage", 3);
        AssertDamage<BinahDragonCharge>("Boss_Binah.prefab", "damage", 5);
        AssertDamage<BinahTail>("BinahFX/Binah_Tail.prefab", "damage", 3);
        AssertDamage<GroundFireZone>("BinahFX/Binah_FireZone.prefab", "damage", 2);
        AssertDamage<BossLineShooter>("Boss_HoverCraft.prefab", "damage", 3);
        AssertDamage<BossLineShooter>("Boss_HoverShip.prefab", "damage", 3);
        AssertDamage<HoverShipMortar>("Boss_HoverShip.prefab", "damage", 3);
        AssertDamage<HoverShipRingMissiles>("Boss_HoverShip.prefab", "damage", 4);
        AssertDamage<HoverShipGuidedAttack>("Boss_HoverShip.prefab", "contactDamage", 4);
        AssertDamage<HoverShipElectricNet>("HoverCraft/HoverShip_ElectricNet.prefab", "damagePerTick", 2);
        AssertDamage<GroundFireZone>("HoverCraft/HoverShip_FireCircle.prefab", "damage", 2);
        for (int i = 1; i <= 5; i++) AssertDamage<GuidedMissile>("HoverCraft/HoverShip_GuidedMissile_0" + i + ".prefab", "damage", 3);
    }

    // 特殊機制不加：Binah 光炮、Perorozilla 吞雞、Wakamo 炸彈
    [Test]
    public void Mechanics_KeepTheirDamage()
    {
        AssertDamage<BinahCannonMechanic>("Boss_Binah.prefab", "cannonDamage", 15);
        AssertDamage<BossAbsorbAttack>("Boss_Perorozilla.prefab", "playerAbsorbDamage", 15);
        AssertDamage<HoverOverflowMechanic>("Boss_HoverCraft.prefab", "bombDamage", 10);
    }

    // 使用者 2026-12-11：受傷後的無敵時間 1 秒 → 0.5 秒
    [Test]
    public void BattlePlayer_InvincibilityIsHalfASecond()
    {
        const string scenePath = "Assets/STG game/Scenes/mian game.unity";
        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            PlayerHealth health = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                health = root.GetComponentInChildren<PlayerHealth>(true);
                if (health != null) break;
            }
            Assert.IsNotNull(health);
            Assert.AreEqual(0.5f, health.InvincibilityDuration, 0.0001f);
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
