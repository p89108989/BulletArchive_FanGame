using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 玩家被 Perorozilla 的水波打到後變成雞：角色外觀換成小 Peroro、不能攻擊 (射擊與技能全鎖)，
// 自己左右亂走 (像敵方小雞的巡邏：沿 X 軸走、碰到邊界或隨機時折返)，照樣會受傷。
// 要左右 (A / D) 交替連打 pressesPerSide 下才變回來 —— 同一邊連按不算；進度給 UI 進度條顯示。
// 變成雞時被 Boss 吸收會扣血並直接變回來 (由 BossAbsorbAttack 呼叫 Revert)
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerActionLock))]
public class PlayerChickenForm : MonoBehaviour
{
    [Header("Look")]
    [SerializeField, Tooltip("變成雞時顯示的模型 Prefab (小 Peroro，含 Animator)，留空時只隱藏角色")] private GameObject chickenPrefab;
    [SerializeField, Min(0.01f), Tooltip("雞模型的世界縮放 (玩家根物件本身有縮放，會自動換算)")] private float chickenWorldScale = 4f;
    [SerializeField, Tooltip("變身 / 變回來時生成的特效 (煙霧)，可留空")] private GameObject poofEffect;
    [SerializeField, Tooltip("不隱藏的子物件名稱 (例如腳下的面向光圈)")] private string[] keepVisibleNames = { "FacingRing" };

    [Header("Wander")]
    [SerializeField, Range(0.1f, 2f), Tooltip("亂走的速度 (移動速度的倍率)")] private float wanderSpeedScale = 0.6f;
    [SerializeField, Tooltip("隨機折返的間隔 (秒，最小 / 最大)")] private Vector2 turnInterval = new Vector2(1.2f, 3f);
    [SerializeField, Tooltip("亂走範圍的左右邊界 (世界 X 最小 / 最大)，碰到就折返")] private Vector2 wanderRangeX = new Vector2(-98f, -3f);

    [Header("Escape")]
    [SerializeField, Min(1), Tooltip("左右各要按幾下才變回來 (要左右交替)")] private int pressesPerSide = 20;
    [SerializeField, Tooltip("往左的按鍵")] private Key leftKey = Key.A;
    [SerializeField, Tooltip("往右的按鍵")] private Key rightKey = Key.D;

    [Header("Sound")]
    [SerializeField, Tooltip("變成雞的聲音")] private SoundEffect transformSound = new SoundEffect();
    [SerializeField, Tooltip("變回來的聲音")] private SoundEffect revertSound = new SoundEffect();

    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");

    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    private PlayerMovement movement;
    private PlayerActionLock actionLock;
    private GameObject chicken;
    private Animator chickenAnimator;
    private float direction = 1f;
    private float nextTurnTime;
    private int presses;
    // 上一次算進度的是哪一邊 (0 = 還沒按、-1 = 左、1 = 右)
    private int lastSide;

    public bool IsChicken { get; private set; }
    // 0~1：連打進度
    public float EscapeProgress => presses / (float)(pressesPerSide * 2);

