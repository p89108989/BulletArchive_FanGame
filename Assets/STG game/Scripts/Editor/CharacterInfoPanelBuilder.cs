#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// 選角資訊面板 + Wakamo 上鎖 / 標題畫面解鎖 (使用者 2026-12-11)。
// 在現有的 CharacterSelect / Title 場景上加東西 (重跑會先刪掉舊的)；CharacterSelectBuilder、TitleSceneBuilder 重建場景時也會呼叫這裡。
// 貼圖 (六角形、光帶、星光、鎖頭、射速方塊) 都是程式畫的，放在 resources/prefab/CharacterSelect/UI
public static class CharacterInfoPanelBuilder
{
    private const string SelectScenePath = "Assets/STG game/Scenes/CharacterSelect.unity";
    private const string TitleScenePath = "Assets/STG game/Scenes/Title.unity";
    private const string ProfileFolder = "Assets/STG game/resources/prefab/CharacterS/";
    private const string UiFolder = "Assets/STG game/resources/prefab/CharacterSelect/UI";
    private const string HexOutlinePath = UiFolder + "/Hex_Outline.png";
    private const string HexFillPath = UiFolder + "/Hex_Fill.png";
    private const string StreakPath = UiFolder + "/Glow_Streak.png";
    private const string SparklePath = UiFolder + "/Sparkle.png";
    private const string LockPath = UiFolder + "/Lock.png";
    private const string BlockPath = UiFolder + "/RateBlock.png";
    private const string VideoTexturePath = UiFolder + "/SkillVideo.renderTexture";
    private const string ClickHexMaterialPath = UiFolder + "/ClickHex.mat";
    private const string ClickHexPrefabPath = UiFolder + "/TitleWakamo_ClickHex.prefab";
    // 使用者 2026-12-11 指定：點標題的 Wakamo 依序講 cafe_monolog_1~5
    private const string MonologFormat = "Assets/STG game/resources/Audio/HoverCraft/wakamo_cafe_monolog_{0}.ogg";
    private const int MonologCount = 5;
    private const string UnlockSoundPath = "Assets/STG game/resources/Audio/UI_Login.ogg";

    internal const string LockedCharacterId = "CH0175";
    private const string PanelName = "CharacterInfoPanel";
    private const string LockIconName = "Lock";
    private const string CelebrationName = "UnlockCanvas";

    private static readonly Color PanelColor = new Color(0.33f, 0.35f, 0.4f, 0.9f);
    private static readonly Color Navy = new Color(0.17f, 0.24f, 0.36f);
    private static readonly Color Cyan = new Color(0.35f, 1f, 0.9f, 1f);
    private static readonly Color HintGrey = new Color(0.75f, 0.77f, 0.8f, 0f);

    private struct ProfileInfo
    {
        public string asset;
        public WeaponType weapon;
        public string burst;
        public string special;
    }

    // 技能說明是我依目前的實作寫的草稿，使用者可以直接在 Inspector 改 (設定檔已經有文字就不覆蓋)
    private static readonly ProfileInfo[] Profiles =
    {
        new ProfileInfo { asset = "Rio", weapon = WeaponType.HG,
            burst = "消耗藍、黃能量，朝前方射出持續數秒的綠色雷射，貫穿敵人並消除藍、黃子彈。",
            special = "呼叫無人機部隊，Boss 優先、對數個目標進行繞行轟炸。每場次數有限，可撿道具補充。" },
        new ProfileInfo { asset = "Toki", weapon = WeaponType.AR,
            burst = "一段時間內改成綠色全自動射擊 (每秒 10 發)，可消除藍、黃子彈。",
            special = "換上外骨骼裝甲型態並回復體力，期間改用全自動綠色機槍；時間到時發射光束砲重擊目標。" },
        new ProfileInfo { asset = "Arisu", weapon = WeaponType.RL,
            burst = "接下來的射擊變成拋物線能量球，落地擴散環形光波，造成範圍傷害並消除藍、黃子彈。",
            special = "蓄力後發射持續 5 秒的巨大光束，可以用滑鼠控制方向。" },
        new ProfileInfo { asset = "Wakamo", weapon = WeaponType.SR,
            burst = "消耗任意顏色的能量快速裝填，之後幾發射得更快；每 4 發的最後一發威力 ×1.5。",
            special = "對全體敵人留下印記 10 秒，累積期間受到的傷害後一口氣引爆。發動時回復體力。" },
    };

