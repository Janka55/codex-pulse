"""Build and run the CodexPulse C# integration tests on Windows. No pip packages."""
import argparse
import json
import os
from pathlib import Path
import sqlite3
import subprocess
from tempfile import TemporaryDirectory
import time
import uuid


HERE = Path(__file__).resolve().parent


def identity(n, turn=False):
    return str(uuid.UUID(int=(1000 if turn else 0) + n))


def fixture(folder, updated, *, segmented=False):
    folder.mkdir()
    now = int(time.time() * 1000)
    meta = sqlite3.connect(folder / "state_5.sqlite")
    hist = sqlite3.connect(folder / "thread_history_1.sqlite")
    meta.executescript("""
        CREATE TABLE threads (
            id TEXT PRIMARY KEY, name TEXT, title TEXT, preview TEXT,
            updated_at_ms INTEGER, archived INTEGER, source TEXT,
            thread_source TEXT, agent_nickname TEXT, agent_path TEXT,
            creator_account_id TEXT, creator_user_id TEXT
        );
        CREATE TABLE thread_read_receipts (thread_id TEXT PRIMARY KEY, first_unread_turn TEXT);
    """)
    hist.executescript("""
        CREATE TABLE thread_turns (
            thread_id TEXT, turn_id TEXT, rollout_ordinal INTEGER, status TEXT,
            started_at INTEGER, completed_at INTEGER, error_json TEXT
        );
        CREATE TABLE thread_items (
            thread_id TEXT, turn_id TEXT, rollout_ordinal INTEGER, item_type TEXT,
            item_json TEXT, created_at_ms INTEGER, started_at_ms INTEGER, completed_at_ms INTEGER
        );
    """)
    ordinals = {}
    stamps = {}

    def thread(n, status="inProgress", *, age=None, unread=False, archived=0,
               source="vscode", origin="user", nickname=None, agent_path="/root",
               account="acct", user="user", name="示例", title="标题", preview="预览"):
        stamp = now - (age if age is not None else 30 + n) * 1000
        key, turn = identity(n), identity(n, True)
        stamps[n] = stamp
        ordinals[n] = 10
        meta.execute("INSERT INTO threads VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
                     (key, name, title, preview, stamp, archived, source, origin,
                      nickname, agent_path, account, user))
        meta.execute("INSERT INTO thread_read_receipts VALUES (?,?)", (key, turn if unread else None))
        end = stamp // 1000 if status in ("completed", "failed", "interrupted") else None
        err = '{"error":{"message":"timeout from server"}}' if status == "failed" else None
        hist.execute("INSERT INTO thread_turns VALUES (?,?,?,?,?,?,?)",
                     (key, turn, 10, status, stamp // 1000 - 15, end, err))

    def item(n, kind, **fields):
        ordinals[n] += 1
        payload = json.dumps(dict(type=kind, **fields), ensure_ascii=False)
        stamp = stamps[n] - 1000 + ordinals[n]
        hist.execute("INSERT INTO thread_items VALUES (?,?,?,?,?,?,?,?)",
                     (identity(n), identity(n, True), ordinals[n], kind, payload, stamp, stamp, stamp))

    thread(1, name="**测试**\n登录", origin=None, agent_path=None)
    item(1, "userMessage", content=[{"type": "text", "text": "开始"}])
    item(1, "agentMessage", text="已定位\n**原因**")
    item(1, "commandExecution", command="pytest -q", status="inProgress",
         aggregatedOutput="one test passed")
    item(1, "functionCallOutput", text="internal-output")
    thread(2, "running", age=5, name="")
    item(2, "userMessage", content=[{"type": "text", "text": "核对截图"}, {"type": "localImage"}])
    thread(3, "completed", unread=not updated)
    item(3, "agentMessage", text="已完成")
    thread(4, "completed", unread=updated)
    thread(5, "failed")
    thread(6, "blocked")
    item(6, "agentMessage", text="缺少依赖")
    thread(7)
    item(7, "agentMessage", delivery="async", questions=[{"title": "选择主题"}])
    item(7, "webSearch", action={"type": "openPage"})
    if updated:
        item(7, "userMessage", content=[{"type": "text", "text": "深色"}])
        item(7, "fileChange", changes=[{"path": "theme.css"}])
    thread(8)
    item(8, "requestUserInput", questions=[{"question": "选择格式"}])
    item(8, "userMessage", content="PNG")
    thread(9, "interrupted", unread=True)
    thread(10)
    item(10, "approvalRequest", status="pending")
    thread(11, age=360)
    thread(12, "completed", age=172800, unread=True)
    thread(13, age=172800)
    thread(14, archived=1, unread=True)
    thread(15, source='{"subagent":{"other":"guardian"}}')
    thread(16, nickname="Agent")
    thread(17, agent_path="/root/child")
    thread(18, origin="automation")
    thread(19, user="other-user")
    thread(20, account="other-acct", age=1)
    thread(64, account=None, user=None)
    if updated:
        thread(65, account="new-acct", user="new-user", age=0)
        item(65, "agentMessage", text="新对话进展")
        thread(66, "completed", account="new-acct", user="new-user")
        thread(67, "completed", account="new-acct", user="new-user", unread=True)
        thread(68, account="new-acct", user="new-user", origin="subagent")
        thread(69, account="new-acct", user="new-user", archived=1)
    thread(21, "failed", age=172800)
    thread(22, "interrupted")
    thread(23, "failed", age=172800, unread=True)
    thread(24, "unknown")
    thread(25, "completed")
    hist.execute("INSERT INTO thread_turns VALUES (?,?,?,?,?,?,?)",
                 (identity(25), identity(999, True), 2, "failed", now // 1000 - 180, now // 1000 - 80, None))
    thread(26, name=None, title=None, preview=None)
    item(26, "imageView", path="internal-private", data="X" * 140000)
    thread(27, "waitingForUserInput")
    thread(28, "waitingForApproval")
    thread(29, "in_progress", name=None, title=None)
    item(29, "plan", text="1. 分析\n2. 修复")
    thread(30, "completed" if updated else "inProgress")
    item(30, "agentMessage", text="即将执行")
    thread(31)
    item(31, "agentMessage", text="执行后有新消息")
    thread(32)
    item(32, "agentMessage", text="过期授权")
    thread(33, "blocked")
    thread(34)
    item(34, "commandExecution", status="waitingForApproval", command="internal-command")
    thread(35)
    item(35, "agentMessage", delivery="async", questions=[{"title": "未答问题"}])
    item(35, "agentMessage", text="同时处理其他任务", questions=[])
    thread(36)
    item(36, "userInputRequest", question="已答", status="answered")
    thread(37, "completed", unread=True)
    item(37, "agentMessage", text="完成", questions=[{"title": "旧问题"}])
    item(37, "agentMessage", text="最终答复")
    thread(38)
    item(38, "agentMessage", text="准备校验文件")
    item(38, "mcpToolCall", server="example", tool="exec", status="completed",
         arguments={"title": "校验依赖版本", "code": "internal-command"},
         result={"content": [{"type": "text", "text": "internal-blob" + "x" * (180 * 1024)}]})
    thread(39)
    item(39, "agentMessage", text="准备更新")
    item(39, "mcpToolCall", server="example", tool="js", status="completed",
         arguments={"title": "检查更新列表", "code": "internal-code"})
    item(39, "reasoning", text="internal-reasoning", summary=["internal-summary"],
         content=["internal-content"])
    if updated:
        item(39, "agentMessage", text="已完成检查")
    thread(40)
    item(40, "agentMessage", text="正在准备")
    item(40, "commandExecution", status="failed", command="pytest -q",
         exitCode=1, aggregatedOutput="internal-output")
    if updated:
        item(40, "agentMessage", text="已改用备用方案")
    thread(41)
    item(41, "requestUserInput", status="answered" if updated else "pending",
         questions=[{"title": "选择目录"}])
    if updated:
        item(41, "agentMessage", text="继续处理目录")
    thread(42)
    item(42, "agentMessage", text="已读取清单")
    item(42, "futureUnknownEvent", text="internal-unknown", title="internal-title",
         content=[{"type": "text", "text": "internal-content"}])
    thread(43)
    item(43, "agentMessage", text="已保存草稿")
    item(43, "userMessage", content=[{"type": "text", "text": "使用新版模板"}])
    logs = sqlite3.connect(folder / "logs_2.sqlite")
    logs.execute("CREATE TABLE logs(thread_id TEXT, ts INTEGER, ts_nanos INTEGER, target TEXT, feedback_log_body TEXT)")

    def signal(n, target, marker, age=5, turn=None):
        ms = now - age * 1000
        body = f'run_turn{{turn.id="{identity(turn or n, True)}"}}:{marker} internal-log'
        logs.execute("INSERT INTO logs VALUES (?,?,?,?,?)",
                     (identity(n), ms // 1000, ms % 1000 * 1000000, target, body))

    for n in range(44, 50):
        thread(n)
        item(n, "agentMessage", text="准备工作")
    signal(44, "codex_core::compact_remote_v2::attempt", "run_auto_compact{reason=ContextLimit}")
    signal(45, "codex_api::sse::responses", "response.compaction.compacting")
    signal(46, "codex_api::sse::responses", "response.compaction.compacting", turn=44)
    signal(46, "feedback_tags", "run_auto_compact{")
    signal(46, "codex_core::session::turn", "auto_compact_scope_tokens=500")
    signal(46, "codex_api::sse::responses", "response.compaction.compacting", age=300)
    signal(47, "codex_core::session::world_state", "run_auto_compact{reason=ContextLimit}")
    signal(30, "codex_api::sse::responses", "response.compaction.compacting")
    item(48, "contextCompaction", summary="internal-summary")
    item(49, "contextCompaction", summary="internal-summary")
    hist.execute("UPDATE thread_items SET completed_at_ms=NULL WHERE thread_id=? AND item_type='contextCompaction'",
                 (identity(49),))
    if updated:
        item(44, "contextCompaction", summary="internal-summary")
        item(45, "agentMessage", text="继续工作")
        hist.execute("UPDATE thread_items SET completed_at_ms=? WHERE thread_id IN (?,?) AND rollout_ordinal=12",
                     (now - 1000, identity(44), identity(45)))
    for n in range(50, 56):
        thread(n, "failed" if n==53 else "inProgress")
        item(n,"agentMessage",text="核对格式")
    for i in range(3):
        item(50, "commandExecution", command="pytest", status="completed")
    item(50,"fileChange",changes=[{"path":"a.cs","kind":{"type":"update"},"diff":"@@ -1 +1 @@\n-a\n+b"}])
    item(50,"reasoning",text="internal-reasoning")
    for age,attempt in [(10,1),(7,2)]:
        signal(51,"codex_core::responses_retry",f"retrying response stream retries={attempt} max_retries=5 delay=200ms",age)
    signal(52,"codex_core::responses_retry","retrying response stream retries=1 max_retries=5",turn=51)
    signal(52,"codex_rmcp_client::streamable_http_retry","retrying response stream retries=1 max_retries=5")
    hist.execute("UPDATE thread_turns SET error_json=? WHERE thread_id=?",
                 (json.dumps({"codexErrorInfo":{"responseTooManyFailedAttempts":{}}}),identity(53)))
    item(54,"error",willRetry=True,error={"message":"internal-output"})
    signal(55,"codex_core::responses_retry","retrying 3/5 retries=3 max_retries=5",age=8)
    logs.execute("UPDATE logs SET feedback_log_body=replace(feedback_log_body,'\"','') WHERE thread_id=?", (identity(55),))
    if updated:
        for n in (51,54,55):
            item(n,"agentMessage",text="连接后继续")
            hist.execute("UPDATE thread_items SET started_at_ms=?,completed_at_ms=? WHERE thread_id=? AND rollout_ordinal=?",
                         (now-1000,now-500,identity(n),ordinals[n]))
    hist.execute("UPDATE thread_items SET completed_at_ms=NULL WHERE item_type='reasoning'")
    thread(56)
    item(56,"reasoning",text="internal-reasoning")
    signal(56,"codex_core::stream_events_utils",'Output item item_type="message"',age=4)
    signal(56,"codex_core::stream_events_utils",'Output item item_type="reasoning"',age=3,turn=55)
    if updated:
        signal(56,"codex_core::stream_events_utils","output_item_done",age=2)
        item(56,"agentMessage",text="正文第一行\n正文第二行")
        hist.execute("UPDATE thread_items SET completed_at_ms=? WHERE thread_id=? AND item_type='agentMessage'", (now-1000,identity(56)))
    thread(57)
    item(57,"agentMessage",text="修订后" if updated else "初稿")
    for n, error in [
        (58, {"codexErrorInfo":"usageLimitExceeded", "message":"You've hit your usage limit. Try again at 17:30."}),
        (59, {"codexErrorInfo":"rateLimitExceeded", "message":"Rate limit exceeded. Check your quota."}),
        (60, None),
    ]:
        thread(n, "failed")
        hist.execute("UPDATE thread_turns SET error_json=? WHERE thread_id=?",
                     (json.dumps(error) if error else None, identity(n)))
    item(60, "error", error={"code":"insufficient_quota"})
    thread(61)
    item(61, "streamError", willRetry=True, error={"type":"usage_limit_reached"})
    if updated:
        item(61, "agentMessage", text="继续处理")
    thread(62)
    item(62, "agentMessage", text="You've hit your usage limit")
    thread(63)
    item(63, "mcpToolCall", tool="demo", status="failed", error={"code":"insufficient_quota"})
    if segmented:
        # A long chat has one state row. Later turns and items can use the
        # second UUID from its rollout filename, while logs keep the first.
        meta.execute("ALTER TABLE threads ADD COLUMN rollout_path TEXT")

        def rollout(n, segment, suffix=".jsonl", owner=None):
            filename = f"rollout-2026-12-30T10-57-09-{identity(owner or n)}_{identity(segment)}{suffix}"
            meta.execute("UPDATE threads SET rollout_path=? WHERE id=?", ("sessions/" + filename, identity(n)))

        for n in (1, 7, 30, 37, 44, 51, 60):
            segment = 5000 + n
            rollout(n, segment, ".jsonl.zst" if n == 37 else ".jsonl")
            hist.execute("UPDATE thread_turns SET thread_id=?,rollout_ordinal=35457 WHERE thread_id=?",
                         (identity(segment), identity(n)))
            hist.execute("UPDATE thread_items SET thread_id=? WHERE thread_id=?", (identity(segment), identity(n)))
            if n != 37:
                hist.execute("INSERT INTO thread_turns VALUES (?,?,?,?,?,?,?)",
                             (identity(n), identity(8000 + n, True), 26030, "completed",
                              now // 1000 - 3600, now // 1000 - 3500, None))
        rollout(2, 5002)  # Rotation announced before any history is available.
        rollout(8, 5001, owner=1)  # The filename belongs to another chat.
        rollout(4, 14)  # Never borrow a real archived thread's history.
        rollout(36, 5036)
        hist.execute("INSERT INTO thread_turns VALUES (?,?,?,?,?,?,?)",
                     (identity(5036), identity(8036, True), 99999, "completed",
                      now // 1000 - 7200, now // 1000 - 7100, None))
    logs.commit()
    logs.close()
    if updated:
        item(43, "agentMessage", text="已切换模板")
        hist.execute("ALTER TABLE thread_turns ADD COLUMN duration_ms INTEGER")
        hist.execute("UPDATE thread_turns SET duration_ms = 138000 WHERE thread_id IN (?,?,?)",
                     (identity(4), identity(5), identity(9)))
        hist.execute("UPDATE thread_turns SET duration_ms = -1 WHERE thread_id = ?", (identity(12),))
    for conn in (meta, hist):
        conn.commit()
        conn.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--src", type=Path, help="Plugin source directory containing feed, preview and locale files")
    parser.add_argument("--live", action="store_true",
                        help="Read only the current Codex session. No message text is printed or saved.")
    args = parser.parse_args()
    src = args.src or HERE.parent / "src"
    if not args.src and not src.exists():
        src = HERE.parent.parent / "outputs" / "CodexPulse" / "plugins" / "codex-pulse" / "src"
    compiler = Path(os.environ["WINDIR"]) / "Microsoft.NET" / "Framework64" / "v4.0.30319" / "csc.exe"
    sources = ("Feed.cs", "Changes.cs", "Signals.cs", "Preview.cs", "PreviewActions.cs", "Loc.cs",
               "LocActions.cs", "LocInterface.cs", "LocPreview.cs", "Sqlite.cs")
    with TemporaryDirectory(prefix="pulse-feed-") as staging:
        root = Path(staging)
        exe = root / "FeedTests.exe"
        subprocess.run([str(compiler), "/nologo", "/langversion:5", "/platform:x64", "/codepage:65001",
                        "/r:System.Web.Extensions.dll", "/out:" + str(exe), str(HERE / "FeedTests.cs"),
                        *[str(src / name) for name in sources]], check=True)
        fixture(root / "fixture 测试", False)
        fixture(root / "next", True)
        fixture(root / "segments", False, segmented=True)
        return subprocess.run([str(exe), str(root), "live" if args.live else "fixtures"], timeout=30).returncode


if __name__ == "__main__":
    raise SystemExit(main())
