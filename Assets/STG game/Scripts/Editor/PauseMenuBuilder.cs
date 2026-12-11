#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 暫停選單 (由 BattleFlowBuilder 呼叫)：半透明遮罩 + 白色圓角卡片 (底下鋪 title 同款的淡藍三角形圖樣、右下角三角裝飾)，
// 「PAUSE」標題 + 黃色底線，五顆藍色斜切按鈕：繼續 / 重新開始 / 設定 / 返回選擇角色 / 撤退 (使用者 2026-12-11)。
// 接到場景中 HUD 的 PauseController (暫停鍵打開選單)；設定面板放在選單底下，關選單時一起收起來。
// 卡片、按鈕的畫法也給設定面板 (SettingsMenuBuilder) 共用，風格一致
public static class PauseMenuBuilder
{
    private const string AtlasPath = "Assets/STG game/resources/model/BattleUI/Atlas/Common.png";
    private const string MaterialPath = "Assets/STG game/resources/prefab/UI/Pause_PanelPattern.mat";
    private const string RestartSceneName = "mian game";
    private const string CharacterSelectSceneName = "CharacterSelect";
    // 字卡 (500) 之上、結算 (600) 之下 (兩者不會同時出現)，轉場 (1000) 在最上面
    private const int CanvasOrder = 550;

    private static readonly Vector2 CardSize = new Vector2(760f, 980f);
    private static readonly Vector2 ConfirmCardSize = new Vector2(760f, 520f);
    private static readonly Color DangerRed = new Color32(0xF0, 0x5A, 0x5A, 0xFF);
    private static readonly Color DangerShadow = new Color32(0xA8, 0x33, 0x3A, 0xFF);
    internal static readonly Vector2 ButtonSize = new Vector2(520f, 92f);
    // 第一顆按鈕中心 (相對卡片中心)；卡片加高讓最下面的按鈕不壓到右下角裝飾
    private const float FirstButtonY = 200f;
    private const float ButtonSpacing = 112f;
    private const float ButtonSlant = 22f;

    internal static readonly Color Dim = new Color(0.03f, 0.06f, 0.12f, 0.6f);
    internal static readonly Color TextNavy = new Color32(0x23, 0x3E, 0x65, 0xFF);
    internal static readonly Color AccentYellow = new Color32(0xFF, 0xEC, 0x59, 0xFF);
    internal static readonly Color ButtonBlue = new Color32(0x4A, 0x9D, 0xF5, 0xFF);
    internal static readonly Color ButtonShadow = new Color32(0x2C, 0x5F, 0xA8, 0xFF);
    private static readonly Color ButtonSubText = new Color(1f, 1f, 1f, 0.75f);
    private static readonly Color PatternTop = new Color32(0xE6, 0xF2, 0xFF, 0xFF);
    private static readonly Color PatternBottom = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Color DecoColor = new Color32(0x9C, 0xC8, 0xF8, 0xFF);

    public static void Create(Font font, SceneTransition transition)
    {
        GameObject canvasObject = new GameObject("PauseCanvas", typeof(RectTransform));
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasOrder;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();
        RectTransform root = (RectTransform)canvasObject.transform;

        RectTransform panel = CharacterSelectBuilder.NewRect("Panel", root);
        CharacterSelectBuilder.Stretch(panel, 0f);
        // 遮罩要擋住點擊，避免點到底下的 HUD 暫停鍵
        RectTransform dim = CharacterSelectBuilder.NewRect("Dim", panel);
        CharacterSelectBuilder.Stretch(dim, 0f);
        CharacterSelectBuilder.AddImage(dim.gameObject, null, Dim).raycastTarget = true;

        RectTransform card = CreateCard(panel, font, "PAUSE", CardSize);
        Button continueButton = CreateButton(card, font, "Continue", "繼續", "C O N T I N U E", AtlasSprite("Common_Icon_Play"), 0);
        Button restartButton = CreateButton(card, font, "Restart", "重新開始", "R E S T A R T", AtlasSprite("common_icon_return"), 1);
        Button settingsButton = CreateButton(card, font, "Settings", "設定", "S E T T I N G S", AtlasSprite("Common_Icon_Option"), 2);
        Button characterSelectButton = CreateButton(card, font, "CharacterSelect", "返回選擇角色", "C H A R A C T E R", AtlasSprite("Common_Icon_Back"), 3);
        Button retreatButton = CreateButton(card, font, "Retreat", "撤退", "R E T R E A T", SettingsMenuBuilder.RetreatIcon(), 4);
        SettingsPanel settings = SettingsMenuBuilder.AddPanel(panel);
        GameObject confirm = CreateRetreatConfirm(panel, font, out Button confirmYes, out Button confirmNo, out Text confirmMessage);

        PauseController controller = Object.FindFirstObjectByType<PauseController>(FindObjectsInactive.Include);
        if (controller == null) Debug.LogWarning("[PauseMenuBuilder] 場景中找不到 PauseController (BattleHUD)，暫停鍵不會打開選單");
        else SetReference(controller, "menu", panel.gameObject);

        PauseMenu menu = canvasObject.AddComponent<PauseMenu>();
        SerializedObject serialized = new SerializedObject(menu);
        serialized.FindProperty("pauseController").objectReferenceValue = controller;
        serialized.FindProperty("continueButton").objectReferenceValue = continueButton;
        serialized.FindProperty("restartButton").objectReferenceValue = restartButton;
        serialized.FindProperty("characterSelectButton").objectReferenceValue = characterSelectButton;
        serialized.FindProperty("retreatButton").objectReferenceValue = retreatButton;
        serialized.FindProperty("settingsButton").objectReferenceValue = settingsButton;
        serialized.FindProperty("settingsPanel").objectReferenceValue = settings;
        serialized.FindProperty("retreatConfirm").objectReferenceValue = confirm;
        serialized.FindProperty("confirmRetreatButton").objectReferenceValue = confirmYes;
        serialized.FindProperty("cancelRetreatButton").objectReferenceValue = confirmNo;
        serialized.FindProperty("retreatMessage").objectReferenceValue = confirmMessage;
        // BattleFlowBuilder 重建時 BattleFlow 晚一步才建立，由它再呼叫 WireBattleFlow
        serialized.FindProperty("battleFlow").objectReferenceValue = Object.FindFirstObjectByType<BattleFlow>(FindObjectsInactive.Include);
        serialized.FindProperty("sceneTransition").objectReferenceValue = transition;
        serialized.FindProperty("restartSceneName").stringValue = RestartSceneName;
        serialized.FindProperty("characterSelectSceneName").stringValue = CharacterSelectSceneName;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
    }

