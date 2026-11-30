using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 戰鬥場景的護盾是貼著角色外框的發光外皮：藍 / 黃護盾物件底下是複製角色身體的蒙皮網格 (共用同一副骨架，跟著動作走)，
// 使用 STG/ShieldRim 材質；不再有原本的大球，也不再有以大球為準的子彈判定 (改回用身體判定)
public class ShieldRimSceneTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    private Scene scene;
    private bool wasOpen;

    [SetUp]
    public void SetUp()
    {
        scene = SceneManager.GetSceneByPath(ScenePath);
        wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
    }

    [TearDown]
    public void TearDown()
    {
        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    private PlayerPolarity FindPlayer()
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            PlayerPolarity found = root.GetComponentInChildren<PlayerPolarity>(true);
            if (found != null) return found;
        }

        return null;
    }

    [TestCase("blueShield")]
    [TestCase("yellowShield")]
    public void Shield_IsARimSkinOnTheBody(string field)
    {
        PlayerPolarity player = FindPlayer();
        GameObject shield = (GameObject)typeof(PlayerPolarity)
            .GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .GetValue(player);

        Assert.IsNull(shield.GetComponent<MeshRenderer>(), "the old sphere is gone");
        SkinnedMeshRenderer[] rims = shield.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Assert.That(rims.Length, Is.GreaterThan(0));

        SkinnedMeshRenderer body = null;
        foreach (SkinnedMeshRenderer renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.name == "CH0331_Body") body = renderer;
        }

        bool coversBody = false;
        foreach (SkinnedMeshRenderer rim in rims)
        {
            foreach (Material material in rim.sharedMaterials) Assert.AreEqual("STG/ShieldRim", material.shader.name);
            if (rim.sharedMesh == body.sharedMesh && rim.rootBone == body.rootBone && rim.bones.Length == body.bones.Length) coversBody = true;
        }

        Assert.IsTrue(coversBody, "a copy of the body mesh driven by the same skeleton");
    }

    [Test]
    public void BulletHits_UseTheBodyAgain()
    {
        PlayerPolarity player = FindPlayer();

        Assert.IsNull(player.transform.Find("ShieldHitbox"));
    }
}
