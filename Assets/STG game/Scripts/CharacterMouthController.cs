using System.Collections.Generic;
using UnityEngine;

// 蔚藍檔案風格動態嘴型與表情控制器 (搭配 STG/BAAnimeCharacter Shader 的 _MouthTile 8×8 共用嘴型圖集)：
// 1. 選角畫面 (SelectableCharacter)：
//    - 待機：角色預設嘴型 (Rio/Toki 103、Arisu 701、Wakamo 004)
//    - 被點選並播放語音時：即時偵測 GameAudio 語音波形振幅，以日系動畫 12 fps 節奏自然對嘴張合！
//    - 語音講完仍處於選中姿勢：切為各角色專屬微笑嘴型 (Rio 自信微笑、Toki 溫柔微笑、Arisu 開朗大笑、Wakamo 魅惑微笑)
// 2. 戰鬥場景 (PlayerLaser / PlayerHealth / BattleFlow)：
//    - 講語音 (開場/衝刺/開大/移動/勝利) 時即時對嘴
//    - 受傷瞬間短暫皺眉痛呼嘴型、施放大招時切換氣勢嘴型、勝利時保持笑臉
// 3. 完整支援 BA 標準動畫事件 SetMouthTile(int code)，且透過 GetPropertyBlock 安全更新不覆蓋上鎖變暗色！
public class CharacterMouthController : MonoBehaviour
{
    private static readonly int MouthTileId = Shader.PropertyToID("_MouthTile");

    [Header("Character Identity")]
    [SerializeField, Tooltip("角色 ID (CH0331 / CH0187 / CH0334 / CH0175)，留空會自動從 SelectableCharacter 或物件名稱推測")]
    private string characterId;

    [Header("Mouth Tile Codes (BA 8x8 Atlas: col*100 + row)")]
    [SerializeField] private int idleMouth = 103;
    [SerializeField] private int smileMouth = 400;
    [SerializeField] private int talkSmallMouth = 203;
    [SerializeField] private int talkMediumMouth = 501;
    [SerializeField] private int talkWideMouth = 600;
    [SerializeField] private int battleShoutMouth = 601;
    [SerializeField] private int hurtMouth = 401;

    [Header("Lip-Sync Cadence")]
    [SerializeField, Range(6f, 24f), Tooltip("動畫對嘴更新頻率 (日系動畫約 12~14 fps 最自然)")]
    private float lipSyncFps = 13f;
    [SerializeField, Range(0.01f, 0.3f)] private float talkThresholdSmall = 0.04f;
    [SerializeField, Range(0.05f, 0.5f)] private float talkThresholdMedium = 0.14f;
    [SerializeField, Range(0.10f, 0.8f)] private float talkThresholdWide = 0.30f;

    private readonly List<Renderer> eyeMouthRenderers = new List<Renderer>(2);
    private MaterialPropertyBlock mpb;
    private SelectableCharacter selectable;
    private PlayerHealth playerHealth;
    private PlayerLaser playerLaser;
    private BattleFlow battleFlow;

    private int currentCode = -1;
    private int manualCode = -1;
    private float manualUntil;
    private float hurtUntil;
    private bool isVictory;
    private float nextLipSyncTime;
    private int lipSyncCode = -1;
    private bool wasPicked;
    private float pickedVoiceGraceUntil;

    public int CurrentMouthCode => currentCode;

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();
        selectable = GetComponentInParent<SelectableCharacter>();
        if (string.IsNullOrEmpty(characterId))
        {
            if (selectable != null && !string.IsNullOrEmpty(selectable.CharacterId)) characterId = selectable.CharacterId;
            else characterId = GuessCharacterId(gameObject.name);
        }

        ApplyPresetForCharacter(characterId);
        CacheEyeMouthRenderers();

