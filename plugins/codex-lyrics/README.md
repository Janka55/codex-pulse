# Codex Lyrics · User guide

**English** · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Русский](README.ru.md)

The ZIP language sets the marketplace listing and starter prompts. All packages include the same six-language overlay.

## Install and control

Extract the Windows ZIP to a permanent folder. If you cloned the repository, run `.\Build.ps1` here first. Start `CodexLyrics.exe` manually or run the following commands in PowerShell from the folder containing `.agents` and `plugins`.

```powershell
codex plugin marketplace add .
codex plugin add codex-lyrics@lyrics-local
```

In a new Codex chat, select Codex Lyrics and try one of these requests.

- Show my Codex chat overlay.
- Show up to three chats at a time.
- Match the overlay language to Codex.

## Window and settings

- Click a row to open the chat through the local Codex link handler. Hover to pause rotation, then scroll to read the current item. The tooltip can show command output, paths and patches. It has no history.
- Drag the center to move the window or either side to resize it (320–640, default 480). Right-click to change the number of rows (1–99, default 1), page interval (1–3600 seconds, default 8), or opacity (30–100% in steps of 5, default 70%). Extra chats rotate in pages that fit your screen.
- Language and theme follow Codex until you select a value. If no language is set, the overlay checks Windows and falls back to English for unsupported languages. Chat text stays in the original language. Choose Restore defaults twice to reset preferences, including size and position. Closing the menu cancels the reset.

## Status and alerts

A retry brings the affected page forward. The red connection icon flashes and the counter appears when available. The overlay reads Codex retry events without probing the network. A tool error alone does not trigger a disconnect alert.

Chats waiting for approval or input, blocked chats and errors appear before routine activity. Four minutes without an update triggers a check reminder. Only unread completions appear. Opening the chat lets Codex manage its read status. The overlay hides after 12 idle seconds. If you minimized it yourself, use the tray icon to restore it.

Running chats use relative time. Other rows show local time in HH:mm. Completed turns show elapsed time only when Codex records it. The overlay shows the latest event, including context compaction. Reply text can arrive after generation ends. Only the phase is shown while thinking. Green and red counts come from actual file changes.

## Privacy and compatibility

The overlay reads local Codex data and never calls a model or uploads chats. Commands, paths and output may contain secrets. Hide chat content also hides tooltip details but leaves titles visible. Minimize the overlay before sharing a screen if titles are sensitive.

The optional PermissionRequest hook stores a timestamp marker for the current turn. It cannot approve or reject a request. Review the hook in Codex before enabling it. When switching accounts, quit the overlay and reopen it from a chat in the target account.

## Command line and removal

Run these examples separately in the plugin folder. A second launch controls the running instance.

```powershell
.\CodexLyrics.exe --show
.\CodexLyrics.exe --rows 3
.\CodexLyrics.exe --language en
.\CodexLyrics.exe --language auto
.\CodexLyrics.exe --next
.\CodexLyrics.exe --hide
.\CodexLyrics.exe --exit
```

For the Microsoft Store app, `.\FollowCodex.ps1` creates a per-user scheduled task. Run `.\FollowCodex.ps1 -Disable` before moving the folder or uninstalling. Quit the overlay, then run the commands below only if you registered the plugin. The second command removes the dedicated local marketplace.

```powershell
codex plugin remove codex-lyrics@lyrics-local
codex plugin marketplace remove lyrics-local
```

## Technical details

Codex can change its local data format. The observer watches database files and rechecks them about every 0.5 seconds while active or every 3 seconds when idle. It reads records up to 8 MiB. The table below lists its local inputs and settings.

- `CODEX_HOME` → `%USERPROFILE%\.codex`
- `config.toml` → `desktop.localeOverride`
- `state_*.sqlite`, `thread_history_*.sqlite`, `logs_*.sqlite`
- `thread_turns.duration_ms`
- `%LOCALAPPDATA%\CodexLyrics`

```powershell
.\Build.ps1
python .\tests\run_feed_tests.py
```
