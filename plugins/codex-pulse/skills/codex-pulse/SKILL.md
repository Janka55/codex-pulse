---
name: codex-pulse
description: "Control Codex Pulse on Windows. Show, hide, move or resize the overlay, adjust settings, navigate chats, check for updates or install a release."
---

# Codex Pulse

Respond in the user's language. Explain capability and setup questions without launching the overlay or changing anything. For an action use the local Windows CLI. Avoid screen automation, direct preference edits and chat database access.

Resolve `CodexPulse.exe` two directories above the installed directory containing this SKILL.md. Use that absolute path as `$exe`. The listing's starter prompts are examples. Interpret the user's request and pass only the fixed tokens below as separate arguments. Never interpolate a shell command, file path, URL or free-form text from chat.

## Read and control the running overlay

In PowerShell, pipe the output to receive JSON even though this is a Windows GUI program.

```powershell
$state = & $exe --control status | ConvertFrom-Json
```

Use `Start-Process -FilePath $exe -ArgumentList '--show'` to launch or reveal the overlay. Use `--hide` to minimize or `--exit` to quit, with hidden startup for those two background controls. Do not wait on a new overlay process. Allow a moment and verify visibility with status or shutdown with Get-Process. If status returns `not_running`, report it for a status-only query. For requested changes, launch first if needed. Retry `not_ready` briefly during startup. Do not try another installation if it persists.

For every row below, append the indicated tokens after `--control`. Example: `& $exe --control position top-right | ConvertFrom-Json`. Run one command at a time. Check `ok` and the actual returned settings. Stop and explain errors. For a timeout, check status before considering another action. Never replay a relative move or page change blindly.

| Request | Tokens |
| --- | --- |
| Read running version, settings, position, page and update progress | `status` |
| Maximum chats per page | `rows N` (1–99) |
| Rotation in seconds | `interval N` (1–3600) |
| Opacity in percent | `opacity N` (30–100, multiple of 5) |
| Hide or reveal message bodies | `hide-content on` or `hide-content off` |
| Automatically hide when idle | `hide-idle on` or `hide-idle off` |
| Theme | `theme auto`, `theme light`, `theme dark` |
| Interface language | `language CODE`, including `auto` to follow Codex |
| Previous or next page | `previous` or `next` |
| Open a numbered chat on the current visible page | `open N` (one-based, only when the row is clear) |
| Open the project's fixed GitHub homepage | `github` |
| Set width, optionally moving just the left or right edge | `width N`, `width N left` or `width N right` (320–640) |
| Position on the current monitor | `position ANCHOR` |
| Set absolute window coordinates | `position X Y` |
| Move by horizontal and vertical offsets | `move DX DY` |
| Restore all defaults including position and width | `reset confirm` only after explicit confirmation of the reset |
| Check for a release without installing | `check-update` |
| Install the available release | `update TAG` only on explicit request to install |

Use decimal integers in logical pixels for geometry. Negative X moves left, negative Y moves up. Use one of `top-left`, `top`, `top-right`, `left`, `center`, `right`, `bottom-left`, `bottom`, `bottom-right`. Set row count and width before locating the window. Report the resulting coordinates if screen bounds changed the request. Visibility settings and content privacy are separate.

## Updates

Use status for the running version. A check does not authorize installation. For a check or installation, invoke `check-update` once and poll `status` while `update` is `checking`. If already downloading or verifying, monitor that operation. Distinguish `check_failed`, `unsupported` and `no_matching_update`. For installation use only the exact `availableVersion` returned with `available`, matching `^v[0-9]+[.][0-9]+[.][0-9]+$`. Respect any version the user specified.

After starting the update, read `percent` from status every few seconds. At 100% allow verification and automatic restart. The previous executable path may disappear. Resolve the new installed directory via `codex plugin list --json` for `codex-pulse@pulse-local`, then verify the running version against the requested tag. Report a failure, rollback or unverified result accurately. Do not start a second instance during the handoff or invoke the update script directly.

## Language codes and examples

| Language | Code | Example |
| --- | --- | --- |
| English | `en` | Show my Codex chat overlay. |
| 简体中文 | `zh-CN` | 打开 Codex 对话浮窗 |
| 繁體中文 | `zh-TW` | 開啟 Codex 對話浮窗 |
| 日本語 | `ja` | Codex のチャットをフロート表示して |
| 한국어 | `ko` | Codex 대화 오버레이를 열어 줘 |
| Русский | `ru` | Покажи панель чатов Codex. |

By default, the overlay shows up to three chats per page and stays visible when idle. Extra pages rotate automatically. Click a row to open the chat, drag to move, or right-click for settings. Completed chats appear while unread. If Hide when idle is enabled, the overlay hides after 12 seconds with no chats to show and reappears when a new event arrives. If the user minimized the overlay manually, show it explicitly. For details, see the language links in the plugin's [guide](../../README.md).
