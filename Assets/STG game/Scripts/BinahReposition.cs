using System;
using System.Collections;
using UnityEngine;

// Binah 換位：Move_Start 潛入地底 → 換到新位置 (潛在地底期間關掉受擊判定，打不到看不見的身體)
// → Move_End 竄出，探出地面時潑沙並觸發 OnEmerged (例如生成沙堆) → 等竄出動作播完。
// 例行換位 (中間夾著地底的龍車) 與光炮機制「回到中間」共用；MoveTo 是協程，由呼叫端的協程 yield return 執行
public class BinahReposition : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField, Tooltip("Binah 的 Animator (需有 MoveStart / MoveEnd 狀態)，可留空")] private Animator animator;
    [SerializeField, Min(0f), Tooltip("切到潛入 / 竄出動作的混合時間 (秒)")] private float crossFade = 0.2f;
    [SerializeField, Min(0f), Tooltip("Move_Start 從開始到整隻潛入地底的時間 (秒，含動畫播放速度)")] private float diveDuration = 3.6f;
    [SerializeField, Min(0f), Tooltip("Move_End 開始後多久探出地面 (秒)，此時潑沙")] private float emergeDelay = 0.5f;
    [SerializeField, Min(0f), Tooltip("探出地面後，竄出動作還要播多久才回到 Idle (秒)")] private float settleDuration = 3.2f;

    [Header("Sand Splash")]
    [SerializeField, Tooltip("竄出時的潑沙特效，可留空")] private GameObject splashPrefab;
    [SerializeField, Tooltip("潑沙特效相對 Binah 的位置 (本地座標：往前 = 往場地)")] private Vector3 splashOffset = new Vector3(0f, 5f, 25f);
    [SerializeField, Min(0.1f), Tooltip("潑沙特效的放大倍數")] private float splashScale = 2f;

    [Header("Sound")]
    [SerializeField, Tooltip("開始潛入移動的聲音")] private SoundEffect moveSound = new SoundEffect();
    [SerializeField, Tooltip("竄出潑沙的聲音")] private SoundEffect splashSound = new SoundEffect();

    // 狀態與觸發器同名
    private static readonly int MoveStartHash = Animator.StringToHash("MoveStart");
    private static readonly int MoveEndHash = Animator.StringToHash("MoveEnd");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    // 探出地面的那一刻觸發 (此時已在新位置)
    public event Action OnEmerged;
    public bool IsMoving { get; private set; }

    private Collider[] colliders;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>(true);
    }

    // 被中斷 (例如物件停用) 時確保不會停在「打不到」的狀態
    private void OnDisable()
    {
        if (IsMoving) SetHittable(true);
        IsMoving = false;
    }

    public IEnumerator MoveTo(Vector3 position, Quaternion rotation)
    {
        return MoveTo(position, rotation, null);
    }

    // underground：整隻潛入地底後、竄出前要做的事 (例如龍車)，可為 null
    public IEnumerator MoveTo(Vector3 position, Quaternion rotation, Func<IEnumerator> underground)
    {
        IsMoving = true;
        EnterState(MoveStartHash);
        moveSound.Play();
        yield return new WaitForSeconds(diveDuration);

        SetHittable(false);
        if (underground != null) yield return underground();
        transform.SetPositionAndRotation(position, rotation);
        EnterState(MoveEndHash);
        yield return new WaitForSeconds(emergeDelay);

        SetHittable(true);
        splashSound.Play();
        if (splashPrefab != null)
        {
            GameObject splash = Instantiate(splashPrefab, transform.TransformPoint(splashOffset), Quaternion.identity);
            splash.transform.localScale = Vector3.one * splashScale;
            splash.SetActive(true);
        }

        OnEmerged?.Invoke();
        yield return new WaitForSeconds(settleDuration);
        IsMoving = false;
    }

    // 直接切換狀態而不是丟觸發器：普通攻擊播放中丟的觸發器會留在佇列裡，
    // 等回到 Idle 才生效，可能在竄出之後又把 Binah 拉回地底的 MoveIng 迴圈 (人不見了，攻擊照打)。
    // 順便清掉殘留的攻擊 / 換位觸發器，竄出後回到 Idle 才不會被舊指令帶走
    private void EnterState(int stateHash)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        animator.ResetTrigger(MoveStartHash);
        animator.ResetTrigger(MoveEndHash);
        animator.ResetTrigger(AttackHash);
        if (animator.HasState(0, stateHash)) animator.CrossFadeInFixedTime(stateHash, crossFade, 0);
        else animator.SetTrigger(stateHash);
    }

    private void SetHittable(bool hittable)
    {
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null) colliders[i].enabled = hittable;
        }
    }
}
