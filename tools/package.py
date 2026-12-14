"""Pack only tracked distribution files plus the freshly built Windows executable."""
import hashlib
import subprocess
import zipfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
dist = root / "dist"
archive = dist / "CodexLyrics-Windows-x64.zip"
paths = subprocess.check_output(
    ["git", "ls-files", "-z", "--", "LICENSE", "README*.md", ".agents", "docs/screenshots", "plugins/codex-lyrics"],
    cwd=root,
).decode("utf-8").split("\0")
files = {p: root / p for p in paths if p}
required = {"LICENSE", ".agents/plugins/marketplace.json", "plugins/codex-lyrics/.codex-plugin/plugin.json"}
for language in ("en", "zh-CN", "zh-TW", "ja", "ko", "ru"):
    required.add("README.md" if language == "en" else f"README.{language}.md")
    for theme in ("light", "dark"):
        required.add(f"docs/screenshots/{language}-{theme}.png")
if not required.issubset(files):
    raise RuntimeError(f"Missing files: {required - files.keys()}")
files["plugins/codex-lyrics/CodexLyrics.exe"] = dist / "CodexLyrics.exe"
with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as out:
    for name, source in sorted(files.items()):
        if source.is_symlink() or not source.is_file():
            raise ValueError(name)
        out.write(source, "CodexLyrics/" + name)
with zipfile.ZipFile(archive) as bundle:
    if bundle.testzip() or len(bundle.namelist()) != len(files):
        raise RuntimeError("Archive verification failed")
    for name, source in files.items():
        if bundle.read("CodexLyrics/" + name) != source.read_bytes():
            raise RuntimeError(name)
digest = hashlib.sha256(archive.read_bytes()).hexdigest()
(dist / "SHA256SUMS.txt").write_text(f"{digest}  {archive.name}\n", encoding="ascii")
print(archive.name, len(files), "files", digest)