    // 撤退的二次確認 (使用者 2026-12-11)：再一層遮罩 + 同款白卡片，說明文字 + 取消 (藍) / 撤退 (紅，表示不可回頭)
    private static GameObject CreateRetreatConfirm(RectTransform panel, Font font, out Button yes, out Button no, out Text message)
    {
        RectTransform root = CharacterSelectBuilder.NewRect("RetreatConfirm", panel);
        CharacterSelectBuilder.Stretch(root, 0f);
        RectTransform dim = CharacterSelectBuilder.NewRect("Dim", root);
        CharacterSelectBuilder.Stretch(dim, 0f);
        CharacterSelectBuilder.AddImage(dim.gameObject, null, Dim).raycastTarget = true;

        RectTransform card = CreateCard(root, font, "撤退", ConfirmCardSize);
        RectTransform messageRect = CharacterSelectBuilder.NewRect("Message", card);
        messageRect.anchorMin = messageRect.anchorMax = new Vector2(0.5f, 0.5f);
        messageRect.sizeDelta = new Vector2(640f, 120f);
        messageRect.anchoredPosition = new Vector2(0f, 15f);
        message = CharacterSelectBuilder.AddText(messageRect, font, "", 34, TextNavy);
        message.lineSpacing = 1.2f;

        // 英文副標要放得下 (C A N C E L / R E T R E A T)
        Vector2 size = new Vector2(300f, ButtonSize.y);
        no = CreateButtonAt(card, font, "Cancel", "取消", "C A N C E L", AtlasSprite("Common_Icon_Back"), new Vector2(-165f, -130f), size);
        yes = CreateButtonAt(card, font, "ConfirmRetreat", "撤退", "R E T R E A T", SettingsMenuBuilder.RetreatIcon(), new Vector2(165f, -130f), size);
        yes.transform.Find("Body").GetComponent<SlantedRect>().color = DangerRed;
        yes.transform.Find("Shadow").GetComponent<SlantedRect>().color = DangerShadow;
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    // 撤退要經過 BattleFlow 判定勝敗
    public static void WireBattleFlow(BattleFlow flow)
    {
        PauseMenu menu = Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        if (menu == null) return;

        SerializedObject serialized = new SerializedObject(menu);
        serialized.FindProperty("battleFlow").objectReferenceValue = flow;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 白色圓角卡片：內側鋪淡藍漸層 + 三角形圖樣、右下角三角裝飾、上方 PAUSE 標題與黃色底線
    internal static RectTransform CreateCard(RectTransform panel, Font font, string heading, Vector2 size)
    {
        RectTransform card = CharacterSelectBuilder.NewRect("Card", panel);
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.sizeDelta = size;
        Image background = CharacterSelectBuilder.AddImage(card.gameObject, AtlasSprite("Common_Popup_Bg"), Color.white);
        background.type = Image.Type.Sliced;
        background.raycastTarget = true;

        RectTransform pattern = CharacterSelectBuilder.NewRect("Pattern", card);
        CharacterSelectBuilder.Stretch(pattern, 26f);
        Image patternImage = CharacterSelectBuilder.AddImage(pattern.gameObject, null, Color.white);
        patternImage.material = GetOrCreatePatternMaterial();
        patternImage.raycastTarget = false;

        RectTransform deco = CharacterSelectBuilder.NewRect("Deco", card);
        deco.anchorMin = deco.anchorMax = deco.pivot = new Vector2(1f, 0f);
        deco.sizeDelta = new Vector2(170f, 170f);
        deco.anchoredPosition = new Vector2(-28f, 28f);
        CharacterSelectBuilder.AddImage(deco.gameObject, AtlasSprite("Popup_System_Deco"), DecoColor).raycastTarget = false;

        RectTransform title = CharacterSelectBuilder.NewRect("Title", card);
        title.anchorMin = title.anchorMax = new Vector2(0.5f, 1f);
        title.sizeDelta = new Vector2(500f, 100f);
        title.anchoredPosition = new Vector2(0f, -95f);
        Text titleText = CharacterSelectBuilder.AddText(title, font, heading, 72, TextNavy);
        titleText.fontStyle = FontStyle.BoldAndItalic;
        titleText.raycastTarget = false;

        RectTransform underline = CharacterSelectBuilder.NewRect("Underline", card);
        underline.anchorMin = underline.anchorMax = new Vector2(0.5f, 1f);
        underline.sizeDelta = new Vector2(150f, 9f);
        underline.anchoredPosition = new Vector2(0f, -150f);
        CharacterSelectBuilder.AddImage(underline.gameObject, null, AccentYellow).raycastTarget = false;
        return card;
    }

    // 藍色斜切按鈕：深藍陰影 + 藍底 + 白色圖示、中文主標與英文副標
    private static Button CreateButton(RectTransform card, Font font, string name, string label, string subLabel, Sprite icon, int index)
    {
        return CreateButtonAt(card, font, name, label, subLabel, icon, new Vector2(0f, FirstButtonY - index * ButtonSpacing), ButtonSize);
    }

    // center：相對卡片中心
    internal static Button CreateButtonAt(RectTransform card, Font font, string name, string label, string subLabel, Sprite icon, Vector2 center, Vector2 size)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect("Button_" + name, card);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = center;

        SlantedRect shadow = Slanted("Shadow", rect, ButtonShadow);
        shadow.rectTransform.anchoredPosition = new Vector2(6f, -6f);
        shadow.raycastTarget = false;
        SlantedRect body = Slanted("Body", rect, ButtonBlue);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = body;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
        colors.pressedColor = new Color(0.85f, 0.9f, 0.97f);
        button.colors = colors;
        rect.gameObject.AddComponent<UiButtonFeedback>();

        RectTransform iconRect = CharacterSelectBuilder.NewRect("Icon", rect);
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.sizeDelta = new Vector2(56f, 56f);
        iconRect.anchoredPosition = new Vector2(100f, 0f);
        Image iconImage = CharacterSelectBuilder.AddImage(iconRect.gameObject, icon, Color.white);
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        Text main = CharacterSelectBuilder.AddText(TextRect(rect, "Label", 160f, 12f, 56f), font, label, 46, Color.white);
        main.alignment = TextAnchor.MiddleLeft;
        main.fontStyle = FontStyle.BoldAndItalic;
        main.raycastTarget = false;
        Text sub = CharacterSelectBuilder.AddText(TextRect(rect, "SubLabel", 163f, -28f, 26f), font, subLabel, 18, ButtonSubText);
        sub.alignment = TextAnchor.MiddleLeft;
        sub.fontStyle = FontStyle.Italic;
        sub.raycastTarget = false;
        return button;
    }

    internal static SlantedRect Slanted(string name, RectTransform parent, Color color)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect(name, parent);
        CharacterSelectBuilder.Stretch(rect, 0f);
        SlantedRect graphic = rect.gameObject.AddComponent<SlantedRect>();
        graphic.color = color;
        graphic.Slant = ButtonSlant;
        return graphic;
    }

    // 按鈕裡的一行文字：x 從左邊算，y 是相對按鈕中心的偏移
    private static RectTransform TextRect(RectTransform parent, string name, float x, float y, float height)
    {
        RectTransform rect = CharacterSelectBuilder.NewRect(name, parent);
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = new Vector2(x, y - height * 0.5f);
        rect.offsetMax = new Vector2(-30f, y + height * 0.5f);
        return rect;
    }

    private static Material GetOrCreatePatternMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("STG/UITrianglePattern"));
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        material.SetColor("_TopColor", PatternTop);
        material.SetColor("_BottomColor", PatternBottom);
        material.SetColor("_TriangleColor", ButtonBlue);
        material.SetFloat("_CellSize", 140f);
        EditorUtility.SetDirty(material);
        return material;
    }

    internal static Sprite AtlasSprite(string name)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AtlasPath))
        {
            if (asset is Sprite sprite && sprite.name == name) return sprite;
        }

        Debug.LogWarning("[PauseMenuBuilder] 找不到 sprite Common/" + name);
        return null;
    }

    private static void SetReference(Object target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
