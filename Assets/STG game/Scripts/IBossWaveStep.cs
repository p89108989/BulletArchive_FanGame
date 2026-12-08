using System.Collections;

// 波次事件 (BossWaveCycle) 裡的一個步驟 (召喚、雷射、吸收)：何時開始、攻擊權都由 BossWaveCycle 管，
// 步驟本身只負責「做完這一招」，結束時 Perform 的協程跟著結束
public interface IBossWaveStep
{
    IEnumerator Perform();
}
