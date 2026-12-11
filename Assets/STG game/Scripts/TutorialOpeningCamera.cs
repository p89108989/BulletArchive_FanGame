using System.Collections;
using UnityEngine;

// 教學開場的鏡頭：先把遊玩用的相機移到角色臉的正前方 (像老師面對面看著 Rio)，開場白講完再平滑移回原本的遊玩視角。
// 全部用真實時間 (開場時遊戲是暫停的)。
// 場景的天空是方盒 (給俯視角用的貼圖)，水平看到盒子的四個角 (45°、135°...) 會穿幫成一根灰柱：
// 特寫時把角色暫時轉到臉朝正東西南北 (最多轉 45°)，鏡頭正對天空盒一面的中央，拉回遊玩視角後再轉回來
public class TutorialOpeningCamera : MonoBehaviour
{
    [SerializeField, Tooltip("遊玩用的相機 (Up Camera)")] private Camera playCamera;
    [SerializeField, Tooltip("玩家 (找臉的骨頭、決定正面方向)，留空時自動抓 Tag 為 Player 的角色")] private Transform player;
    [SerializeField, Tooltip("臉的骨頭名稱 (在目前顯示的角色模型底下找)")] private string headBoneName = "Bip001 Head";
    [SerializeField, Tooltip("臉的骨頭上「臉朝外」的軸 (Bip 骨架是 Y 軸)；臉的方向跟角色正面差太多時取兩者中間")] private Vector3 headFaceAxis = Vector3.up;
    [SerializeField, Range(0f, 1f), Tooltip("鏡頭方向偏向臉的比例 (0 = 角色正面，1 = 臉的正面)")] private float faceAxisWeight = 0.7f;
    [SerializeField, Min(0.1f), Tooltip("相機離臉多遠 (m)")] private float faceDistance = 10f;
    [SerializeField, Tooltip("相機比臉高多少 (m)")] private float faceHeight = 0.3f;
    [SerializeField, Tooltip("看向臉的哪個高度 (m，相對臉的骨頭；負的 = 往下多照到上半身)")] private float lookOffset = -0.3f;
    [SerializeField, Range(10f, 90f), Tooltip("特寫時的視野角度")] private float faceFieldOfView = 35f;
    [SerializeField, Min(0.1f), Tooltip("移回遊玩視角花多久 (秒)")] private float returnDuration = 1.4f;
    [SerializeField, Tooltip("特寫時把角色轉到鏡頭正對天空盒一面的中央 (避開盒子角落的接縫)")] private bool alignToSkyboxFaces = true;

    private Vector3 playPosition;
    private Quaternion playRotation;
    private float playFieldOfView;
    private bool atFace;
    private Quaternion playerRotation;

    private void Awake()
    {
        if (player != null) return;

        GameObject found = GameObject.FindWithTag("Player");
        if (found != null) player = found.transform;
    }

    // 記下遊玩視角，相機切到臉的正前方
    public void FocusFace()
    {
        if (playCamera == null || player == null) return;

        Transform camera = playCamera.transform;
        playPosition = camera.position;
        playRotation = camera.rotation;
        playFieldOfView = playCamera.fieldOfView;

        Transform head = FindHead();
        Vector3 face = head != null ? head.position : player.position + Vector3.up * 8f;
        Vector3 forward = player.forward;
        if (head != null) forward = Vector3.Lerp(forward, head.TransformDirection(headFaceAxis).normalized, faceAxisWeight);
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();

        playerRotation = player.rotation;
        if (alignToSkyboxFaces)
        {
            // 鏡頭看的方向 (= -forward) 轉到最近的 0/90/180/270 度；角色跟著轉同樣角度，臉還是正對鏡頭
            float lookYaw = Mathf.Atan2(-forward.x, -forward.z) * Mathf.Rad2Deg;
            float delta = Mathf.Round(lookYaw / 90f) * 90f - lookYaw;
            player.RotateAround(player.position, Vector3.up, delta);
            forward = Quaternion.Euler(0f, delta, 0f) * forward;
            if (head != null) face = head.position;
        }

        camera.position = face + forward * faceDistance + Vector3.up * faceHeight;
        camera.rotation = Quaternion.LookRotation(face + Vector3.up * lookOffset - camera.position, Vector3.up);
        playCamera.fieldOfView = faceFieldOfView;
        atFace = true;
    }

    // 平滑移回遊玩視角 (緩入緩出)
    public IEnumerator ReturnToPlay()
    {
        if (!atFace) yield break;

        Transform camera = playCamera.transform;
        Vector3 fromPosition = camera.position;
        Quaternion fromRotation = camera.rotation;
        float fromFieldOfView = playCamera.fieldOfView;
        for (float elapsed = 0f; elapsed < returnDuration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / returnDuration);
            camera.position = Vector3.Lerp(fromPosition, playPosition, t);
            camera.rotation = Quaternion.Slerp(fromRotation, playRotation, t);
            playCamera.fieldOfView = Mathf.Lerp(fromFieldOfView, playFieldOfView, t);
            yield return null;
        }

        camera.position = playPosition;
        camera.rotation = playRotation;
        playCamera.fieldOfView = playFieldOfView;
        // 鏡頭拉遠了才轉回來，看不出角色突然轉身
        player.rotation = playerRotation;
        atFace = false;
    }

    // 只在顯示中的角色模型底下找 (玩家身上掛著每個角色的模型，沒選到的是關著的)
    private Transform FindHead()
    {
        foreach (Transform bone in player.GetComponentsInChildren<Transform>(false))
        {
            if (bone.name == headBoneName) return bone;
        }
        return null;
    }
}
