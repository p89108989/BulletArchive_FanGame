using UnityEngine;

// 播放一個動畫片段的其中一段 (startTime → endTime，遊戲時間)，播完把整個物件移除。
// 用 AnimationClip.SampleAnimation 直接套到 target (通常是匯入模型的根節點)，不需要 Animator Controller；
// 例如 CH0158 無人機演出的開頭：兩台無人機從上方降到 Rio 身邊
public class ClipSegmentPlayer : MonoBehaviour
{
    [SerializeField, Tooltip("要播的動畫片段")] private AnimationClip clip;
    [SerializeField, Tooltip("動畫套用的對象 (片段裡的路徑從這裡算起)，留空用自己")] private GameObject target;
    [SerializeField, Min(0f), Tooltip("從片段的第幾秒開始")] private float startTime;
    [SerializeField, Min(0f), Tooltip("播到片段的第幾秒結束 (結束後移除整個物件)")] private float endTime = 1f;
    [SerializeField, Min(0.01f), Tooltip("播放速度倍率")] private float speed = 1f;

    private float time;

    // 播放速度倍率 (例如無人機轟炸依設定加速演出)
    public float Speed
    {
        get => speed;
        set => speed = Mathf.Max(0.01f, value);
    }

    private void OnEnable()
    {
        if (target == null) target = gameObject;
        time = startTime;
        Sample();
    }

    private void Update()
    {
        if (clip == null) return;

        time += Time.deltaTime * speed;
        if (time >= endTime)
        {
            Destroy(gameObject);
            return;
        }

        Sample();
    }

    private void Sample()
    {
        if (clip != null) clip.SampleAnimation(target, Mathf.Min(time, endTime));
    }
}
