using System.Collections;
using UnityEngine;

// Boss Wakamo 的普通攻擊 (使用者 2026-12-10)：和玩家版一樣的一發長線條子彈 (紅色)，對準玩家，冷卻 1.5 秒。
// 由 HoverWakamoBrain 決定何時出手
[RequireComponent(typeof(BossLineShooter))]
public class HoverWakamoNormalAttack : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField, Min(0f), Tooltip("冷卻 (秒，從出手開始算)")] private float cooldown = 1.5f;
    [SerializeField, Min(0f), Tooltip("舉槍到子彈射出的時間 (秒)")] private float windup = 0.15f;
    [SerializeField, Min(0f), Tooltip("射出後收槍的時間 (秒)，期間不做別的事")] private float recover = 0.5f;

    [Header("Muzzle")]
    [SerializeField, Tooltip("槍口 (子彈從這裡射出)，留空用下面的高度")] private Transform muzzle;
    [SerializeField, Tooltip("沒有槍口時，子彈從腳底往上多高射出 (m)")] private float muzzleHeight = 3f;

    [Header("Animation")]
    [SerializeField, Tooltip("播放射擊動作的 Animator，可留空")] private Animator animator;
    [SerializeField, Tooltip("射擊的狀態名稱")] private string attackState = "Attack";
    [SerializeField, Min(0f), Tooltip("切換動作的混合時間 (秒)")] private float crossFade = 0.1f;

    private BossLineShooter shooter;
    private float readyAt;
    private int attackHash;

    public bool IsReady => Time.time >= readyAt;

    private void Awake()
    {
        shooter = GetComponent<BossLineShooter>();
        attackHash = Animator.StringToHash(attackState);
    }

    public IEnumerator Attack(Transform target)
    {
        readyAt = Time.time + BossPower.Scale(null, cooldown);
        if (animator != null && animator.HasState(0, attackHash)) animator.CrossFadeInFixedTime(attackHash, crossFade, 0, 0f);
        if (windup > 0f) yield return new WaitForSeconds(windup);

        if (target != null)
        {
            Vector3 origin = MuzzlePosition;
            shooter.Fire(origin, target.position - origin);
        }
        if (recover > 0f) yield return new WaitForSeconds(recover);
    }

    public Vector3 MuzzlePosition => muzzle != null ? muzzle.position : transform.position + Vector3.up * muzzleHeight;
}
