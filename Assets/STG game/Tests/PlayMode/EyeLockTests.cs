using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// BA 動畫會轉眼球骨 (Xtra_eyeL/R) 做飄眼神，原作的眼睛 Shader 讓瞳孔一直畫在眼白上；
// 我們用一般材質，轉超過幾度瞳孔就躲到臉後面變成「翻白眼」。EyeLock 在動畫之後把眼球固定回原本朝向
public class EyeLockTests
{
    private GameObject root;

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(root);
    }

    [UnityTest]
    public IEnumerator AnimatedEyeTurn_IsUndoneAfterTheAnimation()
    {
        root = new GameObject("Model");
        root.SetActive(false);
        Transform eye = new GameObject("Bip001 Xtra_eyeL").transform;
        eye.SetParent(root.transform, false);
        Quaternion rest = Quaternion.Euler(13f, 0f, 270f);
        eye.localRotation = rest;
        EyeLock eyeLock = root.AddComponent<EyeLock>();
        TestUtil.SetField(eyeLock, "eyes", new[] { eye });
        root.SetActive(true);

        // 模擬 Animator 在 LateUpdate 之前把眼球轉開
        yield return null;
        eye.localRotation = rest * Quaternion.Euler(0f, 0f, 18f);
        yield return new WaitForEndOfFrame();

        Assert.Less(Quaternion.Angle(rest, eye.localRotation), 0.01f);
    }
}
