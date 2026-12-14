# Codex Lyrics

**English** · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Русский](README.ru.md)

Keep an eye on Codex without switching windows. This small, always-on-top overlay for Windows shows the latest activity from each chat and flags connection retries, blocked tasks, and requests for approval.

**[Download for Windows x64](https://github.com/Janka55/codex-lyrics/releases/latest/download/CodexLyrics-Windows-x64.zip)** · [All releases](https://github.com/Janka55/codex-lyrics/releases) · [User guide](plugins/codex-lyrics/README.md) · [MIT](LICENSE)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark.png">
  <img src="docs/screenshots/en-light.png" alt="Codex Lyrics showing file changes, a retry, a completed task, and the right-click menu" width="841">
</picture>

[Light](docs/screenshots/en-light.png) · [Dark](docs/screenshots/en-dark.png)

## Get started

The ZIP language sets the marketplace listing and starter prompts. All packages include the same six-language overlay.

1. Open the Codex desktop app on Windows 10 or 11 (x64), sign in, and start a chat.
2. Download **CodexLyrics-Windows-x64.zip** from Releases and extract the whole folder. Open `CodexLyrics` and run `plugins/codex-lyrics/CodexLyrics.exe`. The executable is unsigned. The source archives require a build.
3. The overlay shows one chat by default. It hides after 12 idle seconds. Start a task or click the waveform icon in the system tray to bring it back.

## Using the overlay

- Click a row to open its chat. Hover to pause rotation and use the wheel to read the current message, command output, or patch.
- Drag the middle to move the overlay or either edge to resize it. Right-click to set the row limit, rotation interval, opacity, language, and theme.
- Active text shimmers. Green and red counts come from file edits. A red connection icon flashes during retries. Finished chats appear while unread.

> **Before sharing your screen**
>
> Messages, paths, commands, and output can contain secrets. **Hide chat content** keeps titles visible. Minimize to the tray to hide everything.

## How it works

This independent project reads local Codex history and status logs in read-only mode. It makes no model calls and uploads no chats. Messages may appear only after Codex saves them. Updates to the desktop app can change the data format.

## Optional integration

The overlay runs on its own. To control it from Codex, run these commands in the extracted folder containing `.agents` and `plugins`. Keep that folder in place.

```powershell
codex plugin marketplace add .
codex plugin add codex-lyrics@lyrics-local
```

For the Microsoft Store version of Codex, run `.\FollowCodex.ps1` in the plugin folder to add a per-user launch task. Run `.\FollowCodex.ps1 -Disable` before moving or removing it.

## Build from source

From the repository root, run the following in PowerShell on Windows x64. The build uses the .NET Framework compiler. Only the test suite requires Python 3.

```powershell
.\plugins\codex-lyrics\Build.ps1
.\plugins\codex-lyrics\CodexLyrics.exe
```

**Tests**

```powershell
python .\plugins\codex-lyrics\tests\run_feed_tests.py
```

## License

[MIT](LICENSE) © 2026 Janka55
