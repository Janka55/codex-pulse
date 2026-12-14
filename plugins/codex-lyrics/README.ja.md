# Codex Lyrics · 使い方

[English](README.md) · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · **日本語** · [한국어](README.ko.md) · [Русский](README.ru.md)

ZIP の言語はプラグイン一覧の説明とプロンプト例に適用されます。どの版でも同じ6言語を選べます。

## インストールと操作

Windows 用 ZIP を常用するフォルダーに展開します。ソースから使う場合は、このフォルダーで先に `.\Build.ps1` を実行します。`CodexLyrics.exe` を直接起動するか、`.agents` と `plugins` があるフォルダーで PowerShell を開き、以下を実行します。

```powershell
codex plugin marketplace add .
codex plugin add codex-lyrics@lyrics-local
```

Codex の新しいチャットで Codex Lyrics を選び、次のように依頼できます。

- Codex のチャットをフロート表示して
- 同時に表示するチャットを最大 3 件にして
- 表示言語を Codex に合わせて

## 表示と設定

- 行をクリックすると、Codex のリンクを使ってチャットを開きます。ポインターを置くと自動切り替えが止まります。ホイールを回すと現在の項目の出力、パス、差分を確認できます。過去の項目は表示しません。
- 中央をドラッグして移動し、両端で幅を調整します（320～640、初期値 480）。右クリックで表示件数（1～99、初期値 1）、切替間隔（1～3600 秒、初期値 8）、不透明度（30～100%、5%刻み、初期値 70%）を変更できます。画面に収まらないチャットは次のページに表示されます。
- 初期設定では Codex の言語とテーマに従います。言語が未設定の場合は Windows の言語を確認し、未対応なら英語を使います。会話の原文は変わりません。初期設定に戻す項目をもう一度押すと位置や幅もリセットされます。メニューを閉じると取り消せます。

## 状態と通知

再接続時には該当のページに移り、赤いアイコンが点滅します。記録があれば試行回数も表示します。Codex の再試行イベントだけを参照し、ネットワークの疎通確認は行いません。個別のツールのエラーは切断として扱いません。

承認待ち、返信待ち、保留中、エラーのチャットを優先します。4 分間更新がない場合は確認を促します。完了したチャットは未読の間だけ表示し、既読の管理は Codex に任せます。12 秒間動きがないと自動で隠れます。手動で隠した場合は通知領域から戻してください。

実行中は経過時間、その他は現地時刻を HH:mm で表示します。完了までの所要時間は記録がある場合に限ります。コンテキストの圧縮を含め、最新の動作だけを表示します。本文は生成後に表示されることがあります。思考中は状態だけを表示し、赤と緑の数字には実際のファイル差分を使います。

## プライバシーと互換性

ローカルの Codex データを読み取ります。モデルの呼び出しやチャットの送信は行いません。コマンドやパス、出力に機密情報が含まれる場合があります。内容を隠すと詳細も消えますが、タイトルは残ります。タイトルも隠すには通知領域に最小化してください。

任意の PermissionRequest フックは現在のターンの要求時刻だけを記録し、承認や拒否は行いません。利用前に Codex でフックを確認してください。アカウントを変更する場合は終了し、切り替え先のチャットから起動し直します。

## コマンドと削除

以下はプラグインのフォルダーで個別に実行します。起動中の場合は既存のウィンドウを操作します。

```powershell
.\CodexLyrics.exe --show
.\CodexLyrics.exe --rows 3
.\CodexLyrics.exe --language ja
.\CodexLyrics.exe --language auto
.\CodexLyrics.exe --next
.\CodexLyrics.exe --hide
.\CodexLyrics.exe --exit
```

Microsoft Store 版では `.\FollowCodex.ps1` がユーザー用の起動タスクを作成します。移動や削除の前に `.\FollowCodex.ps1 -Disable` を実行してください。終了後、プラグインを登録した場合に限り次を実行します。2 行目は専用のローカルマーケットプレイスを削除します。

```powershell
codex plugin remove codex-lyrics@lyrics-local
codex plugin marketplace remove lyrics-local
```

## 技術情報

Codex の更新でデータ形式が変わる場合があります。データベースの変更を監視し、実行中は約 0.5 秒、待機中は約 3 秒ごとに再確認します。読み取りの上限は 1 件あたり 8 MiB です。参照先と設定は以下のとおりです。

- `CODEX_HOME` → `%USERPROFILE%\.codex`
- `config.toml` → `desktop.localeOverride`
- `state_*.sqlite`, `thread_history_*.sqlite`, `logs_*.sqlite`
- `thread_turns.duration_ms`
- `%LOCALAPPDATA%\CodexLyrics`

```powershell
.\Build.ps1
python .\tests\run_feed_tests.py
```