    [MenuItem("Tools/STG/Build Character Info Panel + Wakamo Unlock")]
    public static void BuildAll()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (!SceneManager.GetSceneAt(i).isDirty) continue;

            Debug.LogWarning("[CharacterInfoPanelBuilder] 場景 " + SceneManager.GetSceneAt(i).name + " 有未儲存的修改，請先存檔再執行。");
            return;
        }

        ApplyProfiles();
        Scene select = EditorSceneManager.OpenScene(SelectScenePath, OpenSceneMode.Single);
        ApplySelectScene();
        EditorSceneManager.SaveScene(select);
        Scene title = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
        ApplyTitleScene();
        EditorSceneManager.SaveScene(title);
        EditorSceneManager.OpenScene(SelectScenePath, OpenSceneMode.Single);
        Debug.Log("[CharacterInfoPanelBuilder] 選角資訊面板與 Wakamo 解鎖已建立");
    }

    [MenuItem("Tools/STG/Reset Character Unlocks")]
    private static void ResetUnlocks()
    {
        CharacterUnlocks.Lock(LockedCharacterId);
        Debug.Log("[CharacterInfoPanelBuilder] Wakamo 已重新上鎖");
    }

    // ---- 角色設定檔 ----

    public static void ApplyProfiles()
    {
        foreach (ProfileInfo info in Profiles)
        {
            CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfileFolder + "CharacterProfile_" + info.asset + ".asset");
            if (profile == null)
            {
                Debug.LogWarning("[CharacterInfoPanelBuilder] 找不到角色設定檔 " + info.asset);
                continue;
            }

            SerializedObject serialized = new SerializedObject(profile);
            serialized.FindProperty("weaponType").enumValueIndex = (int)info.weapon;
            SetIfEmpty(serialized.FindProperty("burstDescription"), info.burst);
            SetIfEmpty(serialized.FindProperty("specialDescription"), info.special);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        AssetDatabase.SaveAssets();
    }

    private static void SetIfEmpty(SerializedProperty property, string value)
    {
        if (string.IsNullOrEmpty(property.stringValue)) property.stringValue = value;
    }

    private static CharacterProfile[] LoadProfiles()
    {
        CharacterProfile[] profiles = new CharacterProfile[Profiles.Length];
        for (int i = 0; i < Profiles.Length; i++)
        {
            profiles[i] = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfileFolder + "CharacterProfile_" + Profiles[i].asset + ".asset");
        }
        return profiles;
    }

    // ---- 選角場景 (目前的 Active 場景) ----

    public static void ApplySelectScene()
    {
        CreateTextures();
        CharacterSelectScreen screen = Object.FindFirstObjectByType<CharacterSelectScreen>(FindObjectsInactive.Include);
        Canvas canvas = FindOverlayCanvas();
        if (screen == null || canvas == null)
        {
            Debug.LogWarning("[CharacterInfoPanelBuilder] 選角場景找不到 CharacterSelectScreen 或 Canvas");
            return;
        }

        Transform old = canvas.transform.Find(PanelName);
        // 重建時放回原本的圖層順序 (左上角齒輪選單之後才建，要維持在面板上面)
        int siblingIndex = old != null ? old.GetSiblingIndex() : -1;
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Font font = AssetDatabase.LoadAssetAtPath<Font>(CharacterSelectBuilder.FontPath);
        CharacterInfoPanel panel = CreatePanel((RectTransform)canvas.transform, font);
        if (siblingIndex >= 0) panel.transform.SetSiblingIndex(siblingIndex);

        SerializedObject serialized = new SerializedObject(screen);
        SerializedProperty profiles = serialized.FindProperty("profiles");
        CharacterProfile[] loaded = LoadProfiles();
        profiles.arraySize = loaded.Length;
        for (int i = 0; i < loaded.Length; i++) profiles.GetArrayElementAtIndex(i).objectReferenceValue = loaded[i];
        serialized.FindProperty("infoPanel").objectReferenceValue = panel;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        SerializedProperty characters = serialized.FindProperty("characters");
        for (int i = 0; i < characters.arraySize; i++)
        {
            SelectableCharacter character = (SelectableCharacter)characters.GetArrayElementAtIndex(i).objectReferenceValue;
            if (character != null) SetupLock(character);
        }
        EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
    }

    private static Canvas FindOverlayCanvas()
    {
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.name == "Canvas") return canvas;
        }
        return null;
    }

    // Wakamo 上鎖 (名牌加鎖頭、文字變灰)；其他角色只接上名牌文字
    private static void SetupLock(SelectableCharacter character)
    {
        SerializedObject serialized = new SerializedObject(character);
        Button plate = (Button)serialized.FindProperty("nameplateButton").objectReferenceValue;
        bool locked = character.CharacterId == LockedCharacterId;
        serialized.FindProperty("unlockId").stringValue = locked ? LockedCharacterId : "";
        GameObject lockIcon = null;
        if (plate != null)
        {
            Text name = plate.GetComponentInChildren<Text>(true);
            serialized.FindProperty("nameplateText").objectReferenceValue = name;
            Transform old = plate.transform.Find(LockIconName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (locked)
            {
                RectTransform icon = CharacterSelectBuilder.NewRect(LockIconName, plate.transform);
                icon.anchorMin = icon.anchorMax = new Vector2(1f, 0.5f);
                icon.sizeDelta = new Vector2(48f, 48f);
                icon.anchoredPosition = new Vector2(-34f, 0f);
                CharacterSelectBuilder.AddImage(icon.gameObject, CharacterSelectBuilder.LoadSprite(LockPath), Navy).raycastTarget = false;
                lockIcon = icon.gameObject;
            }
        }
        serialized.FindProperty("lockIcon").objectReferenceValue = lockIcon;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static CharacterInfoPanel CreatePanel(RectTransform canvas, Font font)
    {
        RectTransform root = CharacterSelectBuilder.NewRect(PanelName, canvas);
        // 放在名牌、按鈕下面 (畫面上蓋住其他角色，但不擋出擊按鈕)
        root.SetSiblingIndex(0);
        root.anchorMin = new Vector2(0.585f, 0.36f);
        root.anchorMax = new Vector2(0.95f, 0.96f);
        root.offsetMin = root.offsetMax = Vector2.zero;
        CharacterSelectBuilder.AddImage(root.gameObject, CharacterSelectBuilder.RoundedSprite(), PanelColor);
        CharacterInfoPanel panel = root.gameObject.AddComponent<CharacterInfoPanel>();

        RectTransform content = Area("Content", root, 0f, 0f, 1f, 1f);

        // 技能影片
        RectTransform frame = Area("VideoFrame", content, 0.05f, 0.44f, 0.95f, 0.95f);
        CharacterSelectBuilder.AddImage(frame.gameObject, null, Color.black);
        RectTransform videoRect = Area("Video", frame, 0f, 0f, 1f, 1f);
        RawImage videoImage = videoRect.gameObject.AddComponent<RawImage>();
        RenderTexture videoTexture = VideoTexture();
        videoImage.texture = videoTexture;
        videoImage.raycastTarget = false;
        RectTransform placeholder = Area("Placeholder", frame, 0f, 0f, 1f, 1f);
        CharacterSelectBuilder.AddImage(placeholder.gameObject, null, new Color(0.08f, 0.09f, 0.11f, 1f)).raycastTarget = false;
        Text placeholderText = Label(Area("Text", placeholder, 0f, 0f, 1f, 1f), font, "技能展示影片", 40, new Color(1f, 1f, 1f, 0.75f));
        placeholderText.supportRichText = true;

        VideoPlayer video = root.gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = true;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = videoTexture;
        video.audioOutputMode = VideoAudioOutputMode.None;

        // 武器種類 + 射速
        Label(Area("WeaponCaption", content, 0.05f, 0.35f, 0.2f, 0.41f), font, "武器", 26, Color.white).alignment = TextAnchor.MiddleLeft;
        Text weapon = Label(Area("Weapon", content, 0.2f, 0.33f, 0.45f, 0.42f), font, "AR", 46, new Color(1f, 0.85f, 0.25f));
        weapon.alignment = TextAnchor.MiddleLeft;
        weapon.fontStyle = FontStyle.BoldAndItalic;
        Label(Area("RateCaption", content, 0.05f, 0.27f, 0.2f, 0.33f), font, "射速", 26, Color.white).alignment = TextAnchor.MiddleLeft;
        Sprite block = CharacterSelectBuilder.LoadSprite(BlockPath);
        Image[] blocks = AddBlockRow(content, block, "Block", 0.275f, 0.325f);
        // 火力 (每發傷害)，和射速一樣的平行四邊形方塊
        Label(Area("PowerCaption", content, 0.05f, 0.2f, 0.2f, 0.26f), font, "火力", 26, Color.white).alignment = TextAnchor.MiddleLeft;
        Image[] powerBlocks = AddBlockRow(content, block, "Power", 0.205f, 0.255f);

        // F / Q 技能
        Button[] buttons = new Button[2];
        Image[] icons = new Image[2];
        Text[] names = new Text[2];
        string[] keys = { "F", "Q" };
        for (int i = 0; i < 2; i++)
        {
            float x = 0.55f + i * 0.22f;
            RectTransform skill = Area("Skill_" + keys[i], content, x, 0.24f, x + 0.18f, 0.42f);
            Image border = CharacterSelectBuilder.AddImage(skill.gameObject, CharacterSelectBuilder.RoundedSprite(), Color.white);
            buttons[i] = skill.gameObject.AddComponent<Button>();
            buttons[i].targetGraphic = border;
            buttons[i].transition = Selectable.Transition.None;
            RectTransform iconRect = Area("Icon", skill, 0.08f, 0.08f, 0.92f, 0.92f);
            icons[i] = CharacterSelectBuilder.AddImage(iconRect.gameObject, null, Color.white);
            icons[i].preserveAspect = true;
            icons[i].raycastTarget = false;
            Text key = Label(Area("Key", skill, 0f, 0.7f, 0.3f, 1f), font, keys[i], 26, Color.white);
            key.gameObject.AddComponent<Outline>().effectColor = Color.black;
            names[i] = Label(Area("Name", content, x - 0.02f, 0.19f, x + 0.2f, 0.24f), font, "", 22, Color.white);
        }

        Text description = Label(Area("Description", content, 0.05f, 0.02f, 0.95f, 0.18f), font, "", 24, Color.white);
        description.alignment = TextAnchor.UpperLeft;
        description.horizontalOverflow = HorizontalWrapMode.Wrap;

        // 上鎖：整片壓黑 + 鎖頭 + 提示
        RectTransform locked = Area("Locked", root, 0f, 0f, 1f, 1f);
        CharacterSelectBuilder.AddImage(locked.gameObject, CharacterSelectBuilder.RoundedSprite(), new Color(0.02f, 0.02f, 0.04f, 0.94f));
        RectTransform lockIcon = Area("LockIcon", locked, 0.42f, 0.52f, 0.58f, 0.72f);
        Image lockImage = CharacterSelectBuilder.AddImage(lockIcon.gameObject, CharacterSelectBuilder.LoadSprite(LockPath), new Color(1f, 1f, 1f, 0.85f));
        lockImage.preserveAspect = true;
        lockImage.raycastTarget = false;
        Text hint = Label(Area("Hint", locked, 0.05f, 0.25f, 0.95f, 0.5f), font, "尚未解鎖\n<size=26>似乎可以在標題畫面找找看解鎖的方法……</size>", 44, Color.white);
        hint.supportRichText = true;
        hint.horizontalOverflow = HorizontalWrapMode.Wrap;
        locked.gameObject.SetActive(false);

        SerializedObject serialized = new SerializedObject(panel);
        serialized.FindProperty("normalContent").objectReferenceValue = content.gameObject;
        serialized.FindProperty("lockedCover").objectReferenceValue = locked.gameObject;
        serialized.FindProperty("weaponText").objectReferenceValue = weapon;
        SetArray(serialized.FindProperty("rateBlocks"), blocks);
        SetArray(serialized.FindProperty("powerBlocks"), powerBlocks);
        serialized.FindProperty("damagePerBlock").floatValue = 1.6f;
        SetArray(serialized.FindProperty("skillButtons"), buttons);
        SetArray(serialized.FindProperty("skillIcons"), icons);
        SetArray(serialized.FindProperty("skillNames"), names);
        serialized.FindProperty("descriptionText").objectReferenceValue = description;
        serialized.FindProperty("videoPlayer").objectReferenceValue = video;
        serialized.FindProperty("videoImage").objectReferenceValue = videoImage;
        serialized.FindProperty("placeholder").objectReferenceValue = placeholder.gameObject;
        serialized.FindProperty("placeholderText").objectReferenceValue = placeholderText;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        root.gameObject.SetActive(false);
        return panel;
    }

    private static RenderTexture VideoTexture()
    {
        RenderTexture texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(VideoTexturePath);
        if (texture != null) return texture;

        texture = new RenderTexture(1280, 720, 0) { name = "SkillVideo" };
        AssetDatabase.CreateAsset(texture, VideoTexturePath);
        return texture;
    }

    // ---- 標題畫面 (目前的 Active 場景) ----

    public static void ApplyTitleScene()
    {
        CreateTextures();
        GameObject wakamo = GameObject.Find("Wakamo");
        Camera camera = Camera.main;
        if (wakamo == null || camera == null)
        {
            Debug.LogWarning("[CharacterInfoPanelBuilder] 標題場景找不到 Wakamo 或主相機");
            return;
        }

        if (camera.GetComponent<PhysicsRaycaster>() == null) camera.gameObject.AddComponent<PhysicsRaycaster>();
        AddClickBox(wakamo);

        GameObject old = GameObject.Find(CelebrationName);
        if (old != null) Object.DestroyImmediate(old);
        Font font = AssetDatabase.LoadAssetAtPath<Font>(CharacterSelectBuilder.FontPath);
        UnlockCelebration celebration = CreateCelebration(font);

        TitleWakamoUnlock unlock = wakamo.GetComponent<TitleWakamoUnlock>();
        if (unlock == null) unlock = wakamo.AddComponent<TitleWakamoUnlock>();
        CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfileFolder + "CharacterProfile_Wakamo.asset");
        SerializedObject serialized = new SerializedObject(unlock);
        serialized.FindProperty("characterId").stringValue = LockedCharacterId;
        serialized.FindProperty("clicksNeeded").intValue = 5;
        serialized.FindProperty("celebration").objectReferenceValue = celebration;
        serialized.FindProperty("portrait").objectReferenceValue = profile != null ? profile.Portrait : null;
        SerializedProperty voices = serialized.FindProperty("clickVoices");
        voices.arraySize = MonologCount;
        for (int i = 0; i < MonologCount; i++)
        {
            string path = string.Format(MonologFormat, i + 1);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning("[CharacterInfoPanelBuilder] 找不到語音 " + path);
            SerializedProperty voice = voices.GetArrayElementAtIndex(i);
            voice.FindPropertyRelative("clip").objectReferenceValue = clip;
            voice.FindPropertyRelative("volume").floatValue = 1f;
            voice.FindPropertyRelative("minInterval").floatValue = 0f;
        }
        serialized.FindProperty("clickEffectPrefab").objectReferenceValue = ClickHexPrefab();
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(wakamo.scene);
    }

    // 點擊判定：包住模型的方框 (模型是氣墊船的子物件，換算成自己的本地座標)
    private static void AddClickBox(GameObject wakamo)
    {
        BoxCollider box = wakamo.GetComponent<BoxCollider>();
        if (box == null) box = wakamo.AddComponent<BoxCollider>();
        Bounds bounds = CharacterSelectBuilder.RendererBounds(wakamo);
        Vector3 scale = wakamo.transform.lossyScale;
        box.center = wakamo.transform.InverseTransformPoint(bounds.center);
        box.size = new Vector3(bounds.size.x / Mathf.Abs(scale.x), bounds.size.y / Mathf.Abs(scale.y), bounds.size.z / Mathf.Abs(scale.z));
        box.isTrigger = true;
    }

    private static UnlockCelebration CreateCelebration(Font font)
    {
        GameObject root = new GameObject(CelebrationName, typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        UnlockCelebration celebration = root.AddComponent<UnlockCelebration>();

        RectTransform content = CharacterSelectBuilder.NewRect("Content", root.transform);
        CharacterSelectBuilder.Stretch(content, 0f);
        Image dim = CharacterSelectBuilder.AddImage(content.gameObject, null, new Color(0f, 0f, 0f, 0f));

        Sprite outline = CharacterSelectBuilder.LoadSprite(HexOutlinePath);
        Sprite fill = CharacterSelectBuilder.LoadSprite(HexFillPath);
        Sprite sparkle = CharacterSelectBuilder.LoadSprite(SparklePath);

        Image streak = Centered("Streak", content, CharacterSelectBuilder.LoadSprite(StreakPath), new Vector2(1500f, 200f), new Vector2(0f, -40f), Cyan);

        Vector2[] floatSpots =
        {
            new Vector2(-520f, -60f), new Vector2(-330f, 10f), new Vector2(-260f, -150f), new Vector2(-120f, -200f),
            new Vector2(170f, -170f), new Vector2(300f, 20f), new Vector2(420f, -110f), new Vector2(560f, -30f),
        };
        Image[] floating = new Image[floatSpots.Length];
        for (int i = 0; i < floating.Length; i++)
        {
            float size = 34f + (i * 17 % 30);
            floating[i] = Centered("FloatHex" + i, content, outline, new Vector2(size, size), floatSpots[i], i % 3 == 0 ? Color.white : Cyan);
        }

        Image burst = Centered("HexBurst", content, fill, new Vector2(520f, 520f), new Vector2(0f, -40f), Cyan);
        Image[] sides =
        {
            Centered("SideHexL", content, fill, new Vector2(300f, 300f), new Vector2(-120f, -40f), Cyan),
            Centered("SideHexR", content, fill, new Vector2(300f, 300f), new Vector2(120f, -40f), Cyan),
        };
        Image frame = Centered("HexFrame", content, outline, new Vector2(300f, 300f), new Vector2(0f, -40f), Cyan);
        Image portrait = Centered("Portrait", content, null, new Vector2(215f, 215f), new Vector2(0f, -40f), Color.white);
        portrait.preserveAspect = true;

        Vector2[] sparkleSpots = { new Vector2(-150f, 60f), new Vector2(140f, 90f), new Vector2(-110f, -170f), new Vector2(160f, -150f), new Vector2(-30f, 120f), new Vector2(60f, -210f) };
        Image[] sparkles = new Image[sparkleSpots.Length];
        for (int i = 0; i < sparkles.Length; i++)
        {
            float size = 40f + (i % 3) * 18f;
            sparkles[i] = Centered("Sparkle" + i, content, sparkle, new Vector2(size, size), sparkleSpots[i], Color.white);
        }

        RectTransform titleRect = CharacterSelectBuilder.NewRect("Title", content);
        titleRect.sizeDelta = new Vector2(400f, 110f);
        titleRect.anchoredPosition = new Vector2(0f, 150f);
        Text title = CharacterSelectBuilder.AddText(titleRect, font, "UNLOCK", 76, Color.white);
        title.fontStyle = FontStyle.BoldAndItalic;

        RectTransform[] lines = new RectTransform[2];
        for (int i = 0; i < 2; i++)
        {
            RectTransform line = CharacterSelectBuilder.NewRect(i == 0 ? "LineL" : "LineR", content);
            line.pivot = new Vector2(i == 0 ? 1f : 0f, 0.5f);
            line.anchoredPosition = new Vector2(i == 0 ? -205f : 205f, 150f);
            line.sizeDelta = new Vector2(0f, 3f);
            CharacterSelectBuilder.AddImage(line.gameObject, null, Color.white).raycastTarget = false;
            lines[i] = line;
        }

        RectTransform hintRect = CharacterSelectBuilder.NewRect("Hint", content);
        hintRect.sizeDelta = new Vector2(600f, 60f);
        hintRect.anchoredPosition = new Vector2(0f, -260f);
        Text hint = CharacterSelectBuilder.AddText(hintRect, font, "點擊任一處關閉", 30, HintGrey);

        SerializedObject serialized = new SerializedObject(celebration);
        serialized.FindProperty("content").objectReferenceValue = content.gameObject;
        serialized.FindProperty("dim").objectReferenceValue = dim;
        serialized.FindProperty("title").objectReferenceValue = title;
        SetArray(serialized.FindProperty("lines"), lines);
        serialized.FindProperty("portrait").objectReferenceValue = portrait;
        serialized.FindProperty("hexFrame").objectReferenceValue = frame;
        serialized.FindProperty("hexBurst").objectReferenceValue = burst;
        SetArray(serialized.FindProperty("sideHexes"), sides);
        SetArray(serialized.FindProperty("sparkles"), sparkles);
        serialized.FindProperty("streak").objectReferenceValue = streak;
        SetArray(serialized.FindProperty("floatingHexes"), floating);
        serialized.FindProperty("hint").objectReferenceValue = hint;
        serialized.FindProperty("flashSound.clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(UnlockSoundPath);
        serialized.FindProperty("flashSound.volume").floatValue = 0.8f;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        content.gameObject.SetActive(false);
        return celebration;
    }

    // 置中、不接點擊、一開始透明 (由演出控制)
    private static Image Centered(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 position, Color color)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect(name, parent);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        color.a = 0f;
        Image image = CharacterSelectBuilder.AddImage(rect.gameObject, sprite, color);
        image.raycastTarget = false;
        return image;
    }

    // 每次點 Wakamo 冒出的小六角形 (世界座標粒子)
    private static GameObject ClickHexPrefab()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ClickHexMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, ClickHexMaterialPath);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(HexOutlinePath));
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.One);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);

        GameObject root = new GameObject("TitleWakamo_ClickHex");
        try
        {
            ParticleSystem system = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = true;
            main.duration = 0.3f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(Cyan, Color.white);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            root.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            root.SetActive(false);
            return PrefabUtility.SaveAsPrefabAsset(root, ClickHexPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---- 程式畫的貼圖 ----

    private static void CreateTextures()
    {
        CharacterSelectBuilder.EnsureFolder(UiFolder);
        WriteTexture(HexOutlinePath, 256, 256, (x, y) => Band(Hex(x, y), 0.94f, 0.03f));
        // 內部半透明、邊緣亮
        WriteTexture(HexFillPath, 256, 256, (x, y) =>
        {
            float d = Hex(x, y);
            if (d > 1f) return 0f;
            return Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0.6f, 1f, d)) * (1f - Mathf.SmoothStep(0.97f, 1f, d));
        });
        WriteTexture(StreakPath, 256, 64, (x, y) => Mathf.Pow(1f - Mathf.Abs(x), 1.5f) * Mathf.Exp(-y * y * 12f));
        WriteTexture(SparklePath, 64, 64, (x, y) =>
        {
            float cross = Mathf.Max(Mathf.Exp(-Mathf.Abs(x) * 30f) * (1f - Mathf.Abs(y)), Mathf.Exp(-Mathf.Abs(y) * 30f) * (1f - Mathf.Abs(x)));
            return Mathf.Clamp01(cross + Mathf.Exp(-(x * x + y * y) * 40f));
        });
        WriteTexture(LockPath, 128, 128, LockShape);
        // 射速方塊：往右斜的平行四邊形
        WriteTexture(BlockPath, 64, 48, (x, y) => Mathf.Abs(x - y * 0.35f) <= 0.62f && Mathf.Abs(y) <= 0.9f ? 1f : 0f);
    }

    // 尖頂六角形：邊上 = 1
    private static float Hex(float x, float y)
    {
        x = Mathf.Abs(x);
        y = Mathf.Abs(y);
        const float Cos30 = 0.8660254f;
        return Mathf.Max(x, x * 0.5f + y * Cos30) / Cos30 * 0.98f;
    }

    // 細線 + 外圍淡淡的光暈
    private static float Band(float d, float centre, float halfWidth)
    {
        float k = Mathf.Abs(d - centre) / halfWidth;
        return Mathf.Clamp01(1.5f - k) + 0.35f * Mathf.Exp(-k * k * 0.08f);
    }

    private static float LockShape(float x, float y)
    {
        // 鎖身：下半部的方塊；鎖環：上半部的半圓環
        bool body = Mathf.Abs(x) <= 0.62f && y >= -0.85f && y <= 0.05f;
        float ring = Mathf.Sqrt(x * x + (y - 0.05f) * (y - 0.05f));
        bool shackle = y > 0.05f && ring >= 0.3f && ring <= 0.46f;
        bool keyhole = Mathf.Abs(x) <= 0.07f && y <= -0.2f && y >= -0.55f;
        return (body || shackle) && !keyhole ? 1f : 0f;
    }

    // 以中心為原點、-1~1 的座標畫一張白色 + alpha 的貼圖，存成 Sprite
    private static void WriteTexture(string path, int width, int height, System.Func<float, float, float> alpha)
    {
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null) return;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width * 2f - 1f;
                float v = (y + 0.5f) / height * 2f - 1f;
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(u, v)) * 255f));
            }
        }
        texture.SetPixels32(pixels);
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        CharacterSelectBuilder.LoadSprite(path);
    }

    // ---- 小工具 ----

    // 一排 5 個平行四邊形方塊 (射速、火力共用)
    private static Image[] AddBlockRow(Transform parent, Sprite sprite, string prefix, float yMin, float yMax)
    {
        Image[] blocks = new Image[5];
        for (int i = 0; i < blocks.Length; i++)
        {
            float x = 0.2f + i * 0.052f;
            RectTransform rect = Area(prefix + i, parent, x, yMin, x + 0.045f, yMax);
            blocks[i] = CharacterSelectBuilder.AddImage(rect.gameObject, sprite, Color.white);
            blocks[i].raycastTarget = false;
        }
        return blocks;
    }

    private static RectTransform Area(string name, Transform parent, float xMin, float yMin, float xMax, float yMax)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect(name, parent);
        rect.anchorMin = new Vector2(xMin, yMin);
        rect.anchorMax = new Vector2(xMax, yMax);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Text Label(RectTransform rect, Font font, string content, int size, Color color)
    {
        return CharacterSelectBuilder.AddText(rect, font, content, size, color);
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
#endif
