# Bullet Archive — Blue Archive Fan Game

![Unity](https://img.shields.io/badge/Engine-Unity%206-black?logo=unity)
![C#](https://img.shields.io/badge/Language-C%23-512BD4)
![Claude Code](https://img.shields.io/badge/Main%20Logic-Claude%20Code%20(Opus%205.5)-orange)
![Antigravity](https://img.shields.io/badge/Art%20%26%20QA-Antigravity%20(Gemini%20Neon%204)-4285F4)
![MCP](https://img.shields.io/badge/Integration-Unity%20MCP-blue)
![Superpowers](https://img.shields.io/badge/Workflow-Superpowers-purple)
![Status](https://img.shields.io/badge/Status-Feature%20Complete-brightgreen)

## 開發狀態｜Development Status

**主要開發告一段落｜Feature Complete**

遊戲的核心玩法、四名可操作角色、三場 Boss 戰、無盡模式與教學模式皆已完成，並經過後期美術優化、Bug 測試及包體優化。後續以數值平衡與小幅修正為主。

## 專案簡介｜Overview

Bullet Archive 是一款以《蔚藍檔案》（Blue Archive）為靈感、使用 Unity 開發的非官方 3D 彈幕射擊同人遊戲。

遊戲以傳統彈幕射擊為基礎，加入「**屬性護盾吸收**」機制：敵人的攻擊分為不同顏色的屬性，玩家切換對應顏色的護盾即可吸收彈幕、累積能量，再轉化為角色的超頻技能反擊。玩家不只要閃避，更要判斷顏色、選擇吸收或迴避。

本專案以 Vibe Coding 為主要開發方式，結合 Claude Code、Superpowers 與 Unity MCP 建立結構化的 AI 輔助開發流程，後期再由 Antigravity 進行美術優化與 Bug 測試，是一次多個 AI Agent 分工協作完成遊戲的實驗。

## 遊戲內容｜Game Content

### 核心機制

- **屬性護盾**：敵方攻擊分為三種顏色——藍色「脈衝」、黃色「烈焰」、綠色「超頻」。按 Space 切換藍／黃護盾，吸收同色攻擊；綠色護盾只能用超頻技能破除。
- **能量與技能**：吸收攻擊累積能量，消耗能量施放 F 超頻技能與 Q 特殊技能。
- **警示圈**：Boss 與敵人會在地面落下警示圈。紅圈無法吸收，必須移出圈外或衝刺閃避；藍／黃圈可以用同色護盾吸收。
- **掉落道具**：擊破敵人有機率掉落醫療包、能量箱、增益道具（手槍＝攻擊、拉麵＝射速、軍靴＝移速）與 Q 技能補充道具。

### 可操作角色

| 角色 | 特色 |
|---|---|
| 調月リオ（Rio） | 初始角色，教學模式的引導者；Q 技能呼叫無人機轟炸 |
| 飛鳥馬トキ（Toki） | Q 技能切換為裝甲型態，雙機槍與光束砲 |
| 天童アリス（Arisu） | 光之劍超頻砲擊與火焰攻擊 |
| 狐坂ワカモ（Wakamo） | 需解鎖；引爆印記與腳下雷光 |

每名角色擁有各自的一般攻擊、F 超頻技能、Q 特殊技能、技能特寫與台詞。

### 關卡與模式

| 模式 | 內容 |
|---|---|
| Perorozilla | 石塊、水球變雞、四色護盾雞、吸收暈眩與波次機制 |
| Binah | 散彈能量球、三道光炮、地底龍車突進、尾巴攻擊與沙漠場地 |
| HoverCraft（Wakamo） | 氣墊船載具戰，飛彈彈幕、電網、拋物線轟炸與巨大飛彈 |
| Endless Nightmare | 無盡模式，四個階段的砲台與小兵 Pattern 輪替 |
| 教學模式 | 由 Rio 引導的 7 個階段：移動、攻擊、護盾、能量與技能、特殊敵人與顏色、警示圈、掉落道具，最後介紹畫面資訊 |

### 操作方式

| 按鍵 | 動作 |
|---|---|
| W A S D | 移動 |
| Shift | 衝刺（瞬間無敵） |
| 滑鼠左鍵（按住） | 朝滑鼠方向射擊 |
| Space | 切換藍／黃護盾 |
| F | 超頻技能（消耗能量） |
| Q | 特殊技能 |
| Esc | 暫停選單（設定、撤退） |

## AI 協作分工｜AI Collaboration

本專案由開發者負責遊戲設計、需求定義與成果驗證，並由兩個 AI Agent 分工協作：

| 角色 | AI Agent | 負責內容 |
|---|---|---|
| 主程式邏輯 | **Claude Code（Claude Opus 5.5）** | 遊戲系統架構、戰鬥與技能邏輯、角色與 Boss 行為、UI 流程、教學與無盡模式、自動化測試、編輯器工具、包體優化 |
| 後期美術優化與 Bug 測試 | **Antigravity（Gemini Neon 4）** | 全專案美術與特效重製、Shader 與視覺呈現優化、實機測試與 Bug 修正 |
| 遊戲設計與驗證 | 開發者 | 玩法與數值設計、需求定義、技術選擇、成果驗收與迭代方向 |

兩個 Agent 在同一個 Git 專案上交接：Antigravity 完成美術重製後，由 Claude Code 重新分析專案、以新美術為準更新測試，並修正交接過程中產生的問題，確保兩邊的修改不會互相覆蓋。

## AI 輔助開發｜AI-Assisted Development

為避免 LLM 在長期開發中產生架構不一致、過度設計、非預期修改及技術債務，本專案導入三個層級的開發機制：

| Development Layer | Tool | Purpose |
|---|---|---|
| Project Guidelines | CLAUDE.md | 定義專案層級的開發規範與技術限制 |
| Development Workflow | Superpowers | 引導 LLM 遵循結構化的軟體開發流程 |
| Engine Integration | Unity MCP | 建立 AI Agent 與 Unity Editor 之間的操作介面 |

### 1. 專案層級開發規範（CLAUDE.md）

透過 [CLAUDE.md](./CLAUDE.md) 建立專案專屬的開發指引，作為 LLM 生成與修改程式碼的共同依據：

- 維持程式碼風格與命名方式的一致性。
- 避免非必要的功能擴充與程式碼修改。
- 維持遊戲系統的模組化與可維護性。
- 遵循 Unity 生命週期、序列化與效能相關原則（避免每幀 GC、在 Awake 快取引用等）。
- 限制 LLM 的修改範圍，降低對既有功能造成的影響。

### 2. 結構化開發流程（Superpowers）

本專案導入 [Superpowers](https://github.com/obra/superpowers) 作為 Claude Code 的開發輔助套件，透過 Agent Skills 引導 LLM 遵循較具結構性的軟體工程流程：

| Workflow | Description |
|---|---|
| Brainstorming | 在實作前釐清需求、功能目標及設計方向 |
| Implementation Planning | 將開發需求拆分為具體且可驗證的實作任務 |
| Incremental Development | 依照規劃逐步實作功能，降低大規模修改的風險 |
| Test-Driven Development | 先寫測試、確認失敗，再實作功能 |
| Systematic Debugging | 以系統化方式分析問題及追蹤錯誤根本原因 |
| Code Review | 檢查生成程式碼的品質及需求符合程度 |
| Verification | 在宣告功能完成前進行必要的驗證 |

相關設計與開發規劃文件存放於 [`docs/superpowers/`](./docs/superpowers)。

### 3. Unity MCP 整合（Model Context Protocol）

透過 Unity MCP 建立 AI Agent 與 Unity Editor 之間的互動管道，使 LLM 除了讀寫程式碼，也能直接操作遊戲引擎：

- 讀取場景階層、GameObject 與 Component 資訊。
- 建立與設定場景物件、Prefab 及遊戲資源。
- 讀取 Unity Console 的錯誤與警告。
- 執行 EditMode／PlayMode 自動化測試。
- 進入 Play Mode 截圖，驗證實際畫面。

降低在程式碼編輯器與 Unity Editor 之間反覆手動操作的成本。

## 品質與工具｜Quality & Tooling

- **自動化測試**：以 Unity Test Framework 撰寫 EditMode 318 個、PlayMode 644 個測試，涵蓋戰鬥機制、技能、Boss 行為、UI 流程與場景設定。
- **數值平衡表**：Unity 編輯器視窗（`Tools/STG/數值平衡表`），集中列出 Prefab、戰鬥場景與設定檔中約 860 個平衡數值，依玩家角色／Boss／一般敵人／道具掉落分類，可直接修改並匯出匯入 CSV，方便用 Excel 做數值平衡。
- **技能展示模式**：戰鬥中按 6 開啟，能量與 Q 次數無限、所有敵人停火，用於錄製技能展示影片。
- **包體優化**：分析三個建置場景實際引用的資源，將使用中的素材整理至 `Assets/STG game/GameAssets/`，移除未使用的素材與一次性建置工具，`Assets` 由 2.4GB 降至 1.4GB。

## 開發流程｜Development Workflow

1. 開發者提出遊戲設計及功能需求。
2. 透過 Superpowers 進行需求分析與設計討論。
3. 確認系統架構、功能範圍及實作方向。
4. 建立開發計畫並拆分實作任務。
5. Claude Code 依照 CLAUDE.md 與開發計畫，以 TDD 方式實作。
6. 透過 Unity MCP 操作編輯器、執行測試並截圖驗證。
7. Antigravity 進行美術優化與實機 Bug 測試。
8. 開發者確認成果並持續迭代。

此模式保留 Vibe Coding 快速原型開發的優勢，同時透過明確的規範、開發流程、自動化測試與人工驗證，提高專案的可控性與長期維護能力。

## 技術與工具｜Tech Stack

| Category | Technology |
|---|---|
| Game Engine | Unity 6（6000.0.74f1）, Universal Render Pipeline |
| Programming Language | C# |
| Input | Unity Input System |
| Testing | Unity Test Framework（EditMode / PlayMode） |
| Game Genre | 3D Bullet Hell / Shooting Game |
| Main Logic Agent | Claude Code（Claude Opus 5.5） |
| Art & QA Agent | Antigravity（Gemini Neon 4） |
| Agent Skills & Workflow | Superpowers |
| LLM Instruction Management | CLAUDE.md |
| Engine Integration | Unity MCP（Model Context Protocol） |
| Version Control | Git / GitHub |

## 專案結構｜Project Structure

- `Assets/STG game/Scenes/` — 標題、角色選擇、戰鬥三個遊戲場景。
- `Assets/STG game/Scripts/` — 遊戲程式腳本；`Editor/` 為編輯器工具（數值平衡表、技能影片錄製）。
- `Assets/STG game/Shaders/` — 自訂 Shader（角色卡通渲染、護盾、光束、特效等）。
- `Assets/STG game/GameAssets/` — 遊戲實際使用的模型、動畫、Prefab、音效、影片等資源。
- `Assets/STG game/Tests/` — EditMode／PlayMode 自動化測試。
- `Packages/`、`ProjectSettings/` — Unity 套件與專案設定。
- `docs/superpowers/` — 結構化開發的需求、設計及規劃文件。
- `.mcp.json` — MCP Server 連線設定。
- `CLAUDE.md` — AI Agent 的專案規範及限制。

## 個人開發內容｜My Contributions

本專案為個人開發專案，主要負責：

- 遊戲核心玩法、屬性護盾與能量機制設計。
- 角色、Boss、關卡與教學內容規劃。
- 數值設計與遊玩體驗調整。
- AI 輔助開發環境建置（Claude Code、Superpowers、Unity MCP、Antigravity）。
- 多 AI Agent 的分工規劃與交接管理。
- LLM 開發規範及限制條件制定。
- AI 產出內容的檢查、實機測試與功能驗收。

## 相關工具｜References

- [Unity](https://unity.com/)
- [Claude Code](https://code.claude.com/)
- [Superpowers](https://github.com/obra/superpowers)
- [Model Context Protocol](https://modelcontextprotocol.io/)
- [Google Antigravity](https://antigravity.google/)

## 素材來源｜Asset Sources

本專案使用部分《蔚藍檔案》（Blue Archive）的原作遊戲素材，包含角色模型、貼圖、動畫及音效等資源，作為同人遊戲開發、視覺呈現及技術研究用途。

相關素材透過以下第三方開源工具取得：

- [Blue Archive Asset Downloader](https://github.com/ZM-Kimu/Blue-Archive-Asset-Downloader) — 由 ZM-Kimu 開發的《蔚藍檔案》遊戲素材下載工具。

感謝原工具開發者及相關開源社群的技術貢獻。

## 免責聲明｜Disclaimer

Bullet Archive 為受《蔚藍檔案》（Blue Archive）啟發的非官方、非營利同人遊戲開發專案，主要用於個人遊戲開發學習、技術研究及作品展示。

本專案與《蔚藍檔案》的官方開發商及發行商無任何隸屬、合作或授權關係。

專案中所涉及的原作角色、模型、貼圖、動畫及其他相關素材，其智慧財產權均歸原權利人所有。

素材下載工具僅作為資源取得的技術途徑，其開源授權不代表原作遊戲素材亦具有相同的授權。本專案不主張對原作素材擁有任何權利。
