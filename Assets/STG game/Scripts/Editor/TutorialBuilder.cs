#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 教學模式 (使用者 2026-12-11)：
// 1. 戰鬥場景加一個 Tutorial 物件：TutorialDirector + 開場臉部特寫鏡頭 + 自己的 Canvas (排在戰鬥 HUD 上面)，
//    Canvas 裡有聚光燈 (四塊暗色長條 + 外框)、左上教學目標、左下 Rio 的對話框 (沿用技能對話框的蔚藍檔案樣式)
// 2. 教學時要關掉的東西 (砲台群、直升機、戰車、Boss 流程...) 與各階段生成的 Prefab 都接好
// 3. 標題畫面的教學按鈕接上 GameSelection 與要載入的場景
// 可重複執行：Tutorial 物件整個重建
// 4. Tools/STG/Update Tutorial Lessons (使用者 2026-12-13)：不重建，只接新階段要用的 Prefab、把指定階段的台詞換成程式預設值，
//    場景上其他東西 (美術、UI 位置、其他台詞) 都不動
public static class TutorialBuilder
{
    private const string BattleScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string TitleScenePath = "Assets/STG game/Scenes/Title.unity";
    private const string PrefabFolder = "Assets/STG game/resources/prefab";
    private const string TurretPath = PrefabFolder + "/EnemyTurret.prefab";
    private const string ChickenPath = PrefabFolder + "/Peroro_Minion.prefab";
    private const string EnergyBoxPath = PrefabFolder + "/Perorozilla/EnergyBox.prefab";
    private const string ChargePickupPath = PrefabFolder + "/DroneStrike/DroneChargePickup.prefab";
    private const string GameSelectionPath = PrefabFolder + "/CharacterSelect/GameSelection.asset";
    private const string TutorialMusicPath = "Assets/STG game/resources/Audio/Theme_03.ogg";
    private const string ClickSoundPath = "Assets/STG game/resources/Audio/UI_Login.ogg";
    private const string HostName = "Tutorial";
    private const string BattleSceneName = "mian game";

    // 教學時整個關掉的場景根物件
    private static readonly string[] DisabledRoots = { "Enemy", "Apache", "Tank", "CornerBarrage", "AreaStrikeSpawner", "ShieldTrooperSpawner", "EndlessNightmare" };

    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
    private static readonly Color ShadeColor = new Color(0f, 0f, 0f, 0.72f);
    private static readonly Color FrameColor = new Color(1f, 0.86f, 0.3f, 1f);
    private static readonly Color PanelNavy = new Color(0.0235f, 0.1765f, 0.3176f, 0.85f);
    private static readonly Color DialogOutline = new Color(0.212f, 0.275f, 0.341f, 1f);
    private static readonly Color HologramTint = new Color(0.55f, 0.85f, 1f, 1f);
    private static readonly Color HologramBack = new Color(0.12f, 0.35f, 0.55f, 1f);
    private static readonly Color DialogText = new Color(0.243f, 0.267f, 0.29f, 1f);

    private static readonly Vector2 ObjectivesPosition = new Vector2(16f, -250f);
    private static readonly Vector2 ObjectivesSize = new Vector2(420f, 360f);
    private const float RowHeight = 38f;
    private static readonly Vector2 DialoguePosition = new Vector2(16f, 210f);
    private static readonly Vector2 PortraitSize = new Vector2(150f, 150f);
    private static readonly Vector2 BubbleSize = new Vector2(760f, 168f);

    // Update Tutorial Lessons 會換回程式預設值的階段與台詞 (含 6 種掉落道具、拉寬間距與固定字體換行)
    private static readonly string[] UpdatedLessons =
    {
        "openingLines", "moveLesson", "attackLesson",
        "shieldLesson", "shieldYellowLine",
        "skillLesson", "specialLesson",
        "warningLesson", "warningBlueLine", "warningYellowLine",
        "itemLesson", "itemHealLine", "itemEnergyLine",
        "itemDamageBuffLine", "itemFireRateBuffLine", "itemMoveSpeedBuffLine", "itemChargeLine",
        "itemDistance", "itemSpacingX", "itemRowSpacing",
    };

