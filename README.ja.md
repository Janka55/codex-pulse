# Codex Lyrics

[English](README.md) · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · **日本語** · [한국어](README.ko.md) · [Русский](README.ru.md)

Codex をバックグラウンドで動かしたまま、各チャットの進捗を確認できます。Windows の最前面に小さなウィンドウを表示し、接続の再試行、作業の停止、承認待ちを知らせます。

**[Windows x64 版をダウンロード](https://github.com/Janka55/codex-lyrics/releases/latest/download/CodexLyrics-Windows-x64-ja.zip)** · [リリース一覧](https://github.com/Janka55/codex-lyrics/releases) · [使い方](plugins/codex-lyrics/README.ja.md) · [MIT](LICENSE)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/ja-dark.png">
  <img src="docs/screenshots/ja-light.png" alt="ファイルの変更、再接続、完了したタスクと右クリックメニューを表示する Codex Lyrics" width="841">
</picture>

[ライト](docs/screenshots/ja-light.png) · [ダーク](docs/screenshots/ja-dark.png)

## 使い始める

ZIP の言語はプラグイン一覧の説明とプロンプト例に適用されます。どの版でも同じ6言語を選べます。

1. Windows 10 または 11（x64）で Codex デスクトップアプリにサインインし、チャットを開始します。
2. Releases から **CodexLyrics-Windows-x64-ja.zip** をダウンロードし、すべて展開します。`CodexLyrics` フォルダーを開き、`plugins/codex-lyrics/CodexLyrics.exe` を実行します。実行ファイルは未署名です。ソースコード版はビルドが必要です。
3. 初期設定では 1 件ずつ表示し、12 秒間動きがないと自動的に隠れます。新しいタスクを開始するか、通知領域の波形アイコンをクリックすると再表示できます。

## 基本操作

- 行をクリックすると該当のチャットが開きます。行にポインターを合わせると自動切り替えが止まり、ホイールで現在のメッセージ、コマンド出力、ファイルの差分を読めます。
- 中央をドラッグすると移動し、左右の端をドラッグすると幅を調整できます。右クリックで表示件数、切り替え間隔、不透明度、言語、テーマを変更できます。
- 実行中は文字の上を光が左から右へ流れます。緑と赤の数字はファイルの追加行数と削除行数です。再接続中は赤いアイコンが点滅します。完了したチャットは未読の間だけ表示されます。

> **画面を共有する前に**
>
> 本文、パス、コマンド、出力には機密情報が含まれることがあります。**会話の内容を隠す** を有効にしてもタイトルは残ります。すべて隠すには通知領域に最小化してください。

## 仕組み

個人開発のツールです。ローカルの Codex の履歴とステータスログを読み取り専用で参照します。モデルの呼び出しや会話のアップロードは行いません。本文の表示は保存後になる場合があります。アプリの更新でデータ形式が変わる可能性があります。

## 連携機能（任意）

単独で使用できます。Codex のチャットから操作する場合は、展開した `.agents` と `plugins` があるフォルダーで以下を実行し、そのフォルダーを残してください。

```powershell
codex plugin marketplace add .
codex plugin add codex-lyrics@lyrics-local
```

Microsoft Store 版の Codex と一緒に起動するには、プラグインのフォルダーで `.\FollowCodex.ps1` を実行し、現在のユーザー用のタスクを登録します。移動や削除の前に `.\FollowCodex.ps1 -Disable` を実行してください。

## ソースからビルド

Windows x64 で、リポジトリのルートから PowerShell で以下を実行します。.NET Framework のコンパイラを使います。Python 3 はテスト時のみ必要です。

```powershell
.\plugins\codex-lyrics\Build.ps1
.\plugins\codex-lyrics\CodexLyrics.exe
```

**テスト**

```powershell
python .\plugins\codex-lyrics\tests\run_feed_tests.py
```

## ライセンス

[MIT](LICENSE) © 2026 Janka55
