using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// 播放一個動畫片段的其中一段 (startTime → endTime，遊戲時間)，播完把整個物件移除。
// Generic 動畫在建置版 (Build) 中直接呼叫 AnimationClip.SampleAnimation 且物件無 Animator 時可能失效；
// 改用官方執行期 PlayableGraph + AnimationClipPlayable 驅動 Animator，在編輯器與建置版行為完全一致。
// 若片段標記為 legacy (例如純測試用動畫) 則退回 SampleAnimation。
public class ClipSegmentPlayer : MonoBehaviour
{
    [SerializeField, Tooltip("要播的動畫片段")] private AnimationClip clip;
    [SerializeField, Tooltip("動畫套用的對象 (片段裡的路徑從這裡算起)，留空用自己")] private GameObject target;
    [SerializeField, Min(0f), Tooltip("從片段的第幾秒開始")] private float startTime;
    [SerializeField, Min(0f), Tooltip("播到片段的第幾秒結束 (結束後移除整個物件)")] private float endTime = 1f;
    [SerializeField, Min(0.01f), Tooltip("播放速度倍率")] private float speed = 1f;

    private float time;
    private PlayableGraph playableGraph;
    private AnimationClipPlayable clipPlayable;
    private bool usePlayables;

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
        SetupGraph();
        Sample();
    }

    private void OnDisable()
    {
        DestroyGraph();
    }

    private void OnDestroy()
    {
        DestroyGraph();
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

    private void SetupGraph()
    {
        DestroyGraph();
        usePlayables = false;
        if (clip == null || target == null || clip.legacy) return;

        Animator animator = target.GetComponent<Animator>();
        if (animator == null) animator = target.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.fireEvents = false;

        playableGraph = PlayableGraph.Create("ClipSegmentPlayer_" + clip.name);
        playableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(playableGraph, "Animation", animator);
        clipPlayable = AnimationClipPlayable.Create(playableGraph, clip);
        clipPlayable.SetApplyFootIK(false);
        clipPlayable.SetApplyPlayableIK(false);
        output.SetSourcePlayable(clipPlayable);
        playableGraph.Play();
        usePlayables = true;
    }

    private void DestroyGraph()
    {
        usePlayables = false;
        if (playableGraph.IsValid()) playableGraph.Destroy();
    }

    private void Sample()
    {
        if (clip == null || target == null) return;

        float sampleTime = Mathf.Min(time, endTime);
        if (usePlayables && playableGraph.IsValid())
        {
            clipPlayable.SetTime(sampleTime);
            playableGraph.Evaluate(0f);
        }
        else
        {
            clip.SampleAnimation(target, sampleTime);
        }
    }
}
