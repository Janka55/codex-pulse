# Codex Pulse

[English](README.md) · [简体中文](README.zh-CN.md) · **繁體中文** · [日本語](README.ja.md) · [한국어](README.ko.md) · [Русский](README.ru.md)

將 Codex 切到背景後，仍能隨時查看工作進度。這個 Windows 置頂浮窗會顯示每段對話的最新動態，並在斷線重試、工作受阻或等待核准時提醒你。

**[下載 Windows x64 版](https://github.com/Janka55/codex-pulse/releases/latest/download/CodexPulse-Windows-x64-zh-TW.zip)** · [官網](https://janka55.github.io/codex-pulse/?lang=zh-TW) · [所有版本](https://github.com/Janka55/codex-pulse/releases) · [使用手冊](plugins/codex-pulse/README.zh-TW.md) · [MIT](LICENSE)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/zh-TW-dark.png">
  <img src="docs/screenshots/zh-TW-light.png" alt="Codex Pulse 浮窗顯示檔案增刪、重新連線和額度提醒。右鍵選單顯示目前版本，GitHub 圖示左側的地球圖示可開啟官網。" width="841">
</picture>

[淺色](docs/screenshots/zh-TW-light.png) · [深色](docs/screenshots/zh-TW-dark.png)

## 快速開始

安裝包的語言決定外掛市集說明和建議提示詞。所有版本都包含相同的六語浮窗。

1. 在 Windows 10 或 11（x64）上開啟 Codex 桌面版，登入並開始對話。
2. 從 Releases 下載 **CodexPulse-Windows-x64-zh-TW.zip** 並完整解壓縮。進入 `CodexPulse` 資料夾，按兩下 `plugins/codex-pulse/CodexPulse.exe`。程式未經數位簽章，原始碼壓縮檔須自行編譯。
3. 預設同時顯示最多 3 則對話，閒置時保持顯示。如需自動收起，請在右鍵選單勾選「閒置時自動收起」。連續 12 秒沒有需要留意的對話時，浮窗就會收起。

## 操作方式

- 將滑鼠停在浮窗上可暫停輪播。按一下任一列，即可在 Codex 開啟對應的對話並查看詳情。
- 拖曳中央可移動浮窗，拖曳左右邊緣可調整寬度。按右鍵可設定顯示筆數上限、輪播間隔、不透明度、語言和佈景主題。
- 工作進行時，亮光會從左到右掃過文字。紅綠數字表示檔案增刪行數。斷線重試時，紅色連線圖示會閃爍。已完成的對話僅在未讀時顯示。
- 按右鍵查看「目前版本」。Windows 發行版啟動時會向 GitHub 檢查更新。有新版時，版本號右側會出現「更新」。按下後，按鈕會變成下載百分比和進度環。驗證通過後浮窗會自動重新啟動並保留設定。

> **分享螢幕前**
>
> 訊息、路徑、指令與輸出可能包含敏感資訊。開啟**隱藏對話內容**後，標題仍然可見。如需完全隱藏，請將浮窗縮小至系統匣。

## 運作方式

本工具由社群獨立開發，僅以唯讀方式存取本機的 Codex 歷程與狀態記錄。浮窗不會呼叫模型或上傳對話。訊息可能要等 Codex 寫入後才會顯示，桌面版更新也可能變更資料格式。

## 在對話中控制浮窗

浮窗可獨立執行。若要在 Codex 對話中控制浮窗，請在解壓縮後含有 `.agents` 和 `plugins` 的資料夾執行以下指令，並保留此資料夾。

```powershell
codex plugin marketplace add .
codex plugin add codex-pulse@pulse-local
```

在新對話中選取 **@Codex Pulse**，技能會透過本機指令控制浮窗。可以試試以下說法。

- 「把浮窗寬度設為 420，移到右上角。」
- 「隱藏對話內容，每 10 秒翻一頁。」
- 「檢查有沒有新版本，先不要安裝。」

**待核准提醒是選用功能。** `PermissionRequest` 掛鉤會標記等待授權的對話，不會代你核准或拒絕要求。Codex 會同時核對掛鉤定義和外掛檔案。即使命令沒有變更，更新外掛後仍可能需要再次確認。略過這一步仍可正常使用浮窗與對話控制。

若使用 Microsoft Store 版 Codex，可在外掛資料夾執行 `.\FollowCodex.ps1`，為目前使用者新增啟動排程。移動或移除前，請先執行 `.\FollowCodex.ps1 -Disable`。

## 從原始碼建置

在 Windows x64 上，從儲存庫根目錄開啟 PowerShell 並執行以下指令。建置使用 .NET Framework 編譯器，僅測試需要 Python 3。

```powershell
.\plugins\codex-pulse\Build.ps1
.\plugins\codex-pulse\CodexPulse.exe
```

**測試**

```powershell
python .\plugins\codex-pulse\tests\run_feed_tests.py
```

## 授權條款

[MIT](LICENSE) © 2026 Janka55
