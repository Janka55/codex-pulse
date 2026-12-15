"""Exercise the real Windows CLI and overlay IPC with isolated preferences and no desktop interaction."""
import concurrent.futures
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import time
import uuid

plugin = Path(__file__).resolve().parents[1] / "plugins/codex-pulse"


def isolate(folder):
    shutil.copytree(plugin / "src", folder / "src")
    shutil.copytree(plugin / "assets", folder / "assets")
    shutil.copy(plugin / "Build.ps1", folder)
    path = folder / "src/Program.cs"
    text = path.read_text(encoding="utf-8")
    # A different session object namespace is required even on developer machines.
    for old, new in [
        ("CodexPulse_28B7167C_", "PulseTest_" + uuid.uuid4().hex + "_"),
        ('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexPulse")',
         "Release.Folder"),
        ("new Overlay(o,feed)", "new Overlay(o,null)"),
        ("app.MainWindow=win;", """app.MainWindow=win;
                    win.IsHitTestVisible=false;
                    ((FrameworkElement)win.Content).Opacity=0;
                    win.Accept(new List<Entry>{new Entry{Id="1",Title="TEST_SECRET"},new Entry{Id="2"}});"""),
    ]:
        assert text.count(old) == 1, old
        text = text.replace(old, new)
    path.write_text(text, encoding="utf-8")
    exe = folder / "Isolated.exe"
    subprocess.run(["powershell.exe", "-NoProfile", "-File", folder / "Build.ps1", "-Output", exe], check=True)
    return exe


def test(folder):
    exe = isolate(folder)
    env = dict(os.environ, CODEX_HOME=str(folder))

    def run(*args):
        return subprocess.run([exe, *args], capture_output=True, timeout=10, env=env)

    def query(command="status", error=None):
        result = run("--control", *command.split())
        assert b"TEST_SECRET" not in result.stdout
        data = json.loads(result.stdout)
        assert data["ok"] == (error is None) and data.get("error") == error, (command, data)
        assert result.returncode == int(error is not None), (command, result.returncode)
        return data

    def start():
        owner = subprocess.Popen([exe, "--show"], env=env)
        for _ in range(50):
            if b'"ok":true' in run("--control", "status").stdout:
                return owner
            time.sleep(0.1)
        owner.terminate()
        raise RuntimeError("Cannot contact the isolated overlay")

    query(error="not_running")
    owner = start()
    try:
        assert query()["visible"]
        assert query("rows 1")["pages"] == 2
        assert query("next")["page"] == 2
        assert query("previous")["page"] == 1
        assert query("rows 3")["pages"] == 1
        query("previous", "no_more_pages")
        query("open 3", "row_unavailable")
        for cmd in ["rows 100", "interval 0", "opacity 72", "width 641", "width 300", "width 450 other",
                    "theme pink", "hide-idle yes", "language zh", "position abc", "move 10", "status now",
                    "position 2147483647 1", "github example.com", "update;other"]:
            query(cmd, "invalid_arguments")
        query("reset", "confirmation_required")
        query("update v99.0.0", "check_version")
        query("check-update")
        for _ in range(20):
            state = query()["update"]
            if state != "checking":
                break
            time.sleep(0.1)
        assert state == "unsupported", state
        run("--hide")
        assert not query()["visible"]
        for cmd, key, value in [("language zh-CN", "language", "zh-CN"), ("theme dark", "theme", "dark"),
                                ("hide-content on", "hideContent", True), ("hide-idle on", "hideWhenIdle", True),
                                ("opacity 55", "opacity", 55), ("interval 12", "interval", 12), ("width 410", "width", 410)]:
            result = query(cmd)
            assert result[key] == value and not result["visible"], result
        for place in ("top-left", "top", "top-right", "left", "center", "right", "bottom-left", "bottom", "bottom-right"):
            query("position " + place)
        a = query("position center")
        b = query("width 390 left")
        assert abs(b["x"] - a["x"] - 20) < 1, (a, b)
        c = query("width 380 right")
        assert c["x"] == b["x"]
        d = query("move -10 5")
        assert abs(d["x"] - c["x"] + 10) < 1 and abs(d["y"] - c["y"] - 5) < 1, (c, d)
        assert query("position 99999 99999")["x"] != 99999
        pos = query("position 45 60")
        assert (pos["x"], pos["y"]) == (45, 60), pos
        with concurrent.futures.ThreadPoolExecutor(4) as pool:
            values = list(range(10, 22))
            assert list(pool.map(lambda i: query("interval " + str(i))["interval"], values)) == values
        run("--show")
        assert query()["visible"]
        before = query()
    finally:
        run("--exit")
        owner.wait(timeout=6)
    owner = start()
    try:
        after = query()
        for key in ("theme", "language", "hideContent", "hideWhenIdle", "opacity", "rows", "interval", "width", "x", "y"):
            assert before[key] == after[key], key
        defaults = query("reset confirm")
        assert defaults["width"] == 480 and defaults["opacity"] == 70 and defaults["theme"] == "auto"
        assert not defaults["hideContent"] and not defaults["hideWhenIdle"]
    finally:
        run("--exit")
        owner.wait(timeout=6)
    print("PASS: isolated control IPC, validation, concurrent requests, tray, geometry, persistence, reset")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory(prefix="pulse-control-") as tmp:
        test(Path(tmp))
