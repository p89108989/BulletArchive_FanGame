using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 角色腳下的面向光圈：平貼地面的圓圈，面向那一側多一個尖角；
// 掛在玩家根物件底下跟著轉身，使用 STG/FacingRing 與 PlayerFacingRing 依護盾顏色變色並顯示衝刺冷卻倒數
public class FacingRingTests
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";

    [Test]
    public void Player_HasAFlatShieldRing_PointingTheWayItFaces_WithCooldownSupport()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            PlayerLaser player = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<PlayerLaser>(true);
            }

            Assert.IsNotNull(player);
            Transform ring = player.transform.Find("FacingRing");
            Assert.IsNotNull(ring, "direct child of the player: turns with it");

            Assert.Greater(Vector3.Dot(-ring.forward, Vector3.up), 0.99f, "lies flat, facing up");
            Assert.Greater(Vector3.Dot(ring.up, player.transform.forward), 0.99f, "texture top = the way the player faces");
            Assert.That(ring.position.y, Is.InRange(0.35f, 0.5f), "just above the floor");
            Assert.That(ring.lossyScale.x, Is.InRange(8f, 16f), "around the character's feet");

            Material material = ring.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual("STG/FacingRing", material.shader.name, "uses custom shield + dash cooldown shader");
            Assert.IsTrue(material.HasProperty("_CooldownProgress"), "shader supports radial dash cooldown");
            Color color = material.GetColor("_BaseColor");
            Assert.Greater(color.b, color.r + 0.5f, "blue by default matching starting Blue shield");
            Assert.LessOrEqual(color.a, 0.8f, "see-through");

            PlayerFacingRing controller = ring.GetComponent<PlayerFacingRing>();
            Assert.IsNotNull(controller, "PlayerFacingRing drives shield color and dash cooldown");
            SerializedObject so = new SerializedObject(controller);
            Assert.AreEqual(ring.GetComponent<MeshRenderer>(), so.FindProperty("ringRenderer").objectReferenceValue);
            Assert.AreEqual(player.GetComponent<PlayerPolarity>(), so.FindProperty("playerPolarity").objectReferenceValue);
            Assert.AreEqual(player.GetComponent<PlayerMovement>(), so.FindProperty("playerMovement").objectReferenceValue);

            // 尖角在貼圖上方 (= 面向那一側)，下方圓圈外面是空的
            Texture2D map = (Texture2D)material.GetTexture("_BaseMap");
            Texture2D pixels = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(pixels.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(map))));
                int mid = pixels.width / 2;
                Assert.Greater(pixels.GetPixel(mid, pixels.height - 6).a, 0.5f, "pointer tip on the facing side");
                Assert.Less(pixels.GetPixel(mid, 5).a, 0.05f, "nothing outside the ring behind");
                Assert.Less(pixels.GetPixel(mid, mid).a, 0.05f, "hollow in the middle");
            }
            finally
            {
                Object.DestroyImmediate(pixels);
            }
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
