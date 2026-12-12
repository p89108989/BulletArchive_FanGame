#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 使用者 2026-12-11：設定面板 (BGM / 語音 / 特效音) 與各場景的入口
// - 設定面板 Prefab：跟暫停選單同款的白卡片 + PAUSE 樣式標題；拉桿用斜切平行四邊形 (同按鈕、射速方塊的風格)
// - 標題：左側選單多一顆「設定」
// - 選角：左上角齒輪，點開 返回大廳 / 設定
// - 戰鬥：暫停選單 (PauseMenuBuilder) 重建成五顆按鈕
// 面板是一個覆寫排序的子 Canvas，放進各場景既有的 Canvas 底下 (沿用它的縮放)
public static class SettingsMenuBuilder
{
    public const string PanelPrefabPath = "Assets/STG game/resources/prefab/UI/SettingsPanel.prefab";
    private const string TitleScenePath = "Assets/STG game/Scenes/Title.unity";
    private const string SelectScenePath = "Assets/STG game/Scenes/CharacterSelect.unity";
    private const string BattleScenePath = "Assets/STG game/Scenes/mian game.unity";
    private const string TitleIconFolder = "Assets/STG game/resources/prefab/Title";
    private const string PanelName = "SettingsPanel";
    private const string GearMenuName = "GearMenu";
    // 暫停 (550)、結算 (600) 之上，轉場 (1000) 之下
    private const int PanelSortingOrder = 700;

    private static readonly Vector2 CardSize = new Vector2(860f, 800f);
    private static readonly float[] RowY = { 160f, 60f, -40f };
    private static readonly string[] RowLabels = { "BGM", "語音", "特效音" };
    private const float DividerY = -100f;
    private const float DisplayRowY = -160f;
    private static readonly Vector2 ModeButtonSize = new Vector2(210f, 62f);
    private const float ModeButtonSlant = 14f;
    private static readonly Vector2 SliderSize = new Vector2(400f, 30f);
    private const float SliderSlant = 12f;
    private static readonly Vector2 HandleSize = new Vector2(30f, 52f);
    private const float HandleSlant = 14f;

    private static readonly Color TrackColor = new Color32(0xD6, 0xE6, 0xF8, 0xFF);
    private static readonly Color HandleShadow = new Color32(0x23, 0x3E, 0x65, 0x90);
    private static readonly Color DropdownItem = new Color32(0xF5, 0xFA, 0xFF, 0xFF);

    [MenuItem("Tools/STG/Build Settings + Menus")]
    public static void BuildAll()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (!SceneManager.GetSceneAt(i).isDirty) continue;

