#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 建立 Rio 的特殊技能「無人機轟炸」(Tools/STG/Build Drone Strike)：
// 1. 無人機 Prefab：CH0158 (Rio) 的無人機模型；登場演出 Prefab：CH0158 原作無人機動畫的開頭
// 2. 次數道具 Prefab (青色發光方塊，浮動旋轉)；盾兵的掉落由 ShieldTrooperBuilder 接上
// 3. 戰鬥場景的玩家掛上 PlayerDroneStrike (爆炸特效、音效)，並重建盾兵讓它掉道具
// 戰鬥場景有未存的修改時只建 Prefab、不動場景；可重複執行
public static class DroneStrikeBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/DroneStrike";
    private const string DronePath = Folder + "/Drone_CH0158.prefab";
    private const string EscortPath = Folder + "/DroneEscort_CH0158.prefab";
    private const string Ch0158Folder = "Assets/STG game/resources/model/CH0331_調月リオ/CH0158_調月リオ/";
    private const string DroneModelPath = Ch0158Folder + "bundles/Assets/_MX/Characters/CH0158/Animation/CH0158_Exs_Drone.glb";
    private const string DroneClipPath = Ch0158Folder + "Animation/CH0158_Exs_Drone.anim";
    // 模型裡動畫套用的節點 (動畫路徑從這裡算起)
    private const string DroneRig = "CH0158_Exs_Drone";
    // 攻擊無人機約 5m 寬、登場演出放大 15 倍：俯視鏡頭很遠，照角色比例 (原作角色約 1.6m，這裡 Rio 約 11m) 會小到只剩一個點
    private const float DroneScale = 30f;
    private const float EscortScale = 15f;
    // 登場演出播原作動畫的前 1 秒 (兩台無人機從上方降到角色身邊)，對上特寫的長度
    private const float EscortEndTime = 1f;
    public const string PickupPath = Folder + "/DroneChargePickup.prefab";
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string ExplosionPrefabPath = "Assets/STG game/resources/prefab/EnemyExplosion.prefab";
    private const string PickupEffectPath = "Assets/STG game/resources/prefab/HealPack/HealPack_Pickup.prefab";
    private const string AudioFolder = "Assets/STG game/resources/Audio/";
    private const string RioAudioFolder = "Assets/STG game/resources/model/CH0331_調月リオ/bundles/Assets/_MX/Characters/CH0331/Audio_CH0331/";
    private const string RioVoicePath = "Assets/STG game/resources/Audio/Voices/Voice_CH0331.asset";
    private static readonly Color DroneCyan = new Color(0.2f, 0.85f, 1f);

    [MenuItem("Tools/STG/Build Drone Strike")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "DroneStrike");

        GameObject drone = BuildDrone();
        GameObject escort = BuildEscort();
        AssetDatabase.DeleteAsset(Folder + "/Drone_Placeholder.prefab");
        BuildPickup();
        SetRioExSkillVoice();
        AssetDatabase.SaveAssets();
        WirePlayer(drone, escort);
        ShieldTrooperBuilder.Build();
        Debug.Log("[DroneStrikeBuilder] 已建立無人機轟炸");
    }

    // 攻擊用的無人機：CH0158 (Rio) 的無人機模型，模型裡有左右兩台 (綁在 bone_dron_L / R)，只留左邊那台、放到原點
    private static GameObject BuildDrone()
    {
        GameObject root = new GameObject("Drone_CH0158");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DroneModelPath));
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * DroneScale;
            Transform right = model.transform.Find(DroneRig + "/bone_root/bone_dron_R");
            if (right != null) right.localScale = Vector3.zero;
            Transform left = model.transform.Find(DroneRig + "/bone_root/bone_dron_L");
            if (left != null) model.transform.localPosition = -root.transform.InverseTransformPoint(left.position);
            NoShadows(model);
            return PrefabUtility.SaveAsPrefabAsset(root, DronePath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 發動時在 Rio 身邊播的登場演出：CH0158 原作的無人機動畫開頭 (兩台從上方降到角色身邊)，配合 Rio 的身高放大，播完自己移除
    private static GameObject BuildEscort()
    {
        GameObject root = new GameObject("DroneEscort_CH0158");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DroneModelPath));
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * EscortScale;
            NoShadows(model);
            ClipSegmentPlayer player = root.AddComponent<ClipSegmentPlayer>();
            SerializedObject settings = new SerializedObject(player);
            settings.FindProperty("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AnimationClip>(DroneClipPath);
            settings.FindProperty("target").objectReferenceValue = model.transform.Find(DroneRig).gameObject;
            settings.FindProperty("startTime").floatValue = 0f;
            settings.FindProperty("endTime").floatValue = EscortEndTime;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, EscortPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void NoShadows(GameObject target)
    {
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void BuildPickup()
    {
        GameObject root = new GameObject("DroneChargePickup");
        try
        {
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.5f;
            trigger.center = Vector3.up * 2f;

            GameObject model = new GameObject("Model");
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.up * 1.6f;
            Material glow = Material("DroneCharge_Glow", DroneCyan, DroneCyan * 2.5f);
            AddCube(model.transform, "Core", Vector3.one * 1.4f, Vector3.zero, Quaternion.Euler(45f, 0f, 45f), glow);

            DroneChargePickup pickup = root.AddComponent<DroneChargePickup>();
            SerializedObject settings = new SerializedObject(pickup);
            settings.FindProperty("model").objectReferenceValue = model.transform;
            settings.FindProperty("pickupEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PickupEffectPath);
            SetSound(settings, "pickupSound", "SE_Laser_02", 0.6f, 0f);
            settings.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PickupPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Rio 發動 EX 技能的語音
    private static void SetRioExSkillVoice()
    {
        CharacterVoiceSet rio = AssetDatabase.LoadAssetAtPath<CharacterVoiceSet>(RioVoicePath);
        if (rio == null)
        {
            Debug.LogWarning("[DroneStrikeBuilder] 找不到 Rio 的語音設定 " + RioVoicePath);
            return;
        }

        string voice = RioAudioFolder.Replace("Audio_CH0331/", "") + "ch0331_exskill_1.ogg";
        string[] found = AssetDatabase.FindAssets("ch0331_exskill_1 t:AudioClip", new[] { "Assets/STG game/resources/model/CH0331_調月リオ" });
        if (found.Length > 0) voice = AssetDatabase.GUIDToAssetPath(found[0]);
        SerializedObject settings = new SerializedObject(rio);
        SetSound(settings, "exSkill", voice, 1f, 0f);
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rio);
    }

    // 戰鬥場景的玩家 (有 PlayerLaser 的物件) 掛上無人機轟炸
    private static void WirePlayer(GameObject drone, GameObject escort)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[DroneStrikeBuilder] 戰鬥場景有未儲存的修改，只建立了 Prefab，沒有幫玩家掛上技能");
            return;
        }

        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        PlayerLaser laser = null;
        SkillCutIn cutIn = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (laser == null) laser = root.GetComponentInChildren<PlayerLaser>(true);
            if (cutIn == null) cutIn = root.GetComponentInChildren<SkillCutIn>(true);
        }

        if (cutIn == null) Debug.LogWarning("[DroneStrikeBuilder] 戰鬥場景的 HUD 沒有技能特寫，請先執行 Tools/STG/Build Battle HUD");

        if (laser == null)
        {
            Debug.LogWarning("[DroneStrikeBuilder] 戰鬥場景找不到玩家 (PlayerLaser)");
        }
        else
        {
            PlayerDroneStrike strike = laser.GetComponent<PlayerDroneStrike>();
            if (strike == null) strike = laser.gameObject.AddComponent<PlayerDroneStrike>();
            SerializedObject settings = new SerializedObject(strike);
            settings.FindProperty("cutIn").objectReferenceValue = cutIn;
            settings.FindProperty("dronePrefab").objectReferenceValue = drone;
            settings.FindProperty("escortPrefab").objectReferenceValue = escort;
            settings.FindProperty("impactEffectPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath);
            SetSound(settings, "launchSound", RioAudioFolder + "SFX_CH0331_Ex_Cast.ogg", 0.8f, 0f);
            SetSound(settings, "impactSound", RioAudioFolder + "SFX_CH0331_Ex_Hit_01.ogg", 0.6f, 0.05f);
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    private static void AddCube(Transform parent, string name, Vector3 size, Vector3 position, Quaternion rotation, Material material)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localRotation = rotation;
        cube.transform.localScale = size;
        MeshRenderer renderer = cube.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static Material Material(string name, Color color, Color emission)
    {
        string path = Folder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", color);
        material.SetColor("_EmissionColor", emission);
        if (emission.maxColorComponent > 0f) material.EnableKeyword("_EMISSION");
        else material.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void SetSound(SerializedObject settings, string field, string clipName, float volume, float minInterval)
    {
        AudioClip clip = null;
        foreach (string extension in new[] { ".wav", ".ogg", ".mp3" })
        {
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + clipName + extension);
            if (clip != null) break;
        }

        // 完整路徑 (含副檔名) 直接載入
        if (clip == null) clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipName);
        if (clip == null) Debug.LogWarning("[DroneStrikeBuilder] 找不到音檔 " + clipName);
        SerializedProperty sound = settings.FindProperty(field);
        sound.FindPropertyRelative("clip").objectReferenceValue = clip;
        sound.FindPropertyRelative("volume").floatValue = volume;
        sound.FindPropertyRelative("minInterval").floatValue = minInterval;
    }
}
#endif
