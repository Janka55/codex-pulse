# Codex Pulse

[English](README.md) · **简体中文** · [繁體中文](README.zh-TW.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Русский](README.ru.md)

把 Codex 放到后台，也能看到任务在做什么。这个 Windows 置顶浮窗逐条展示对话的最新动态，遇到断网重试、阻塞或等待审批时会提醒你。

**[下载 Windows x64 版](https://github.com/Janka55/codex-pulse/releases/latest/download/CodexPulse-Windows-x64-zh-CN.zip)** · [官网](https://janka55.github.io/codex-pulse/?lang=zh-CN) · [所有版本](https://github.com/Janka55/codex-pulse/releases) · [使用手册](plugins/codex-pulse/README.zh-CN.md) · [MIT](LICENSE)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/zh-CN-dark.png">
  <img src="docs/screenshots/zh-CN-light.png" alt="Codex Pulse 浮窗显示文件增减、重连和额度提醒。右键菜单显示当前版本，GitHub 图标左侧的地球图标可打开官网。" width="841">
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
- 右键查看「当前版本」。Windows 发布版会在启动时检查 GitHub，有新版时，版本号右侧会出现「更新」。点击后，按钮会变成下载百分比和进度环。校验通过后浮窗自动重启，保留你的设置。

> **共享屏幕前**
>
> 正文、路径、命令和输出中可能含有敏感信息。开启**隐藏对话内容**后，标题仍然可见。如需完全隐藏，请收起到托盘。

## 工作原理

这是独立开发的工具。浮窗以只读方式访问本机 Codex 历史和状态日志，不调用模型，也不上传对话。正文可能要等到 Codex 写入后才出现，桌面端更新也可能改变数据格式。

## 在对话中控制浮窗

浮窗可以独立运行。若要在 Codex 对话中控制浮窗，请在解压后包含 `.agents` 和 `plugins` 的目录中执行以下命令，并保留该目录。

```powershell
codex plugin marketplace add .
codex plugin add codex-pulse@pulse-local
```

在新对话中选择 **@Codex Pulse**，技能会通过本地命令控制浮窗。可以试试这些说法。

- 「把浮窗宽度设为 420，移到右上角。」
- 「隐藏对话内容，每 10 秒翻一页。」
- 「检查有没有新版本，先不安装。」

**待审批提醒是可选的。** `PermissionRequest` 钩子用于标记正在等待授权的对话，不会代你批准或拒绝请求。Codex 会同时核对钩子定义和插件文件。即使钩子命令没变，更新插件后也可能需要重新确认。跳过这一步，浮窗和对话控制仍可正常使用。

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
