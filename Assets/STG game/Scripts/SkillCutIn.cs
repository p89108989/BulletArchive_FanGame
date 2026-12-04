using UnityEngine;
using UnityEngine.UI;

// 技能發動的角色特寫 (HUD 上的滿版演出)：畫面中間展開一條臉部特寫帶 (立繪的眼睛一帶，加色調、半透明、慢慢放大)，
// 淡出後從畫面中央擴散一個六角形閃光 (= 無人機起飛的瞬間)。時間軸見 SkillCutInTimeline。
// 用遊戲時間 (Time.deltaTime)：暫停時演出一起停住。平常整個物件是關的，Play 時才打開，播完自己關掉
public class SkillCutIn : MonoBehaviour
{
    [Header("Timing (秒)")]
    [SerializeField, Min(0.01f), Tooltip("特寫帶展開的時間")] private float openTime = 0.15f;
    [SerializeField, Min(0f), Tooltip("特寫停留的時間 (臉慢慢放大)")] private float holdTime = 0.6f;
    [SerializeField, Min(0.01f), Tooltip("特寫帶淡出的時間；淡出結束時無人機起飛")] private float closeTime = 0.15f;
    [SerializeField, Min(0.01f), Tooltip("六角形閃光擴散淡出的時間")] private float flashTime = 0.35f;

    [Header("Face")]
    [SerializeField, Tooltip("臉部特寫 (RawImage，顯示 faceTexture 的 facePixelRect 範圍)，可留空")] private RawImage face;
    [SerializeField, Tooltip("角色立繪")] private Texture faceTexture;
    [SerializeField, Tooltip("立繪中要放大的範圍 (像素，原點在左上角)：眼睛一帶")] private RectInt facePixelRect = new RectInt(0, 0, 190, 66);

    [Header("Parts")]
    [SerializeField, Tooltip("特寫帶 (展開時垂直方向從 0 長到全高)，可留空")] private RectTransform band;
    [SerializeField, Tooltip("特寫帶的透明度控制，可留空")] private CanvasGroup bandGroup;
    [SerializeField, Tooltip("特寫時壓暗畫面的底色，可留空")] private CanvasGroup backdrop;
    [SerializeField, Tooltip("六角形閃光，可留空")] private RectTransform flash;
    [SerializeField, Tooltip("六角形閃光的透明度控制，可留空")] private CanvasGroup flashGroup;

    [Header("Sound")]
    [SerializeField, Tooltip("特寫出現的音效")] private SoundEffect cutInSound = new SoundEffect();

    private SkillCutInTimeline timeline;
    private float elapsed;

    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        timeline = new SkillCutInTimeline(openTime, holdTime, closeTime, flashTime);
        if (faceTexture != null) SetFace(faceTexture, facePixelRect);
    }

    // 換成另一個角色的立繪 (CharacterHudView 依這場戰鬥的角色呼叫)
    public void SetFace(Texture texture, RectInt pixelRect)
    {
        faceTexture = texture;
        facePixelRect = pixelRect;
        if (face == null || texture == null) return;

        face.texture = texture;
        // 像素範圍 (左上原點) → uvRect (左下原點)
        float width = texture.width;
        float height = texture.height;
        face.uvRect = new Rect(pixelRect.x / width, 1f - (pixelRect.y + pixelRect.height) / height, pixelRect.width / width, pixelRect.height / height);
    }

    // 開始播放；回傳幾秒後該讓無人機起飛 (特寫淡出結束、閃光開始)
    public float Play()
    {
        timeline = new SkillCutInTimeline(openTime, holdTime, closeTime, flashTime);
        elapsed = 0f;
        IsPlaying = true;
        gameObject.SetActive(true);
        cutInSound.Play();
        Apply(timeline.Evaluate(0f));
        return timeline.LaunchTime;
    }

    private void Update()
    {
        if (!IsPlaying) return;

        elapsed += Time.deltaTime;
        SkillCutInTimeline.Frame frame = timeline.Evaluate(elapsed);
        Apply(frame);
        if (!frame.finished) return;

        IsPlaying = false;
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        IsPlaying = false;
    }

    private void Apply(SkillCutInTimeline.Frame frame)
    {
        if (band != null) band.localScale = new Vector3(1f, frame.bandOpen, 1f);
        if (bandGroup != null) bandGroup.alpha = frame.bandAlpha;
        if (backdrop != null) backdrop.alpha = frame.bandAlpha;
        if (face != null) face.rectTransform.localScale = new Vector3(frame.zoom, frame.zoom, 1f);
        if (flash != null) flash.localScale = Vector3.one * frame.flashScale;
        if (flashGroup != null) flashGroup.alpha = frame.flashAlpha;
    }
}