        // 若在戰鬥場景掛於玩家角色模型上，自動連結玩家生命、武器與勝利事件
        if (selectable == null)
        {
            playerHealth = GetComponentInParent<PlayerHealth>();
            playerLaser = GetComponentInParent<PlayerLaser>();
            battleFlow = FindAnyObjectByType<BattleFlow>();
        }
    }

    private void OnEnable()
    {
        if (playerHealth != null) playerHealth.OnDamaged += HandleDamaged;
        if (battleFlow != null) battleFlow.OnVictoryResultsShown += HandleVictory;
        ApplyMouth(idleMouth, force: true);
    }

    private void OnDisable()
    {
        if (playerHealth != null) playerHealth.OnDamaged -= HandleDamaged;
        if (battleFlow != null) battleFlow.OnVictoryResultsShown -= HandleVictory;
    }

    // 依各角色個性設定預設的 BA 8×8 嘴型組合
    public void ApplyPresetForCharacter(string id)
    {
        characterId = id;
        switch (id)
        {
            case "CH0331": // Rio：冷靜寡言的冰山美人，待機與選中皆維持無表情一字嘴 (103)，僅說話時自然對嘴
                idleMouth = 103;
                smileMouth = 103;
                talkSmallMouth = 203;
                talkMediumMouth = 501;
                talkWideMouth = 402;
                battleShoutMouth = 501;
                hurtMouth = 401;
                break;
            case "CH0187": // Toki：淡定酷女僕，待機一字嘴 (103)，選中／勝利時露出自信斜嘴表情 (603)
                idleMouth = 103;
                smileMouth = 603;
                talkSmallMouth = 203;
                talkMediumMouth = 501;
                talkWideMouth = 600;
                battleShoutMouth = 501;
                hurtMouth = 401;
                break;
            case "CH0334": // Arisu：平常為溫柔閉口淺笑 (400)，選中為明朗閉口微笑 (006)，僅在說話或喊招時才張口！
                idleMouth = 400;
                smileMouth = 6;
                talkSmallMouth = 500;
                talkMediumMouth = 600;
                talkWideMouth = 102;
                battleShoutMouth = 601;
                hurtMouth = 3;
                break;
            case "CH0175": // Wakamo：優雅狐娘，平常溫柔微笑、選中與開口充滿魅惑活力
                idleMouth = 4;
                smileMouth = 704;
                talkSmallMouth = 503;
                talkMediumMouth = 500;
                talkWideMouth = 600;
                battleShoutMouth = 601;
                hurtMouth = 401;
                break;
        }
    }

    // BA 動畫事件或外部腳本指定嘴型 (例如 SetMouthTile(401))
    public void SetMouthTile(int code)
    {
        if (!MouthTile.IsValid(code)) return;
        manualCode = code;
        manualUntil = float.PositiveInfinity;
        ApplyMouth(code);
    }

    public void SetTemporaryMouth(int code, float duration)
    {
        if (!MouthTile.IsValid(code)) return;
        manualCode = code;
        manualUntil = Time.unscaledTime + Mathf.Max(0.05f, duration);
        ApplyMouth(code);
    }

    public void ClearManualMouth()
    {
        manualCode = -1;
        manualUntil = 0f;
    }

    private void HandleDamaged()
    {
        hurtUntil = Time.unscaledTime + 0.65f;
    }

    private void HandleVictory()
    {
        isVictory = true;
    }

    private void LateUpdate()
    {
        if (eyeMouthRenderers.Count == 0) return;

        float now = Time.unscaledTime;

        // 1. 外部或動畫事件明確指定嘴型時優先
        if (manualCode >= 0)
        {
            if (now <= manualUntil)
            {
                ApplyMouth(manualCode);
                return;
            }
            manualCode = -1;
        }

        // 2. 選角畫面模式
        if (selectable != null)
        {
            if (selectable.IsLocked)
            {
                wasPicked = false;
                ApplyMouth(idleMouth);
                return;
            }

            bool picked = selectable.IsPicked;
            if (picked && !wasPicked)
            {
                // 剛被選中的 0.15 秒內稍微等待語音開始
                pickedVoiceGraceUntil = now + 0.15f;
            }
            wasPicked = picked;

            if (!picked)
            {
                ApplyMouth(idleMouth);
                return;
            }

            if (GameAudio.IsVoicePlaying)
            {
                ApplyMouth(EvaluateLipSync(now, smileMouth));
            }
            else if (now < pickedVoiceGraceUntil)
            {
                ApplyMouth(smileMouth);
            }
            else
            {
                // 講完選角語音後保持親切微笑表情！
                ApplyMouth(smileMouth);
            }
            return;
        }

        // 3. 戰鬥畫面模式 (只有當前啟用中的角色模型會執行 LateUpdate)
        if (now < hurtUntil)
        {
            ApplyMouth(hurtMouth);
            return;
        }

        if (GameAudio.IsVoicePlaying)
        {
            ApplyMouth(EvaluateLipSync(now, isVictory ? smileMouth : idleMouth));
            return;
        }

        if (isVictory)
        {
            ApplyMouth(smileMouth);
            return;
        }

        if (playerLaser != null && (playerLaser.IsBeamOverrideActive || playerLaser.IsBurstActive || playerLaser.IsArmorGunActive))
        {
            ApplyMouth(battleShoutMouth);
            return;
        }

        ApplyMouth(idleMouth);
    }

    private int EvaluateLipSync(float now, int restingCode)
    {
        if (lipSyncCode < 0 || now >= nextLipSyncTime)
        {
            float loudness = GameAudio.GetVoiceLoudness();
            if (loudness >= talkThresholdWide) lipSyncCode = talkWideMouth;
            else if (loudness >= talkThresholdMedium) lipSyncCode = talkMediumMouth;
            else if (loudness >= talkThresholdSmall) lipSyncCode = talkSmallMouth;
            else lipSyncCode = restingCode;

            nextLipSyncTime = now + 1f / Mathf.Max(4f, lipSyncFps);
        }
        return lipSyncCode;
    }

    private void CacheEyeMouthRenderers()
    {
        eyeMouthRenderers.Clear();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].name.Contains("EyeMouth"))
                {
                    eyeMouthRenderers.Add(r);
                    break;
                }
            }
        }
    }

    private void ApplyMouth(int code, bool force = false)
    {
        if (!force && code == currentCode) return;
        currentCode = code;

        for (int i = 0; i < eyeMouthRenderers.Count; i++)
        {
            Renderer r = eyeMouthRenderers[i];
            if (r == null) continue;
            // 先讀出現有 MPB (保留 SelectableCharacter 上鎖壓暗的 _BaseColor!) 再只寫 _MouthTile
            r.GetPropertyBlock(mpb);
            mpb.SetFloat(MouthTileId, code);
            r.SetPropertyBlock(mpb);
        }
    }

    private static string GuessCharacterId(string objectName)
    {
        if (string.IsNullOrEmpty(objectName)) return "";
        if (objectName.Contains("CH0331")) return "CH0331";
        if (objectName.Contains("CH0187")) return "CH0187";
        if (objectName.Contains("CH0334")) return "CH0334";
        if (objectName.Contains("CH0175")) return "CH0175";
        return "";
    }
}
