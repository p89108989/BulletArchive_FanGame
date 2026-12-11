// 依攻擊顏色調整受到的傷害 (例如藍、黃護盾被綠色攻擊打到只吃一半)；EnemyHealth 在同物件上找，可以沒有
public interface IDamageScale
{
    float DamageScale(AttackColor color);
}
