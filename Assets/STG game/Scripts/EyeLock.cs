using UnityEngine;

// BA 動畫會轉眼球骨 (Xtra_eyeL/R) 做飄眼神，原作的眼睛 Shader 讓瞳孔一直畫在眼白上面；
// 我們用一般的 glTF 材質，眼球轉超過幾度瞳孔就躲到臉的表面後面，看起來像翻白眼 (Rio 待機、Toki 被點選時最明顯)。
// 每幀在動畫之後 (LateUpdate) 把眼球固定回模型原本的朝向
public class EyeLock : MonoBehaviour
{
    [SerializeField, Tooltip("眼球骨 (例如 Bip001 Xtra_eyeL / Xtra_eyeR)")] private Transform[] eyes = new Transform[0];
    [SerializeField, Tooltip("眼球固定的朝向 (local)，Configure 時記下；數量不符時開場自動記下目前的朝向")] private Quaternion[] restRotations = new Quaternion[0];

    // 在模型還是原本姿勢時呼叫 (Editor 產生場景時)：記下眼球朝向。開場時別的腳本可能已經取樣過動畫，所以不在那時記
    public void Configure(Transform[] eyeBones)
    {
        eyes = eyeBones;
        CaptureRest();
    }

    private void Awake()
    {
        if (eyes == null) eyes = new Transform[0];
        if (restRotations == null || restRotations.Length != eyes.Length) CaptureRest();
    }

    private void CaptureRest()
    {
        restRotations = new Quaternion[eyes.Length];
        for (int i = 0; i < eyes.Length; i++)
        {
            restRotations[i] = eyes[i] != null ? eyes[i].localRotation : Quaternion.identity;
        }
    }

    private void LateUpdate()
    {
        for (int i = 0; i < eyes.Length; i++)
        {
            if (eyes[i] != null) eyes[i].localRotation = restRotations[i];
        }
    }
}
