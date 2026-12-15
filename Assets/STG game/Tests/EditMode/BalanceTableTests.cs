using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 數值平衡表 (使用者 2026-12-15)：把散在 prefab / 場景 / 設定檔上的平衡數值集中列出、可直接修改、可匯出匯入 CSV
public class BalanceTableTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void Cleanup()
    {
        foreach (GameObject go in created) if (go != null) Object.DestroyImmediate(go);
        created.Clear();
    }

    private GameObject Make(string name, Transform parent = null)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent);
        else created.Add(go);
        return go;
    }

    [TestCase("PlayerMovement", BalanceCategory.Player)]
    [TestCase("WeaponAim", BalanceCategory.Player)]
    [TestCase("CharacterProfile", BalanceCategory.Player)]
    [TestCase("BinahTail", BalanceCategory.Boss)]
    [TestCase("HoverShipMortar", BalanceCategory.Boss)]
    [TestCase("BossProfile", BalanceCategory.Boss)]
    [TestCase("PeroroMinion", BalanceCategory.Boss)]
    [TestCase("EnemyHealth", BalanceCategory.Enemy)]
    [TestCase("ShieldTrooper", BalanceCategory.Enemy)]
    [TestCase("EndlessTurretMortar", BalanceCategory.Enemy)]
    [TestCase("HealPackDrop", BalanceCategory.Item)]
    [TestCase("BuffPickup", BalanceCategory.Item)]
    [TestCase("EnergyBox", BalanceCategory.Item)]
    [TestCase("EnemyHitFlash", BalanceCategory.Cosmetic)]
    [TestCase("FxBeamDrop", BalanceCategory.Cosmetic)]
    [TestCase("SkillCutIn", BalanceCategory.Cosmetic)]
    [TestCase("CharacterMouthController", BalanceCategory.Cosmetic)]
    [TestCase("TutorialDirector", BalanceCategory.Cosmetic)]
    [TestCase("RotorSpin", BalanceCategory.Cosmetic)]
    [TestCase("PulseAlpha", BalanceCategory.Cosmetic)]
    [TestCase("WaterRipple", BalanceCategory.Cosmetic)]
    [TestCase("HoverMechanicHud", BalanceCategory.Cosmetic)]
    [TestCase("WakamoQCastVfx", BalanceCategory.Cosmetic)]
    [TestCase("EnemyHealthBarUI", BalanceCategory.Cosmetic)]
    [TestCase("PlayerFullBurst", BalanceCategory.Player)]
    [TestCase("HoverShipMissileBarrage", BalanceCategory.Boss)]
    public void Categorize_ByComponentName(string typeName, BalanceCategory expected)
    {
        Assert.AreEqual(expected, BalanceCategorizer.Categorize(typeName));
    }

    [TestCase("hurtSound.volume", true)]
    [TestCase("deathSound.pitch", true)]
    [TestCase("shakeStrength", true)]
    [TestCase("maxHealth", false)]
    [TestCase("fireInterval", false)]
    public void CosmeticFields_AreRecognised(string propertyPath, bool expected)
    {
        Assert.AreEqual(expected, BalanceCategorizer.IsCosmeticField(propertyPath));
    }

    [Test]
    public void ScanGameObject_ListsEnemyMaxHealth_WithLabelTooltipAndPath()
    {
        GameObject root = Make("Turret");
        Make("Body", root.transform).AddComponent<EnemyHealth>();

        List<BalanceEntry> entries = BalanceScanner.ScanGameObject(root, "Assets/Test.prefab", false);

        BalanceEntry hp = entries.Find(e => e.PropertyPath == "maxHealth");
        Assert.IsNotNull(hp, "maxHealth is listed");
        Assert.AreEqual(BalanceCategory.Enemy, hp.Category);
        Assert.AreEqual("Turret/Body", hp.ObjectPath);
        Assert.AreEqual("EnemyHealth", hp.ComponentName);
        Assert.AreEqual("Max Health", hp.Label);
        Assert.AreEqual("最大血量", hp.Tooltip);
        Assert.IsTrue(hp.IsInteger);
        Assert.AreEqual(100.0, hp.GetValue());
        Assert.IsFalse(entries.Exists(e => e.PropertyPath.StartsWith("hurtSound")), "sound settings are not balance values");
    }

    [Test]
    public void ScanGameObject_IncludeAll_AlsoListsCosmeticFields()
    {
        GameObject root = Make("Turret");
        root.AddComponent<EnemyHealth>();

        List<BalanceEntry> entries = BalanceScanner.ScanGameObject(root, "Assets/Test.prefab", true);

        Assert.IsTrue(entries.Exists(e => e.PropertyPath == "hurtSound.volume"));
    }

    [Test]
    public void SetValue_WritesBackToTheComponent()
    {
        GameObject root = Make("Turret");
        EnemyHealth health = root.AddComponent<EnemyHealth>();
        BalanceEntry hp = BalanceScanner.ScanGameObject(root, "Assets/Test.prefab", false).Find(e => e.PropertyPath == "maxHealth");

        hp.SetValue(250);

        Assert.AreEqual(250, health.MaxHealth);
        Assert.AreEqual(250.0, hp.GetValue());
    }

    [Test]
    public void DuplicateComponents_GetDistinctKeys()
    {
        GameObject root = Make("Turret");
        root.AddComponent<EnemyHealth>();
        root.AddComponent<EnemyHealth>();

        List<BalanceEntry> hp = BalanceScanner.ScanGameObject(root, "Assets/Test.prefab", false).FindAll(e => e.PropertyPath == "maxHealth");

        Assert.AreEqual(2, hp.Count);
        Assert.AreEqual("EnemyHealth", hp[0].ComponentName);
        Assert.AreEqual("EnemyHealth#1", hp[1].ComponentName);
        Assert.AreNotEqual(hp[0].Key, hp[1].Key);
    }

    [Test]
    public void Csv_LineRoundTrip_KeepsCommasQuotesAndNewlines()
    {
        var fields = new List<string> { "plain", "a,b", "say \"hi\"", "line1\nline2", "" };

        List<List<string>> rows = BalanceCsv.ParseRows(BalanceCsv.ToCsvLine(fields) + "\n" + BalanceCsv.ToCsvLine(fields));

        Assert.AreEqual(2, rows.Count);
        CollectionAssert.AreEqual(fields, rows[0]);
        CollectionAssert.AreEqual(fields, rows[1]);
    }

    [Test]
    public void Csv_WriteThenRead_ReturnsTheCurrentValues()
    {
        GameObject root = Make("Turret");
        root.AddComponent<EnemyHealth>();
        List<BalanceEntry> entries = BalanceScanner.ScanGameObject(root, "Assets/Test.prefab", false);

        Dictionary<string, string> values = BalanceCsv.ReadValues(BalanceCsv.Write(entries));

        BalanceEntry hp = entries.Find(e => e.PropertyPath == "maxHealth");
        Assert.AreEqual("100", values[hp.Key]);
    }

    [Test]
    public void Csv_Apply_UpdatesMatchingEntriesAndReportsUnknownKeys()
    {
        GameObject root = Make("Turret");
        EnemyHealth health = root.AddComponent<EnemyHealth>();
        List<BalanceEntry> entries = BalanceScanner.ScanGameObject(root, "Assets/Test.prefab", false);
        BalanceEntry hp = entries.Find(e => e.PropertyPath == "maxHealth");
        var values = new Dictionary<string, string> { { hp.Key, "321" }, { "bogus|key", "5" } };
        var unmatched = new List<string>();

        int changed = BalanceCsv.Apply(entries, values, unmatched);

        Assert.AreEqual(1, changed);
        Assert.AreEqual(321, health.MaxHealth);
        CollectionAssert.AreEqual(new[] { "bogus|key" }, unmatched);
    }

    [Test]
    public void RealTurretPrefab_ListsItsHealth()
    {
        const string path = "Assets/STG game/GameAssets/prefab/EnemyTurret.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab);

        List<BalanceEntry> entries = BalanceScanner.ScanGameObject(prefab, path, false);

        BalanceEntry hp = entries.Find(e => e.ComponentName == "EnemyHealth" && e.PropertyPath == "maxHealth");
        Assert.IsNotNull(hp);
        Assert.AreEqual(BalanceCategory.Enemy, hp.Category);
        Assert.Greater(hp.GetValue(), 0.0);
    }
}
