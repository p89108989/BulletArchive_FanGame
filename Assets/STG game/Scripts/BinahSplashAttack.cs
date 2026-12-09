using System;
using System.Collections;
using UnityEngine;

// Binah 的例行換位：每打完 beamsPerRelocation 次長條光炮就換位一次 (沒接長條光炮時改用 interval 計時)。
// 換位 = Move_Start 潛入 → 在地底發動龍車 (BinahDragonCharge，可留空) → 在隨機的另一個位置 Move_End 竄出 (竄出時潑沙，不再堆沙堆)。
// 要拿到攻擊使用權才換位 (換位期間其他攻擊暫停)；光炮特殊機制進行中不換位
// (機制開始時正在換位就中斷，交給機制自己的「回到中間」)；Boss 死亡後停止
[RequireComponent(typeof(EnemyHealth))]
public class BinahSplashAttack : MonoBehaviour
{
    [Serializable]
    public struct Spot
    {
        [Tooltip("Binah 根物件的位置")] public Vector3 position;
        [Tooltip("面向 (Y 軸角度)，要朝向場地")] public float yaw;
    }

    [Header("References")]
    [SerializeField, Tooltip("潛入/竄出 (含潑沙)；留空則直接瞬移")] private BinahReposition reposition;
    [SerializeField, Tooltip("潛入地底後的龍車，可留空 (直接換位)")] private BinahDragonCharge dragonCharge;
    [SerializeField, Tooltip("光炮特殊機制，進行中暫停換位，可留空")] private BinahCannonMechanic mechanic;
    [SerializeField, Tooltip("攻擊使用權：拿到才換位、換位期間佔住；留空時自動抓同物件上的")] private BossAttackGate attackGate;
    [SerializeField, Tooltip("長條光炮：打完指定次數就換位；留空時改用 interval 計時")] private BinahLaneBeamAttack laneBeam;

    [Header("Timing")]
    [SerializeField, Min(1), Tooltip("每打完幾次長條光炮就換位一次")] private int beamsPerRelocation = 1;
    [SerializeField, Min(0.1f), Tooltip("沒接長條光炮時，每隔幾秒換位一次")] private float interval = 30f;

    [Header("Spots")]
    [SerializeField, Tooltip("可以換到的位置 (場地外圍三面)；每次隨機換到目前以外的位置")] private Spot[] spots = Array.Empty<Spot>();

    private EnemyHealth health;
    private float timer;
    private int beamsSinceRelocation;
    private bool relocationPending;
    private Coroutine routine;
    private Func<IEnumerator> runCharge;

    public bool IsRelocating => routine != null;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        if (attackGate == null) attackGate = GetComponent<BossAttackGate>();
        if (dragonCharge != null) runCharge = dragonCharge.Run;
    }

    private void OnEnable()
    {
        health.OnDied += StopRelocating;
        if (mechanic != null) mechanic.OnMechanicStarted += StopRelocating;
        if (laneBeam != null) laneBeam.OnAttackFinished += CountBeam;
    }

    private void OnDisable()
    {
        health.OnDied -= StopRelocating;
        if (mechanic != null) mechanic.OnMechanicStarted -= StopRelocating;
        if (laneBeam != null) laneBeam.OnAttackFinished -= CountBeam;
        StopRelocating();
    }

    private void CountBeam()
    {
        beamsSinceRelocation++;
        if (beamsSinceRelocation < beamsPerRelocation) return;

        beamsSinceRelocation = 0;
        relocationPending = true;
    }

    private void Update()
    {
        if (health.IsDead || routine != null || spots.Length < 2) return;
        if (mechanic != null && mechanic.IsRunning) return;

        if (laneBeam == null)
        {
            timer += Time.deltaTime;
            if (timer >= interval) relocationPending = true;
        }

        if (!relocationPending) return;

        // 其他攻擊進行中就下一幀再試
        if (attackGate != null && !attackGate.TryAcquire(this)) return;

        relocationPending = false;
        timer = 0f;
        routine = StartCoroutine(Relocate(spots[PickNextSpot()]));
    }

    private IEnumerator Relocate(Spot spot)
    {
        Quaternion rotation = Quaternion.Euler(0f, spot.yaw, 0f);
        if (reposition != null) yield return reposition.MoveTo(spot.position, rotation, runCharge);
        else transform.SetPositionAndRotation(spot.position, rotation);

        routine = null;
        if (attackGate != null) attackGate.Release(this);
    }

    // 隨機挑一個「不是目前所在」的位置 (目前所在 = 離 Binah 最近的那個；龍車衝完時 Binah 在哪都沒關係，竄出點照樣挑)
    private int PickNextSpot()
    {
        int current = 0;
        float closest = float.MaxValue;
        for (int i = 0; i < spots.Length; i++)
        {
            float distance = (spots[i].position - transform.position).sqrMagnitude;
            if (distance >= closest) continue;
            closest = distance;
            current = i;
        }

        int next = UnityEngine.Random.Range(0, spots.Length - 1);
        return next >= current ? next + 1 : next;
    }

    private void StopRelocating()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (dragonCharge != null) dragonCharge.Abort();
        if (attackGate != null) attackGate.Release(this);
        timer = 0f;
        relocationPending = false;
    }
}
