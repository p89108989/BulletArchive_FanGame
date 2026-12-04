#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 建立 Rio 的特殊技能「無人機轟炸」(Tools/STG/Build Drone Strike)：
// 1. 無人機組 Prefab：CH0158 (Rio) 的兩台無人機 + 原作演出動畫 (降下 → 繞圈 → 飛走)，白色材質
// 2. 次數道具 Prefab (青色發光方塊，浮動旋轉)；盾兵的掉落由 ShieldTrooperBuilder 接上
// 3. 戰鬥場景的玩家掛上 PlayerDroneStrike (爆炸特效、音效)，並重建盾兵讓它掉道具
// 戰鬥場景有未存的修改時只建 Prefab、不動場景；可重複執行
public static class DroneStrikeBuilder
{
    private const string Folder = "Assets/STG game/resources/prefab/DroneStrike";
    private const string SortiePath = Folder + "/DroneSortie_CH0158.prefab";
    private const string MuzzleFirePath = Folder + "/Drone_MuzzleFire.prefab";
    private const string Ch0158Folder = "Assets/STG game/resources/model/CH0331_調月リオ/CH0158_調月リオ/";
    private const string DroneModelPath = Ch0158Folder + "bundles/Assets/_MX/Characters/CH0158/Animation/CH0158_Exs_Drone.glb";
    private const string DroneClipPath = Ch0158Folder + "Animation/CH0158_Exs_Drone.anim";
    // 模型裡動畫套用的節點 (動畫路徑從這裡算起)
    private const string DroneRig = "CH0158_Exs_Drone";
    // 自發光強度 (乘在貼圖上)：太高會變成整片白光，看不出機身的明暗
    private const float DroneEmission = 0.45f;
    // 無人機機身的放大倍率 (疊在依目標體型的縮放上)：約 8~10m 寬，和砲台差不多大
    private const float DroneBodyScale = 5f;
    public const string PickupPath = Folder + "/DroneChargePickup.prefab";
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string ExplosionPrefabPath = "Assets/STG game/resources/prefab/EnemyExplosion.prefab";
    private const string PickupEffectPath = "Assets/STG game/resources/prefab/HealPack/HealPack_Pickup.prefab";
    private const string AudioFolder = "Assets/STG game/resources/Audio/";
    private const string RioAudioFolder = "Assets/STG game/resources/model/CH0331_調月リオ/bundles/Assets/_MX/Characters/CH0331/Audio_CH0331/";
    private static readonly Color DroneCyan = new Color(0.2f, 0.85f, 1f);

    [MenuItem("Tools/STG/Build Drone Strike")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "DroneStrike");

