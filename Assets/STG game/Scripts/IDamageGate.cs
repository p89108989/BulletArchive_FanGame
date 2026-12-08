// 擋在 EnemyHealth 前面的傷害過濾 (例如小雞的屬性盾)：回傳 true = 這次攻擊被擋下，不扣本體的血
public interface IDamageGate
{
    bool Absorbs(int amount, AttackColor color);
}
