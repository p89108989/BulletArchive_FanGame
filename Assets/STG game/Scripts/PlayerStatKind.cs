// 玩家可以被 buff / debuff 的數值 (HoverCraft 第一階段的溢傷機制)；新值加在最後，避免已序列化的數值錯位
public enum PlayerStatKind
{
    FireRate,
    MoveSpeed,
    Damage,
}
