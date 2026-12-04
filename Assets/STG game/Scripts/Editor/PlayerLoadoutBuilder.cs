#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 戰鬥場景的可操作角色設定 (Tools/STG/Setup Player Loadout)：
// 1. 建立各角色的設定檔 (CharacterProfile)：已存在的不覆蓋，Inspector 上調過的數值會保留
// 2. 把還沒放進場景的角色模型掛到玩家底下 (和 Rio 的 CH0331 同一層，動畫路徑才對得上)，預設隱藏
// 3. 重建護盾外皮 (每個角色一份)、設定 WeaponAim 與 PlayerLoadout、HUD 加上依角色換圖的 CharacterHudView
// 會儲存戰鬥場景，場景有未存的修改時不執行；可重複執行
public static class PlayerLoadoutBuilder
{
    private const string ScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string ProfileFolder = "Assets/STG game/resources/prefab/Characters";
    private const string SelectionPath = "Assets/STG game/resources/prefab/CharacterSelect/GameSelection.asset";
    private const string AnimationFolder = "Assets/STG game/resources/model/animation/";
    private const string PortraitFolder = "Assets/STG game/resources/model/BattleUI/02_Tactics/01_Character/";
    private const string IconFolder = "Assets/STG game/resources/model/BattleUI/Skillicon/";
    private const string FullArtFolder = "Assets/STG game/resources/model/BattleUI/charaterfullimg/";
    private const string ArmorFxPath = ProfileFolder + "/Toki_ArmorTransformFx.prefab";

    // 一個角色要放進場景的資料
    private class CharacterSpec
    {
        public string id;
        public string displayName;
        public string profileName;
        public string modelPath;
        public string controllerPath;
        public string gripClip;
        public string portraitPath;
        public string burstIconPath;
        public string burstName;
        public string specialIconPath;
        public string specialName;
        // Q 特寫：從立繪裁出眼睛一帶 (像素，左上原點)
        public string cutInArtPath;
        public RectInt cutInEyes;
        public float shotsPerSecond;
        public int shotDamage;
        public PlayerShotMode shotMode;
        public PlayerBurstMode burstMode;
        // 平常型態不顯示的網格 (動畫不會開關它們)
        public string[] hiddenMeshes = new string[0];
        // 換成非金屬材質複本並烘上預設嘴型 (glb 材質預設全金屬會發暗)；Rio 早就用自己的材質 (RioMouthBuilder)，不重做
        public bool bakeMaterials = true;
    }

    private static readonly CharacterSpec Rio = new CharacterSpec
    {
        id = "CH0331",
        displayName = "調月リオ",
        profileName = "CharacterProfile_Rio",
        modelPath = "Assets/STG game/resources/model/CH0331_調月リオ/bundles/Assets/_MX/AddressableAsset/Character/CH0331/CH0331.glb",
        controllerPath = AnimationFolder + "Rio_BA.controller",
        gripClip = "CH0331_Normal_Attack_Ing",
        portraitPath = PortraitFolder + "Skill_Portrait_CH0331.png",
        burstIconPath = IconFolder + "調月リオ/COMMON_SKILLICON_EN0004_SCENARIOEXSKILL01.png",
        burstName = "Burst",
        specialIconPath = IconFolder + "調月リオ/COMMON_SKILLICON_CROSS.png",
        specialName = "Drone",
        cutInArtPath = FullArtFolder + "Rio_(Winter)_00.png",
        cutInEyes = new RectInt(360, 235, 190, 66),
        shotsPerSecond = 4f,
        shotDamage = 2,
        bakeMaterials = false,
    };

    // Toki：一般射擊是三連射 (半自動，每發 3)，F 是綠色全自動子彈；Q 外骨骼的特寫用 Abi-Eshuh 立繪
    private static readonly CharacterSpec Toki = new CharacterSpec
    {
        id = "CH0187",
        displayName = "飛鳥馬トキ",
        profileName = "CharacterProfile_Toki",
        modelPath = "Assets/STG game/resources/model/CH0187_飛鳥馬トキ/bundles/Assets/_MX/AddressableAsset/Character/CH0187/CH0187.glb",
        controllerPath = AnimationFolder + "Toki_BA.controller",
        gripClip = "CH0187_Normal_Attack_Ing01",
        portraitPath = PortraitFolder + "Skill_Portrait_CH0187.png",
        burstIconPath = IconFolder + "飛鳥馬トキ/COMMON_SKILLICON_FAN.png",
        burstName = "Burst",
        specialIconPath = IconFolder + "飛鳥馬トキ/SKILLICON_CH0187_EXSKILL.png",
        specialName = "Armor",
        cutInArtPath = FullArtFolder + "Toki_(Abi-Eshuh_mode)_00.png",
        cutInEyes = new RectInt(742, 234, 104, 36),
        shotsPerSecond = 4f,
        shotDamage = 3,
        shotMode = PlayerShotMode.Volley,
        burstMode = PlayerBurstMode.GreenShots,
        // A_Body = 女僕裝 (平常)；B_Body = 緊身戰鬥服、Machine = 外骨骼 (Q 裝甲型態才顯示)
        hiddenMeshes = new[] { "CH0187_B_Body", "CH0187_Machine" },
    };

