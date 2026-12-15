#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Toki 變回時留下的外骨骼空殼：照 BA 的 CH0187_FormRelease_Machine 滑開 (0.3 秒內往後 0.68)，
// 0.57 秒起淡出 (原作 AniEvt_EnableDitherLines)，1.5 秒後消失
public class ReleasedArmorShellTests
{
    private const string MotionPath = "Assets/STG game/GameAssets/model/CH0187_飛鳥馬トキ/FormRelease/CH0187_FormRelease_Machine.anim";
    private GameObject root;
    private Transform shell;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Shell");
        root.SetActive(false);
        shell = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        shell.SetParent(root.transform, false);
        ReleasedArmorShell component = root.AddComponent<ReleasedArmorShell>();
        TestUtil.SetField(component, "shell", shell);
        TestUtil.SetField(component, "motion", UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>(MotionPath));
        TestUtil.SetField(component, "renderers", new Renderer[] { shell.GetComponent<Renderer>() });
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.Destroy(root);
    }

    [UnityTest]
    public IEnumerator SlidesAway_FadesOut_ThenDisappears()
    {
        ReleasedArmorShell component = root.GetComponent<ReleasedArmorShell>();
        root.SetActive(true);
        yield return new WaitForSeconds(0.45f);

        Assert.That(shell.localPosition.z, Is.EqualTo(-0.68f).Within(0.03f), "slid like the original");
        Assert.AreEqual(1f, component.Alpha, 0.001f, "solid before 0.57 s");

        yield return new WaitForSeconds(0.6f);
        Assert.That(component.Alpha, Is.InRange(0.05f, 0.9f), "fading");

        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(root == null, "gone after 1.5 s");
    }
}
#endif
