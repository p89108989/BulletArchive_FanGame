using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 盾兵 (使用者 2026-12-08)：能量盾破掉的音效換成 SE_Electric_04；
// 被打倒後掉的無人機次數道具改用醫療箱模型，紅色部分換成藍色 (和真的補血醫療箱區分)
public class ShieldTrooperDropTests
{
    private const string TrooperPath = "Assets/STG game/GameAssets/prefab/ShieldTrooper/ShieldTrooper.prefab";
    private const string PickupPath = "Assets/STG game/GameAssets/prefab/DroneStrike/DroneChargePickup.prefab";
    private const string HealPackPath = "Assets/STG game/GameAssets/prefab/HealPack/HealPack.prefab";
    private const string HealPackModelPath = "Assets/STG game/GameAssets/model/NP0075_鷲見セリナ/bundles/Assets/_MX/3DObject/Serina_Original_Healpack/Serina_Original_Healpack.glb";

    [Test]
    public void ShieldBreak_PlaysElectric04()
    {
        GameObject trooper = AssetDatabase.LoadAssetAtPath<GameObject>(TrooperPath);
        Assert.IsNotNull(trooper);
        EnergyShield shield = trooper.GetComponentInChildren<EnergyShield>(true);
        Assert.IsNotNull(shield);
        Object clip = new SerializedObject(shield.GetComponent<EnemyHealth>()).FindProperty("deathSound.clip").objectReferenceValue;
        Assert.IsNotNull(clip);
        Assert.AreEqual("SE_Electric_04", clip.name);
    }

    // 撿東西都不出聲 (使用者 2026-12-09：移除所有撿到東西的音效)
    [Test]
    public void Pickups_HaveNoSound()
    {
        foreach (System.Type type in new[] { typeof(HealPack), typeof(DroneChargePickup), typeof(EnergyBox) })
        {
            Assert.IsNull(type.GetField("pickupSound", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), type.Name);
        }
    }

    [Test]
    public void DroneChargePickup_IsABlueHealPack()
    {
        GameObject pickup = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath);
        Assert.IsNotNull(pickup);
        Mesh healPackMesh = AssetDatabase.LoadAssetAtPath<Mesh>(HealPackModelPath);
        Assert.IsNotNull(healPackMesh);

        MeshFilter[] filters = pickup.GetComponentsInChildren<MeshFilter>(true);
        MeshFilter box = System.Array.Find(filters, f => f.sharedMesh == healPackMesh);
        Assert.IsNotNull(box, "heal pack model");

        Texture2D map = (Texture2D)box.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap");
        Assert.IsNotNull(map);
        Texture2D pixels = new Texture2D(2, 2);
        try
        {
            Assert.IsTrue(pixels.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(map))));
            // 原本的紅色格子在左上角 (PNG 的第一列)
            Color cross = pixels.GetPixel(0, pixels.height - 1);
            Assert.Greater(cross.b, cross.r + 0.3f, "red part is blue now");
        }
        finally
        {
            Object.DestroyImmediate(pixels);
        }
    }
}
