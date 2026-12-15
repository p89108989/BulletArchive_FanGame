using NUnit.Framework;
using UnityEditor;

// 四位角色放 F 大招時，左上對話框的台詞 (使用者 2026-12-11 指定)
public class CharacterBurstLineTests
{
    private const string ProfileFolder = "Assets/STG game/GameAssets/prefab/CharacterS/";

    [TestCase("CharacterProfile_Rio", "敵方敗局已定。")]
    [TestCase("CharacterProfile_Toki", "時，出動。")]
    [TestCase("CharacterProfile_Arisu", "這就是愛麗絲的全力！光啊！")]
    [TestCase("CharacterProfile_Wakamo", "與您共度的這段時光……被打擾了呢。")]
    public void Profile_HasTheBurstLine(string profileName, string line)
    {
        CharacterProfile profile = AssetDatabase.LoadAssetAtPath<CharacterProfile>(ProfileFolder + profileName + ".asset");
        Assert.IsNotNull(profile);
        Assert.AreEqual(line, profile.BurstLine);
    }
}
