---
name: codex-lyrics
description: "Show or hide the Codex Lyrics overlay on Windows, set the number of visible chats, and change the interface language."
---

# Codex Lyrics

Respond in the user's language. For questions about behavior or setup, explain the relevant steps without launching the overlay. For a control request, resolve `CodexLyrics.exe` two directories above the installed directory containing this SKILL.md. Use the absolute path and PowerShell `Start-Process`.

| Request | Arguments |
| --- | --- |
| Show the overlay with saved settings | `--show` |
| Set the maximum number of chats per page | `--rows N` with an integer from 1 to 99 |
| Follow the Codex language | `--language auto` |
| Set the language | `--language CODE` |
| Go to the next page | `--next` |
| Minimize to the tray | `--hide` |
| Quit | `--exit` |

Use only the listed arguments. Pass a validated number or language code as a separate argument. Never pass free-form user text. Show the window when requested and use hidden startup for background controls. The executable forwards commands to the running instance. Do not wait for the overlay to exit after launching. Verify with `Get-Process -Name CodexLyrics`, allowing a moment for shutdown when quitting. Report any specific launch error. There is no need to read chat contents.

## Language codes and examples

| Language | Code | Example |
| --- | --- | --- |
| English | `en` | Show my Codex chat overlay. |
| 简体中文 | `zh-CN` | 打开 Codex 对话浮窗 |
| 繁體中文 | `zh-TW` | 開啟 Codex 對話浮窗 |
| 日本語 | `ja` | Codex のチャットをフロート表示して |
| 한국어 | `ko` | Codex 대화 오버레이를 열어 줘 |
| Русский | `ru` | Покажи панель чатов Codex. |

The overlay shows one chat by default and rotates additional pages. Click a row to open the chat, drag to move, or right-click for settings. Completed chats appear while unread. Automatic hiding after 12 idle seconds ends when a new event arrives. If the user minimized the overlay manually, show it explicitly. For details, see the language links in the plugin's [guide](../../README.md).