    // 變成雞 / 變回來時觸發 (true = 變成雞)
    public event Action<bool> OnChickenChanged;
    // 連打進度改變時觸發 (0~1)
    public event Action<float> OnEscapeProgress;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        actionLock = GetComponent<PlayerActionLock>();
    }

    private void OnDisable()
    {
        if (IsChicken) Revert();
    }

    private void Update()
    {
        if (!IsChicken) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard[leftKey].wasPressedThisFrame) RegisterEscapePress(true);
            if (keyboard[rightKey].wasPressedThisFrame) RegisterEscapePress(false);
            if (!IsChicken) return;
        }

        Wander();
    }

    // 變成雞 (已經是雞時不重複)
    public void Transform()
    {
        if (IsChicken) return;

        IsChicken = true;
        presses = 0;
        lastSide = 0;
        HideCharacter();
        ShowChicken(true);
        actionLock.Lock(this);
        direction = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        ScheduleTurn();
        movement.SetAutoMove(new Vector3(direction * wanderSpeedScale, 0f, 0f));
        Poof();
        transformSound.Play();
        OnChickenChanged?.Invoke(true);
        OnEscapeProgress?.Invoke(0f);
    }

    // 變回原本的角色
    public void Revert()
    {
        if (!IsChicken) return;

        IsChicken = false;
        for (int i = 0; i < hiddenRenderers.Count; i++)
        {
            if (hiddenRenderers[i] != null) hiddenRenderers[i].forceRenderingOff = false;
        }
        hiddenRenderers.Clear();
        ShowChicken(false);
        actionLock.Unlock(this);
        movement.ClearAutoMove();
        Poof();
        revertSound.Play();
        OnChickenChanged?.Invoke(false);
    }

    // 按下左 (left = true) 或右：要和上一下不同邊才算一下
    public void RegisterEscapePress(bool left)
    {
        if (!IsChicken) return;

        int side = left ? -1 : 1;
        if (side == lastSide) return;

        lastSide = side;
        presses++;
        OnEscapeProgress?.Invoke(EscapeProgress);
        if (presses >= pressesPerSide * 2) Revert();
    }

    // 沿 X 軸走，碰到邊界或時間到就折返
    private void Wander()
    {
        float x = transform.position.x;
        bool turn = Time.time >= nextTurnTime
            || (direction > 0f && x >= wanderRangeX.y)
            || (direction < 0f && x <= wanderRangeX.x);
        if (!turn) return;

        if (x >= wanderRangeX.y) direction = -1f;
        else if (x <= wanderRangeX.x) direction = 1f;
        else direction = -direction;
        ScheduleTurn();
        movement.SetAutoMove(new Vector3(direction * wanderSpeedScale, 0f, 0f));
    }

    private void ScheduleTurn()
    {
        nextTurnTime = Time.time + UnityEngine.Random.Range(turnInterval.x, Mathf.Max(turnInterval.x, turnInterval.y));
    }

    // 只隱藏啟用中物件上的 Renderer (正在受傷閃爍、暫時 enabled = false 的也算)，變回來時只開這些 (原本就停用的護盾、其他角色模型不會被打開)。
    // 用 forceRenderingOff 而不是 enabled：受傷閃爍 (PlayerHitFlash) 會改 enabled，用 enabled 藏會被它打開
    private void HideCharacter()
    {
        hiddenRenderers.Clear();
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer.forceRenderingOff || IsKeptVisible(renderer.transform)) continue;

            renderer.forceRenderingOff = true;
            hiddenRenderers.Add(renderer);
        }
    }

    private bool IsKeptVisible(Transform part)
    {
        for (Transform t = part; t != null && t != transform; t = t.parent)
        {
            if (chicken != null && t == chicken.transform) return true;
            for (int i = 0; i < keepVisibleNames.Length; i++)
            {
                if (t.name == keepVisibleNames[i]) return true;
            }
        }

        return false;
    }

    // 雞模型第一次變身時才生成，之後重複使用
    private void ShowChicken(bool visible)
    {
        if (chickenPrefab == null) return;

        if (chicken == null)
        {
            if (!visible) return;

            chicken = Instantiate(chickenPrefab, transform);
            chicken.name = "ChickenForm";
            float scale = Mathf.Max(0.0001f, transform.lossyScale.x);
            chicken.transform.localPosition = Vector3.zero;
            chicken.transform.localRotation = Quaternion.identity;
            chicken.transform.localScale = Vector3.one * (chickenWorldScale / scale);
            chickenAnimator = chicken.GetComponentInChildren<Animator>();
        }

        chicken.SetActive(visible);
        if (visible && chickenAnimator != null) chickenAnimator.SetBool(IsWalkingHash, true);
    }

    private void Poof()
    {
        if (poofEffect != null) Instantiate(poofEffect, transform.position, Quaternion.identity).SetActive(true);
    }
}
