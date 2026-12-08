using System.Collections;
using UnityEngine;

// Perorozilla 的波次事件 (使用者 2026-12-08)：召喚小雞 → 雷射 (破紅盾的機會) → 吸收 → 休息，依固定時間表循環。
// 召喚、雷射、吸收是同一個機制，順序固定、不再各自排程互搶；石塊與水球照自己的頻率在空檔出手。
// 每個事件開始前 reserveLead 秒先預約攻擊權：之後只有來得及在事件前做完的普通攻擊能出手，事件準時開始 (機制優先)
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(BossAttackGate))]
public class BossWaveCycle : MonoBehaviour
{
    [Header("Steps (需實作 IBossWaveStep)")]
    [SerializeField, Tooltip("召喚小雞 (BossSummonAttack)")] private MonoBehaviour summonStep;
    [SerializeField, Tooltip("雷射 (BossLaserAttack)")] private MonoBehaviour laserStep;
    [SerializeField, Tooltip("吸收 (BossAbsorbAttack)")] private MonoBehaviour absorbStep;

    [Header("Schedule (秒，雷射與吸收從召喚開始算)")]
    [SerializeField, Min(0f), Tooltip("Boss 出場後第一次召喚")] private float firstWaveDelay = 4f;
    [SerializeField, Min(0f), Tooltip("召喚開始後幾秒觸發雷射 (之後還有蓄力)；小雞約在召喚後 4~5 秒落地")] private float laserTime = 16f;
    [SerializeField, Min(0f), Tooltip("召喚開始後幾秒開始吸收 (之後還有吸氣時間)；要晚於雷射整段結束")] private float absorbTime = 36f;
    [SerializeField, Min(0f), Tooltip("吸收結束 (收招或暈眩完) 後休息幾秒才召喚下一波")] private float restAfterAbsorb = 15f;
    [SerializeField, Min(0f), Tooltip("事件前幾秒預約攻擊權；要不短於最長的普通攻擊 (水球動作 4 秒)，事件才不會被擠後")] private float reserveLead = 4f;

    // 波次事件 (機制) 優先於普通攻擊的預約
    private const int ReservePriority = 10;

    private IBossWaveStep summon;
    private IBossWaveStep laser;
    private IBossWaveStep absorb;
    private EnemyHealth health;
    private BossAttackGate gate;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        gate = GetComponent<BossAttackGate>();
        summon = AsStep(summonStep, nameof(summonStep));
        laser = AsStep(laserStep, nameof(laserStep));
        absorb = AsStep(absorbStep, nameof(absorbStep));
    }

    private void OnEnable()
    {
        StartCoroutine(CycleLoop());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (gate != null) gate.Release(this);
    }

    private IEnumerator CycleLoop()
    {
        float waveStart = Time.time + firstWaveDelay;
        while (true)
        {
            yield return RunAt(waveStart, summon, summonStep);
            yield return RunAt(waveStart + laserTime, laser, laserStep);
            yield return RunAt(waveStart + absorbTime, absorb, absorbStep);
            waveStart = Time.time + restAfterAbsorb;
        }
    }

    // 等到 time 前 reserveLead 秒先預約 (來得及在 time 前做完的普通攻擊仍可出手)，
    // time 一到 (且前一招做完) 就由步驟自己的元件執行 (停用時能自行收尾)
    private IEnumerator RunAt(float time, IBossWaveStep step, MonoBehaviour runner)
    {
        while (Time.time < time - reserveLead || health.IsDead) yield return null;

        gate.Reserve(this, ReservePriority, time);
        while (Time.time < time || !gate.TryAcquire(this)) yield return null;

        if (step != null && runner != null && runner.isActiveAndEnabled) yield return runner.StartCoroutine(step.Perform());
        gate.Release(this);
    }

    private IBossWaveStep AsStep(MonoBehaviour component, string fieldName)
    {
        if (component is IBossWaveStep step) return step;

        Debug.LogError($"[BossWaveCycle] {fieldName} 需要指定實作 IBossWaveStep 的元件", this);
        return null;
    }
}
