using UnityEngine;

// Boss 的攻擊排隊：同一時間只允許一個攻擊 (召喚、普通攻擊、雷射) 播放動畫，避免互相打斷或觸發器殘留。
// 攻擊開始前呼叫 TryAcquire，動作結束後呼叫 Release。
// 有固定時間表的機制 (BossWaveCycle) 可以先 Reserve：預約期間其他攻擊拿不到攻擊權，
// 正在進行的攻擊做完後就輪到預約者，機制才不會被普通攻擊往後擠。
// 冷卻比較長的攻擊 (水球) 也用低優先權預約排隊，不會被連續丟的石塊搶光；優先權高的預約可以蓋掉低的。
// 預約可以帶開始時間：來得及在那之前做完的攻擊 (TryAcquire 給動作長度) 照樣可以先出手，事件前不會乾等
public class BossAttackGate : MonoBehaviour
{
    private Object owner;
    private Object reservedBy;
    private int reservedPriority;
    private float reservedStart;

    public bool IsBusy => owner != null;

    // 目前沒有其他攻擊在進行時取得使用權並回傳 true；預約者取得後預約就用掉了。
    // 被別人預約時，只有給了動作長度 (duration 秒) 且能在預約的開始時間前做完才放行
    public bool TryAcquire(Object requester, float duration = float.PositiveInfinity)
    {
        if (owner != null || EnemyCeasefire.Active) return false;
        if (reservedBy != null && reservedBy != requester && Time.time + duration > reservedStart) return false;

        owner = requester;
        if (reservedBy == requester) reservedBy = null;
        return true;
    }

    // 預約下一個使用權 (不打斷正在進行的攻擊)；startTime = 預約者打算開始的時間 (預設 = 越快越好，別人都不能插隊)。
    // 別人已用更高的優先權預約時不變
    public void Reserve(Object requester, int priority = 0, float startTime = float.NegativeInfinity)
    {
        if (reservedBy != null && reservedBy != requester && reservedPriority > priority) return;

        reservedBy = requester;
        reservedPriority = priority;
        reservedStart = startTime;
    }

    // 不等待、直接接管使用權 (例如由血量觸發的特殊機制)；原本的攻擊之後呼叫 Release 不會放掉這次的使用權
    public void ForceAcquire(Object requester)
    {
        owner = requester;
    }

    // 放掉使用權；預約者停用時也要呼叫，順便取消還沒用掉的預約
    public void Release(Object requester)
    {
        if (owner == requester) owner = null;
        if (reservedBy == requester) reservedBy = null;
    }
}
