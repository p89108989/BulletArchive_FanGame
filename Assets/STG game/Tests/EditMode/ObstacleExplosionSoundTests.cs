using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 使用者 2026-12-11：HoverCraft 共用的 SFX_Obstacles 爆炸音效也套到其他 Boss / 小怪
public class ObstacleExplosionSoundTests
{
    private const string PrefabFolder = "Assets/STG game/GameAssets/prefab/";

    private static GameObject Load(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
        Assert.IsNotNull(prefab, name);
        return prefab;
    }

    private static string ClipName(Object component, string field)
    {
        Assert.IsNotNull(component);
        Object clip = new SerializedObject(component).FindProperty(field + ".clip").objectReferenceValue;
        return clip != null ? clip.name : null;
    }

    [Test]
    public void Perorozilla_StonesLandWithACrashingRock()
    {
        Assert.AreEqual("SFX_Obstacles_prop_Desert_Rock4", ClipName(Load("Boss_Perorozilla").GetComponent<BossDebrisAttack>(), "landSound"));
    }

    [Test]
    public void Binah_DebrisAndDragonCharge_UseHeavierExplosions()
    {
        GameObject binah = Load("Boss_Binah");
        Assert.AreEqual("SFX_Obstacles_Explosion_M_03", ClipName(binah.GetComponent<BossDebrisAttack>(), "landSound"));
        Assert.AreEqual("SFX_Obstacles_Explosion_M_02", ClipName(binah.GetComponent<BinahDragonCharge>(), "chargeSound"));
    }

    [Test]
    public void ChickenShield_BreaksWithAnElectronicExplosion()
    {
        Assert.AreEqual("SFX_Obstacles_prop_Electronic_Explosion_03", ClipName(Load("Peroro_Minion").GetComponent<ColorShield>(), "breakSound"));
    }

    [Test]
    public void ShieldTrooperDroid_DiesWithAnElectronicExplosion()
    {
        Assert.AreEqual("SFX_Obstacles_prop_Electronic_Explosion_03", ClipName(Load("ShieldTrooper/ShieldTrooper").GetComponent<EnemyHealth>(), "deathSound"));
    }

    [Test]
    public void EndlessTurret_DiesWithASmallExplosion()
    {
        Assert.AreEqual("SFX_Obstacles_Explosion_S_02", ClipName(Load("EnemyTurret").GetComponent<EnemyHealth>(), "deathSound"));
    }
}
