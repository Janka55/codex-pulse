# Codex Pulse · 使用手冊

[English](README.md) · [简体中文](README.zh-CN.md) · **繁體中文** · [日本語](README.ja.md) · [한국어](README.ko.md) · [Русский](README.ru.md)

安裝包的語言決定外掛市集說明和建議提示詞。所有版本都包含相同的六語浮窗。

## 安裝與控制

將 Windows ZIP 完整解壓縮到固定資料夾。若從原始碼安裝，請先在此執行 `.\Build.ps1`。可直接開啟 `CodexPulse.exe`，或在含有 `.agents` 和 `plugins` 的資料夾中開啟 PowerShell 並執行以下指令。

```powershell
codex plugin marketplace add .
codex plugin add codex-pulse@pulse-local
```

在 Codex 新對話中選取 Codex Pulse，試試以下指令。

- 開啟 Codex 對話浮窗
- 把浮窗寬度設為 420，移到右上角
- 檢查 Codex Pulse 是否有更新，先不要安裝

## 浮窗與設定

- 將滑鼠停在浮窗上可暫停輪播。按一下任一列，即可在 Codex 開啟對應的對話並查看詳情。
- 拖曳中央可移動浮窗，拖曳兩側可調整寬度（320–640，預設 480）。按右鍵可設定顯示筆數（1–99，預設 3）、輪播間隔（1–3600 秒，預設 8）和不透明度（30–100%，每次調整 5%，預設 70%）。超出螢幕可用高度時自動分頁。 右鍵選單和下拉式清單的不透明度固定為 95%。
- 語言與佈景主題預設跟隨 Codex。若未設定語言，會參考 Windows 的顯示語言，不支援時使用英文。對話保留原文。連按兩次還原設定的選項會重設所有偏好、大小與位置。關閉選單即可取消。

## 更新版本

右鍵選單的「目前版本」會一直顯示執行中的浮窗版本。「相關連結」旁的 GitHub 圖示可開啟專案首頁。發行版啟動時會向 GitHub 檢查一次正式版本，不會傳送對話內容。有相符的新版時，右側會出現「更新」。按下後按鈕會變成百分比與圓環，達到 100% 後請等待驗證及自動重新啟動。

更新會保留個人設定。請將完整套件解壓縮至獨立資料夾。本機外掛需要 Codex CLI。檔案被占用時，請關閉使用該資料夾的程式後重試。原始碼目錄和沒有更新清單的舊版需手動升級。

## 狀態與提醒

重試時自動切到相關頁面，紅色連線圖示會閃爍，有次數記錄時一併顯示。浮窗只讀取 Codex 的重試事件，不主動測試網路。單一工具出錯不會觸發斷線警示。

當 Codex 回報額度已用盡時，浮窗會切到對應頁面，紅色儀表圖示會閃爍。開啟對話可查看原始提示及其中提供的重設時間。單純的請求頻率限制不會觸發此警示。

待核准、待回覆、受阻和異常的對話會優先顯示。4 分鐘未更新時提醒檢查。已完成的對話只顯示未讀項目，已讀狀態由 Codex 管理。「閒置時自動收起」預設關閉。開啟後，連續 12 秒沒有需要留意的對話時，浮窗就會收起。手動縮小後，請按系統匣圖示叫回浮窗。

執行中顯示相對時間，其他狀態以本機時間 HH:mm 顯示。已完成的工作僅在有正式記錄時顯示耗時。只呈現最新動態，包含壓縮上下文。回覆可能在產生完畢後才出現，思考時只顯示階段。紅綠數字來自實際檔案變更。

## 隱私與相容性

浮窗只讀取本機 Codex 資料，不呼叫模型或上傳對話。指令、路徑和輸出可能包含敏感資訊。隱藏對話內容後仍會顯示標題。分享螢幕前若需隱藏標題，請縮小至系統匣。

選用的 PermissionRequest 掛鉤只為目前回合留下時間標記，無法核准或拒絕要求。啟用前請在 Codex 檢查掛鉤。

浮窗依目前的 Codex 資料目錄（`CODEX_HOME`）監看對話。共用同一目錄的不同帳號和工作區可能同時顯示，切換帳號後不必重新啟動。

## 命令列與移除

在外掛資料夾中分別執行以下範例。重複啟動可控制正在執行的浮窗。

在對話中選取 Codex Pulse，即可透過本機命令調整選單設定、拖曳任一側調整寬度、移至角落或座標、相對移動、翻頁、依列號開啟對話、前往 GitHub 或確認還原預設值。檢查更新與安裝分開執行。查詢狀態不會傳回對話標題或內容。 [CLI](skills/codex-pulse/SKILL.md)

```powershell
.\CodexPulse.exe --show
.\CodexPulse.exe --rows 3
.\CodexPulse.exe --language zh-TW
.\CodexPulse.exe --language auto
.\CodexPulse.exe --next
.\CodexPulse.exe --control status | ConvertFrom-Json
.\CodexPulse.exe --control width 420 | ConvertFrom-Json
.\CodexPulse.exe --control position top-right | ConvertFrom-Json
.\CodexPulse.exe --control check-update | ConvertFrom-Json
.\CodexPulse.exe --hide
.\CodexPulse.exe --exit
```

若使用 Microsoft Store 版 Codex，執行 `.\FollowCodex.ps1` 可為目前使用者建立排程工作。移動或移除前先執行 `.\FollowCodex.ps1 -Disable`。結束浮窗後，若曾註冊外掛，再執行下列指令。第二行會移除專用本機市集。

```powershell
codex plugin remove codex-pulse@pulse-local
codex plugin marketplace remove pulse-local
```

## 技術細節

Codex 可能變更本機資料格式。浮窗會監聽資料庫變更，執行中約每 0.5 秒、閒置時約每 3 秒重新檢查。單筆上限為 8 MiB。以下列出資料來源與設定位置。

- `CODEX_HOME` → `%USERPROFILE%\.codex`
- `config.toml` → `desktop.localeOverride`
- `state_*.sqlite`, `thread_history_*.sqlite`, `logs_*.sqlite`
- `thread_turns.duration_ms`
- `%LOCALAPPDATA%\CodexPulse`

```powershell
.\Build.ps1
python .\tests\run_feed_tests.py
```