    [MenuItem("Tools/STG/Update Tutorial Lessons")]
    public static void UpdateLessons()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[TutorialBuilder] 請先離開 Play Mode 再執行。");
            return;
        }

        bool done = EditScene(BattleScenePath, UpdateLessonsIn);
        Debug.Log("[TutorialBuilder] 教學階段更新 " + (done ? "OK" : "略過"));
    }

    private static bool UpdateLessonsIn(Scene scene)
    {
        TutorialDirector director = Find<TutorialDirector>(scene);
        if (director == null)
        {
            Debug.LogWarning("[TutorialBuilder] 戰鬥場景還沒有教學，請先執行 Build Tutorial");
            return false;
        }

        SerializedObject so = new SerializedObject(director);
        WireLessonContent(so, scene);
        ResetToDefaults(so, UpdatedLessons);
        GameObject hud = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "BattleHUD") { hud = root; break; }
        }
        if (hud != null)
        {
            WireUiStops(so.FindProperty("uiStops"), hud.transform);
            FixSkillDialogOverflow(hud.transform);
        }
        FixTutorialUiLayout(director.transform);
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    // 警示圈用實戰的 AreaStrike Prefab；四種道具接實戰的醫療包、能量箱、增益盒與 Q 技能補充道具
    private static void WireLessonContent(SerializedObject so, Scene scene)
    {
        AreaStrikeSpawner strikes = Find<AreaStrikeSpawner>(scene);
        if (strikes != null) so.FindProperty("warningStrikePrefab").objectReferenceValue = new SerializedObject(strikes).FindProperty("strikePrefab").objectReferenceValue;

        GameObject chargePickup = AssetDatabase.LoadAssetAtPath<GameObject>(ChargePickupPath);
        if (chargePickup != null) so.FindProperty("chargePickupPrefab").objectReferenceValue = chargePickup;

        HealPackDrop drop = AssetDatabase.LoadAssetAtPath<GameObject>(TurretPath).GetComponent<HealPackDrop>();
        if (drop == null) return;

        SerializedProperty drops = new SerializedObject(drop).FindProperty("drops");
        for (int i = 0; i < drops.arraySize; i++)
        {
            GameObject prefab = drops.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue as GameObject;
            if (prefab == null) continue;

            if (prefab.GetComponent<HealPack>() != null) so.FindProperty("healPackPrefab").objectReferenceValue = prefab;
            else if (prefab.GetComponent<EnergyBox>() != null) so.FindProperty("energyBoxPrefab").objectReferenceValue = prefab;
            else if (prefab.GetComponent<BuffBox>() != null) so.FindProperty("buffBoxPrefab").objectReferenceValue = prefab;
        }
    }

    // 預設台詞寫在 TutorialDirector 的欄位初始值：建一個暫時的元件讀出來再複製過去
    private static void ResetToDefaults(SerializedObject so, string[] fields)
    {
        GameObject temp = new GameObject("TutorialDefaults") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            SerializedObject defaults = new SerializedObject(temp.AddComponent<TutorialDirector>());
            foreach (string field in fields) so.CopyFromSerializedProperty(defaults.FindProperty(field));
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }
    }

    [MenuItem("Tools/STG/Build Tutorial")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[TutorialBuilder] 請先離開 Play Mode 再執行。");
            return;
        }

        bool battleDone = EditScene(BattleScenePath, ConfigureBattleScene);
        bool titleDone = EditScene(TitleScenePath, ConfigureTitleScene);
        Debug.Log("[TutorialBuilder] 戰鬥場景 " + (battleDone ? "OK" : "略過") + "、標題畫面 " + (titleDone ? "OK" : "略過"));
    }

    // 打開 (或沿用已開的) 場景、修改、存檔；已開且有未存修改時不動
    private static bool EditScene(string path, System.Func<Scene, bool> configure)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty)
        {
            Debug.LogWarning("[TutorialBuilder] " + path + " 有未儲存的修改，略過");
            return false;
        }

        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            if (!configure(scene)) return false;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return true;
        }
        finally
        {
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    // ---- 標題畫面 ----

    private static bool ConfigureTitleScene(Scene scene)
    {
        TitleScreen title = Find<TitleScreen>(scene);
        if (title == null)
        {
            Debug.LogWarning("[TutorialBuilder] 標題畫面找不到 TitleScreen");
            return false;
        }

        SerializedObject so = new SerializedObject(title);
        so.FindProperty("gameSelection").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameSelection>(GameSelectionPath);
        so.FindProperty("tutorialCharacterId").stringValue = "CH0331";
        so.FindProperty("tutorialSceneName").stringValue = BattleSceneName;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    // ---- 戰鬥場景 ----

    private static bool ConfigureBattleScene(Scene scene)
    {
        BattleFlow flow = Find<BattleFlow>(scene);
        PlayerHealth player = null;
        Camera playCamera = null;
        GameObject hud = null;
        List<GameObject> disabled = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == HostName) Object.DestroyImmediate(root);
            else if (root.name == "BattleHUD") hud = root;
            else if (root.name == "Up Camera") playCamera = root.GetComponent<Camera>();
            else if (System.Array.IndexOf(DisabledRoots, root.name) >= 0) disabled.Add(root);
        }
        foreach (PlayerHealth candidate in FindAll<PlayerHealth>(scene))
        {
            if (candidate.CompareTag("Player")) player = candidate;
        }

        if (flow == null || player == null || playCamera == null || hud == null)
        {
            Debug.LogWarning("[TutorialBuilder] 戰鬥場景缺 BattleFlow / 玩家 / Up Camera / BattleHUD");
            return false;
        }

        GameObject host = new GameObject(HostName);
        SceneManager.MoveGameObjectToScene(host, scene);
        TutorialOpeningCamera opening = host.AddComponent<TutorialOpeningCamera>();
        SetReferences(opening, ("playCamera", playCamera), ("player", player.transform));

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        RectTransform canvas = BuildCanvas(host.transform);
        TutorialSpotlight spotlight = BuildSpotlight(canvas);
        TutorialObjectiveList objectives = BuildObjectives(canvas, font);
        TutorialDialogue dialogue = BuildDialogue(canvas, font);

        TutorialDirector director = host.AddComponent<TutorialDirector>();
        ShieldTrooperSpawner trooperSpawner = Find<ShieldTrooperSpawner>(scene);
        EnemyBulletSpawner bulletSpawner = Find<EnemyBulletSpawner>(scene);
        SerializedObject so = new SerializedObject(director);
        so.FindProperty("gameSelection").objectReferenceValue = new SerializedObject(flow).FindProperty("gameSelection").objectReferenceValue;
        so.FindProperty("flow").objectReferenceValue = flow;
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("objectives").objectReferenceValue = objectives;
        so.FindProperty("dialogue").objectReferenceValue = dialogue;
        so.FindProperty("spotlight").objectReferenceValue = spotlight;
        so.FindProperty("openingCamera").objectReferenceValue = opening;
        so.FindProperty("viewCamera").objectReferenceValue = playCamera.transform;
        so.FindProperty("turretPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(TurretPath);
        so.FindProperty("chickenPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ChickenPath);
        so.FindProperty("energyBoxPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(EnergyBoxPath);
        WireLessonContent(so, scene);
        if (trooperSpawner != null)
        {
            SerializedObject spawner = new SerializedObject(trooperSpawner);
            so.FindProperty("trooperPrefab").objectReferenceValue = spawner.FindProperty("trooperPrefab").objectReferenceValue;
            so.FindProperty("areaMin").vector2Value = spawner.FindProperty("areaMin").vector2Value;
            so.FindProperty("areaMax").vector2Value = spawner.FindProperty("areaMax").vector2Value;
            so.FindProperty("groundHeight").floatValue = spawner.FindProperty("groundHeight").floatValue;
        }
        if (bulletSpawner != null)
        {
            SerializedObject spawner = new SerializedObject(bulletSpawner);
            so.FindProperty("bulletPrefab").objectReferenceValue = spawner.FindProperty("bulletPrefab").objectReferenceValue;
            so.FindProperty("bulletSpeed").floatValue = spawner.FindProperty("bulletSpeed").floatValue;
            so.FindProperty("aimHeight").floatValue = spawner.FindProperty("aimHeightOffset").floatValue;
        }

        SetReferences(flow, ("tutorialMusic", AssetDatabase.LoadAssetAtPath<AudioClip>(TutorialMusicPath)));
        SetArray(so.FindProperty("disabledObjects"), disabled);
        List<Object> behaviours = new List<Object>();
        AddIfFound<CombatPhaseController>(scene, behaviours);
        AddIfFound<DebugBossShortcut>(scene, behaviours);
        AddIfFound<EndlessDebugShortcut>(scene, behaviours);
        SetArray(so.FindProperty("disabledBehaviours"), behaviours);
        // 修正左上角 F 技能啟動對話框與教學 UI 文字溢出
        FixSkillDialogOverflow(hud.transform);
        WireUiStops(so.FindProperty("uiStops"), hud.transform);
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    // UI 介紹依序亮起的 HUD 區域與說明 (對應四種掉落道具與三色系統，台詞精簡防溢出)
    private static void WireUiStops(SerializedProperty stops, Transform hud)
    {
        (string path, string line)[] entries =
        {
            ("BottomLeft/HealthBar", "左下角是體力條。撿醫療包能回復體力，滿血時會多出額外體力；歸零就戰敗。"),
            ("BottomLeft/PlayerStatus", "旁邊是角色與狀態列。增益道具（手槍攻擊、拉麵射速、軍靴移速）會顯示於此。"),
            ("BottomRight/EnergyGauges", "右下角是藍「脈衝」與黃「烈焰」能量條。吸收同色攻擊或撿能量箱都能累積。"),
            ("BottomRight/SkillCards", "上面是技能卡，顯示衝刺冷卻、F 超頻技能狀態，以及 Q 特殊技能剩餘次數。"),
            ("TopLeft/Stage", "左上角是目前的關卡名稱。"),
            ("TopRight/Timer", "右上角是戰鬥時間，越快打完評價越好。"),
            ("TopRight/BtnPause", "旁邊的按鈕可以暫停，也能調整設定或撤退。"),
        };

        List<(RectTransform target, string line)> found = new List<(RectTransform, string)>();
        foreach ((string path, string line) in entries)
        {
            RectTransform target = hud.Find(path) as RectTransform;
            if (target == null) Debug.LogWarning("[TutorialBuilder] HUD 找不到 " + path);
            else found.Add((target, line));
        }

        stops.arraySize = found.Count;
        for (int i = 0; i < found.Count; i++)
        {
            SerializedProperty stop = stops.GetArrayElementAtIndex(i);
            stop.FindPropertyRelative("target").objectReferenceValue = found[i].target;
            stop.FindPropertyRelative("line").stringValue = found[i].line;
        }
    }

    // ---- UI ----

    // 排在戰鬥 HUD (sortingOrder 10) 上面：聚光燈的暗色要蓋住 HUD，對話框與目標再蓋在暗色上面
    private static RectTransform BuildCanvas(Transform host)
    {
        GameObject go = new GameObject("TutorialCanvas", typeof(RectTransform));
        go.transform.SetParent(host, false);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;
        return (RectTransform)go.transform;
    }

    private static TutorialSpotlight BuildSpotlight(RectTransform canvas)
    {
        RectTransform root = NewRect("Spotlight", canvas);
        Stretch(root, Vector2.zero, Vector2.zero);
        Image[] shades = new Image[4];
        string[] names = { "Top", "Bottom", "Left", "Right" };
        for (int i = 0; i < shades.Length; i++)
        {
            shades[i] = AddImage(NewRect("Shade_" + names[i], root).gameObject, BattleHudBuilder.SolidWhiteSprite(), ShadeColor);
            shades[i].gameObject.SetActive(false);
        }

        RectTransform frame = NewRect("Frame", root);
        AddImage(frame.gameObject, BattleHudBuilder.Sprite("Common", "Common_Line_Raius20px"), FrameColor);
        frame.gameObject.SetActive(false);

        TutorialSpotlight spotlight = root.gameObject.AddComponent<TutorialSpotlight>();
        SetReferences(spotlight, ("root", root), ("top", shades[0]), ("bottom", shades[1]), ("left", shades[2]), ("right", shades[3]), ("frame", frame));
        return spotlight;
    }

    // 左上：深藍底 + 階段標題 + 目標列 (「◆ 文字」，完成時變灰並劃線)
    private static TutorialObjectiveList BuildObjectives(RectTransform canvas, Font font)
    {
        RectTransform host = NewRect("Objectives", canvas);
        Place(host, new Vector2(0f, 1f), ObjectivesPosition, ObjectivesSize);
        RectTransform panel = NewRect("Panel", host);
        Stretch(panel, Vector2.zero, Vector2.zero);
        AddImage(panel.gameObject, BattleHudBuilder.SolidWhiteSprite(), PanelNavy);

        Text title = AddText(NewRect("Label_Title", panel), font, "", 28, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;
        title.color = FrameColor;
        title.horizontalOverflow = HorizontalWrapMode.Wrap;
        title.verticalOverflow = VerticalWrapMode.Overflow;
        title.resizeTextForBestFit = false;
        Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(ObjectivesSize.x - 36f, 44f));

        RectTransform row = NewRect("Row", panel);
        Place(row, new Vector2(0f, 1f), new Vector2(18f, -62f), new Vector2(ObjectivesSize.x - 36f, RowHeight));
        Text bullet = AddText(NewRect("Bullet", row), font, "◆", 18, TextAnchor.MiddleLeft);
        bullet.color = FrameColor;
        Place(bullet.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(24f, RowHeight));
        Text label = AddText(NewRect("Label", row), font, "", 24, TextAnchor.MiddleLeft);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.resizeTextForBestFit = false;
        Stretch(label.rectTransform, new Vector2(30f, 0f), new Vector2(-6f, 0f));
        Image strike = AddImage(NewRect("Strike", row).gameObject, BattleHudBuilder.SolidWhiteSprite(), Color.white);
        strike.rectTransform.sizeDelta = new Vector2(0f, 3f);
        strike.gameObject.SetActive(false);

        TutorialObjectiveList list = host.gameObject.AddComponent<TutorialObjectiveList>();
        SetReferences(list, ("panel", panel.gameObject), ("titleLabel", title), ("rowTemplate", row));
        panel.gameObject.SetActive(false);
        return list;
    }

    // 左下：Rio 的投影頭像 (藍色全像投影色調) + 對話泡泡 + 「▼」繼續提示
    private static TutorialDialogue BuildDialogue(RectTransform canvas, Font font)
    {
        RectTransform host = NewRect("Dialogue", canvas);
        Place(host, Vector2.zero, DialoguePosition, new Vector2(PortraitSize.x + BubbleSize.x, PortraitSize.y));
        RectTransform panel = NewRect("Panel", host);
        Stretch(panel, Vector2.zero, Vector2.zero);

        RectTransform card = NewRect("Portrait", panel);
        Place(card, new Vector2(0f, 0.5f), Vector2.zero, PortraitSize);
        AddImage(card.gameObject, BattleHudBuilder.Sprite("Common", "Common_Tab_Normal_Btn"), new Color(0.8f, 0.95f, 1f, 1f));
        RectTransform inner = NewRect("Inner", card);
        Stretch(inner, new Vector2(7f, 9f), new Vector2(-7f, -9f));
        AddImage(inner.gameObject, BattleHudBuilder.Sprite("Combat", "Combat_Textbg"), HologramBack);
        inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        RectTransform face = NewRect("Face", inner);
        Stretch(face, new Vector2(-12f, -6f), new Vector2(12f, 6f));
        Image faceImage = AddImage(face.gameObject, BattleHudBuilder.LoadSpriteFile(BattleHudBuilder.PortraitPath), HologramTint);
        faceImage.preserveAspect = true;
        RectTransform outline = NewRect("Outline", card);
        Stretch(outline, new Vector2(5f, 7f), new Vector2(-5f, -7f));
        AddImage(outline.gameObject, BattleHudBuilder.Sprite("Common", "Common_Line_Raius20px"), DialogOutline);

        RectTransform bubble = NewRect("Bubble", panel);
        Place(bubble, new Vector2(0f, 0.5f), new Vector2(PortraitSize.x - 4f, 0f), BubbleSize);
        AddImage(bubble.gameObject, BattleHudBuilder.Sprite("Combat", "Combat_Balloon_Sup"), Color.white);

        Text speaker = AddText(NewRect("Label_Speaker", bubble), font, "リオ", 22, TextAnchor.UpperLeft);
        speaker.fontStyle = FontStyle.Bold;
        speaker.color = new Color(0.2f, 0.45f, 0.75f, 1f);
        Place(speaker.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -12f), new Vector2(200f, 28f));

        Text line = AddText(NewRect("Label_Line", bubble), font, "", 26, TextAnchor.UpperLeft);
        line.fontStyle = FontStyle.Bold;
        line.color = DialogText;
        line.horizontalOverflow = HorizontalWrapMode.Wrap;
        line.verticalOverflow = VerticalWrapMode.Overflow;
        line.resizeTextForBestFit = false;
        line.lineSpacing = 1.1f;
        Stretch(line.rectTransform, new Vector2(40f, 14f), new Vector2(-34f, -44f));

        Text hint = AddText(NewRect("Hint", bubble), font, "▼", 22, TextAnchor.MiddleCenter);
        hint.color = new Color(0.2f, 0.45f, 0.75f, 1f);
        Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-18f, 10f), new Vector2(28f, 28f));

        TutorialDialogue dialogue = host.gameObject.AddComponent<TutorialDialogue>();
        SetReferences(dialogue, ("panel", panel.gameObject), ("lineLabel", line), ("continueHint", hint.gameObject),
            ("clickSound", AssetDatabase.LoadAssetAtPath<AudioClip>(ClickSoundPath)));
        panel.gameObject.SetActive(false);
        return dialogue;
    }

    // ---- 共用 ----

    // 修正 BattleHUD 左上角 F 技能啟動對話框 (SkillDialog)：固定字體大小並以換行顯示，微加寬泡泡容納兩行文字
    private static void FixSkillDialogOverflow(Transform hud)
    {
        if (hud == null) return;
        SkillDialogUI dialog = hud.GetComponentInChildren<SkillDialogUI>(true);
        if (dialog == null) return;

        Text label = new SerializedObject(dialog).FindProperty("lineLabel").objectReferenceValue as Text;
        if (label == null) return;

        RectTransform bubble = label.transform.parent as RectTransform;
        if (bubble != null)
        {
            bubble.sizeDelta = new Vector2(Mathf.Max(bubble.sizeDelta.x, 380f), Mathf.Max(bubble.sizeDelta.y, 92f));
            EditorUtility.SetDirty(bubble);
        }

        label.fontSize = 24;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.resizeTextForBestFit = false;
        RectTransform rt = label.rectTransform;
        rt.offsetMin = new Vector2(rt.offsetMin.x, 6f);
        rt.offsetMax = new Vector2(-16f, -6f);
        EditorUtility.SetDirty(label);
    }

    // 同步既有教學 Canvas 的大小、固定字體換行防溢出，並把對話講者名稱改為「リオ」
    private static void FixTutorialUiLayout(Transform tutorialRoot)
    {
        if (tutorialRoot == null) return;
        Transform canvas = tutorialRoot.Find("TutorialCanvas");
        if (canvas == null) return;

        RectTransform objHost = canvas.Find("Objectives") as RectTransform;
        if (objHost != null)
        {
            objHost.sizeDelta = ObjectivesSize;
            Transform titleT = objHost.Find("Panel/Label_Title");
            if (titleT != null && titleT.TryGetComponent(out Text title))
            {
                title.rectTransform.sizeDelta = new Vector2(ObjectivesSize.x - 36f, 44f);
                title.fontSize = 28;
                title.horizontalOverflow = HorizontalWrapMode.Wrap;
                title.verticalOverflow = VerticalWrapMode.Overflow;
                title.resizeTextForBestFit = false;
                EditorUtility.SetDirty(title);
            }
            RectTransform rowT = objHost.Find("Panel/Row") as RectTransform;
            if (rowT != null)
            {
                rowT.sizeDelta = new Vector2(ObjectivesSize.x - 36f, RowHeight);
                Transform lblT = rowT.Find("Label");
                if (lblT != null && lblT.TryGetComponent(out Text lbl))
                {
                    lbl.fontSize = 24;
                    lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                    lbl.verticalOverflow = VerticalWrapMode.Overflow;
                    lbl.resizeTextForBestFit = false;
                    lbl.rectTransform.offsetMax = new Vector2(-6f, 0f);
                    EditorUtility.SetDirty(lbl);
                }
            }
        }

        RectTransform dlgHost = canvas.Find("Dialogue") as RectTransform;
        if (dlgHost != null)
        {
            dlgHost.sizeDelta = new Vector2(PortraitSize.x + BubbleSize.x, Mathf.Max(PortraitSize.y, BubbleSize.y));
            RectTransform bubble = dlgHost.Find("Panel/Bubble") as RectTransform;
            if (bubble != null)
            {
                bubble.sizeDelta = BubbleSize;
                Transform speakerT = bubble.Find("Label_Speaker");
                if (speakerT != null && speakerT.TryGetComponent(out Text speaker))
                {
                    speaker.text = "リオ";
                    EditorUtility.SetDirty(speaker);
                }
                Transform lineT = bubble.Find("Label_Line");
                if (lineT != null && lineT.TryGetComponent(out Text line))
                {
                    line.fontSize = 26;
                    line.horizontalOverflow = HorizontalWrapMode.Wrap;
                    line.verticalOverflow = VerticalWrapMode.Overflow;
                    line.resizeTextForBestFit = false;
                    line.lineSpacing = 1.1f;
                    line.rectTransform.offsetMin = new Vector2(40f, 14f);
                    line.rectTransform.offsetMax = new Vector2(-34f, -44f);
                    EditorUtility.SetDirty(line);
                }
            }
        }
    }

    private static T Find<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    private static List<T> FindAll<T>(Scene scene) where T : Component
    {
        List<T> all = new List<T>();
        foreach (GameObject root in scene.GetRootGameObjects()) all.AddRange(root.GetComponentsInChildren<T>(true));
        return all;
    }

    private static void AddIfFound<T>(Scene scene, List<Object> list) where T : Component
    {
        T found = Find<T>(scene);
        if (found != null) list.Add(found);
    }

    private static void SetArray<T>(SerializedProperty property, List<T> values) where T : Object
    {
        property.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void SetReferences(Object target, params (string field, Object value)[] references)
    {
        SerializedObject so = new SerializedObject(target);
        foreach ((string field, Object value) in references) so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    // 錨點與 pivot 都放在 corner (例如左上 = (0,1))，position 是相對那個角的位置
    private static void Place(RectTransform rect, Vector2 corner, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static Image AddImage(GameObject target, Sprite sprite, Color color)
    {
        Image image = target.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        return image;
    }

    private static Text AddText(RectTransform rect, Font font, string content, int size, TextAnchor alignment)
    {
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }
}
#endif
