# Codex Pulse

**English** · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Русский](README.ru.md)

Keep an eye on Codex without switching windows. This small, always-on-top overlay for Windows shows the latest activity from each chat and flags connection retries, blocked tasks, and requests for approval.

**[Download for Windows x64](https://github.com/Janka55/codex-pulse/releases/latest/download/CodexPulse-Windows-x64.zip)** · [Website](https://janka55.github.io/codex-pulse/) · [All releases](https://github.com/Janka55/codex-pulse/releases) · [User guide](plugins/codex-pulse/README.md) · [MIT](LICENSE)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark.png">
  <img src="docs/screenshots/en-light.png" alt="Codex Pulse showing file edits, retry and quota alerts, and the current version. In the context menu, the globe to the left of GitHub opens the project website." width="841">
</picture>

[Light](docs/screenshots/en-light.png) · [Dark](docs/screenshots/en-dark.png)

## Get started

The ZIP language sets the marketplace listing and starter prompts. All packages include the same six-language overlay.

1. Open the Codex desktop app on Windows 10 or 11 (x64), sign in, and start a chat.
2. Download **CodexPulse-Windows-x64.zip** from Releases and extract the whole folder. Open `CodexPulse` and run `plugins/codex-pulse/CodexPulse.exe`. The executable is unsigned. The source archives require a build.
3. The overlay shows up to three chats at a time and stays visible when idle by default. Right-click and select **Hide when idle** to hide it after 12 seconds with no chats to show.

## Using the overlay

- Hover to pause rotation. Click a row to open the chat in Codex and see the full details.
- Drag the middle to move the overlay or either edge to resize it. Right-click to set the row limit, rotation interval, opacity, language, and theme.
- Active text shimmers. Green and red counts come from file edits. A red connection icon flashes during retries. Finished chats appear while unread.
- Right-click to see **Current version**. The Windows release checks GitHub at startup. When a newer version is available, click **Update** beside the version number. The button shows download progress, then the overlay verifies the package and restarts with your settings.

> **Before sharing your screen**
>
> Messages, paths, commands, and output can contain secrets. **Hide chat content** keeps titles visible. Minimize to the tray to hide everything.

## How it works

This independent project reads local Codex history and status logs in read-only mode. It makes no model calls and uploads no chats. Messages may appear only after Codex saves them. Updates to the desktop app can change the data format.

## Control the overlay from chat

The overlay runs on its own. To control it from Codex, run these commands in the extracted folder containing `.agents` and `plugins`. Keep that folder in place.

```powershell
codex plugin marketplace add .
codex plugin add codex-pulse@pulse-local
```

In a new chat, select **@Codex Pulse**. The skill sends commands to the local overlay. Try any of these requests.

- “Set the width to 420 and move the overlay to the top right.”
- “Hide chat content and rotate every 10 seconds.”
- “Check for updates without installing anything.”

**Optional approval alerts.** The `PermissionRequest` hook marks a chat as waiting for approval. It cannot approve or deny requests. Codex checks both the hook definition and the installed plugin files. An update can trigger a new review even if the hook command stays the same. The overlay and chat controls work without it.

For the Microsoft Store version of Codex, run `.\FollowCodex.ps1` in the plugin folder to add a per-user launch task. Run `.\FollowCodex.ps1 -Disable` before moving or removing it.

## Build from source

From the repository root, run the following in PowerShell on Windows x64. The build uses the .NET Framework compiler. Only the test suite requires Python 3.

```powershell
.\plugins\codex-pulse\Build.ps1
.\plugins\codex-pulse\CodexPulse.exe
```

**Tests**

```powershell
python .\plugins\codex-pulse\tests\run_feed_tests.py
```

## License

[MIT](LICENSE) © 2026 Janka55
