using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 教學模式左下角的對話框 (Rio 的投影頭像 + 台詞)：台詞逐字打出來 (用真實時間，遊戲暫停時也會動)。
// 兩種台詞：
//   等玩家按 (開場、畫面說明)：打字中按一下 = 直接顯示整句，再按一下才往下 (左鍵 / Enter / 空白鍵)
//   自動 (遊玩中)：打完字停 autoHoldSeconds 秒自己往下，不擋操作
public class TutorialDialogue : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("整個對話框 (頭像 + 台詞)")] private GameObject panel;
    [SerializeField, Tooltip("台詞文字")] private Text lineLabel;
    [SerializeField, Tooltip("等玩家按時顯示的「按一下繼續」提示，可留空")] private GameObject continueHint;

    [Header("Sound")]
    [SerializeField, Tooltip("點一下推進對話時的 UI 點擊音 (跟按鈕同一個)")] private AudioClip clickSound;

    [Header("Timing")]
    [SerializeField, Min(1f), Tooltip("每秒打出幾個字")] private float charactersPerSecond = 28f;
    [SerializeField, Min(0f), Tooltip("自動台詞打完字後停幾秒才往下")] private float autoHoldSeconds = 2.2f;

    private bool advanceRequested;
    private bool waitingForInput;

    public bool IsShowing => panel != null && panel.activeSelf;

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
        if (continueHint != null) continueHint.SetActive(false);
    }

    // 只有在等玩家按的台詞才讀輸入，遊玩中的左鍵 / 空白鍵不會被吃掉
    private void Update()
    {
        if (!waitingForInput) return;

        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        bool pressed = (mouse != null && mouse.leftButton.wasPressedThisFrame)
            || (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame));
        if (pressed) Advance();
    }

    // 打字中 = 直接打完；打完了 = 往下一句
    public void Advance()
    {
        // 只有等玩家按的台詞才算「點了對話」；自動台詞不接受點擊，不出聲
        if (waitingForInput) GameAudio.PlaySfx(clickSound);
        advanceRequested = true;
    }

    public IEnumerator Say(string line, bool waitForInput)
    {
        if (panel != null) panel.SetActive(true);
        if (continueHint != null) continueHint.SetActive(false);
        waitingForInput = waitForInput;
        advanceRequested = false;
        // 中英混排時 Text 會在半形空白處提早換行 (「按 Shift」後面整段中文被當成一個字擠到下一行)；換成不斷行空白，讓中文照字換行
        string text = (line ?? string.Empty).Replace(' ', ' ');

        float shown = 0f;
        int lastCount = -1;
        while (shown < text.Length)
        {
            if (advanceRequested && waitForInput)
            {
                advanceRequested = false;
                break;
            }

            shown += charactersPerSecond * Time.unscaledDeltaTime;
            // 字數有變才換字串，避免每幀配置
            int countNow = Mathf.Min(text.Length, Mathf.FloorToInt(shown));
            if (countNow != lastCount)
            {
                lastCount = countNow;
                lineLabel.text = text.Substring(0, countNow);
            }
            yield return null;
        }
        lineLabel.text = text;

        if (!waitForInput)
        {
            for (float held = 0f; held < autoHoldSeconds; held += Time.unscaledDeltaTime) yield return null;
            yield break;
        }

        if (continueHint != null) continueHint.SetActive(true);
        advanceRequested = false;
        while (!advanceRequested) yield return null;
        advanceRequested = false;
        waitingForInput = false;
        if (continueHint != null) continueHint.SetActive(false);
    }

    public void Hide()
    {
        waitingForInput = false;
        if (panel != null) panel.SetActive(false);
    }
}