            Debug.LogWarning("[SettingsMenuBuilder] 場景 " + SceneManager.GetSceneAt(i).name + " 有未儲存的修改，請先存檔再執行。");
            return;
        }

        BuildPanelPrefab();
        Scene title = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
        ApplyTitleScene();
        EditorSceneManager.SaveScene(title);
        Scene select = EditorSceneManager.OpenScene(SelectScenePath, OpenSceneMode.Single);
        ApplySelectScene();
        EditorSceneManager.SaveScene(select);
        Scene battle = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
        ApplyBattleScene();
        EditorSceneManager.SaveScene(battle);
        EditorSceneManager.OpenScene(SelectScenePath, OpenSceneMode.Single);
        Debug.Log("[SettingsMenuBuilder] 設定面板、標題設定鍵、選角齒輪、暫停選單已建立");
    }

    // ---- 設定面板 Prefab ----

    public static GameObject BuildPanelPrefab()
    {
        Font font = AssetDatabase.LoadAssetAtPath<Font>(CharacterSelectBuilder.FontPath);
        GameObject root = new GameObject(PanelName, typeof(RectTransform));
        try
        {
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = PanelSortingOrder;
            root.AddComponent<GraphicRaycaster>();
            SettingsPanel settings = root.AddComponent<SettingsPanel>();

            RectTransform panel = CharacterSelectBuilder.NewRect("Panel", root.transform);
            CharacterSelectBuilder.Stretch(panel, 0f);
            // 遮罩擋住底下的按鈕
            RectTransform dim = CharacterSelectBuilder.NewRect("Dim", panel);
            CharacterSelectBuilder.Stretch(dim, 0f);
            CharacterSelectBuilder.AddImage(dim.gameObject, null, PauseMenuBuilder.Dim).raycastTarget = true;

            RectTransform card = PauseMenuBuilder.CreateCard(panel, font, "設定", CardSize);
            Slider[] sliders = new Slider[3];
            Text[] values = new Text[3];
            for (int i = 0; i < 3; i++) sliders[i] = CreateRow(card, font, i, out values[i]);
            CreateDisplayDivider(card);
            CreateDisplayModeRow(card, font,
                out Button fullScreenButton, out Graphic fullScreenBg, out Text fullScreenLabel,
                out Button windowedButton, out Graphic windowedBg, out Text windowedLabel);
            Button close = PauseMenuBuilder.CreateButtonAt(card, font, "Close", "關閉", "C L O S E", PauseMenuBuilder.AtlasSprite("Common_Icon_Back"),
                new Vector2(0f, -295f), new Vector2(380f, PauseMenuBuilder.ButtonSize.y));

            SerializedObject serialized = new SerializedObject(settings);
            serialized.FindProperty("panel").objectReferenceValue = panel.gameObject;
            serialized.FindProperty("musicSlider").objectReferenceValue = sliders[0];
            serialized.FindProperty("voiceSlider").objectReferenceValue = sliders[1];
            serialized.FindProperty("sfxSlider").objectReferenceValue = sliders[2];
            serialized.FindProperty("musicValue").objectReferenceValue = values[0];
            serialized.FindProperty("voiceValue").objectReferenceValue = values[1];
            serialized.FindProperty("sfxValue").objectReferenceValue = values[2];
            serialized.FindProperty("fullScreenButton").objectReferenceValue = fullScreenButton;
            serialized.FindProperty("windowedButton").objectReferenceValue = windowedButton;
            serialized.FindProperty("fullScreenBackground").objectReferenceValue = fullScreenBg;
            serialized.FindProperty("windowedBackground").objectReferenceValue = windowedBg;
            serialized.FindProperty("fullScreenLabel").objectReferenceValue = fullScreenLabel;
            serialized.FindProperty("windowedLabel").objectReferenceValue = windowedLabel;
            serialized.FindProperty("closeButton").objectReferenceValue = close;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            return PrefabUtility.SaveAsPrefabAsset(root, PanelPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 一行：左邊名稱、中間斜切拉桿、右邊百分比
    private static Slider CreateRow(RectTransform card, Font font, int index, out Text value)
    {
        RectTransform label = CharacterSelectBuilder.NewRect("Label_" + RowLabels[index], card);
        label.anchorMin = label.anchorMax = new Vector2(0.5f, 0.5f);
        label.sizeDelta = new Vector2(180f, 60f);
        // 右緣和拉桿左端留 30 px，斜切的底軌不會碰到字
        label.anchoredPosition = new Vector2(-300f, RowY[index]);
        Text labelText = CharacterSelectBuilder.AddText(label, font, RowLabels[index], 40, PauseMenuBuilder.TextNavy);
        labelText.fontStyle = FontStyle.BoldAndItalic;
        labelText.alignment = TextAnchor.MiddleRight;

        Slider slider = CreateSlider(card, "Slider_" + RowLabels[index], new Vector2(20f, RowY[index]));

        RectTransform valueRect = CharacterSelectBuilder.NewRect("Value_" + RowLabels[index], card);
        valueRect.anchorMin = valueRect.anchorMax = new Vector2(0.5f, 0.5f);
        valueRect.sizeDelta = new Vector2(100f, 60f);
        valueRect.anchoredPosition = new Vector2(300f, RowY[index]);
        value = CharacterSelectBuilder.AddText(valueRect, font, "100", 36, PauseMenuBuilder.TextNavy);
        value.fontStyle = FontStyle.BoldAndItalic;
        value.alignment = TextAnchor.MiddleLeft;
        return slider;
    }

    // 音量與畫面設定之間的淡藍細分隔線
    private static void CreateDisplayDivider(RectTransform card)
    {
        RectTransform line = CharacterSelectBuilder.NewRect("Divider_Display", card);
        line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
        line.sizeDelta = new Vector2(680f, 3f);
        line.anchoredPosition = new Vector2(0f, DividerY);
        CharacterSelectBuilder.AddImage(line.gameObject, null, TrackColor).raycastTarget = false;
    }

    // 畫面模式列：左邊「畫面」，右邊並排「全螢幕」/「視窗」兩顆斜切切換鈕 (不提供比例選項)
    private static void CreateDisplayModeRow(RectTransform card, Font font,
        out Button fullScreenButton, out Graphic fullScreenBg, out Text fullScreenLabel,
        out Button windowedButton, out Graphic windowedBg, out Text windowedLabel)
    {
        RectTransform label = CharacterSelectBuilder.NewRect("Label_DisplayMode", card);
        label.anchorMin = label.anchorMax = new Vector2(0.5f, 0.5f);
        label.sizeDelta = new Vector2(180f, 60f);
        label.anchoredPosition = new Vector2(-300f, DisplayRowY);
        Text labelText = CharacterSelectBuilder.AddText(label, font, "畫面", 40, PauseMenuBuilder.TextNavy);
        labelText.fontStyle = FontStyle.BoldAndItalic;
        labelText.alignment = TextAnchor.MiddleRight;

        fullScreenButton = CreateModeButton(card, font, "Button_FullScreen", "全螢幕", new Vector2(-75f, DisplayRowY),
            true, out fullScreenBg, out fullScreenLabel);
        windowedButton = CreateModeButton(card, font, "Button_Windowed", "視窗", new Vector2(155f, DisplayRowY),
            false, out windowedBg, out windowedLabel);
    }

    private static Button CreateModeButton(RectTransform card, Font font, string name, string caption, Vector2 center,
        bool selectedByDefault, out Graphic bodyGraphic, out Text labelText)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect(name, card);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = ModeButtonSize;
        rect.anchoredPosition = center;

        SlantedRect shadow = PauseMenuBuilder.Slanted("Shadow", rect, HandleShadow);
        shadow.Slant = ModeButtonSlant;
        shadow.rectTransform.anchoredPosition = new Vector2(4f, -4f);
        shadow.raycastTarget = false;

        SlantedRect body = PauseMenuBuilder.Slanted("Body", rect, selectedByDefault ? PauseMenuBuilder.ButtonBlue : TrackColor);
        body.Slant = ModeButtonSlant;
        bodyGraphic = body;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = body;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f);
        colors.pressedColor = new Color(0.88f, 0.92f, 0.98f);
        button.colors = colors;
        rect.gameObject.AddComponent<UiButtonFeedback>();

        RectTransform textRect = CharacterSelectBuilder.NewRect("Label", rect);
        CharacterSelectBuilder.Stretch(textRect, 0f);
        labelText = CharacterSelectBuilder.AddText(textRect, font, caption, 32, selectedByDefault ? Color.white : PauseMenuBuilder.TextNavy);
        labelText.fontStyle = FontStyle.BoldAndItalic;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.raycastTarget = false;
        return button;
    }

    // 斜切拉桿：淺藍底軌 + 主題藍填色 + 黃色斜切把手 (帶深藍陰影)，跟按鈕的平行四邊形一致
    private static Slider CreateSlider(RectTransform parent, string name, Vector2 center)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect(name, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = SliderSize;
        rect.anchoredPosition = center;

        SlantedRect track = PauseMenuBuilder.Slanted("Track", rect, TrackColor);
        track.Slant = SliderSlant;
        track.raycastTarget = true;

        RectTransform fillArea = CharacterSelectBuilder.NewRect("FillArea", rect);
        CharacterSelectBuilder.Stretch(fillArea, 0f);
        SlantedRect fill = PauseMenuBuilder.Slanted("Fill", fillArea, PauseMenuBuilder.ButtonBlue);
        fill.Slant = SliderSlant;
        fill.raycastTarget = false;

        // 把手中心停在軌道兩端內側，不會凸出卡片
        RectTransform handleArea = CharacterSelectBuilder.NewRect("HandleArea", rect);
        CharacterSelectBuilder.Stretch(handleArea, 0f);
        handleArea.offsetMin = new Vector2(HandleSize.x * 0.5f, 0f);
        handleArea.offsetMax = new Vector2(-HandleSize.x * 0.5f, 0f);
        RectTransform handle = CharacterSelectBuilder.NewRect("Handle", handleArea);
        handle.sizeDelta = new Vector2(HandleSize.x, HandleSize.y - SliderSize.y);
        SlantedRect shadow = PauseMenuBuilder.Slanted("Shadow", handle, HandleShadow);
        shadow.Slant = HandleSlant;
        shadow.rectTransform.anchoredPosition = new Vector2(4f, -4f);
        shadow.raycastTarget = false;
        SlantedRect knob = PauseMenuBuilder.Slanted("Body", handle, PauseMenuBuilder.AccentYellow);
        knob.Slant = HandleSlant;

        Slider slider = rect.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle;
        slider.targetGraphic = knob;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        ColorBlock colors = slider.colors;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
        slider.colors = colors;
        return slider;
    }

    // 放進某個 Canvas (或其中的物件) 底下並鋪滿；已經有就換新的
    internal static SettingsPanel AddPanel(Transform parent)
    {
        Transform old = parent.Find(PanelName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPrefabPath);
        if (prefab == null) prefab = BuildPanelPrefab();
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = PanelName;
        RectTransform rect = (RectTransform)instance.transform;
        CharacterSelectBuilder.Stretch(rect, 0f);
        rect.SetAsLastSibling();
        return instance.GetComponent<SettingsPanel>();
    }

    // ---- 標題 ----

    public static void ApplyTitleScene()
    {
        TitleScreen screen = Object.FindFirstObjectByType<TitleScreen>(FindObjectsInactive.Include);
        if (screen == null)
        {
            Debug.LogWarning("[SettingsMenuBuilder] 標題場景找不到 TitleScreen");
            return;
        }

        RectTransform root = (RectTransform)screen.transform;
        Font font = AssetDatabase.LoadAssetAtPath<Font>(CharacterSelectBuilder.FontPath);
        Button settings = TitleSceneBuilder.EnsureSettingsButton(root, font);
        SettingsPanel panel = AddPanel(root);

        SerializedObject serialized = new SerializedObject(screen);
        serialized.FindProperty("settingsButton").objectReferenceValue = settings;
        serialized.FindProperty("settingsPanel").objectReferenceValue = panel;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
    }

    // ---- 選角：左上角齒輪 ----

    public static void ApplySelectScene()
    {
        CharacterSelectScreen screen = Object.FindFirstObjectByType<CharacterSelectScreen>(FindObjectsInactive.Include);
        GameObject canvasObject = GameObject.Find("Canvas");
        if (screen == null || canvasObject == null)
        {
            Debug.LogWarning("[SettingsMenuBuilder] 選角場景找不到 CharacterSelectScreen 或 Canvas");
            return;
        }

        Transform canvas = canvasObject.transform;
        Transform old = canvas.Find(GearMenuName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Font font = AssetDatabase.LoadAssetAtPath<Font>(CharacterSelectBuilder.FontPath);

        RectTransform menuRoot = CharacterSelectBuilder.NewRect(GearMenuName, canvas);
        CharacterSelectBuilder.Stretch(menuRoot, 0f);
        menuRoot.SetAsLastSibling();

        Button gear = CreateGear(menuRoot);

        // 下拉選單：底下先鋪一層透明按鈕 (點外面收起來)，選單本體在上面
        RectTransform dropdown = CharacterSelectBuilder.NewRect("Dropdown", menuRoot);
        CharacterSelectBuilder.Stretch(dropdown, 0f);
        RectTransform blocker = CharacterSelectBuilder.NewRect("CloseArea", dropdown);
        CharacterSelectBuilder.Stretch(blocker, 0f);
        Image blockerImage = CharacterSelectBuilder.AddImage(blocker.gameObject, null, new Color(0f, 0f, 0f, 0f));
        blockerImage.raycastTarget = true;
        Button closeArea = blocker.gameObject.AddComponent<Button>();
        closeArea.transition = Selectable.Transition.None;

        RectTransform list = CharacterSelectBuilder.NewRect("List", dropdown);
        list.anchorMin = list.anchorMax = list.pivot = new Vector2(0f, 1f);
        list.sizeDelta = new Vector2(360f, 196f);
        list.anchoredPosition = new Vector2(24f, -136f);
        SlantedRect listShadow = PauseMenuBuilder.Slanted("Shadow", list, PauseMenuBuilder.ButtonShadow);
        listShadow.rectTransform.anchoredPosition = new Vector2(6f, -6f);
        listShadow.raycastTarget = false;
        SlantedRect listBody = PauseMenuBuilder.Slanted("Body", list, Color.white);
        listBody.raycastTarget = true;
        Button lobby = CreateDropdownItem(list, font, "Lobby", "返回大廳", PauseMenuBuilder.AtlasSprite("Common_Top_Home_Btn"), -54f);
        Button settingsButton = CreateDropdownItem(list, font, "Settings", "設定", PauseMenuBuilder.AtlasSprite("Common_Icon_Option"), -142f);

        SettingsPanel panel = AddPanel(menuRoot);
        CharacterSelectMenu menu = menuRoot.gameObject.AddComponent<CharacterSelectMenu>();
        SerializedObject serialized = new SerializedObject(menu);
        serialized.FindProperty("gearButton").objectReferenceValue = gear;
        serialized.FindProperty("dropdown").objectReferenceValue = dropdown.gameObject;
        serialized.FindProperty("closeArea").objectReferenceValue = closeArea;
        serialized.FindProperty("lobbyButton").objectReferenceValue = lobby;
        serialized.FindProperty("settingsButton").objectReferenceValue = settingsButton;
        serialized.FindProperty("settingsPanel").objectReferenceValue = panel;
        serialized.FindProperty("sceneTransition").objectReferenceValue = new SerializedObject(screen).FindProperty("sceneTransition").objectReferenceValue;
        serialized.FindProperty("lobbySceneName").stringValue = "Title";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        dropdown.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
    }

    // 白色斜切小方塊 + 深藍齒輪 (跟暫停鍵同樣的陰影)
    private static Button CreateGear(RectTransform parent)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect("GearButton", parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(110f, 96f);
        rect.anchoredPosition = new Vector2(24f, -24f);
        SlantedRect shadow = PauseMenuBuilder.Slanted("Shadow", rect, PauseMenuBuilder.ButtonShadow);
        shadow.rectTransform.anchoredPosition = new Vector2(6f, -6f);
        shadow.raycastTarget = false;
        SlantedRect body = PauseMenuBuilder.Slanted("Body", rect, Color.white);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = body;
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.88f, 0.93f, 1f);
        button.colors = colors;
        rect.gameObject.AddComponent<UiButtonFeedback>();

        RectTransform icon = CharacterSelectBuilder.NewRect("Icon", rect);
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.sizeDelta = new Vector2(62f, 62f);
        Image iconImage = CharacterSelectBuilder.AddImage(icon.gameObject, PauseMenuBuilder.AtlasSprite("Common_Icon_Option"), PauseMenuBuilder.TextNavy);
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        return button;
    }

    private static Button CreateDropdownItem(RectTransform list, Font font, string name, string label, Sprite icon, float y)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect("Item_" + name, list);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(310f, 76f);
        rect.anchoredPosition = new Vector2(0f, y);
        SlantedRect body = PauseMenuBuilder.Slanted("Body", rect, DropdownItem);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = body;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.9f, 0.95f, 1f);
        colors.pressedColor = new Color(0.8f, 0.88f, 0.98f);
        button.colors = colors;
        rect.gameObject.AddComponent<UiButtonFeedback>();

        RectTransform iconRect = CharacterSelectBuilder.NewRect("Icon", rect);
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.sizeDelta = new Vector2(44f, 44f);
        iconRect.anchoredPosition = new Vector2(58f, 0f);
        Image iconImage = CharacterSelectBuilder.AddImage(iconRect.gameObject, icon, PauseMenuBuilder.TextNavy);
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        RectTransform textRect = CharacterSelectBuilder.NewRect("Label", rect);
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(100f, 0f);
        textRect.offsetMax = Vector2.zero;
        Text text = CharacterSelectBuilder.AddText(textRect, font, label, 34, PauseMenuBuilder.TextNavy);
        text.fontStyle = FontStyle.BoldAndItalic;
        text.alignment = TextAnchor.MiddleLeft;
        return button;
    }

    // ---- 戰鬥：暫停選單重建 ----

    public static void ApplyBattleScene()
    {
        GameObject old = GameObject.Find("PauseCanvas");
        if (old != null) Object.DestroyImmediate(old);

        Font font = AssetDatabase.LoadAssetAtPath<Font>(CharacterSelectBuilder.FontPath);
        SceneTransition transition = Object.FindFirstObjectByType<SceneTransition>(FindObjectsInactive.Include);
        PauseMenuBuilder.Create(font, transition);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    internal static Sprite RetreatIcon() => TitleIconBaker.Exit(TitleIconFolder);
}
#endif
