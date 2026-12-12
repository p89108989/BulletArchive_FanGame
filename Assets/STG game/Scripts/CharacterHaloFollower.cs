using UnityEngine;

/// <summary>
/// 讓角色光環 (HaloRoot) 在所有動畫與骨骼修正 (WeaponAim / HeadPoseCorrection / EyeLock) 之後，
/// 以 Bip001 Head 的本地座標空間即時跟隨頭部的位置與旋轉。
/// 這樣角色無論轉頭、俯仰、邊移動邊射擊 (包含 Toki 跑步疊加射擊扶正) 或變身裝甲，
/// 光環都能始終鎖定在後腦勺上方固定間距，絕不會脫節或穿進頭部裡面。
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(1000)]
public class CharacterHaloFollower : MonoBehaviour
{
    [SerializeField, Tooltip("要跟隨的頭部骨骼 (Bip001 Head)")]
    private Transform headBone;

    [SerializeField, Tooltip("光環中心在 Bip001 Head 本地空間下的位置 (與頭骨等距，永不穿頭)")]
    private Vector3 headLocalPosition = new Vector3(-0.40f, -0.17f, 0f);

    [SerializeField, Tooltip("光環在 Bip001 Head 本地空間下的旋轉")]
    private Quaternion headLocalRotation = Quaternion.identity;

    [SerializeField, Tooltip("頭骨本地空間中代表「頭頂向上」的單位方向 (用於輕微上下浮動)")]
    private Vector3 headLocalUp = new Vector3(-1f, 0f, 0f);

    [SerializeField, Min(0f), Tooltip("PlayMode 中輕微上下浮動振幅 (頭骨本地單位)")]
    private float bobAmplitude = 0.010f;

    [SerializeField, Min(0f), Tooltip("上下浮動頻率 (rad/s)")]
    private float bobSpeed = 2.2f;

    public Transform HeadBone => headBone;
    public Vector3 HeadLocalPosition => headLocalPosition;
    public Quaternion HeadLocalRotation => headLocalRotation;

    /// <summary>
    /// 在靜態姿勢下，根據「角色本地空間相對頭骨的偏移」自動換算並記錄到 Bip001 Head 本地空間。
    /// </summary>
    public void ConfigureFromCharacterSpace(Transform head, Transform characterRoot, Vector3 offsetFromHeadInCharSpace, Vector3 extraLocalEuler, float bobAmp = 0.010f)
    {
        headBone = head;
        bobAmplitude = bobAmp;

        if (headBone != null && characterRoot != null)
        {
            Vector3 worldTargetPos = headBone.position + characterRoot.TransformVector(offsetFromHeadInCharSpace);
            Quaternion worldTargetRot = characterRoot.rotation * Quaternion.Euler(extraLocalEuler);

            headLocalPosition = headBone.InverseTransformPoint(worldTargetPos);
            headLocalRotation = Quaternion.Inverse(headBone.rotation) * worldTargetRot;
            headLocalUp = headBone.InverseTransformDirection(characterRoot.up).normalized;
        }

        SyncImmediate();
    }

    public void SyncImmediate()
    {
        if (headBone == null) return;

        Vector3 localPos = headLocalPosition;
        if (Application.isPlaying && bobAmplitude > 0f && headLocalUp.sqrMagnitude > 0.0001f)
        {
            localPos += headLocalUp * (Mathf.Sin(Time.time * bobSpeed) * bobAmplitude);
        }

        transform.SetPositionAndRotation(
            headBone.TransformPoint(localPos),
            headBone.rotation * headLocalRotation
        );
    }

    private void LateUpdate()
    {
        SyncImmediate();
    }
}
