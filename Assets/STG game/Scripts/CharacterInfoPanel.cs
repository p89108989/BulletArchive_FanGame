using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// 選角畫面選到角色後跳出的資訊面板 (使用者 2026-12-11)：技能展示影片、武器種類、射速方塊 (越多越快)、F / Q 技能。
// 點技能圖示切換影片與說明；影片還沒錄的技能顯示佔位畫面。上鎖的角色整片壓黑，只提示解鎖方法
public class CharacterInfoPanel : MonoBehaviour
{
    [Header("Placement (畫面比例 0~1)")]
    [SerializeField, Tooltip("選到左半邊的角色時，面板在右邊的 X 範圍")] private Vector2 rightSideX = new Vector2(0.585f, 0.95f);
    [SerializeField, Tooltip("選到右半邊的角色時，面板在左邊的 X 範圍")] private Vector2 leftSideX = new Vector2(0.245f, 0.585f);
    [SerializeField, Tooltip("面板的 Y 範圍 (名牌上方)")] private Vector2 verticalArea = new Vector2(0.36f, 0.96f);

    [Header("Sections")]
    [SerializeField, Tooltip("一般內容 (上鎖時隱藏)")] private GameObject normalContent;
    [SerializeField, Tooltip("上鎖時蓋住整片的黑幕 + 提示")] private GameObject lockedCover;

    [Header("Weapon")]
    [SerializeField, Tooltip("武器種類 (HG / AR / RL / SR)")] private Text weaponText;
    [SerializeField, Tooltip("射速方塊，由左到右")] private Image[] rateBlocks = System.Array.Empty<Image>();
    [SerializeField, Min(0.1f), Tooltip("每秒幾發算一格")] private float shotsPerBlock = 0.8f;
    [SerializeField, Tooltip("火力 (每發傷害) 方塊，由左到右")] private Image[] powerBlocks = System.Array.Empty<Image>();
    [SerializeField, Min(0.1f), Tooltip("每發幾點傷害算一格 (Rio 2 = 1 格、Wakamo 8 = 5 格)")] private float damagePerBlock = 1.6f;
    [SerializeField, Tooltip("亮起的方塊顏色")] private Color litBlockColor = new Color(1f, 0.85f, 0.25f, 1f);
    [SerializeField, Tooltip("沒亮的方塊顏色")] private Color unlitBlockColor = new Color(1f, 1f, 1f, 0.18f);

    [Header("Skills (0 = F 大招、1 = Q 特殊技能)")]
    [SerializeField, Tooltip("技能按鈕 (點了切換影片與說明)")] private Button[] skillButtons = System.Array.Empty<Button>();
    [SerializeField, Tooltip("技能圖示，可留空")] private Image[] skillIcons = System.Array.Empty<Image>();
    [SerializeField, Tooltip("技能名稱，可留空")] private Text[] skillNames = System.Array.Empty<Text>();
    [SerializeField, Tooltip("選中的技能外框顏色")] private Color selectedSkillColor = new Color(1f, 0.85f, 0.25f, 1f);
    [SerializeField, Tooltip("沒選中的技能外框顏色")] private Color normalSkillColor = new Color(1f, 1f, 1f, 0.35f);
    [SerializeField, Tooltip("目前技能的說明")] private Text descriptionText;

    [Header("Video")]
    [SerializeField, Tooltip("播放技能影片 (Render Texture 模式)，可留空")] private VideoPlayer videoPlayer;
    [SerializeField, Tooltip("顯示影片的 RawImage，可留空")] private RawImage videoImage;
    [SerializeField, Tooltip("沒有影片時的佔位畫面")] private GameObject placeholder;
    [SerializeField, Tooltip("佔位畫面上的文字，可留空")] private Text placeholderText;
    [SerializeField, Tooltip("佔位文字 ({0} = 技能名稱)")] private string placeholderFormat = "技能展示影片\n<size=28>{0}（尚未錄製）</size>";

    private CharacterProfile profile;

    public string WeaponLabel => weaponText != null ? weaponText.text : null;
    public int LitBlocks { get; private set; }
    public int LitPowerBlocks { get; private set; }
    public int SelectedSkill { get; private set; } = -1;
    public string Description => descriptionText != null ? descriptionText.text : null;
    public bool IsShowingPlaceholder => placeholder != null && placeholder.activeSelf;
    public bool IsShowingLockedCover => lockedCover != null && lockedCover.activeSelf;

    // 平均每秒射幾發：三連射要把一組之間的冷卻算進去
    public static float EffectiveShotsPerSecond(CharacterWeaponStats weapon)
    {
        if (weapon.shotMode != PlayerShotMode.Volley) return weapon.shotsPerSecond;

        int count = Mathf.Max(1, weapon.volleyCount);
        float cycle = (count - 1) * weapon.volleyShotInterval + weapon.volleyCooldown;
        return cycle > 0f ? count / cycle : weapon.shotsPerSecond;
    }

    public static int FireRateBlocks(float shotsPerSecond, float shotsPerBlock, int max)
    {
        int blocks = Mathf.RoundToInt(shotsPerSecond / Mathf.Max(0.01f, shotsPerBlock));
        return Mathf.Clamp(blocks, 1, Mathf.Max(1, max));
    }

