using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// 實機 PlayMode 驗證四位角色 (Rio / Toki / Arisu / Wakamo) 的光環在：
/// 1. 選角場景播放 Idle / Pickup 轉頭動畫時，精準跟隨 Bip001 Head 位置與旋轉；
/// 2. 戰鬥場景邊移動邊射擊 (包含 WeaponAim 上半身扶正與模型轉向) 時，始終鎖定在後腦勺上方，絕不穿進頭部或延遲脫節。
/// </summary>
public class CharacterHaloTrackingTests
{
    private const string GameSelectionPath = "Assets/STG game/GameAssets/prefab/CharacterSelect/GameSelection.asset";
    private const string CaptureDir = "C:/Users/p8810/.gemini/antigravity/brain/a1cdbeaa-cbd8-4943-84dc-a21f448a27d2/scratch/halo_playmode_verify";

    // 這裡的測試用 Single 模式載入真的戰鬥 / 選角場景：結束後還原成空場景 (見 SceneSnapshot)，避免污染後面的測試
    private SceneSnapshot sceneSnapshot;

    [SetUp]
    public void CaptureScene()
    {
        sceneSnapshot = SceneSnapshot.Capture();
    }

    [UnityTearDown]
    public IEnumerator RestoreScene()
    {
        if (sceneSnapshot != null) yield return sceneSnapshot.Restore();
        sceneSnapshot = null;
    }

    [UnityTest]
    public IEnumerator All4Characters_InMainGame_MovingAndShooting_HaloFollowsHeadWithoutClipping()
    {
        Directory.CreateDirectory(CaptureDir);
        GameSelection selection = AssetDatabase.LoadAssetAtPath<GameSelection>(GameSelectionPath);
        string[] charIds = { "CH0331", "CH0187", "CH0334", "CH0175" };

        try
        {
            foreach (string id in charIds)
            {
                if (selection != null) selection.Select(id, null, false);

                AsyncOperation load = SceneManager.LoadSceneAsync("mian game", LoadSceneMode.Single);
                while (!load.isDone) yield return null;
                yield return null;
                yield return null;

                PlayerLaser laser = Object.FindFirstObjectByType<PlayerLaser>();
                Assert.IsNotNull(laser, id + ": PlayerLaser missing");

                GameObject rioMesh = GameObject.Find("Rio_Mesh");
                Assert.IsNotNull(rioMesh, id + ": Rio_Mesh missing");
                Transform activeRig = rioMesh.transform.Find(id);
                Assert.IsNotNull(activeRig, id + ": character rig missing");
                Assert.IsTrue(activeRig.gameObject.activeInHierarchy, id + ": selected rig should be active");

                CharacterHaloFollower follower = activeRig.GetComponentInChildren<CharacterHaloFollower>(true);
                Assert.IsNotNull(follower, id + ": CharacterHaloFollower missing");
                Assert.IsNotNull(follower.HeadBone, id + ": HeadBone missing");

                MeshRenderer haloMr = follower.GetComponentInChildren<MeshRenderer>(true);
                Assert.IsNotNull(haloMr, id + ": Halo MeshRenderer missing");
                Assert.IsTrue(haloMr.enabled && haloMr.gameObject.activeInHierarchy, id + ": Halo MeshRenderer should be active");

                // 模擬邊跑步移動邊朝右側斜前方射擊 (觸發最劇烈的跑步骨盆前傾 + WeaponAim 上半身 40° 扶正 + 模型轉向！)
                Animator anim = laser.GetComponentInChildren<Animator>();
                laser.AimPointOverride = laser.transform.position + new Vector3(18f, 3f, 22f);
                laser.ForceFireOverride = true;

                // 跑 25 幀讓動畫完全混入「跑步 + 射擊 + WeaponAim 扶正」高張力狀態
                for (int f = 0; f < 25; f++)
                {
                    if (anim != null)
                    {
                        foreach (AnimatorControllerParameter p in anim.parameters)
                        {
                            if (p.type == AnimatorControllerParameterType.Float && (p.name == "Speed" || p.name == "MoveSpeed"))
                                anim.SetFloat(p.name, 1f);
                            else if (p.type == AnimatorControllerParameterType.Bool && (p.name == "IsMoving" || p.name == "Moving" || p.name == "IsRunning"))
                                anim.SetBool(p.name, true);
                        }
                    }
                    yield return null;
                }

                yield return new WaitForEndOfFrame();

                // 驗證 LateUpdate 後 HaloRoot 與 HeadBone 本地預期位置的誤差極小 (包含 0.01 * scale 浮動範圍)
                Transform head = follower.HeadBone;
                Vector3 expectedNoBob = head.TransformPoint(follower.HeadLocalPosition);
                float maxBobWorld = 0.02f * head.lossyScale.y;
                float posError = Vector3.Distance(follower.transform.position, expectedNoBob);
                Assert.LessOrEqual(posError, maxBobWorld + 0.02f,
                    $"{id}: Halo drifted from HeadBone during move+shoot! err={posError:F4} max={maxBobWorld:F4}");

                // 驗證光環旋轉精準跟隨 HeadBone
                Quaternion expectedRot = head.rotation * follower.HeadLocalRotation;
                float rotAngle = Quaternion.Angle(follower.transform.rotation, expectedRot);
                Assert.LessOrEqual(rotAngle, 0.5f, $"{id}: Halo rotation lagged behind HeadBone! angle={rotAngle:F2}");

                // 驗證光環中心位於頭骨後方與上方 (以頭骨本地空間量測：-X > 0.30 表在頭頂上方，-Y > 0.12 表在後腦勺後方，絕不穿頭)
                Vector3 actualLocalInHead = head.InverseTransformPoint(follower.transform.position);
                Assert.Less(actualLocalInHead.x, -0.32f, $"{id}: Halo too low / inside head! localInHead={actualLocalInHead}");
                Assert.Less(actualLocalInHead.y, -0.12f, $"{id}: Halo too far forward / inside head! localInHead={actualLocalInHead}");

                // 實機截一張側面圖 + 一張斜後方戰鬥圖，目視確認 Toki 與所有角色邊跑邊射完全不穿頭！
                CaptureMoveShootShot(head, id);

                laser.ForceFireOverride = false;
                laser.AimPointOverride = null;
            }
        }
        finally
        {
            if (selection != null) selection.Clear();
        }
    }

