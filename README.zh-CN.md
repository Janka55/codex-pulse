# Codex Pulse

[English](README.md) · **简体中文** · [繁體中文](README.zh-TW.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Русский](README.ru.md)

把 Codex 放到后台，也能看到任务在做什么。这个 Windows 置顶浮窗逐条展示对话的最新动态，遇到断网重试、阻塞或等待审批时会提醒你。

**[下载 Windows x64 版](https://github.com/Janka55/codex-pulse/releases/latest/download/CodexPulse-Windows-x64-zh-CN.zip)** · [所有版本](https://github.com/Janka55/codex-pulse/releases) · [使用手册](plugins/codex-pulse/README.zh-CN.md) · [MIT](LICENSE)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/zh-CN-dark.png">
  <img src="docs/screenshots/zh-CN-light.png" alt="Codex Pulse 浮窗中的文件改动、断网重试、额度耗尽提醒、已完成任务和右键菜单" width="841">
</picture>

[浅色](docs/screenshots/zh-CN-light.png) · [深色](docs/screenshots/zh-CN-dark.png)

## 快速开始

安装包语言决定插件市场文案和推荐提示词。所有安装包都包含同一个支持六种语言的浮窗。

1. 在 Windows 10 或 11（x64）上打开 Codex 桌面端，登录并发起一次对话。
2. 从 Releases 下载 **CodexPulse-Windows-x64-zh-CN.zip** 并完整解压。进入 `CodexPulse` 目录，双击 `plugins/codex-pulse/CodexPulse.exe`。程序未签名，源码压缩包需要自行编译。
3. 默认同时最多显示 3 条对话，空闲时保持可见。如需自动收起，右键勾选「空闲时自动收起」，连续 12 秒没有待关注的对话时浮窗就会收起。

## 怎么用

- 悬停暂停轮播。单击一行，在 Codex 中打开对应对话查看详情。
- 拖动中间移动浮窗，拖动左右边缘调整宽度。右键可设置最多显示条数、轮播间隔、不透明度、语言和主题。
- 对话运行时，文字会循环扫光。红绿数字来自文件增删统计。断网重试时，红色连接图标会闪烁。已完成的对话只在未读时展示。

> **共享屏幕前**
>
> 正文、路径、命令和输出中可能含有敏感信息。开启**隐藏对话内容**后，标题仍然可见。如需完全隐藏，请收起到托盘。

## 工作原理

这是独立开发的工具。浮窗以只读方式访问本机 Codex 历史和状态日志，不调用模型，也不上传对话。正文可能要等到 Codex 写入后才出现，桌面端更新也可能改变数据格式。

## 可选联动

浮窗可以独立运行。若要在 Codex 对话中控制浮窗，请在解压后包含 `.agents` 和 `plugins` 的目录中执行以下命令，并保留该目录。

```powershell
codex plugin marketplace add .
codex plugin add codex-pulse@pulse-local
```

使用 Microsoft Store 版 Codex 时，可在插件目录运行 `.\FollowCodex.ps1`，为当前用户添加联动启动任务。移动或删除前，先执行 `.\FollowCodex.ps1 -Disable`。

## 从源码构建

在 Windows x64 上，从仓库根目录打开 PowerShell 并执行以下命令。编译使用 .NET Framework 自带的编译器，只有测试需要 Python 3。

```powershell
.\plugins\codex-pulse\Build.ps1
.\plugins\codex-pulse\CodexPulse.exe
```

**测试**

```powershell
python .\plugins\codex-pulse\tests\run_feed_tests.py
```

## 许可证

[MIT](LICENSE) © 2026 Janka55
