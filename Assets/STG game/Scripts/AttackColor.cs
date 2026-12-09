// 攻擊的顏色，給屬性盾 (ColorShield) 判斷破不破得了盾用：
// 玩家一般射擊 = 當下的極性 (藍 / 黃)；技能與無極性的子彈 (大招光束、F、Q…) = 綠；王的雷射 = 紅。
// 新值一律加在最後，避免已序列化的數值錯位
public enum AttackColor
{
    Blue,
    Yellow,
    Green,
    Red,
}

public static class AttackColors
{
    // 玩家子彈的極性換成攻擊顏色：無極性 (消彈子彈、技能) 算綠色
    public static AttackColor FromShot(BulletPolarity polarity)
    {
        switch (polarity)
        {
            case BulletPolarity.Blue: return AttackColor.Blue;
            case BulletPolarity.Yellow: return AttackColor.Yellow;
            default: return AttackColor.Green;
        }
    }
}