    [UnityTest]
    public IEnumerator All4Characters_InCharacterSelect_HeadTurn_HaloTracksHeadRotation()
    {
        AsyncOperation load = SceneManager.LoadSceneAsync("CharacterSelect", LoadSceneMode.Single);
        while (!load.isDone) yield return null;
        yield return null;

        CharacterSelectScreen screen = Object.FindFirstObjectByType<CharacterSelectScreen>();
        Assert.IsNotNull(screen);
        SelectableCharacter[] chars = (SelectableCharacter[])TestUtil.GetField(screen, "characters");

        // 點選 Toki 與 Rio 播 Pickup 動畫，等待 20 幀讓角色轉頭/擺動作
        screen.PickCharacter(chars[0]);
        for (int i = 0; i < 20; i++) yield return null;
        yield return new WaitForEndOfFrame();

        CharacterHaloFollower[] followers = Object.FindObjectsByType<CharacterHaloFollower>(FindObjectsSortMode.None);
        Assert.AreEqual(4, followers.Length, "All 4 selectable characters must have CharacterHaloFollower");
        foreach (CharacterHaloFollower f in followers)
        {
            Transform head = f.HeadBone;
            Assert.IsNotNull(head);
            Vector3 expectedNoBob = head.TransformPoint(f.HeadLocalPosition);
            float maxBobWorld = 0.02f * head.lossyScale.y;
            Assert.LessOrEqual(Vector3.Distance(f.transform.position, expectedNoBob), maxBobWorld + 0.01f,
                f.transform.parent.name + ": Halo did not track head position in CharacterSelect");
            Assert.LessOrEqual(Quaternion.Angle(f.transform.rotation, head.rotation * f.HeadLocalRotation), 0.5f,
                f.transform.parent.name + ": Halo did not track head rotation in CharacterSelect");
        }
    }

    private static void CaptureMoveShootShot(Transform head, string id)
    {
        GameObject camGo = new GameObject("VerifyCam_" + id);
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.82f, 0.89f, 0.96f, 1f);
        cam.fieldOfView = 35f;

        // 沿著頭骨正側面 (+head.forward = 角色左側) 拍攝，完整呈現頭骨傾斜、後腦勺與光環間距！
        Vector3 headCenter = head.position + (-head.right) * (0.20f * head.lossyScale.y);
        Vector3 sideDir = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (sideDir.sqrMagnitude < 0.01f) sideDir = Vector3.right;

        cam.transform.position = headCenter + sideDir * 14f + Vector3.up * 1.5f;
        cam.transform.LookAt(headCenter + Vector3.up * 0.5f);

        RenderTexture rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(512, 512, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;

        File.WriteAllBytes(Path.Combine(CaptureDir, "moveshoot_" + id + ".jpg"), tex.EncodeToJPG(92));
        Object.Destroy(tex);
        Object.Destroy(rt);
        Object.Destroy(camGo);
    }
}
