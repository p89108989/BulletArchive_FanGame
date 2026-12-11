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

    // 使用者 2026-12-10：藍、黃護盾被綠色攻擊 (技能、無極性子彈) 打到傷害減半，其餘照算
    public const float GreenOnPolarShieldScale = 0.5f;

    public static float ShieldScale(AttackColor shield, AttackColor attack)
    {
        bool polarShield = shield == AttackColor.Blue || shield == AttackColor.Yellow;
        return polarShield && attack == AttackColor.Green ? GreenOnPolarShieldScale : 1f;
    }

    // 這個顏色的攻擊削不削得到這個顏色的盾 / 符文：藍要黃打、黃要藍打 (同色打不動)；綠色藍黃綠都能削；紅色玩家打不動
    public static bool Breaks(AttackColor shield, AttackColor attack)
    {
        switch (shield)
        {
            case AttackColor.Blue: return attack == AttackColor.Yellow || attack == AttackColor.Green;
            case AttackColor.Yellow: return attack == AttackColor.Blue || attack == AttackColor.Green;
            case AttackColor.Green: return attack == AttackColor.Green;
            default: return false;
        }
    }
}
