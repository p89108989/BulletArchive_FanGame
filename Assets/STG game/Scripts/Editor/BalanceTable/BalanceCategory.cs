#if UNITY_EDITOR
// 數值平衡表的分類；Cosmetic = 特效、音效、動畫、UI 這類不影響平衡的數值 (預設隱藏)
public enum BalanceCategory
{
    Player,
    Boss,
    Enemy,
    Item,
    Other,
    Cosmetic
}
#endif
