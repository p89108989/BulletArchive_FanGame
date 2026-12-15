using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// 自動化實機技能展示影片錄製器（使用 Unity 6 原生 MediaEncoder 編碼 1280×720 30fps H.264 MP4）：
/// 依序在真實戰鬥場景 (mian game.unity) 載入 Rio / Toki / Arisu / Wakamo 四位角色，
/// 分別錄製完整的 F 大招與 Q 特殊技能展示（共 8 支影片），並自動匯入且綁定至各角色的 CharacterProfile！
/// </summary>
[InitializeOnLoad]
public static class SkillShowcaseRecorder
{
    private const string FlagRecording = "STG_SkillRec_Active";
    private const string FlagWireAfter = "STG_SkillRec_WireAfter";
    private const string FlagOnlyFile = "STG_SkillRec_OnlyFile";
    private const string VideoFolderAsset = "Assets/STG game/GameAssets/Videos/Skills";
    private const string PreviewFrameDir = "C:/Users/p8810/.gemini/antigravity/brain/a1cdbeaa-cbd8-4943-84dc-a21f448a27d2/scratch/skill_video_frames";

    private const string GameSelectionPath = "Assets/STG game/GameAssets/prefab/CharacterSelect/GameSelection.asset";
    private const string TurretPrefabPath = "Assets/STG game/GameAssets/prefab/EnemyTurret.prefab";
    private const string BulletPrefabPath = "Assets/STG game/GameAssets/prefab/EnemyBullet_SM05.prefab";

    private const int VideoWidth = 1280;
    private const int VideoHeight = 720;
    private const int VideoFps = 30;

    internal struct ClipJob
    {
        public string charId;
        public string charKey;      // Rio / Toki / Arisu / Wakamo
        public bool isQ;            // false = F (burstVideo), true = Q (specialVideo)
        public string fileName;     // e.g. Skill_Rio_F.mp4
        public float totalDuration; // 依技能完整演出長度訂製
    }

    internal static readonly ClipJob[] AllJobs =
    {
        new ClipJob { charId = "CH0331", charKey = "Rio",    isQ = false, fileName = "Skill_Rio_F.mp4",    totalDuration = 6.0f  },
        new ClipJob { charId = "CH0331", charKey = "Rio",    isQ = true,  fileName = "Skill_Rio_Q.mp4",    totalDuration = 5.4f  },
        new ClipJob { charId = "CH0187", charKey = "Toki",   isQ = false, fileName = "Skill_Toki_F.mp4",   totalDuration = 6.0f  },
        new ClipJob { charId = "CH0187", charKey = "Toki",   isQ = true,  fileName = "Skill_Toki_Q.mp4",   totalDuration = 10.4f },
        new ClipJob { charId = "CH0334", charKey = "Arisu",  isQ = false, fileName = "Skill_Arisu_F.mp4",  totalDuration = 4.6f  },
        new ClipJob { charId = "CH0334", charKey = "Arisu",  isQ = true,  fileName = "Skill_Arisu_Q.mp4",  totalDuration = 8.0f  },
        new ClipJob { charId = "CH0175", charKey = "Wakamo", isQ = false, fileName = "Skill_Wakamo_F.mp4", totalDuration = 5.6f  },
        new ClipJob { charId = "CH0175", charKey = "Wakamo", isQ = true,  fileName = "Skill_Wakamo_Q.mp4", totalDuration = 6.8f  },
    };

    static SkillShowcaseRecorder()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Tools/STG/Record All 8 Skill Showcase Videos")]
    public static void StartRecordingAll()
    {
        StartRecordingFiltered("");
    }

    [MenuItem("Tools/STG/Record Rio Q Skill Showcase Video")]
    public static void StartRecordingRioQ()
    {
        StartRecordingFiltered("Skill_Rio_Q.mp4");
    }

