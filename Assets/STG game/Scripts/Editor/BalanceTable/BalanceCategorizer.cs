#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text.RegularExpressions;

// 依「元件類別名稱」把數值分到平衡表的分類。
// 用 PascalCase 拆字比對 (而不是子字串)，避免 "Barrage" 被當成 UI 的 "Bar"、"EnemyHitFlash" 被當成敵人數值。
public static class BalanceCategorizer
{
    private static readonly Regex WordPattern = new Regex("[A-Z]+(?![a-z])|[A-Z][a-z0-9]*|[a-z0-9]+");

    // 特效、音效、動畫、UI、教學演出：不影響戰鬥平衡，優先判定 (EnemyHitFlash 是特效而不是敵人數值)
    private static readonly HashSet<string> CosmeticWords = new HashSet<string>
    {
        "Fx", "Flash", "Visual", "Cut", "Banner", "Mouth", "Halo", "Voice", "Sound", "Audio", "Music",
        "Camera", "UI", "Ui", "Slanted", "Thruster", "Sky", "Transition", "Tutorial", "Landing", "Facing",
        "Debug", "Clock", "Overlay", "Dialogue", "Objective", "Animation", "Anim", "Idle", "Shake", "Trail",
        "Glow", "Blink", "Rect", "Label", "Text", "Icon", "Gauge", "Bar", "Screen", "Menu", "Button",
        "Cursor", "Recorder", "Showcase", "Shortcut", "Feedback", "Performance", "Sprite", "Mesh", "Timeline",
        "Spin", "Alpha", "Ripple", "Hud", "Vfx", "Wake", "Clip"
    };

    private static readonly HashSet<string> PlayerWords = new HashSet<string> { "Player", "Weapon", "Character", "Skill" };
    private static readonly HashSet<string> ItemWords = new HashSet<string> { "Heal", "Buff", "Loot", "Pickup", "Drop", "Box", "Item" };
    private static readonly HashSet<string> BossWords = new HashSet<string> { "Boss", "Binah", "Perorozilla", "Peroro", "Hover", "Overflow" };
    private static readonly HashSet<string> EnemyWords = new HashSet<string>
    {
        "Enemy", "Turret", "Tank", "Apache", "Gunship", "Trooper", "Shield", "Endless", "Corner", "Barrage",
        "Area", "Strike", "Missile", "Arc", "Bullet", "Mortar", "Minion", "Ground"
    };

    // 欄位層級的非平衡數值 (例如 EnemyHealth 裡的 hurtSound.volume)
    private static readonly HashSet<string> CosmeticFieldWords = new HashSet<string>
    {
        "sound", "volume", "pitch", "shake", "flash", "fade", "glow", "blink", "color", "colour", "alpha",
        "anim", "animation", "fx", "vfx", "trail", "wobble", "emission", "clip", "voice", "music", "tint", "gradient"
    };

    // 元件類別名稱 → 分類；判定順序：特效 > 玩家 > 道具 > Boss > 一般敵人 > 其他
    public static BalanceCategory Categorize(string typeName)
    {
        List<string> words = SplitWords(typeName);
        if (ContainsAny(words, CosmeticWords)) return BalanceCategory.Cosmetic;
        if (ContainsAny(words, PlayerWords)) return BalanceCategory.Player;
        if (ContainsAny(words, ItemWords)) return BalanceCategory.Item;
        if (ContainsAny(words, BossWords)) return BalanceCategory.Boss;
        if (ContainsAny(words, EnemyWords)) return BalanceCategory.Enemy;
        return BalanceCategory.Other;
    }

    // 欄位路徑 (例如 "hurtSound.volume") 是不是音效 / 視覺類的數值
    public static bool IsCosmeticField(string propertyPath)
    {
        foreach (string word in SplitWords(propertyPath))
        {
            if (CosmeticFieldWords.Contains(word.ToLowerInvariant())) return true;
        }
        return false;
    }

    // 分類在表格上顯示的中文名稱
    public static string DisplayName(BalanceCategory category)
    {
        switch (category)
        {
            case BalanceCategory.Player: return "玩家角色";
            case BalanceCategory.Boss: return "Boss";
            case BalanceCategory.Enemy: return "一般敵人";
            case BalanceCategory.Item: return "道具掉落";
            case BalanceCategory.Cosmetic: return "視覺/音效";
            default: return "其他";
        }
    }

    private static List<string> SplitWords(string name)
    {
        var words = new List<string>();
        foreach (Match match in WordPattern.Matches(name)) words.Add(match.Value);
        return words;
    }

    private static bool ContainsAny(List<string> words, HashSet<string> set)
    {
        foreach (string word in words) if (set.Contains(word)) return true;
        return false;
    }
}
#endif
