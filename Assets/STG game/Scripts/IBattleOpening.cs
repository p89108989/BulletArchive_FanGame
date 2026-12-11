using System.Collections;

// 戰鬥開場前要先播的演出 (BattleFlow 在進場轉場之後、START 之前等它播完)；例如教學的臉部特寫與開場白
public interface IBattleOpening
{
    // 這場要不要播 (例如不是教學模式就不播)
    bool IsActive { get; }
    // 播放開場；遊戲時間這時是暫停的，要用不受 timeScale 影響的時間
    IEnumerator Play();
}
