# Boss Wakamo HoverCraft — 第一批 (共用系統 + 第一階段) 設計

## 目的
新 Boss「Wakamo HoverCraft」分兩階段。第一批只做第一階段 (Wakamo 本體，500 血) 與它需要的共用系統，
讓使用者先實機看節奏，第二階段 (氣墊船) 與 ex03 機制分在第二、三批。

## 範圍
- 做：新 BossProfile + 第一階段 Wakamo、開場飛彈煙塵、普通攻擊、六連射、溢傷機制 (炸彈 + 6 符文)、
  玩家 buff/debuff 系統、全域「綠打藍黃盾傷害減半」。
- 不做 (之後批次)：Wakamo 倒地後的 Apache 繩梯轉場、鏡頭切換、氣墊船所有攻擊。
  第一批結束時：Wakamo 血量歸零 → 播 Vital_Death，暫時當作 Boss 被打倒 (之後改接第二階段)。

## 使用者決定的內容
- 開場：一顆飛彈射進場中 → 煙塵，強制把玩家推到牆邊 → 煙塵散去 Wakamo 站在場中。
- 普通攻擊：和玩家版 Wakamo 相同 (寬度、長度)，冷卻 1.5 秒；子彈外觀 = 玩家版第 4 發強化彈，
  放大 1.5~2 倍、紅色。
- 六連射 (Exs 動畫)：射擊時間點跟動畫；丟傘段 1 倍速、連射段 0.5 倍速。
  前五發在面向玩家的 180° 內逆時針射出 (普通攻擊的寬度與長度)，第六發是瞄準玩家的扇形爆裂射擊。
- 溢傷機制：王血量 50% 或每 60 秒觸發。玩家被套上定時炸彈 (類似玩家版 Q)，30 秒後引爆判定。
  - 同時生成 6 個符文：固定 3 紅 + 3 buff (藍、黃、綠各一)。位置 = 以王為中心、推到接近牆邊的正六角形頂點，
    哪顆在哪個頂點隨機。
  - buff 符文 20 血，依顏色要用對應顏色攻擊才有傷害：藍符文吃黃、黃符文吃藍，依此類推。
    破壞後掉出 buff 道具 (類型隨機：射速 / 移速 / 傷害，與符文顏色無關)，玩家撿起。
  - 紅色 debuff 符文：只有 Wakamo 的子彈能破，固定被打到 2 下就破；每破一個 Wakamo 疊 1 層 debuff。
  - Wakamo 的子彈打到 buff 符文直接穿過。
  - 判定：Wakamo 有 3 層 → 引爆失敗，Wakamo 暈眩 (受到傷害 ×1.5)，玩家獲得已撿取的 buff；
    不滿 3 層 → 引爆成功，玩家扣 10 血並隨機獲得一種 debuff。
    buff/debuff 持續到下一次溢傷機制或第一階段結束。
  - buff：射速提升 (玩家是 Wakamo 時額外提升換彈速度)、移速提升、傷害提升。
    debuff：射速降低 (Wakamo 額外降低換彈速度)、移速降低、傷害降低，三選一。
- 全域：所有藍、黃護盾被綠色子彈打到傷害減半。
- 素材：buff 符文 PoolFlake/MoveObject_OneWay_Event_01.glb、debuff 符文 PoolFlake/DisposableTileObject_Event_01.glb；
  攻擊 buff 道具 BuffAttackObject、射速 HealObject、移速 TileObject。

## 我的判斷 (使用者可推翻)
- 符文顏色規則直接用 ColorShield.BrokenBy：藍吃黃/綠、黃吃藍/綠、綠只吃綠；綠打藍黃符文同樣套減半。
- 溢傷觸發：血量第一次掉到 50% 立刻觸發；另有 60 秒計時器，每次觸發後重新計時。機制進行中不重複觸發。
- 數值：普通攻擊 / 六連射每發扣 2 血；六連射冷卻 12 秒；第六發扇形 60°、7 發；暈眩 6 秒；
  buff +30% 射速 / +25% 移速 / +30% 傷害 (Wakamo 換彈 +30%)，debuff 各 -25%。全部開在 Inspector。
- 掉落的 buff 撿到時先存起來 (HUD 顯示)，引爆失敗才生效；成功引爆則清掉存著的 buff。
- Wakamo 不移動，只轉身面向玩家。鏡頭用預設戰鬥角度。開場飛彈用 Wakamo_HoverCraft_Missile_01，煙塵用灰色沙塵粒子。
- 暈眩動畫 Vital_Panic、倒地 Vital_Death。
- 玩家身上的炸彈沿用玩家版 Q 的煙霧 / 爆炸特效與倒數。

## 留給實作者
- 計時用協程；buff 系統做成獨立元件 (PlayerStatModifiers)，射擊、移動、彈匣讀取倍率。
- 編輯器 Builder 產生 Prefab 與 BossProfile，沿用 Binah / Perorozilla 的作法 (檢查場景 isDirty)。
- 依 TDD 寫 PlayMode / EditMode 測試。
