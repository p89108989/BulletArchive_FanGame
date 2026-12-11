using UnityEngine;
using UnityEngine.EventSystems;

// 標題畫面氣墊船上的 Wakamo (使用者 2026-12-11)：點她 5 次解鎖選角畫面的 Wakamo。
// 每次點都講一句話 + 身體閃一下 + 冒出小六角形，讓玩家知道「點她有反應」；第 5 次播解鎖演出。
// 已經解鎖過的話只會講話。相機要有 PhysicsRaycaster、這個物件要有 Collider
public class TitleWakamoUnlock : MonoBehaviour, IPointerClickHandler
{
    [Header("Unlock")]
    [SerializeField, Tooltip("要解鎖的角色 ID (CharacterUnlocks)")] private string characterId = "CH0175";
    [SerializeField, Min(1), Tooltip("要點幾次")] private int clicksNeeded = 5;
    [SerializeField, Tooltip("解鎖演出")] private UnlockCelebration celebration;
    [SerializeField, Tooltip("演出中顯示的頭像")] private Sprite portrait;

    [Header("Click Feedback")]
    [SerializeField, Tooltip("每次點依序講的語音 (使用者 2026-12-11：wakamo_cafe_monolog_1~5)，講完再從頭")] private SoundEffect[] clickVoices = System.Array.Empty<SoundEffect>();
    [SerializeField, Min(0.01f), Tooltip("身體閃亮多久 (秒)")] private float flashDuration = 0.18f;
    [SerializeField, Tooltip("閃亮時的顏色 (乘在原本的顏色上，大於 1 會變亮)")] private Color flashColor = new Color(1.9f, 1.9f, 2.1f, 1f);
    [SerializeField, Tooltip("每次點冒出的六角形粒子 (停用的 Prefab)，可留空")] private GameObject clickEffectPrefab;
    [SerializeField, Tooltip("粒子出現在自己位置往上多高 (世界 m)")] private float clickEffectHeight = 1.2f;
    [SerializeField, Min(0.1f), Tooltip("粒子存在多久 (秒)")] private float clickEffectLifetime = 1.5f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int GltfColorId = Shader.PropertyToID("baseColorFactor");

    private Renderer[] renderers;
    private MaterialPropertyBlock flashBlock;
    private float flashUntil;
    private int clicks;
    private int voiceIndex;

    public bool IsFlashing { get; private set; }

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        flashBlock = new MaterialPropertyBlock();
        flashBlock.SetColor(BaseColorId, flashColor);
        flashBlock.SetColor(ColorId, flashColor);
        flashBlock.SetColor(GltfColorId, flashColor);
    }

    private void OnDisable()
    {
        SetFlash(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        RegisterClick();
    }

    public void RegisterClick()
    {
        // 演出播放中的點擊是用來關演出的
        if (celebration != null && celebration.IsShowing) return;

        if (clickVoices.Length > 0)
        {
            clickVoices[voiceIndex % clickVoices.Length]?.PlayAsVoice();
            voiceIndex++;
        }
        Flash();
        if (CharacterUnlocks.IsUnlocked(characterId)) return;

        clicks++;
        if (clicks < clicksNeeded) return;

        CharacterUnlocks.Unlock(characterId);
        if (celebration != null) celebration.Play(portrait);
    }

    private void Update()
    {
        if (IsFlashing && Time.unscaledTime >= flashUntil) SetFlash(false);
    }

    private void Flash()
    {
        flashUntil = Time.unscaledTime + flashDuration;
        SetFlash(true);
        if (clickEffectPrefab == null) return;

        GameObject effect = Instantiate(clickEffectPrefab, transform.position + Vector3.up * clickEffectHeight, Quaternion.identity);
        effect.SetActive(true);
        Destroy(effect, clickEffectLifetime);
    }

    private void SetFlash(bool on)
    {
        IsFlashing = on;
        if (renderers == null) return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].SetPropertyBlock(on ? flashBlock : null);
        }
    }
}