    public static void StartRecordingFiltered(string onlyFileName)
    {
        EnsureFolder(VideoFolderAsset);
        Directory.CreateDirectory(PreviewFrameDir);

        SessionState.SetString(FlagOnlyFile, onlyFileName ?? "");
        SessionState.SetBool(FlagRecording, true);
        SessionState.SetBool(FlagWireAfter, false);
        Debug.Log("[SkillShowcaseRecorder] Entering PlayMode to record " + (string.IsNullOrEmpty(onlyFileName) ? "all 8 skill showcase MP4s" : onlyFileName) + "...");
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/STG/Wire Skill Showcase Videos To Profiles")]
    public static void WireVideosToProfiles()
    {
        AssetDatabase.Refresh();
        int wired = 0;

        foreach (ClipJob job in AllJobs)
        {
            string videoPath = VideoFolderAsset + "/" + job.fileName;
            // MediaEncoder 產出的 MP4 在 WindowsMediaFoundation 下直接解碼會因 Color primaries 0 卡在第 0 幀；
            // 強制啟用 VP8 轉碼即可零警告自動播放且流暢無限循環！
            VideoClipImporter importer = AssetImporter.GetAtPath(videoPath) as VideoClipImporter;
            if (importer != null)
            {
                VideoImporterTargetSettings settings = importer.defaultTargetSettings;
                if (!settings.enableTranscoding || settings.codec != VideoCodec.VP8 || settings.bitrateMode != VideoBitrateMode.High)
                {
                    settings.enableTranscoding = true;
                    settings.codec = VideoCodec.VP8;
                    settings.bitrateMode = VideoBitrateMode.High;
                    importer.defaultTargetSettings = settings;
                    importer.SaveAndReimport();
                }
            }

            VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(videoPath);
            if (clip == null)
            {
                Debug.LogWarning("[SkillShowcaseRecorder] Missing VideoClip: " + videoPath);
                continue;
            }

            string profilePath = "Assets/STG game/GameAssets/prefab/CharacterS/CharacterProfile_" + job.charKey + ".asset";
            CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(profilePath);
            if (profile == null)
            {
                Debug.LogWarning("[SkillShowcaseRecorder] Missing CharacterProfile: " + profilePath);
                continue;
            }

            SerializedObject so = new SerializedObject(profile);
            SerializedProperty prop = so.FindProperty(job.isQ ? "specialVideo" : "burstVideo");
            if (prop != null)
            {
                prop.objectReferenceValue = clip;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(profile);
                wired++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[SkillShowcaseRecorder] Wired {wired}/8 skill VideoClips into CharacterProfile assets.");
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(FlagRecording, false))
        {
            GameObject host = new GameObject("SkillShowcaseRecorderRunner");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<SkillShowcaseRunner>();
        }
        else if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(FlagWireAfter, false))
        {
            SessionState.SetBool(FlagWireAfter, false);
            EditorApplication.delayCall += WireVideosToProfiles;
        }
    }

    private static void EnsureFolder(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    internal static string FullOutputPath(string fileName)
    {
        string dir = Path.Combine(Directory.GetCurrentDirectory(), VideoFolderAsset);
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, fileName);
    }

    internal static string KeyframePath(string fileName)
    {
        Directory.CreateDirectory(PreviewFrameDir);
        return Path.Combine(PreviewFrameDir, Path.GetFileNameWithoutExtension(fileName) + "_mid.jpg");
    }

    /// <summary>
    /// PlayMode 錄製執行體：逐一載入 mian game、布置乾淨示範場地、觸發真實技能演出並以 30fps 編碼為 MP4。
    /// </summary>
    private sealed class SkillShowcaseRunner : MonoBehaviour
    {
        private static readonly Vector3 PlayerSpot = new Vector3(-45f, 0.314f, 30f);
        private static readonly Vector3[] TurretSpots =
        {
            new Vector3(-59f, 0.314f, 54f),
            new Vector3(-45f, 0.314f, 59f),
            new Vector3(-31f, 0.314f, 54f),
        };

        private void Start()
        {
            StartCoroutine(RecordAllRoutine());
        }

        private IEnumerator RecordAllRoutine()
        {
            GameSelection selection = AssetDatabase.LoadAssetAtPath<GameSelection>(GameSelectionPath);
            GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurretPrefabPath);
            GameObject bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BulletPrefabPath);

            bool prevAudioPause = AudioListener.pause;
            AudioListener.pause = true;

            try
            {
                string onlyFile = SessionState.GetString(FlagOnlyFile, "");
                for (int i = 0; i < AllJobs.Length; i++)
                {
                    ClipJob job = AllJobs[i];
                    if (!string.IsNullOrEmpty(onlyFile) && job.fileName != onlyFile) continue;
                    Debug.Log($"[SkillShowcaseRecorder] ({i + 1}/{AllJobs.Length}) Recording {job.fileName}...");
                    yield return RecordSingleJob(job, selection, turretPrefab, bulletPrefab);
                }

                Debug.Log("[SkillShowcaseRecorder] Skill showcase MP4 recording completed!");
                SessionState.SetBool(FlagWireAfter, true);
            }
            finally
            {
                SessionState.SetString(FlagOnlyFile, "");
                Time.captureFramerate = 0;
                Time.timeScale = 1f;
                AudioListener.pause = prevAudioPause;
                if (selection != null) selection.Clear();
                SessionState.SetBool(FlagRecording, false);
                EditorApplication.isPlaying = false;
            }
        }

