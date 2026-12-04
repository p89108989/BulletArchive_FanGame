using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 一組無人機的外觀：繞圈半徑可以單獨收緊 (不影響無人機大小)，貼著目標外圍轉；
// 轟炸時每台無人機朝目標連開幾發火光
public class DroneSortieVisualTests
{
    private GameObject root;

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.Destroy(root);
        foreach (GameObject g in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (g.name.StartsWith("Flash")) Object.Destroy(g);
        }
    }

    private DroneSortieVisual Create(out Transform left, out Transform right, GameObject flash = null)
    {
        root = new GameObject("Sortie");
        root.SetActive(false);
        // glb 的骨架是 Z 朝上匯入：bone_root 繞 X 轉了 -90 度，它的區域 z 軸是世界的上下
        Transform boneRoot = new GameObject("bone_root").transform;
        boneRoot.SetParent(root.transform, false);
        boneRoot.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        left = new GameObject("L").transform;
        left.SetParent(boneRoot, false);
        right = new GameObject("R").transform;
        right.SetParent(boneRoot, false);
        DroneSortieVisual visual = root.AddComponent<DroneSortieVisual>();
        TestUtil.SetField(visual, "drones", new[] { left, right });
        TestUtil.SetField(visual, "muzzleFlashPrefab", flash);
        TestUtil.SetField(visual, "shotInterval", 0.02f);
        root.SetActive(true);
        return visual;
    }

    [UnityTest]
    public IEnumerator OrbitScale_PullsTheDronesInHorizontally_KeepsTheirHeight()
    {
        DroneSortieVisual visual = Create(out Transform left, out Transform right);
        visual.OrbitScale = 0.5f;
        root.transform.SetPositionAndRotation(new Vector3(10f, 0f, 0f), Quaternion.Euler(0f, 30f, 0f));
        left.position = root.transform.TransformPoint(new Vector3(4f, 3f, 2f));
        right.position = root.transform.TransformPoint(new Vector3(-6f, 1f, 0f));
        yield return null;

        // 水平 (無人機組的 x / z) 縮一半，高度不變
        AssertNear(new Vector3(2f, 3f, 1f), root.transform.InverseTransformPoint(left.position));
        AssertNear(new Vector3(-3f, 1f, 0f), root.transform.InverseTransformPoint(right.position));
    }

    // 模型裡兩台共用一個網格，只用一台：另一台的骨骼每幀縮成 0 (動畫每幀都會把它的大小寫回去)
    [UnityTest]
    public IEnumerator HiddenDrone_StaysCollapsed_EvenWhenTheAnimationRestoresIt()
    {
        DroneSortieVisual visual = Create(out Transform left, out Transform right);
        TestUtil.SetField(visual, "drones", new[] { left });
        TestUtil.SetField(visual, "hiddenDrones", new[] { right });
        yield return null;
        Assert.AreEqual(Vector3.zero, right.localScale);

        right.localScale = Vector3.one;
        yield return null;

        Assert.AreEqual(Vector3.zero, right.localScale);
        Assert.AreEqual(Vector3.one, left.localScale);
    }

    // 機身大小倍率：只放大無人機本身 (動畫每幀寫回大小後再乘)，不會一幀一幀越乘越大
    [UnityTest]
    public IEnumerator BodyScale_EnlargesTheDrone_WithoutCompounding()
    {
        DroneSortieVisual visual = Create(out Transform left, out Transform right);
        TestUtil.SetField(visual, "drones", new[] { left });
        TestUtil.SetField(visual, "bodyScale", 2f);
        yield return null;
        yield return null;
        yield return null;
        Assert.AreEqual(Vector3.one * 2f, left.localScale, "not compounding without animation");

        left.localScale = Vector3.one * 1.5f;
        yield return null;
        Assert.AreEqual(Vector3.one * 3f, left.localScale, "applied on top of what the animation wrote");
        Assert.AreEqual(Vector3.one, right.localScale, "only the drones listed");
    }

    private static void AssertNear(Vector3 expected, Vector3 actual)
    {
        Assert.Less(Vector3.Distance(expected, actual), 0.001f, $"expected {expected} but was {actual}");
    }

    [UnityTest]
    public IEnumerator Fire_EachDroneShootsFlashesTowardTheTarget()
    {
        GameObject flash = new GameObject("FlashTemplate");
        flash.SetActive(false);
        DroneSortieVisual visual = Create(out Transform left, out Transform right, flash);
        TestUtil.SetField(visual, "shotsPerVolley", 3);
        left.position = new Vector3(5f, 0f, 0f);
        right.position = new Vector3(-5f, 0f, 0f);

        visual.Fire(Vector3.zero);
        yield return new WaitForSeconds(0.2f);

        GameObject[] flashes = System.Array.FindAll(Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None), g => g.name == "FlashTemplate(Clone)");
        Assert.AreEqual(6, flashes.Length, "3 shots × 2 drones");
        GameObject fromLeft = System.Array.Find(flashes, g => g.transform.position.x > 0f);
        Assert.Greater(Vector3.Dot(fromLeft.transform.forward, Vector3.left), 0.99f, "aimed at the target");
        Object.Destroy(flash);
    }
}
