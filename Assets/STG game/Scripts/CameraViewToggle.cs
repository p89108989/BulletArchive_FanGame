using UnityEngine;
using UnityEngine.InputSystem;

public class CameraViewToggle : MonoBehaviour
{
    [SerializeField, Tooltip("預設使用的相機，未切換時啟用")] private Camera defaultCamera;
    [SerializeField, Tooltip("按下 P 後切換成的第三人稱相機")] private Camera thirdPersonCamera;
    [SerializeField, Tooltip("第三人稱時改用「W 沿角色面向前進、A/D 轉向」的玩家移動元件，留空時自動抓 Tag 為 Player 的角色")]
    private PlayerMovement playerMovement;

    private bool isThirdPerson;

    private void Awake()
    {
        if (defaultCamera == null)
        {
            GameObject upCamera = GameObject.Find("Up Camera");
            if (upCamera != null) defaultCamera = upCamera.GetComponent<Camera>();
        }

        if (thirdPersonCamera == null)
        {
            GameObject thirdViewCamera = GameObject.Find("Third view Camera");
            if (thirdViewCamera != null) thirdPersonCamera = thirdViewCamera.GetComponent<Camera>();
        }

        if (playerMovement == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerMovement = player.GetComponent<PlayerMovement>();
        }

        ApplyView();
    }

    // 每幀讀取 P 鍵，切換固定視角與第三人稱視角
    private void Update()
    {
        if (Time.timeScale <= 0f || SceneTransition.IsBusy) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.pKey.wasPressedThisFrame)
        {
            isThirdPerson = !isThirdPerson;
            ApplyView();
        }
    }

    // 依目前狀態開關兩台相機與各自的 AudioListener，確保同時間只有一台在運作；移動操作跟著視角切換
    private void ApplyView()
    {
        SetCameraActive(defaultCamera, !isThirdPerson);
        SetCameraActive(thirdPersonCamera, isThirdPerson);
        if (playerMovement != null) playerMovement.SetFacingRelativeControls(isThirdPerson);
    }

    private void SetCameraActive(Camera cam, bool active)
    {
        if (cam == null) return;

        cam.enabled = active;

        AudioListener listener = cam.GetComponent<AudioListener>();
        if (listener != null) listener.enabled = active;
    }
}
