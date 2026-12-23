# Codex Pulse · User guide

**English** · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Русский](README.ru.md)

The ZIP language sets the marketplace listing and starter prompts. All packages include the same six-language overlay.

## Install and control

Extract the Windows ZIP to a permanent folder. If you cloned the repository, run `.\Build.ps1` here first. Start `CodexPulse.exe` manually or run the following commands in PowerShell from the folder containing `.agents` and `plugins`.

```powershell
codex plugin marketplace add .
codex plugin add codex-pulse@pulse-local
```

In a new Codex chat, select Codex Pulse and try one of these requests.

- Show my Codex chat overlay.
- Set the overlay width to 420 and move it to the top right.
- Check for Codex Pulse updates without installing.

## Window and settings

- Hover to pause rotation. Click a row to open the chat in Codex and see the full details.
- Drag the center to move the window or either side to resize it (320–640, default 480). Right-click to change the number of rows (1–99, default 3), page interval (1–3600 seconds, default 8), or opacity (30–100% in steps of 5, default 70%). Extra chats rotate in pages that fit your screen. The context menu and dropdowns stay at 95% opacity.
- Language and theme follow Codex until you select a value. If no language is set, the overlay checks Windows and falls back to English for unsupported languages. Chat text stays in the original language. Choose Restore defaults twice to reset preferences, including size and position. Closing the menu cancels the reset.

## Updates

The context menu always shows **Current version** for the running overlay. The GitHub icon under **Related links** opens the project. Packaged builds check GitHub once on launch without sending chat data. When a matching stable release is available, **Update** appears on the right. Click it to replace the button with a percentage and progress ring. At 100%, wait for verification and automatic restart.

Updates preserve your preferences. Keep the extracted folder intact. Source checkouts and older packages without an inventory require a manual upgrade. A local plugin installation also needs the Codex CLI. If verification fails or files are in use, close any tools using the folder and try again.

## Status and alerts

A retry brings the affected page forward. The red connection icon flashes and the counter appears when available. The overlay reads Codex retry events without probing the network. A tool error alone does not trigger a disconnect alert.

When Codex reports that the usage limit has been reached, the overlay switches to that page and flashes a red gauge. Open the chat to see the original error and any reset time. A rate limit alone does not trigger this alert.

Chats waiting for approval or input, blocked chats and errors appear before routine activity. Four minutes without an update triggers a check reminder. Only unread completions appear. Opening the chat lets Codex manage its read status. The overlay stays visible by default. Enable **Hide when idle** to hide it after 12 seconds with no chats to show. If you minimized it yourself, use the tray icon to restore it.

Running chats use relative time. Other rows show local time in HH:mm. Completed turns show elapsed time only when Codex records it. The overlay shows the latest event, including context compaction. Reply text can arrive after generation ends. Only the phase is shown while thinking. Green and red counts come from actual file changes.

## Privacy and compatibility

The overlay reads local Codex data and never calls a model or uploads chats. Commands, paths and output may contain secrets. Hide chat content leaves titles visible. Minimize the overlay before sharing a screen if titles are sensitive.

The optional PermissionRequest hook stores a timestamp marker for the current turn. It cannot approve or reject a request. Review the hook in Codex before enabling it.

Chats from different accounts and workspaces can appear together if they share the same local Codex data directory (`CODEX_HOME`). Switching accounts requires no restart.

## Command line and removal

Run these examples separately in the plugin folder. A second launch controls the running instance.

Select Codex Pulse in chat to control the running overlay through the local CLI. Ask to change menu settings, resize either edge, move to a corner or coordinates, shift by an offset, turn pages, open a visible row by number, visit GitHub or confirm a reset. Checking for updates and installing them are separate actions. Status returns settings without chat titles or messages. [CLI](skills/codex-pulse/SKILL.md)

```powershell
.\CodexPulse.exe --show
.\CodexPulse.exe --rows 3
.\CodexPulse.exe --language en
.\CodexPulse.exe --language auto
.\CodexPulse.exe --next
.\CodexPulse.exe --control status | ConvertFrom-Json
.\CodexPulse.exe --control width 420 | ConvertFrom-Json
.\CodexPulse.exe --control position top-right | ConvertFrom-Json
.\CodexPulse.exe --control check-update | ConvertFrom-Json
.\CodexPulse.exe --hide
.\CodexPulse.exe --exit
```

For the Microsoft Store app, `.\FollowCodex.ps1` creates a per-user scheduled task. Run `.\FollowCodex.ps1 -Disable` before moving the folder or uninstalling. Quit the overlay, then run the commands below only if you registered the plugin. The second command removes the dedicated local marketplace.

```powershell
codex plugin remove codex-pulse@pulse-local
codex plugin marketplace remove pulse-local
```

## Technical details

Codex can change its local data format. The observer watches database files and rechecks them about every 0.5 seconds while active or every 3 seconds when idle. It reads records up to 8 MiB. The table below lists its local inputs and settings.

- `CODEX_HOME` → `%USERPROFILE%\.codex`
- `config.toml` → `desktop.localeOverride`
- `state_*.sqlite`, `thread_history_*.sqlite`, `logs_*.sqlite`
- `thread_turns.duration_ms`
- `%LOCALAPPDATA%\CodexPulse`

```powershell
.\Build.ps1
python .\tests\run_feed_tests.py
```
