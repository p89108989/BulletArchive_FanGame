using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// 會用 Single 模式載入真實場景 (戰鬥 / 選角) 的 PlayMode 測試用：
// 測試前 Capture 記下全域狀態，結束後 Restore 換成空場景、卸載其他場景、清掉場景帶進來的常駐物件，
// 並還原時間縮放與環境光，避免後面的測試跑在殘留的場景裡 (抓到別的玩家、場景名稱讓游標判斷錯誤、Boss 天色殘留)
internal sealed class SceneSnapshot
{
    private readonly HashSet<GameObject> persistentBefore = new HashSet<GameObject>();
    private float timeScale;
    private float fixedDeltaTime;
    private AmbientMode ambientMode;
    private Color ambientLight;
    private float ambientIntensity;
    private SphericalHarmonicsL2 ambientProbe;
    private Material skybox;

    public static SceneSnapshot Capture()
    {
        SceneSnapshot snapshot = new SceneSnapshot();
        foreach (GameObject root in PersistentRoots()) snapshot.persistentBefore.Add(root);
        snapshot.timeScale = Time.timeScale;
        snapshot.fixedDeltaTime = Time.fixedDeltaTime;
        snapshot.ambientMode = RenderSettings.ambientMode;
        snapshot.ambientLight = RenderSettings.ambientLight;
        snapshot.ambientIntensity = RenderSettings.ambientIntensity;
        snapshot.ambientProbe = RenderSettings.ambientProbe;
        snapshot.skybox = RenderSettings.skybox;
        return snapshot;
    }

    public IEnumerator Restore()
    {
        Scene empty = SceneManager.CreateScene("TestCleanup_" + System.Guid.NewGuid().ToString("N"));
        SceneManager.SetActiveScene(empty);

        List<Scene> others = new List<Scene>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene != empty && scene.isLoaded) others.Add(scene);
        }
        foreach (Scene scene in others)
        {
            AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
            while (unload != null && !unload.isDone) yield return null;
        }

        foreach (GameObject root in PersistentRoots())
        {
            if (!persistentBefore.Contains(root)) Object.Destroy(root);
        }
        yield return null;

        // 環境光屬於目前場景：換到空場景、舊場景都卸載完之後才寫回
        Time.timeScale = timeScale;
        Time.fixedDeltaTime = fixedDeltaTime;
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientLight = ambientLight;
        RenderSettings.ambientIntensity = ambientIntensity;
        RenderSettings.ambientProbe = ambientProbe;
        RenderSettings.skybox = skybox;
    }

    // DontDestroyOnLoad 場景的根物件：放一個暫時物件進去才拿得到那個場景
    private static List<GameObject> PersistentRoots()
    {
        GameObject probe = new GameObject("PersistentProbe");
        Object.DontDestroyOnLoad(probe);
        List<GameObject> roots = new List<GameObject>(probe.scene.GetRootGameObjects());
        roots.Remove(probe);
        Object.DestroyImmediate(probe);
        return roots;
    }
}