    private static readonly CharacterSpec[] Characters = { Rio, Toki };

    [MenuItem("Tools/STG/Setup Player Loadout")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[PlayerLoadoutBuilder] 戰鬥場景有未儲存的修改，請先存檔");
            return;
        }

        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        PlayerLaser laser = FindInScene<PlayerLaser>(scene);
        if (laser == null) Debug.LogWarning("[PlayerLoadoutBuilder] 戰鬥場景找不到玩家 (PlayerLaser)");
        else
        {
            Setup(scene, laser);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[PlayerLoadoutBuilder] 已設定玩家的角色換裝");
        }

        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    private static void Setup(Scene scene, PlayerLaser laser)
    {
        Transform player = laser.transform;
        Transform rioModel = player.Find(Rio.id);
        CharacterProfile[] profiles = new CharacterProfile[Characters.Length];
        Transform[] models = new Transform[Characters.Length];
        for (int i = 0; i < Characters.Length; i++)
        {
            profiles[i] = GetOrCreateProfile(Characters[i], laser);
            models[i] = player.Find(Characters[i].id);
            if (models[i] == null) models[i] = PlaceModel(Characters[i], player, rioModel);
            foreach (string mesh in Characters[i].hiddenMeshes)
            {
                Transform hidden = models[i].Find(mesh);
                if (hidden != null) hidden.gameObject.SetActive(false);
            }

            if (Characters[i].bakeMaterials) BakeMaterials(Characters[i], models[i]);
            EyeLockInstaller.ApplyTo(models[i].gameObject);
        }

        // 外皮複製每個角色的網格：模型都放好之後再重建
        ShieldRimBuilder.Build(scene);

        WeaponAim aim = laser.GetComponent<WeaponAim>();
        if (aim == null) aim = laser.gameObject.AddComponent<WeaponAim>();
        SerializedObject aimSettings = new SerializedObject(aim);
        aimSettings.FindProperty("aimSource").objectReferenceValue = laser;
        aimSettings.FindProperty("gripSampleRoot").objectReferenceValue = laser.gameObject;
        aimSettings.ApplyModifiedPropertiesWithoutUndo();

        PlayerLoadout loadout = laser.GetComponent<PlayerLoadout>();
        if (loadout == null) loadout = laser.gameObject.AddComponent<PlayerLoadout>();
        SerializedObject settings = new SerializedObject(loadout);
        settings.FindProperty("gameSelection").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameSelection>(SelectionPath);
        settings.FindProperty("animator").objectReferenceValue = laser.GetComponent<Animator>();
        settings.FindProperty("laser").objectReferenceValue = laser;
        settings.FindProperty("weaponAim").objectReferenceValue = aim;
        SerializedProperty rigs = settings.FindProperty("characters");
        rigs.arraySize = Characters.Length;
        for (int i = 0; i < Characters.Length; i++)
        {
            SerializedProperty rig = rigs.GetArrayElementAtIndex(i);
            Transform model = models[i];
            rig.FindPropertyRelative("profile").objectReferenceValue = profiles[i];
            rig.FindPropertyRelative("model").objectReferenceValue = model.gameObject;
            rig.FindPropertyRelative("hand").objectReferenceValue = FindDeep(model, "Bip001 R Hand");
            rig.FindPropertyRelative("weapon").objectReferenceValue = FindDeep(model, "Bip001_Weapon");
            rig.FindPropertyRelative("muzzle").objectReferenceValue = FindDeep(model, "fire_01");
            SetArray(rig.FindPropertyRelative("skills"), Characters[i] == Rio ? new Object[] { laser.GetComponent<PlayerDroneStrike>() }
                : Characters[i] == Toki ? new Object[] { SetupArmorForm(laser, model, aim) } : new Object[0]);
            SetArray(rig.FindPropertyRelative("extraObjects"), FindRims(player, Characters[i].id));
        }

        settings.ApplyModifiedPropertiesWithoutUndo();

        // 編輯時只顯示第一個角色 (Rio)，遊戲開始由 PlayerLoadout 依選擇切換
        for (int i = 0; i < models.Length; i++)
        {
            models[i].gameObject.SetActive(i == 0);
            foreach (Object rim in FindRims(player, Characters[i].id)) ((GameObject)rim).SetActive(i == 0);
        }

        PauseController hud = FindInScene<PauseController>(scene);
        if (hud != null) BattleHudBuilder.AddCharacterView(hud.transform.root.gameObject);
        else Debug.LogWarning("[PlayerLoadoutBuilder] 戰鬥場景找不到 HUD (PauseController)");
    }