        private IEnumerator RecordSingleJob(ClipJob job, GameSelection selection, GameObject turretPrefab, GameObject bulletPrefab)
        {
            if (selection != null)
                selection.Select(job.charId, null, false);

            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync("mian game", LoadSceneMode.Single);
            while (!load.isDone) yield return null;

            // 等 2 幀讓 PlayerLoadout / Awake / Start 完成初始化
            yield return null;
            yield return null;

            // 1. 清理場景無關的敵人、系統與 UI（只留下乾淨戰場與角色本體）
            DisableSceneClutter();
            Time.timeScale = 1f;

            // 2. 找到玩家並移到開闊乾淨的展示起點
            PlayerLaser laser = FindFirstObjectByType<PlayerLaser>();
            PlayerHealth playerHealth = laser != null ? laser.GetComponent<PlayerHealth>() : null;
            PlayerEnergy playerEnergy = laser != null ? laser.GetComponent<PlayerEnergy>() : null;
            PlayerPolarity playerPolarity = laser != null ? laser.GetComponent<PlayerPolarity>() : null;
            PlayerMovement playerMove = laser != null ? laser.GetComponent<PlayerMovement>() : null;

            if (laser == null)
            {
                Debug.LogError("[SkillShowcaseRecorder] PlayerLaser not found in mian game!");
                yield break;
            }

            Transform playerTr = laser.transform;
            playerTr.SetPositionAndRotation(PlayerSpot, Quaternion.identity);
            Rigidbody rb = playerTr.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = PlayerSpot;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            if (playerHealth != null) playerHealth.GrantInvincibility(999f);
            if (playerPolarity != null) playerPolarity.SetPolarity(BulletPolarity.Blue);
            if (playerEnergy != null)
            {
                playerEnergy.Add(BulletPolarity.Blue, 100f);
                playerEnergy.Add(BulletPolarity.Yellow, 100f);
            }

            // 3. 放置 3 座高血量示範靶砲台（不開火、不會中途被打爆，完整承接所有技能特效與命中回饋！）
            List<EnemyHealth> targets = SpawnShowcaseTurrets(turretPrefab);

            // 4. 針對不同 Q 技能微調演出節奏（拿掉全螢幕 2D CutIn 遮擋並精簡過長待機，完整呈現全部階段）
            PrepareSkillForShowcase(playerTr, job);

            // 5. 直接沿用場景內建的 Up Camera（已配置好 URP PostProcessing / Bloom），切離 Cinemachine 後改以 1280×720 展示構圖渲染！
            GameObject upCamGo = GameObject.Find("Up Camera");
            Camera cam = upCamGo != null ? upCamGo.GetComponent<Camera>() : Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("SkillShowcaseCamera");
                cam = camGo.AddComponent<Camera>();
            }
            // 停用相機上可能移動鏡頭的元件（CameraShake / CinemachineBrain / CameraViewToggle）
            GameObject camMgr = GameObject.Find("CameraManager");
            if (camMgr != null) camMgr.SetActive(false);
            foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name != "UniversalAdditionalCameraData")
                    mb.enabled = false;
            }
            cam.enabled = true;
            cam.fieldOfView = job.charKey == "Arisu" && job.isQ ? 45f : 42f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 300f;
            cam.depth = 99f;

            // 預設乾淨三點半俯視構圖（角色從頭到腳完整入鏡在下方前景，三座靶台與全部爆炸/光束特效在上方開闊展開！）
            Vector3 camPos = job.charKey == "Toki" && job.isQ
                ? new Vector3(-45f, 25.5f, 7.5f)
                : new Vector3(-45f, 27.5f, 6.5f);
            Vector3 camLook = new Vector3(-45f, 2.8f, 43.5f);
            cam.transform.position = camPos;
            cam.transform.LookAt(camLook);

            // 停用場景其他相機避免干擾
            foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (c != cam) c.enabled = false;
            }

            RenderTexture rt = new RenderTexture(VideoWidth, VideoHeight, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            cam.targetTexture = rt;
            Texture2D frameTex = new Texture2D(VideoWidth, VideoHeight, TextureFormat.RGBA32, false);

            string outMp4 = FullOutputPath(job.fileName);
            if (File.Exists(outMp4)) File.Delete(outMp4);

            VideoTrackAttributes videoAttr = new VideoTrackAttributes
            {
                frameRate = new MediaRational(VideoFps),
                width = (uint)VideoWidth,
                height = (uint)VideoHeight,
                includeAlpha = false,
                bitRateMode = VideoBitrateMode.High
            };

            // 開啟固定步長 30fps 錄影，確保影片每一幀都絲滑零掉幀！
            Time.captureFramerate = VideoFps;
            int totalFrames = Mathf.CeilToInt(job.totalDuration * VideoFps);
            float keyRatio = (job.charKey == "Toki" && job.isQ) ? 0.72f
                           : (job.charKey == "Wakamo" && job.isQ) ? 0.72f
                           : (job.charKey == "Arisu" && !job.isQ) ? 0.42f
                           : (job.charKey == "Wakamo" && !job.isQ) ? 0.62f
                           : 0.48f;
            int keyframeIndex = Mathf.RoundToInt(totalFrames * keyRatio);
            bool skillTriggered = false;
            float nextBulletWave = 0.2f;
            int waveIdx = 0;

            using (MediaEncoder encoder = new MediaEncoder(outMp4, videoAttr))
            {
                for (int frame = 0; frame < totalFrames; frame++)
                {
                    float t = frame / (float)VideoFps;

                    // 維持能量與無敵
                    if (playerEnergy != null)
                    {
                        playerEnergy.Add(BulletPolarity.Blue, 10f);
                        playerEnergy.Add(BulletPolarity.Yellow, 10f);
                    }

                    // 執行各角色各技能的專屬動作編排
                    DriveChoreography(job, t, playerTr, laser, targets, bulletPrefab, ref skillTriggered, ref nextBulletWave, ref waveIdx);

                    yield return new WaitForEndOfFrame();

                    cam.Render();
                    RenderTexture prevRt = RenderTexture.active;
                    RenderTexture.active = rt;
                    frameTex.ReadPixels(new Rect(0, 0, VideoWidth, VideoHeight), 0, 0);
                    frameTex.Apply(false, false);
                    RenderTexture.active = prevRt;

                    encoder.AddFrame(frameTex);

                    // 順便存一張高潮瞬間截圖，方便我們立刻目視檢查品質！
                    if (frame == keyframeIndex)
                    {
                        File.WriteAllBytes(KeyframePath(job.fileName), frameTex.EncodeToJPG(90));
                    }
                }
            }

            laser.ForceFireOverride = false;
            laser.AimPointOverride = null;
            Time.captureFramerate = 0;

            cam.targetTexture = null;
            Destroy(frameTex);
            Destroy(rt);
        }

        private void DriveChoreography(
            ClipJob job, float t, Transform playerTr, PlayerLaser laser, List<EnemyHealth> targets,
            GameObject bulletPrefab, ref bool triggered, ref float nextBulletWave, ref int waveIdx)
        {
            // 左右平順掃描 3 座靶台中心的瞄準點
            float sweepX = -45f + Mathf.Sin(t * 1.45f) * 14.5f;
            Vector3 sweepTarget = new Vector3(sweepX, 3.0f, 56f);

            // ---- 1. Rio F: 綠色貫穿雷射 + 消除藍黃敵方子彈 ----
            if (job.charKey == "Rio" && !job.isQ)
            {
                laser.AimPointOverride = sweepTarget;
                SpawnDemoBulletStream(bulletPrefab, t, ref nextBulletWave, ref waveIdx, interval: 0.34f);
                if (!triggered && t >= 0.35f)
                {
                    triggered = laser.TriggerBurstProgrammatically();
                }
                laser.ForceFireOverride = t >= 0.35f && t < 5.75f;
            }
            // ---- 2. Rio Q: 無人機部隊降落繞飛轟炸 ----
            else if (job.charKey == "Rio" && job.isQ)
            {
                laser.AimPointOverride = new Vector3(-45f, 3.0f, 58f);
                laser.ForceFireOverride = false;
                if (!triggered && t >= 0.35f)
                {
                    PlayerDroneStrike drone = playerTr.GetComponent<PlayerDroneStrike>();
                    if (drone != null) triggered = drone.TryStrike();
                }
            }
            // ---- 3. Toki F: 全自動綠色連射 + 消除藍黃敵方子彈 ----
            else if (job.charKey == "Toki" && !job.isQ)
            {
                laser.AimPointOverride = sweepTarget;
                SpawnDemoBulletStream(bulletPrefab, t, ref nextBulletWave, ref waveIdx, interval: 0.30f);
                if (!triggered && t >= 0.35f)
                {
                    triggered = laser.TriggerBurstProgrammatically();
                }
                laser.ForceFireOverride = t >= 0.35f && t < 5.75f;
            }
            // ---- 4. Toki Q: 藍光變身外骨骼 → 雙管綠色機槍掃射 → 蓄力光束砲 → 變回空殼滑離 ----
            else if (job.charKey == "Toki" && job.isQ)
            {
                laser.AimPointOverride = sweepTarget;
                if (!triggered && t >= 0.30f)
                {
                    PlayerArmorForm armor = playerTr.GetComponent<PlayerArmorForm>();
                    if (armor != null) triggered = armor.TryActivate();
                }
                // 裝甲機槍啟動期間持續掃射，光束砲與變回期間自動鎖定
                laser.ForceFireOverride = t >= 2.2f && t < 6.4f;
            }
            // ---- 5. Arisu F: 拋物線 5 顆綠色能量球落地擴散光波 + 消彈 ----
            else if (job.charKey == "Arisu" && !job.isQ)
            {
                // 5 顆依序每 0.42s 落向左、中、右、左前、右前，讓光波交疊與消彈同時呈現！
                Vector3[] orbSpots =
                {
                    new Vector3(-56f, 0.314f, 52f),
                    new Vector3(-45f, 0.314f, 56f),
                    new Vector3(-34f, 0.314f, 52f),
                    new Vector3(-51f, 0.314f, 45f),
                    new Vector3(-39f, 0.314f, 45f),
                };
                int idx = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, t - 0.35f) / 0.42f), 0, orbSpots.Length - 1);
                laser.AimPointOverride = orbSpots[idx];
                SpawnDemoBulletStream(bulletPrefab, t, ref nextBulletWave, ref waveIdx, interval: 0.34f);
                if (!triggered && t >= 0.30f)
                {
                    triggered = laser.TriggerBurstProgrammatically();
                }
                laser.ForceFireOverride = t >= 0.35f && t < 2.65f;
            }
            // ---- 6. Arisu Q: 2s 蓄力光球 + 5s 掃射巨大鋼彈光束 + 導彈齊射 ----
            else if (job.charKey == "Arisu" && job.isQ)
            {
                float beamSweepX = -45f + Mathf.Sin(Mathf.Max(0f, t - 2.3f) * 1.35f) * 16f;
                laser.AimPointOverride = new Vector3(beamSweepX, 3.0f, 56f);
                if (!triggered && t >= 0.25f)
                {
                    PlayerFullBurst fullBurst = playerTr.GetComponent<PlayerFullBurst>();
                    if (fullBurst != null) triggered = fullBurst.TryActivate();
                }
                // 蓄力後按住射擊讓角色跟著瞄準點左右掃射巨大光束
                laser.ForceFireOverride = t >= 2.2f && t < 7.6f;
            }
            // ---- 7. Wakamo F: 先射 2 發消耗彈匣 → F 快速裝填 → 連射含第 4 發 1.5 倍紅光強化彈 ----
            else if (job.charKey == "Wakamo" && !job.isQ)
            {
                int targetIdx = Mathf.FloorToInt(t * 0.7f) % TurretSpots.Length;
                laser.AimPointOverride = TurretSpots[targetIdx] + Vector3.up * 2.5f;
                laser.ForceFireOverride = t >= 0.15f && t < 5.8f;

                if (!triggered && t >= 1.35f)
                {
                    // 等打完 1~2 發讓彈匣不滿後按 F 快速裝填並開始高速射擊（含第 4 發紅光粒子強化彈）
                    triggered = laser.TriggerBurstProgrammatically();
                }
            }
            // ---- 8. Wakamo Q: 櫻花水墨施放特效 → 敵方櫻花印記 → 持續射擊累積傷害 → 全體盛大黑紅引爆！ ----
            else if (job.charKey == "Wakamo" && job.isQ)
            {
                int targetIdx = Mathf.FloorToInt(t * 0.85f) % TurretSpots.Length;
                laser.AimPointOverride = TurretSpots[targetIdx] + Vector3.up * 2.5f;
                if (!triggered && t >= 0.35f)
                {
                    PlayerDetonationMark mark = playerTr.GetComponent<PlayerDetonationMark>();
                    if (mark != null) triggered = mark.TryActivate();
                }
                // 掛上印記後持續開槍累積傷害，直到 4.5s 後全場引爆黑紅櫻花！
                laser.ForceFireOverride = t >= 1.0f && t < 4.7f;
            }
        }

        private void PrepareSkillForShowcase(Transform playerTr, ClipJob job)
        {
            // 移除 2D CutIn（1280×720 純 3D 展示鏡頭不會錄到 Overlay Canvas，直接拿掉 CutIn 延遲讓 3D 特效立刻開演！）
            PlayerDroneStrike drone = playerTr.GetComponent<PlayerDroneStrike>();
            if (drone != null) SetPrivateField(drone, "cutIn", null);

            PlayerArmorForm armor = playerTr.GetComponent<PlayerArmorForm>();
            if (armor != null)
            {
                SetPrivateField(armor, "cutIn", null);
                // 裝甲機槍持續時間從 10s 濃縮成 3.8s，讓 10.6s 影片完整收錄「變身→雙機槍→光束砲→退甲空殼」四段高潮！
                SetPrivateField(armor, "armorDuration", 3.8f);
            }

            PlayerFullBurst fullBurst = playerTr.GetComponent<PlayerFullBurst>();
            if (fullBurst != null) SetPrivateField(fullBurst, "cutIn", null);

            PlayerDetonationMark detonate = playerTr.GetComponent<PlayerDetonationMark>();
            if (detonate != null)
            {
                SetPrivateField(detonate, "cutIn", null);
                // 印記引爆時間從 10s 濃縮成 4.2s，讓 7.2s 影片完整呈現「施放櫻花→印記累積射擊→全體黑紅引爆」！
                SetPrivateField(detonate, "markDuration", 4.2f);
            }
        }

        private void SpawnDemoBulletStream(GameObject bulletPrefab, float t, ref float nextWave, ref int waveIdx, float interval)
        {
            if (bulletPrefab == null || t < nextWave || t > 5.0f) return;
            nextWave = t + interval;
            waveIdx++;

            // 從前方 3 座靶台交替射出緩慢的藍、黃敵方子彈，清楚演示 F 技能「消除藍、黃子彈」的效果！
            for (int i = 0; i < TurretSpots.Length; i++)
            {
                Vector3 origin = TurretSpots[i] + Vector3.up * 3.2f;
                Vector3 toPlayer = (PlayerSpot + Vector3.up * 3.2f - origin).normalized;
                BulletPolarity pol = ((waveIdx + i) % 2 == 0) ? BulletPolarity.Blue : BulletPolarity.Yellow;

                GameObject go = Instantiate(bulletPrefab, origin, Quaternion.identity);
                EnemyBullet eb = go.GetComponent<EnemyBullet>();
                if (eb != null)
                {
                    eb.Launch(toPlayer, 18f, pol, 0, b => { if (b != null) Destroy(b.gameObject); });
                }
            }
        }

        private List<EnemyHealth> SpawnShowcaseTurrets(GameObject turretPrefab)
        {
            List<EnemyHealth> list = new List<EnemyHealth>();
            if (turretPrefab == null) return list;

            for (int i = 0; i < TurretSpots.Length; i++)
            {
                GameObject go = Instantiate(turretPrefab, TurretSpots[i], Quaternion.LookRotation(PlayerSpot - TurretSpots[i], Vector3.up));
                go.name = "ShowcaseTurret_" + i;

                // 停用砲台原本的開火／掉落／重生／隨機屬性盾腳本，保持 3 座乾淨一致的靶台
                foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null) continue;
                    string tn = mb.GetType().Name;
                    if (tn == "EnemyHealth" || tn == "EnemyHitFlash" || tn == "DetonationMark") continue;
                    mb.enabled = false;
                }
                foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
                {
                    if (child != go.transform && child.name.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0)
                        child.gameObject.SetActive(false);
                }

                EnemyHealth eh = go.GetComponent<EnemyHealth>();
                if (eh != null)
                {
                    SetPrivateField(eh, "maxHealth", 9999);
                    PropertyInfo hpProp = typeof(EnemyHealth).GetProperty("CurrentHealth", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (hpProp != null) hpProp.SetValue(eh, 9999);
                    list.Add(eh);
                }
            }
            return list;
        }

        private void DisableSceneClutter()
        {
            string[] disableRoots =
            {
                "Enemy", "Apache", "Tank", "AreaStrikeSpawner", "CombatPhase",
                "SceneTransition", "BattleBanner", "ResultCanvas", "BattleFlow",
                "CornerBarrage", "ShieldTrooperSpawner", "BattleHUD", "PauseCanvas",
                "Canvas", "EndlessNightmare", "Tutorial", "SceneAudio"
            };
            foreach (string name in disableRoots)
            {
                GameObject go = GameObject.Find(name);
                if (go != null) go.SetActive(false);
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            if (target == null) return;
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null) fi.SetValue(target, value);
        }
    }
}