    private void OnEnable()
    {
        for (int i = 0; i < skillButtons.Length; i++)
        {
            int index = i;
            if (skillButtons[i] != null) skillButtons[i].onClick.AddListener(() => SelectSkill(index));
        }

        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.prepareCompleted += OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoLoopPointReached;
            videoPlayer.loopPointReached += OnVideoLoopPointReached;
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < skillButtons.Length; i++)
        {
            if (skillButtons[i] != null) skillButtons[i].onClick.RemoveAllListeners();
        }
        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoLoopPointReached;
            videoPlayer.Stop();
        }
    }

    // pickedOnLeft：選到的角色在左半邊 → 面板放右邊
    public void Show(CharacterProfile character, bool locked, bool pickedOnLeft)
    {
        profile = character;
        gameObject.SetActive(true);
        Place(pickedOnLeft ? rightSideX : leftSideX);

        if (lockedCover != null) lockedCover.SetActive(locked);
        if (normalContent != null) normalContent.SetActive(!locked);
        if (locked || profile == null)
        {
            StopVideo();
            return;
        }

        if (weaponText != null) weaponText.text = profile.WeaponType.ToString();
        LitBlocks = FireRateBlocks(EffectiveShotsPerSecond(profile.Weapon), shotsPerBlock, rateBlocks.Length);
        PaintBlocks(rateBlocks, LitBlocks);
        LitPowerBlocks = FireRateBlocks(profile.Weapon.shotDamage, damagePerBlock, powerBlocks.Length);
        PaintBlocks(powerBlocks, LitPowerBlocks);

        SetSkill(0, profile.BurstIcon, profile.BurstName);
        SetSkill(1, profile.SpecialIcon, profile.SpecialName);
        SelectSkill(0);
    }

    private void PaintBlocks(Image[] blocks, int lit)
    {
        for (int i = 0; i < blocks.Length; i++)
        {
            if (blocks[i] != null) blocks[i].color = i < lit ? litBlockColor : unlitBlockColor;
        }
    }

    public void Hide()
    {
        StopVideo();
        gameObject.SetActive(false);
    }

    public void SelectSkill(int index)
    {
        if (profile == null) return;

        SelectedSkill = index;
        for (int i = 0; i < skillButtons.Length; i++)
        {
            if (skillButtons[i] != null && skillButtons[i].targetGraphic != null) skillButtons[i].targetGraphic.color = i == index ? selectedSkillColor : normalSkillColor;
        }

        bool burst = index == 0;
        if (descriptionText != null) descriptionText.text = burst ? profile.BurstDescription : profile.SpecialDescription;
        PlayVideo(burst ? profile.BurstVideo : profile.SpecialVideo, burst ? profile.BurstName : profile.SpecialName);
    }

    private void SetSkill(int index, Sprite icon, string skillName)
    {
        if (index < skillIcons.Length && skillIcons[index] != null)
        {
            skillIcons[index].sprite = icon;
            skillIcons[index].enabled = icon != null;
        }
        if (index < skillNames.Length && skillNames[index] != null) skillNames[index].text = skillName;
    }

    private void PlayVideo(VideoClip clip, string skillName)
    {
        bool hasClip = clip != null && videoPlayer != null;
        if (placeholder != null) placeholder.SetActive(!hasClip);
        if (placeholderText != null) placeholderText.text = string.Format(placeholderFormat, skillName);
        if (videoImage != null) videoImage.enabled = hasClip;
        if (!hasClip)
        {
            StopVideo();
            return;
        }

        videoPlayer.Stop();
        videoPlayer.source = VideoSource.VideoClip;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
        videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        videoPlayer.skipOnDrop = true;
        videoPlayer.isLooping = true;

        if (videoPlayer.targetTexture != null)
        {
            if (!videoPlayer.targetTexture.IsCreated()) videoPlayer.targetTexture.Create();
            ClearRenderTexture(videoPlayer.targetTexture);
            if (videoImage != null) videoImage.texture = videoPlayer.targetTexture;
        }

        videoPlayer.clip = clip;
        videoPlayer.Prepare();
    }

    private void OnVideoPrepared(VideoPlayer source)
    {
        if (!isActiveAndEnabled || source == null || source.clip == null) return;
        source.isLooping = true;
        source.Play();
    }

    private void OnVideoLoopPointReached(VideoPlayer source)
    {
        if (!isActiveAndEnabled || source == null || source.clip == null) return;
        source.isLooping = true;
        if (!source.isPlaying)
        {
            source.frame = 0;
            source.Play();
        }
    }

    private static void ClearRenderTexture(RenderTexture rt)
    {
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = prev;
    }

    private void StopVideo()
    {
        if (videoPlayer != null)
        {
            videoPlayer.Stop();
            videoPlayer.clip = null;
        }
    }

    private void Place(Vector2 x)
    {
        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(x.x, verticalArea.x);
        rect.anchorMax = new Vector2(x.y, verticalArea.y);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