        GameObject sortie = BuildSortie();
        // 舊版：從 Rio 飛過去的單台無人機、Rio 身邊的登場演出
        AssetDatabase.DeleteAsset(Folder + "/Drone_Placeholder.prefab");
        AssetDatabase.DeleteAsset(Folder + "/Drone_CH0158.prefab");
        AssetDatabase.DeleteAsset(Folder + "/DroneEscort_CH0158.prefab");
        BuildPickup();
        // 各角色 F / Q 技能語音 (Rio 的 Q = ch0331_exskill_2) 統一由 GameplayAudioSetup 設定
        GameplayAudioSetup.GetOrCreateVoiceSets();
        AssetDatabase.SaveAssets();
        WirePlayer(sortie);
        ShieldTrooperBuilder.Build();
        Debug.Log("[DroneStrikeBuilder] 已建立無人機轟炸");
    }

    // 一組無人機 (左右兩台)：CH0158 原作的無人機演出 (從上方降下 → 繞圈 → 往上飛走) 整段播完後移除；
    // 實際大小由 PlayerDroneStrike 依目標體型縮放 (這裡是 1 倍)
    private static GameObject BuildSortie()
    {
        GameObject root = new GameObject("DroneSortie_CH0158");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DroneModelPath));
            model.transform.SetParent(root.transform, false);
            Material body = DroneBodyMaterial();
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.sharedMaterial = body;
            }

            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DroneClipPath);
            ClipSegmentPlayer player = root.AddComponent<ClipSegmentPlayer>();
            SerializedObject settings = new SerializedObject(player);
            settings.FindProperty("clip").objectReferenceValue = clip;
            settings.FindProperty("target").objectReferenceValue = model.transform.Find(DroneRig).gameObject;
            settings.FindProperty("startTime").floatValue = 0f;
            settings.FindProperty("endTime").floatValue = clip != null ? clip.length : 6.33f;
            settings.ApplyModifiedPropertiesWithoutUndo();

            // 繞圈半徑收緊 + 開火火光 (沿用盾兵的槍口火光)
            DroneSortieVisual visual = root.AddComponent<DroneSortieVisual>();
            SerializedObject visualSettings = new SerializedObject(visual);
            // 模型裡左右兩台共用一個網格：只用左邊那台，右邊那台每幀縮成 0
            SerializedProperty drones = visualSettings.FindProperty("drones");
            drones.arraySize = 1;
            drones.GetArrayElementAtIndex(0).objectReferenceValue = model.transform.Find(DroneRig + "/bone_root/bone_dron_L");
            SerializedProperty hidden = visualSettings.FindProperty("hiddenDrones");
            hidden.arraySize = 1;
            hidden.GetArrayElementAtIndex(0).objectReferenceValue = model.transform.Find(DroneRig + "/bone_root/bone_dron_R");
            visualSettings.FindProperty("muzzleFlashPrefab").objectReferenceValue = BuildMuzzleFire();
            visualSettings.FindProperty("flashScale").floatValue = 1f;
            // 機身另外放大 (繞圈路徑與高度不變)：俯視鏡頭很遠，照動畫比例只有一個小白點
            visualSettings.FindProperty("bodyScale").floatValue = DroneBodyScale;
            visualSettings.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, SortiePath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 無人機開火的火光：往開火方向噴出的橘色火舌 (STG/FxSprite 的 Flame 形狀、Forward 朝向) + 槍口一小團橘色光暈，播完刪除
    private static GameObject BuildMuzzleFire()
    {
        GameObject root = new GameObject("Drone_MuzzleFire");
        try
        {
            FxSpriteBurst burst = root.AddComponent<FxSpriteBurst>();
            SerializedObject settings = new SerializedObject(burst);
            SerializedProperty emitters = settings.FindProperty("emitters");
            emitters.arraySize = 2;
            Color orange = new Color(1f, 0.56f, 0.1f, 1f);
            Color amber = new Color(1f, 0.76f, 0.2f, 1f);
            ShieldTrooperBuilder.Emitter(emitters.GetArrayElementAtIndex(0), FxMaterial("Fx_Flame", 6, 3, 0.85f), orange, amber,
                2, 0f, 0.12f, Vector2.zero, 0f, Vector2.zero, Vector2.zero, 0f, new Vector2(3.5f, 4.8f), 1.3f, 0.025f, 0f, 0.35f);
            ShieldTrooperBuilder.Emitter(emitters.GetArrayElementAtIndex(1), FxMaterial("Fx_FireGlow", 0, 1, 0.25f), amber, orange,
                1, 0f, 0.09f, Vector2.zero, 0f, Vector2.zero, Vector2.zero, 0f, new Vector2(2f, 2f), 1.2f, 0.02f, 0f, 0.3f);
            settings.FindProperty("finish").enumValueIndex = (int)FxSpriteBurst.Finish.Destroy;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, MuzzleFirePath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Material FxMaterial(string name, int shape, int facing, float whiteCore)
    {
        string path = Folder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("STG/FxSprite"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetFloat("_Shape", shape);
        material.SetFloat("_Billboard", facing);
        material.SetFloat("_WhiteCore", whiteCore);
        EditorUtility.SetDirty(material);
        return material;
    }

    // glb 的材質是金屬度 1，在 URP 光照下幾乎全黑：改用同一張調色盤貼圖、金屬度 0 的 Lit，加一點同貼圖的自發光讓陰影面也是白的
    private static Material DroneBodyMaterial()
    {
        Texture texture = null;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(DroneModelPath))
        {
            if (asset is Texture2D found) texture = found;
        }

        string path = Folder + "/Drone_CH0158_Body.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 0.35f);
        material.SetTexture("_EmissionMap", texture);
        material.SetColor("_EmissionColor", Color.white * DroneEmission);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(material);
        return material;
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

    // 戰鬥場景的玩家 (有 PlayerLaser 的物件) 掛上無人機轟炸
    private static void WirePlayer(GameObject sortie)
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
            settings.FindProperty("sortiePrefab").objectReferenceValue = sortie;
            // 俯視鏡頭很遠：照角色比例會小到只剩一個點
            settings.FindProperty("scaleRange").vector2Value = new Vector2(16f, 36f);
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
