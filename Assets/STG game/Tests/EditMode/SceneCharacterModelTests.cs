using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// BA 模型裡的 FX_ 網格 (例如 Rio 的 FX_CH0331_Body：特效用的第二份身體) 在原作 prefab 是關閉的，
// glb 匯入後卻是開的，會和本體疊在一起 (頭髮、身體重複一層)。場景裡的角色都不該顯示它們
public class SceneCharacterModelTests
{
    [TestCase("Assets/STG game/Scenes/Title.unity")]
    [TestCase("Assets/STG game/Scenes/CharacterSelect.unity")]
    [TestCase("Assets/STG game/Scenes/mian game.unity")]
    public void Scene_HasNoVisibleFxMeshes(string path)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (SkinnedMeshRenderer renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!renderer.name.StartsWith("FX_")) continue;
                    // 戰鬥場景的模型預設只開第一個角色，所以看自己的 activeSelf
                    Assert.IsFalse(renderer.gameObject.activeSelf, path + ": " + renderer.transform.parent.name + "/" + renderer.name);
                }
            }
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // 會播動畫的場景：每顆眼球骨都要有 EyeLock 固定 (見 EyeLock)，不然飄眼神時會翻白眼。
    // Title 的角色姿勢是烘好的、不播動畫，所以不用
    [TestCase("Assets/STG game/Scenes/CharacterSelect.unity")]
    [TestCase("Assets/STG game/Scenes/mian game.unity")]
    public void AnimatedScene_LocksEveryEyeball(string path)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            int eyes = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name != "Bip001 Xtra_eyeL" && bone.name != "Bip001 Xtra_eyeR") continue;
                    eyes++;
                    EyeLock eyeLock = bone.GetComponentInParent<EyeLock>(true);
                    Assert.IsNotNull(eyeLock, path + ": " + bone.name + " has no EyeLock");
                    CollectionAssert.Contains(LockedEyes(eyeLock), bone, path + ": " + bone.name);
                }
            }

            Assert.Greater(eyes, 0, "characters have eyeball bones");
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static Transform[] LockedEyes(EyeLock eyeLock)
    {
        UnityEditor.SerializedProperty array = new UnityEditor.SerializedObject(eyeLock).FindProperty("eyes");
        Transform[] eyes = new Transform[array.arraySize];
        for (int i = 0; i < eyes.Length; i++) eyes[i] = array.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
        return eyes;
    }
}
