using UnityEngine;

// 開槍時讓槍確實拿在手上、槍管對準射擊方向 (每幀在動畫之後 LateUpdate 修正)：
// 1. 握槍：BA 模型的槍骨掛在根骨底下而不是手上；上半身播射擊、下半身播待機或跑步時，手跟著骨盆擺、槍跟著根骨走，就會脫手。
//    開槍時把槍放到「射擊動畫裡相對於右手」的位置 (gripClip 取樣，沒有就用開場時的姿勢)
// 2. 對準：待機 / 跑步動畫的根骨朝向和射擊動畫不同，疊起來槍管會偏掉 (Rio 待機時偏了將近 180 度)。
//    量出槍管 (weapon → muzzle) 和射擊方向的水平夾角，把整個模型繞垂直軸轉過去補正；停止射擊後慢慢轉回來
// 3. 扶正：跑步動畫的骨盆前傾 (Toki 約 40 度) 疊上射擊的上半身會整個趴下去 (BA 原作不會邊跑邊開槍，沒有這種組合的動畫)。
//    開槍時把上半身 (Spine) 轉回射擊動畫裡的傾斜；只修前後左右傾斜，不動轉向，腳照跑
// 角色共用：骨頭與握槍動畫在 Inspector 指定
public class WeaponAim : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("射擊方向的來源 (需實作 IAimSource，例如 PlayerLaser)，留空時抓同物件上的")] private MonoBehaviour aimSource;
    [SerializeField, Tooltip("要轉向的模型根物件 (玩家底下的角色模型)")] private Transform model;
    [SerializeField, Tooltip("握槍的手 (例如 Bip001 R Hand)")] private Transform hand;
    [SerializeField, Tooltip("槍的骨頭 (例如 Bip001_Weapon)")] private Transform weapon;
    [SerializeField, Tooltip("槍口 (例如 fire_01)：槍管方向 = 槍 → 槍口")] private Transform muzzle;
    [SerializeField, Tooltip("上半身的根 (Bip001 Spine)，父物件是骨盆；留空時在模型底下找 Bip001 Spine")] private Transform spine;

    [Header("Grip")]
    [SerializeField, Tooltip("用來量握槍姿勢的射擊動畫 (取樣一次記下槍相對於手的位置)，留空用開場時的姿勢")] private AnimationClip gripClip;
    [SerializeField, Min(0f), Tooltip("取樣射擊動畫的時間點 (秒)")] private float gripClipTime = 0.2f;
    [SerializeField, Tooltip("取樣動畫時套用的根物件 (動畫路徑從這裡算起)，留空用自己")] private GameObject gripSampleRoot;

    private const string SpineBoneName = "Bip001 Spine";

    [Header("Speed")]
    [SerializeField, Min(1f), Tooltip("模型轉向的速度 (度/秒)")] private float turnSpeed = 900f;
    [SerializeField, Min(0.1f), Tooltip("開始 / 停止射擊時，握槍修正淡入淡出的速度 (每秒)")] private float blendSpeed = 12f;

    private IAimSource source;
    private Quaternion modelBase;
    private Vector3 gripPosition;
    private Quaternion gripRotation = Quaternion.identity;
    // 握槍姿勢裡「模型的正上方」在骨盆座標的方向：執行時骨盆歪多少，上半身就反向扶回多少
    private Vector3 pelvisUp = Vector3.up;
    private float yawOffset;
    private float weight;

    private void Awake()
    {
        source = aimSource as IAimSource;
        if (source == null) source = GetComponent<IAimSource>();
        Initialize();
    }

    // 換成另一個角色的模型與骨頭 (PlayerLoadout 依選到的角色呼叫)，重新量握槍姿勢；gripClip 為 null 時保留原本的
    public void Configure(Transform newModel, Transform newHand, Transform newWeapon, Transform newMuzzle, AnimationClip newGripClip)
    {
        if (model != null && model != newModel) model.localRotation = modelBase;
        model = newModel;
        hand = newHand;
        weapon = newWeapon;
        muzzle = newMuzzle;
        if (newGripClip != null) gripClip = newGripClip;
        yawOffset = 0f;
        weight = 0f;
        Initialize();
    }

    private void Initialize()
    {
        if (model != null) modelBase = model.localRotation;
        if (model != null && (spine == null || !spine.IsChildOf(model))) spine = FindChild(model, SpineBoneName);
        CaptureGrip();
    }

    private void CaptureGrip()
    {
        if (hand == null || weapon == null) return;

        if (gripClip != null) gripClip.SampleAnimation(gripSampleRoot != null ? gripSampleRoot : gameObject, gripClipTime);
        gripPosition = hand.InverseTransformPoint(weapon.position);
        gripRotation = Quaternion.Inverse(hand.rotation) * weapon.rotation;
        if (spine != null && spine.parent != null && model != null) pelvisUp = Quaternion.Inverse(spine.parent.rotation) * model.up;
    }

    private void LateUpdate()
    {
        if (source == null || model == null || hand == null || weapon == null || muzzle == null) return;

        bool aiming = source.IsAiming;
        weight = Mathf.MoveTowards(weight, aiming ? 1f : 0f, blendSpeed * Time.deltaTime);
        if (!aiming && weight <= 0f && Mathf.Approximately(yawOffset, 0f)) return;

        // 只做一次：扶正量是相對於模型算的，之後模型轉向不影響
        StraightenUpperBody();
        ApplyModelYaw();
        Grip();

        float target = 0f;
        if (aiming)
        {
            Vector3 barrel = Flatten(muzzle.position - weapon.position);
            Vector3 wanted = Flatten(source.AimDirection);
            if (barrel.sqrMagnitude > 1e-8f && wanted.sqrMagnitude > 1e-8f) target = yawOffset + Vector3.SignedAngle(barrel, wanted, Vector3.up);
            else target = yawOffset;
        }

        yawOffset = Mathf.MoveTowardsAngle(yawOffset, target, turnSpeed * Time.deltaTime);
        ApplyModelYaw();
        Grip();
    }

    private void ApplyModelYaw()
    {
        // 模型繞玩家的垂直軸轉 (轉的是模型本身的 local 旋轉，玩家根物件的朝向不變)
        model.localRotation = Quaternion.AngleAxis(yawOffset, Vector3.up) * modelBase;
    }

    private void Grip()
    {
        if (weight <= 0f) return;

        Vector3 position = hand.TransformPoint(gripPosition);
        Quaternion rotation = hand.rotation * gripRotation;
        weapon.SetPositionAndRotation(Vector3.Lerp(weapon.position, position, weight), Quaternion.Slerp(weapon.rotation, rotation, weight));
    }

    private void StraightenUpperBody()
    {
        if (weight <= 0f || spine == null || spine.parent == null) return;

        Vector3 current = spine.parent.rotation * pelvisUp;
        Quaternion correction = Quaternion.FromToRotation(current, model.up);
        spine.rotation = Quaternion.Slerp(Quaternion.identity, correction, weight) * spine.rotation;
    }

    private static Transform FindChild(Transform root, string childName)
    {
        foreach (Transform child in root)
        {
            if (child.name == childName) return child;
            Transform found = FindChild(child, childName);
            if (found != null) return found;
        }

        return null;
    }

    private static Vector3 Flatten(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
