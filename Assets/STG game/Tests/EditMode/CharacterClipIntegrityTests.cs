using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// glb 轉出來的 BA 動畫，旋轉曲線的切線是壞的：兩個關鍵影格之間四元數會「鼓起來」(長度到 1~2.5 倍)，
// 正規化後骨頭就轉到別的方向 (Rio 選角 idle 整個人左右扭 56 度、腳在地上滑)。
// 角色實際用到的動畫都必須是從 BA 原始 .anim 修好的版本 (BaClipRepair)，不能直接用 glb 裡的
public class CharacterClipIntegrityTests
{
    [TestCase("Assets/STG game/GameAssets/prefab/CharacterSelect/CH0331_Select.controller")]
    [TestCase("Assets/STG game/GameAssets/prefab/CharacterSelect/CH0187_Select.controller")]
    [TestCase("Assets/STG game/GameAssets/prefab/CharacterSelect/CH0334_Select.controller")]
    [TestCase("Assets/STG game/GameAssets/prefab/CharacterSelect/CH0175_Select.controller")]
    [TestCase("Assets/STG game/GameAssets/model/animation/Rio_BA.controller")]
    [TestCase("Assets/STG game/GameAssets/model/animation/Toki_BA.controller")]
    public void ControllerClips_DoNotUseTheBrokenGlbCurves(string controllerPath)
    {
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        Assert.IsNotNull(controller, controllerPath);

        foreach (AnimationClip clip in controller.animationClips)
        {
            string clipPath = AssetDatabase.GetAssetPath(clip);
            Assert.IsFalse(clipPath.EndsWith(".glb"), clip.name + " comes straight from " + clipPath);
        }
    }

    // 修好的 Rio 選角 idle：原作根骨 (Bip001) 整段不轉，腳踩在原地
    [Test]
    public void RepairedRioIdle_StandsStill()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/STG game/GameAssets/model/animation/BA_Repaired/CH0331_Formation_Idle.anim");
        Assert.IsNotNull(clip);
        GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/STG game/GameAssets/model/CH0331_調月リオ/bundles/Assets/_MX/AddressableAsset/Character/CH0331/Echelon/Echelon_CH0331.glb"));
        try
        {
            Transform root = null;
            Transform foot = null;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Bip001") root = t;
                if (t.name == "Bip001 L Foot") foot = t;
            }

            clip.SampleAnimation(model, 0f);
            Quaternion startRotation = root.rotation;
            Vector3 startFoot = foot.position;
            for (int i = 1; i <= 20; i++)
            {
                clip.SampleAnimation(model, clip.length * i / 20f);
                Assert.Less(Quaternion.Angle(startRotation, root.rotation), 1f, "body does not swivel");
                Assert.Less(Vector3.Distance(startFoot, foot.position), 0.01f, "foot stays planted");
            }
        }
        finally
        {
            Object.DestroyImmediate(model);
        }
    }
}
