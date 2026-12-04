using UnityEngine;

// 掛在 Animator 的 Idle 狀態上：每播完一輪待機抽一次，抽中就觸發 trigger 插播一次特別待機動作
// (BA 原作的 Formation_Idle_Random，平常站著，偶爾擺個姿勢)
public class RandomIdleInsert : StateMachineBehaviour
{
    [SerializeField, Range(0f, 1f), Tooltip("每播完一輪待機，插播特別動作的機率")] private float chancePerLoop = 0.3f;
    [SerializeField, Tooltip("觸發特別待機動作的 trigger 參數名稱")] private string triggerName = "IdleRandom";

    private int lastLoop;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        lastLoop = Mathf.FloorToInt(stateInfo.normalizedTime);
        animator.ResetTrigger(triggerName);
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        int loop = Mathf.FloorToInt(stateInfo.normalizedTime);
        if (loop <= lastLoop) return;

        lastLoop = loop;
        if (Random.value < chancePerLoop) animator.SetTrigger(triggerName);
    }

    // 被點選 (Pickup) 打斷時，別讓沒用掉的 trigger 留到回來才觸發
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.ResetTrigger(triggerName);
    }
}
