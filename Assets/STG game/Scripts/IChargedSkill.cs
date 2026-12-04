using System;

// 按 Q 的特殊技能 (Rio 的無人機轟炸、Toki 的外骨骼裝甲) 的共同介面：每場次數有限，道具可以回復。
// HUD 技能卡、次數道具、語音只透過它溝通，不用知道是哪個角色的技能
public interface IChargedSkill
{
    // 這場選的角色有這個技能 (PlayerLoadout 只開選到的角色的技能元件)
    bool IsEquipped { get; }
    int Charges { get; }
    int MaxCharges { get; }
    // 發動中還剩幾秒 / 總共幾秒 (沒有持續時間的技能都是 0)
    float ActiveTimeRemaining { get; }
    float ActiveDuration { get; }

    // 回復次數 (不超過上限)；已經滿了回傳 false (道具留在地上)
    bool AddCharges(int amount);

    // 成功發動時觸發 (語音、演出用)
    event Action OnSkillStarted;
}
