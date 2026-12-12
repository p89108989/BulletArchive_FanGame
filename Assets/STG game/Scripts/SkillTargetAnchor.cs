using UnityEngine;

/// <summary>
/// 標示大型目標（特別是各 Boss）承受技能與 Debuff 特效（Wakamo Q 櫻花印記／引爆、Rio Q 無人機繞飛轟炸等）的「身體中心」與環繞半徑。
/// 解決 Boss 碰撞體中心偏高（例如 Binah 碰撞體中心在頭頂 Y=50、HoverShip 在甲板頂、Perorozilla 過大）導致特效浮在頭頂或被身體吞沒的問題。
/// </summary>
public class SkillTargetAnchor : MonoBehaviour
{
    [Header("Body Anchor")]
    [SerializeField, Tooltip("身體中心在物件本地空間的偏移量（優先於碰撞體中心）")]
    private Vector3 bodyLocalOffset = Vector3.zero;

    [SerializeField, Min(0.5f), Tooltip("特效環繞的視覺水平半徑 (m)")]
    private float bodyRadius = 8f;

    [Header("Optional VFX Overrides (0 = 依半徑自動換算)")]
    [SerializeField, Min(0f), Tooltip("Wakamo Q 櫻花印記與引爆的縮放覆寫 (0 = 自動)")]
    private float markScaleOverride;

    [SerializeField, Min(0f), Tooltip("Rio Q 無人機組的縮放覆寫 (0 = 自動)")]
    private float droneScaleOverride;

    [SerializeField, Min(0f), Tooltip("Rio Q 無人機繞圈水平半徑覆寫 (m，0 = 自動)")]
    private float droneOrbitRadiusOverride;

    [SerializeField, Min(0f), Tooltip("Rio Q 爆炸在目標身體周圍的隨機散佈半徑 (m，0 = 自動)")]
    private float droneImpactSpread;

    public Vector3 WorldCenter => transform.TransformPoint(bodyLocalOffset);
    public float BodyRadius => bodyRadius;
    public float MarkScaleOverride => markScaleOverride;
    public float DroneScaleOverride => droneScaleOverride;
    public float DroneOrbitRadiusOverride => droneOrbitRadiusOverride;
    public float DroneImpactSpread => droneImpactSpread;

    public void Configure(Vector3 localOffset, float radius, float markScale = 0f, float droneScale = 0f, float droneOrbitRadius = 0f, float impactSpread = 0f)
    {
        bodyLocalOffset = localOffset;
        bodyRadius = Mathf.Max(0.5f, radius);
        markScaleOverride = Mathf.Max(0f, markScale);
        droneScaleOverride = Mathf.Max(0f, droneScale);
        droneOrbitRadiusOverride = Mathf.Max(0f, droneOrbitRadius);
        droneImpactSpread = Mathf.Max(0f, impactSpread);
    }
}