    // Toki 的 Q (外骨骼裝甲)：女僕裝 ⇄ 戰鬥服 + 外骨骼、裝甲 Controller、左右兩挺機槍的槍口、光束砲口 fire_05；
    // 光束外觀和 F 共用，特寫和 Rio 的 Q 共用同一個 HUD 特寫
    private static PlayerArmorForm SetupArmorForm(PlayerLaser laser, Transform model, WeaponAim aim)
    {
        PlayerArmorForm armor = laser.GetComponent<PlayerArmorForm>();
        if (armor == null) armor = laser.gameObject.AddComponent<PlayerArmorForm>();
        SerializedObject settings = new SerializedObject(armor);
        SetArray(settings.FindProperty("normalObjects"), new Object[] { FindDeep(model, "CH0187_A_Body").gameObject });
        SetArray(settings.FindProperty("armorObjects"), new Object[] { FindDeep(model, "CH0187_B_Body").gameObject, FindDeep(model, "CH0187_Machine").gameObject });
        settings.FindProperty("armorController").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimationFolder + "Toki_Armor_BA.controller");
        SetArray(settings.FindProperty("disabledWhileArmored"), new Object[] { aim });
        SetArray(settings.FindProperty("gunMuzzles"), new Object[] { FindDeep(model, "fire_02"), EnsureRightGunMuzzle(model) });
        settings.FindProperty("cannonMuzzle").objectReferenceValue = FindDeep(model, "fire_05");
        settings.FindProperty("cannonBeamPrefab").objectReferenceValue = TokiCannonFxBuilder.BuildBeam();
        settings.FindProperty("cannonChargeOrbPrefab").objectReferenceValue = TokiCannonFxBuilder.BuildChargeOrb();
        PlayerDroneStrike strike = laser.GetComponent<PlayerDroneStrike>();
        if (strike != null) settings.FindProperty("cutIn").objectReferenceValue = new SerializedObject(strike).FindProperty("cutIn").objectReferenceValue;
        settings.FindProperty("transformEffectPrefab").objectReferenceValue = HealPackBuilder.BuildArmorTransformFx(ArmorFxPath);
        settings.FindProperty("releaseShellPrefab").objectReferenceValue = BuildReleaseShell(model);
        settings.FindProperty("releaseShellAnchor").objectReferenceValue = FindDeep(model, "bone_root");
        settings.ApplyModifiedPropertiesWithoutUndo();
        return armor;
    }

    // 變回時留下的外骨骼空殼，照原作 FX_CH0187_FormRelease_Machine 的階層：根 → Pos (轉成 Z 軸朝上) → 網格 (蹲著的外骨骼 Machine123)。
    // 網格與動作從 BA 匯出檔複製到 ShellFolder；材質用外骨骼材質的透明複本 (才能淡出)
    private const string ShellFolder = "Assets/STG game/resources/model/CH0187_飛鳥馬トキ/FormRelease/";
    private const string ShellPath = ProfileFolder + "/Toki_ReleasedArmorShell.prefab";

    private static GameObject BuildReleaseShell(Transform model)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShellFolder + "CH0187_Machine123.asset");
        AnimationClip motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(ShellFolder + "CH0187_FormRelease_Machine.anim");
        Transform machine = FindDeep(model, "CH0187_Machine");
        if (mesh == null || motion == null || machine == null)
        {
            Debug.LogError("[PlayerLoadoutBuilder] 外骨骼空殼缺少網格、動作或 CH0187_Machine (" + ShellFolder + ")");
            return null;
        }

        GameObject root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(ShellPath));
        Transform pos = new GameObject("Pos").transform;
        pos.SetParent(root.transform, false);
        pos.localRotation = new Quaternion(0.6272114f, -0.3265056f, -0.3265056f, -0.6272114f);
        GameObject shell = new GameObject("CH0187_FormRelease_Machine");
        shell.transform.SetParent(pos, false);
        shell.transform.localPosition = new Vector3(-0.2598486f, 0.3711023f, 0f);
        shell.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = shell.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = TransparentCopy(machine.GetComponent<Renderer>().sharedMaterial, ProfileFolder + "/CH0187_Materials/CH0187_Machine_Shell.mat");

        ReleasedArmorShell component = root.AddComponent<ReleasedArmorShell>();
        SerializedObject settings = new SerializedObject(component);
        settings.FindProperty("shell").objectReferenceValue = shell.transform;
        settings.FindProperty("motion").objectReferenceValue = motion;
        SetArray(settings.FindProperty("renderers"), new Object[] { renderer });
        settings.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ShellPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // glTF Shader Graph 材質改成透明 (alpha blend)：保留深度寫入，複雜的外骨骼網格才不會前後亂疊
    private static Material TransparentCopy(Material source, string path)
    {
        Material copy = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (copy == null)
        {
            copy = new Material(source);
            AssetDatabase.CreateAsset(copy, path);
        }
        else
        {
            copy.shader = source.shader;
            copy.CopyPropertiesFromMaterial(source);
        }

        copy.SetFloat("_Surface", 1f);
        copy.SetFloat("_Blend", 0f);
        copy.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        copy.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        copy.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        copy.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        copy.SetFloat("_ZWrite", 1f);
        copy.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        copy.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(copy);
        return copy;
    }

    // 外骨骼右臂機槍的槍口：BA 原始骨架是 Arm_R_05/fire_03，glb 卻把 fire_03 放到左臂底下，右臂沒有槍口。
    // 照原始的區域位置補一個 (重複執行沿用同一個)
    private static Transform EnsureRightGunMuzzle(Transform model)
    {
        Transform arm = FindDeep(model, "bone_Machine_Arm_R_05");
        if (arm == null) return null;

        Transform muzzle = arm.Find("fire_03");
        if (muzzle == null)
        {
            muzzle = new GameObject("fire_03").transform;
            muzzle.SetParent(arm, false);
        }

        muzzle.localPosition = new Vector3(-0.52f, -0.004f, -0.001f);
        muzzle.localRotation = new Quaternion(0.012f, -0.707f, 0.012f, 0.707f);
        return muzzle;
    }

    // 材質複本存在 Characters/<角色ID>_Materials；重複執行會覆寫同一份
    private static void BakeMaterials(CharacterSpec spec, Transform model)
    {
        if (!AssetDatabase.IsValidFolder(ProfileFolder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "Characters");
        string folder = ProfileFolder + "/" + spec.id + "_Materials";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(ProfileFolder, spec.id + "_Materials");
        CharacterMouthBaker.ApplyTo(model.gameObject, spec.id, folder);
        NonMetalMaterials.ApplyTo(model.gameObject, folder);
    }

    // glb 的根底下有同名節點 CH0xxx (骨架與網格的空節點)，網格本體卻在根的第一層：
    // 把網格搬進同名節點取代空節點 (動畫開關網格的路徑是 CH0xxx/CH0xxx_Body)，再把節點掛到玩家底下
    private static Transform PlaceModel(CharacterSpec spec, Transform player, Transform reference)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(spec.modelPath);
        if (asset == null)
        {
            Debug.LogError("[PlayerLoadoutBuilder] 找不到模型 " + spec.modelPath);
            return null;
        }

        GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(asset, player.gameObject.scene);
        PrefabUtility.UnpackPrefabInstance(temp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Transform model = temp.transform.Find(spec.id);
        for (int i = temp.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = temp.transform.GetChild(i);
            if (child == model || child.GetComponent<SkinnedMeshRenderer>() == null) continue;

            Transform placeholder = model.Find(child.name);
            int index = placeholder != null ? placeholder.GetSiblingIndex() : model.childCount;
            child.SetParent(model, true);
            if (placeholder != null) Object.DestroyImmediate(placeholder.gameObject);
            child.SetSiblingIndex(Mathf.Min(index, model.childCount - 1));
        }

        model.SetParent(player, false);
        if (reference != null)
        {
            model.localPosition = reference.localPosition;
            model.localRotation = reference.localRotation;
            model.localScale = reference.localScale;
        }

        Object.DestroyImmediate(temp);
        FxMeshHider.ApplyTo(model.gameObject);
        return model;
    }

    private static CharacterProfile GetOrCreateProfile(CharacterSpec spec, PlayerLaser laser)
    {
        string path = ProfileFolder + "/" + spec.profileName + ".asset";
        CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(path);
        if (profile != null) return profile;

        if (!AssetDatabase.IsValidFolder(ProfileFolder)) AssetDatabase.CreateFolder("Assets/STG game/resources/prefab", "Characters");
        profile = ScriptableObject.CreateInstance<CharacterProfile>();
        AssetDatabase.CreateAsset(profile, path);

        SerializedObject laserSettings = new SerializedObject(laser);
        SerializedObject settings = new SerializedObject(profile);
        settings.FindProperty("characterId").stringValue = spec.id;
        settings.FindProperty("displayName").stringValue = spec.displayName;
        settings.FindProperty("animatorController").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(spec.controllerPath);
        settings.FindProperty("gripClip").objectReferenceValue = FindClip(spec.modelPath, spec.gripClip);
        settings.FindProperty("weapon.shotsPerSecond").floatValue = spec.shotsPerSecond;
        settings.FindProperty("weapon.shotDamage").intValue = spec.shotDamage;
        settings.FindProperty("weapon.shotMode").enumValueIndex = (int)spec.shotMode;
        settings.FindProperty("weapon.burstMode").enumValueIndex = (int)spec.burstMode;
        // F 大招目前各角色相同：沿用場景上 PlayerLaser 已調好的數值
        settings.FindProperty("weapon.burstDuration").floatValue = laserSettings.FindProperty("burstDuration").floatValue;
        settings.FindProperty("weapon.burstEnergyCost").floatValue = laserSettings.FindProperty("burstEnergyCost").floatValue;
        settings.FindProperty("weapon.burstDamagePerTick").intValue = laserSettings.FindProperty("damagePerTick").intValue;
        settings.FindProperty("weapon.burstTickInterval").floatValue = laserSettings.FindProperty("tickInterval").floatValue;
        settings.FindProperty("portrait").objectReferenceValue = LoadSprite(spec.portraitPath);
        settings.FindProperty("burstIcon").objectReferenceValue = LoadSprite(spec.burstIconPath);
        settings.FindProperty("burstName").stringValue = spec.burstName;
        settings.FindProperty("specialIcon").objectReferenceValue = LoadSprite(spec.specialIconPath);
        settings.FindProperty("specialName").stringValue = spec.specialName;
        Texture2D eyes = BattleHudBuilder.BakeCutInEyes(spec.cutInArtPath, spec.cutInEyes, "CutIn_" + spec.id + "_Eyes.png");
        settings.FindProperty("cutInTexture").objectReferenceValue = eyes;
        if (eyes != null) settings.FindProperty("cutInRect").rectIntValue = new RectInt(0, 0, eyes.width, eyes.height);
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return profile;
    }

    // 圖片可能還是 Default 類型 (HUD 建置時才轉成 Sprite)：沒有 Sprite 就轉一次
    private static Sprite LoadSprite(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("[PlayerLoadoutBuilder] 找不到圖片 " + path);
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // 護盾外皮 (ShieldRimBuilder 建在藍、黃護盾底下，名稱 Rim_CH0xxx_*)
    private static Object[] FindRims(Transform player, string id)
    {
        System.Collections.Generic.List<Object> rims = new System.Collections.Generic.List<Object>();
        foreach (SkinnedMeshRenderer renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (renderer.name.StartsWith("Rim_" + id)) rims.Add(renderer.gameObject);
        }

        return rims.ToArray();
    }

    private static void SetArray(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }

        return null;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name) return t;
        }

        return null;
    }

    // glb 內的動畫名稱帶有雜湊後綴 (例如 CH0331_Normal_Idle--79c8...)，以前綴比對
    private static AnimationClip FindClip(string modelPath, string name)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
        {
            if (asset is AnimationClip clip && clip.name.StartsWith(name + "--")) return clip;
        }

        Debug.LogError("[PlayerLoadoutBuilder] 找不到動畫 " + name);
        return null;
    }
}
#endif
