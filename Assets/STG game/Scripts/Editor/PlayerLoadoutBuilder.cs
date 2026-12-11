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
        // 放 F 大招時左上對話框的台詞 (使用者 2026-12-11 指定)
        public string burstLine;
        public string specialIconPath;
        public string specialName;
        // Q 特寫：從立繪裁出眼睛一帶 (像素，左上原點)
        public string cutInArtPath;
        public RectInt cutInEyes;
        // Q 特寫帶的代表色 (Rio 保留 HUD 原本的紅色 = Color.clear)
        public Color cutInTint = Color.clear;
        public float shotsPerSecond;
        public int shotDamage;
        public PlayerShotMode shotMode;
        public PlayerBurstMode burstMode;
        // 一般射擊每組幾發 / 組間隔 / 子彈粗細 (只在新建設定檔時寫入；0 = 用設定檔預設)
        public int volleyCount;
        public float volleyCooldown;
        public float shotScale;
        // 子彈長度 (m，0 = PlayerLaser 預設，和 Rio / Toki 一樣)；每次執行都會寫回設定檔
        public float shotLength;
        // 粗子彈用一般混合的材質 (加亮的黃色疊在淺藍場地上會變白)；false = 子彈 Prefab 原本的加亮材質
        public bool solidShots;
        // 放進場景時要刪掉的節點 (例如 Arisu glb 裡 BA 的 EX 特寫相機 EX_Root)
        public string[] removedNodes = new string[0];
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
        burstLine = "敵方敗局已定。",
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
        burstLine = "時，出動。",
        specialIconPath = IconFolder + "飛鳥馬トキ/SKILLICON_CH0187_EXSKILL.png",
        specialName = "Armor",
        cutInArtPath = FullArtFolder + "Toki_(Abi-Eshuh_mode)_00.png",
        cutInEyes = new RectInt(742, 234, 104, 36),
        // 使用者指定：Toki 的特寫用靛色
        cutInTint = new Color(0.3f, 0.2f, 0.85f, 1f),
        shotsPerSecond = 4f,
        shotDamage = 3,
        shotMode = PlayerShotMode.Volley,
        burstMode = PlayerBurstMode.GreenShots,
        // A_Body = 女僕裝 (平常)；B_Body = 緊身戰鬥服、Machine = 外骨骼 (Q 裝甲型態才顯示)
        hiddenMeshes = new[] { "CH0187_B_Body", "CH0187_Machine" },
    };

    // Arisu：一般射擊一發一發 (射速慢、單發 6、子彈粗)，F 是五發拋物線能量球，Q 全彈發射；特寫天藍色。
    // 技能圖示 (使用者指定)：F = SELECTEXSKILL、Q = EXTRAPASSIVESKILL
    private static readonly CharacterSpec Arisu = new CharacterSpec
    {
        id = "CH0334",
        displayName = "天童アリス",
        profileName = "CharacterProfile_Arisu",
        modelPath = "Assets/STG game/resources/model/CH0334_天童アリス/bundles/Assets/_MX/AddressableAsset/Character/CH0334/CH0334.glb",
        controllerPath = AnimationFolder + "Arisu_BA.controller",
        gripClip = "CH0334_Normal_Attack_Ing",
        portraitPath = PortraitFolder + "Skill_Portrait_CH0334.png",
        burstIconPath = IconFolder + "天童アリス/SKILLICON_CH0334_SELECTEXSKILL.png",
        burstName = "Burst",
        burstLine = "這就是愛麗絲的全力！光啊！",
        specialIconPath = IconFolder + "天童アリス/SKILLICON_CH0334_EXTRAPASSIVESKILL.png",
        specialName = "Full Burst",
        // 使用者 2026-12-07 指定改用戰損立繪 (原檔是 WebP，已轉成 PNG)
        cutInArtPath = FullArtFolder + "Arisu_(Battle,_wounded)_00.png",
        cutInEyes = new RectInt(525, 258, 130, 50),
        cutInTint = new Color(0.35f, 0.78f, 1f, 1f),
        shotsPerSecond = 1.5f,
        shotDamage = 6,
        shotMode = PlayerShotMode.Volley,
        volleyCount = 1,
        volleyCooldown = 0.65f,
        shotScale = 2.2f,
        // 使用者 2026-12-07：調回原本加亮的光 (不用一般混合的材質)
        solidShots = false,
        burstMode = PlayerBurstMode.LobbedOrbs,
        removedNodes = new[] { "EX_Root" },
    };

    // Wakamo (使用者 2026-12-07 指定)：一般射擊 = 彈匣 (4 發，第 4 發 ×1.5)，每發 8、間隔 0.8 秒、綠色貫穿；
    // F = 快速裝填 (COMMON_SKILLICON_RELOAD)、Q = 全體印記 10 秒後引爆 (SKILLICON_CH0175_PUBLICSKILL)。
    // 特寫用和服立繪 (原檔是 WebP，已轉成 PNG)；特寫帶紫色。
    // 子彈：線條、粗細 1.3 倍、和 Toki F 一樣的綠光；長度和 Rio / Toki 一樣 (20 m 太長)
    private static readonly CharacterSpec Wakamo = new CharacterSpec
    {
        id = "CH0175",
        displayName = "狐坂ワカモ",
        profileName = "CharacterProfile_Wakamo",
        modelPath = "Assets/STG game/resources/model/CH0175_狐坂ワカモ/bundles/Assets/_MX/AddressableAsset/Character/CH0175/CH0175.glb",
        controllerPath = AnimationFolder + "Wakamo_BA.controller",
        gripClip = "CH0175_Normal_Attack_Ing",
        portraitPath = PortraitFolder + "Skill_Portrait_CH0175.png",
        burstIconPath = IconFolder + "狐坂ワカモ/COMMON_SKILLICON_RELOAD.png",
        burstName = "Reload",
        burstLine = "與您共度的這段時光……被打擾了呢。",
        specialIconPath = IconFolder + "狐坂ワカモ/SKILLICON_CH0175_PUBLICSKILL.png",
        specialName = "Detonate",
        cutInArtPath = FullArtFolder + "Wakamo_(Kimono)_00.png",
        cutInEyes = new RectInt(250, 318, 110, 44),
        // 使用者 2026-12-07：Rio 紅、Toki 靛、Arisu 天藍、Wakamo 紫
        cutInTint = new Color(0.62f, 0.22f, 0.95f, 1f),
        shotsPerSecond = 1.25f,
        shotDamage = 8,
        shotMode = PlayerShotMode.Magazine,
        volleyCount = 1,
        volleyCooldown = 0.8f,
        // 使用者 2026-12-08：粗 1.3 倍；顏色和 Toki F 的綠色子彈一樣 (子彈 Prefab 原本加亮的光)
        shotScale = 1.3f,
        solidShots = false,
        burstMode = PlayerBurstMode.QuickReload,
        // 傘只在原作的部分動作裡出現，平常拿在手上會擋住槍
        hiddenMeshes = new[] { "CH0175_Umbrella" },
    };

    private static readonly CharacterSpec[] Characters = { Rio, Toki, Arisu, Wakamo };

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
            ApplyPlayerShotColors(laser);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[PlayerLoadoutBuilder] 已設定玩家的角色換裝");
        }

        if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
    }

    // 玩家子彈的藍 / 黃 (偏白的淡色)：和敵方子彈的飽和色區分，一眼看得出哪些是自己射的。
    // 藍色略偏紫，太接近青色會融進淺藍場地
    private static readonly Color PlayerShotBlue = new Color(0.5f, 0.6f, 1f, 1f);
    private static readonly Color PlayerShotYellow = new Color(1f, 0.93f, 0.55f, 1f);

    private static void ApplyPlayerShotColors(PlayerLaser laser)
    {
        SerializedObject settings = new SerializedObject(laser);
        settings.FindProperty("blueColor").colorValue = PlayerShotBlue;
        settings.FindProperty("yellowColor").colorValue = PlayerShotYellow;
        settings.ApplyModifiedPropertiesWithoutUndo();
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
            foreach (string node in Characters[i].removedNodes)
            {
                Transform removed = FindDeep(models[i], node);
                if (removed != null) Object.DestroyImmediate(removed.gameObject);
            }

            ApplyCutInTint(profiles[i], Characters[i]);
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
                : Characters[i] == Toki ? new Object[] { SetupArmorForm(laser, model, aim) }
                : Characters[i] == Arisu ? SetupArisu(laser, model)
                : Characters[i] == Wakamo ? SetupWakamo(laser, model) : new Object[0]);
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
        if (hud != null)
        {
            BattleHudBuilder.AddCharacterView(hud.transform.root.gameObject);
            BattleHudBuilder.AddMagazineBar(hud.transform.root.gameObject, LoadSprite(BulletIconPath), MagazineCapacity);
            BattleHudBuilder.AddStatsPanel(hud.transform.root.gameObject);
            BattleHudBuilder.WireCutInTint(hud.transform.root.GetComponentInChildren<SkillCutIn>(true));
        }
        else Debug.LogWarning("[PlayerLoadoutBuilder] 戰鬥場景找不到 HUD (PauseController)");

        ExcludeFromSkillTargets(FindInScene<ApacheGunship>(scene));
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

    // Arisu 的 F (能量球) 與 Q (全彈發射)、翅膀 / 腳的噴射火焰；Q 的特寫和 Rio / Toki 共用同一個 HUD 特寫
    private static readonly string[] ThrusterNodes =
    {
        "FX_CH0334_Gear_Wing_R_Boost_01", "FX_CH0334_Gear_Wing_L_Boost_01",
        "FX_CH0334_Gear_GearBoost_L_Boost_01", "FX_CH0334_Gear_GearBoost_R_Boost_01",
    };
    private const string MissilePath = "Assets/STG game/resources/prefab/StrikeMissile.prefab";
    private const string FlameName = "Arisu_ThrusterFlame";

    private static Object[] SetupArisu(PlayerLaser laser, Transform model)
    {
        PlayerOrbLauncher launcher = GetOrAdd<PlayerOrbLauncher>(laser.gameObject);
        SerializedObject orbs = new SerializedObject(launcher);
        orbs.FindProperty("orbPrefab").objectReferenceValue = ArisuFxBuilder.BuildOrb();
        orbs.FindProperty("wavePrefab").objectReferenceValue = ArisuFxBuilder.BuildWave();
        SerializedObject laserSettings = new SerializedObject(laser);
        orbs.FindProperty("enemyLayers").intValue = laserSettings.FindProperty("enemyLayers").intValue;
        orbs.FindProperty("bulletLayers").intValue = laserSettings.FindProperty("bulletLayers").intValue;
        orbs.FindProperty("waveRadius").floatValue = OrbWaveRadius;
        orbs.ApplyModifiedPropertiesWithoutUndo();

        ThrusterFlames thrusters = GetOrAdd<ThrusterFlames>(laser.gameObject);
        GameObject flamePrefab = ArisuFxBuilder.BuildFlame();
        System.Collections.Generic.List<Object> flames = new System.Collections.Generic.List<Object>();
        foreach (string nodeName in ThrusterNodes)
        {
            Transform node = FindDeep(model, nodeName);
            if (node == null)
            {
                Debug.LogWarning("[PlayerLoadoutBuilder] 找不到噴口 " + nodeName);
                continue;
            }

            // BA 的噴射特效掛在 節點 → Gear_Boost_Base → boost* (它的 +Z = 噴射方向)；重複執行沿用同一個火焰
            Transform boost = node;
            foreach (Transform child in node.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith("boost"))
                {
                    boost = child;
                    break;
                }
            }

            Transform flame = boost.Find(FlameName);
            if (flame == null)
            {
                flame = ((GameObject)PrefabUtility.InstantiatePrefab(flamePrefab, boost)).transform;
                flame.name = FlameName;
            }

            flame.localPosition = Vector3.zero;
            // BA 噴口節點的 +Z 指向機身內側，火焰轉 180° 才會往背後外側噴
            flame.localRotation = Quaternion.Euler(0f, 180f, 0f);
            flame.localScale = ThrusterFlameSize;
            flames.Add(flame);
        }

        SerializedObject thrusterSettings = new SerializedObject(thrusters);
        SetArray(thrusterSettings.FindProperty("flames"), flames.ToArray());
        thrusterSettings.ApplyModifiedPropertiesWithoutUndo();

        PlayerFullBurst burst = GetOrAdd<PlayerFullBurst>(laser.gameObject);
        SerializedObject q = new SerializedObject(burst);
        q.FindProperty("beamPrefab").objectReferenceValue = ArisuFxBuilder.BuildBeam();
        q.FindProperty("missilePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(MissilePath);
        SetArray(q.FindProperty("missileMuzzles"), new Object[] { FindDeep(model, "bone_missilepod_L"), FindDeep(model, "bone_missilepod_R") });
        q.FindProperty("thrusters").objectReferenceValue = thrusters;
        q.FindProperty("beamDamagePerTick").intValue = BeamDamagePerTick;
        q.FindProperty("beamTickInterval").floatValue = BeamTickInterval;
        q.FindProperty("chargeTime").floatValue = BeamChargeTime;
        q.FindProperty("beamOriginForward").floatValue = BeamOriginForward;
        // 蓄力光球沿用 Toki 光束砲的那顆 (同一套卡通光束配色)
        PlayerArmorForm armor = laser.GetComponent<PlayerArmorForm>();
        if (armor != null)
        {
            q.FindProperty("chargeOrbPrefab").objectReferenceValue = new SerializedObject(armor).FindProperty("cannonChargeOrbPrefab").objectReferenceValue;
        }

        PlayerDroneStrike strike = laser.GetComponent<PlayerDroneStrike>();
        if (strike != null)
        {
            SerializedObject drone = new SerializedObject(strike);
            q.FindProperty("cutIn").objectReferenceValue = drone.FindProperty("cutIn").objectReferenceValue;
            q.FindProperty("missileImpactPrefab").objectReferenceValue = drone.FindProperty("impactEffectPrefab").objectReferenceValue;
        }

        q.ApplyModifiedPropertiesWithoutUndo();
        return new Object[] { burst, launcher, thrusters };
    }

    // Wakamo 的彈匣 (PlayerMagazine) 與 Q (PlayerDetonationMark)；槍口火光用 Rio 無人機的爆炸 (使用者指定先試這個)，
    // 換彈時間 = Normal_Reload 動畫的長度；Q 的特寫和其他角色共用同一個 HUD 特寫
    private const string BulletIconPath = IconFolder + "狐坂ワカモ/wakamo bullet.png";
    private const int MagazineCapacity = 8;
    private const float WakamoShotInterval = 0.8f;
    private const float WakamoFastShotInterval = 0.3f;
    private const float WakamoMarkDuration = 10f;

    private static Object[] SetupWakamo(PlayerLaser laser, Transform model)
    {
        PlayerMagazine magazine = GetOrAdd<PlayerMagazine>(laser.gameObject);
        SerializedObject mag = new SerializedObject(magazine);
        mag.FindProperty("capacity").intValue = MagazineCapacity;
        mag.FindProperty("loadNormal").intValue = 3;
        mag.FindProperty("loadEmpowered").intValue = 1;
        mag.FindProperty("empoweredMultiplier").floatValue = 1.5f;
        mag.FindProperty("pierces").boolValue = true;
        mag.FindProperty("shotInterval").floatValue = WakamoShotInterval;
        mag.FindProperty("fastShotInterval").floatValue = WakamoFastShotInterval;
        mag.FindProperty("fastShotCount").intValue = 4;
        mag.FindProperty("quickReloadCost").floatValue = 40f;
        AnimationClip reload = FindClip(Wakamo.modelPath, "CH0175_Normal_Reload");
        if (reload != null) mag.FindProperty("reloadTime").floatValue = reload.length;
        mag.FindProperty("muzzle").objectReferenceValue = FindDeep(model, "fire_01");

        PlayerDroneStrike strike = laser.GetComponent<PlayerDroneStrike>();
        SerializedObject drone = strike != null ? new SerializedObject(strike) : null;
        if (drone != null) mag.FindProperty("muzzleFlashPrefab").objectReferenceValue = drone.FindProperty("impactEffectPrefab").objectReferenceValue;
        // 第 4 發 (×1.5) 身上纏繞的紅光 (使用者 2026-12-07)
        mag.FindProperty("empoweredTrailPrefab").objectReferenceValue = WakamoFxBuilder.BuildEmpoweredTrail();
        mag.ApplyModifiedPropertiesWithoutUndo();

        PlayerDetonationMark mark = GetOrAdd<PlayerDetonationMark>(laser.gameObject);
        SerializedObject q = new SerializedObject(mark);
        q.FindProperty("markDuration").floatValue = WakamoMarkDuration;
        q.FindProperty("healAmount").intValue = 5;
        q.FindProperty("markEffectPrefab").objectReferenceValue = WakamoFxBuilder.BuildMarkSmoke();
        q.FindProperty("detonationEffectPrefab").objectReferenceValue = WakamoFxBuilder.BuildDetonation();
        if (drone != null) q.FindProperty("cutIn").objectReferenceValue = drone.FindProperty("cutIn").objectReferenceValue;
        q.ApplyModifiedPropertiesWithoutUndo();
        return new Object[] { magazine, mark };
    }

    // F 光波半徑 (m)：第一版 60 太大，減半
    private const float OrbWaveRadius = 30f;
    // Q 光束：每秒 20 傷 (每 0.25 秒 5)，發射前蓄力 2 秒
    private const int BeamDamagePerTick = 5;
    private const float BeamTickInterval = 0.25f;
    private const float BeamChargeTime = 2f;
    // 蓄力光球 / 光束起點在角色根節點前方幾公尺：Exs01 架砲時身體會退到根節點後方約 8.6 m，
    // 0.25 m → 球離身體約 9.6 m，和 Toki 砲口前的蓄力球 (PlayerArmorForm.cannonChargeOrbForward) 一樣遠
    private const float BeamOriginForward = 0.25f;

    // 噴射火焰在噴口節點座標的大小 (BA 的火焰網格長約 0.4、寬約 0.1)
    private static readonly Vector3 ThrusterFlameSize = new Vector3(0.12f, 0.12f, 0.45f);

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    // 角色技能找目標時跳過 (使用者 2026-12-07：Apache 不能被指定)。Apache 的 EnemyHealth 是場景上的覆寫，所以寫在場景裡
    private static void ExcludeFromSkillTargets(Component enemy)
    {
        EnemyHealth health = enemy != null ? enemy.GetComponent<EnemyHealth>() : null;
        if (health == null)
        {
            Debug.LogWarning("[PlayerLoadoutBuilder] 戰鬥場景找不到 Apache 的 EnemyHealth");
            return;
        }

        SerializedObject settings = new SerializedObject(health);
        settings.FindProperty("skillTargetable").boolValue = false;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    // 技能特寫帶的代表色：每次都同步成這裡的設定 (透明 = 保留 HUD 原本的紅色，Rio)
    private static void ApplyCutInTint(CharacterProfile profile, CharacterSpec spec)
    {
        if (profile == null) return;

        SerializedObject settings = new SerializedObject(profile);
        settings.FindProperty("cutInTint").colorValue = spec.cutInTint;
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(profile);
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
        if (profile != null)
        {
            ApplyShotMaterial(profile, spec);
            ApplyCutInArt(profile, spec);
            return profile;
        }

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
        if (spec.volleyCount > 0) settings.FindProperty("weapon.volleyCount").intValue = spec.volleyCount;
        if (spec.volleyCooldown > 0f) settings.FindProperty("weapon.volleyCooldown").floatValue = spec.volleyCooldown;
        if (spec.shotScale > 0f) settings.FindProperty("weapon.shotScale").floatValue = spec.shotScale;
        // F 大招目前各角色相同：沿用場景上 PlayerLaser 已調好的數值
        settings.FindProperty("weapon.burstDuration").floatValue = laserSettings.FindProperty("burstDuration").floatValue;
        settings.FindProperty("weapon.burstEnergyCost").floatValue = laserSettings.FindProperty("burstEnergyCost").floatValue;
        settings.FindProperty("weapon.burstDamagePerTick").intValue = laserSettings.FindProperty("damagePerTick").intValue;
        settings.FindProperty("weapon.burstTickInterval").floatValue = laserSettings.FindProperty("tickInterval").floatValue;
        settings.FindProperty("portrait").objectReferenceValue = LoadSprite(spec.portraitPath);
        settings.FindProperty("burstIcon").objectReferenceValue = LoadSprite(spec.burstIconPath);
        settings.FindProperty("burstName").stringValue = spec.burstName;
        settings.FindProperty("burstLine").stringValue = spec.burstLine;
        settings.FindProperty("specialIcon").objectReferenceValue = LoadSprite(spec.specialIconPath);
        settings.FindProperty("specialName").stringValue = spec.specialName;
        Texture2D eyes = BattleHudBuilder.BakeCutInEyes(spec.cutInArtPath, spec.cutInEyes, "CutIn_" + spec.id + "_Eyes.png");
        settings.FindProperty("cutInTexture").objectReferenceValue = eyes;
        if (eyes != null) settings.FindProperty("cutInRect").rectIntValue = new RectInt(0, 0, eyes.width, eyes.height);
        settings.ApplyModifiedPropertiesWithoutUndo();
        ApplyShotMaterial(profile, spec);
        return profile;
    }

    // 子彈材質、長度、粗細每次都同步 (設定檔建立後才加的欄位，已存在的設定檔也要補上)
    private static void ApplyShotMaterial(CharacterProfile profile, CharacterSpec spec)
    {
        SerializedObject settings = new SerializedObject(profile);
        settings.FindProperty("weapon.shotMaterial").objectReferenceValue = spec.solidShots ? ArisuFxBuilder.BuildSolidShotMaterial() : null;
        settings.FindProperty("weapon.shotLength").floatValue = spec.shotLength;
        if (spec.shotScale > 0f) settings.FindProperty("weapon.shotScale").floatValue = spec.shotScale;
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    // 特寫的眼睛每次都從立繪重新裁 (換立繪、調整範圍後重跑就會更新)
    private static void ApplyCutInArt(CharacterProfile profile, CharacterSpec spec)
    {
        Texture2D eyes = BattleHudBuilder.BakeCutInEyes(spec.cutInArtPath, spec.cutInEyes, "CutIn_" + spec.id + "_Eyes.png");
        if (eyes == null) return;

        SerializedObject settings = new SerializedObject(profile);
        settings.FindProperty("cutInTexture").objectReferenceValue = eyes;
        settings.FindProperty("cutInRect").rectIntValue = new RectInt(0, 0, eyes.width, eyes.height);
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(profile);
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
