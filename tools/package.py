"""Build the English distribution and the five localized plugin listings."""
import hashlib
import json
import re
import subprocess
import zipfile

from listings import LANGUAGES, PLUGIN, ROOT, render

dist = ROOT / "dist"
names = subprocess.check_output(
    ["git", "ls-files", "-z", "--", "LICENSE", "README*.md", ".agents", "docs/screenshots", PLUGIN],
    cwd=ROOT,
).decode("utf-8").split("\0")
files = {name: ROOT / name for name in names if name}
required = {"LICENSE", *render("en")}
for language in LANGUAGES:
    guide = "README.md" if language == "en" else f"README.{language}.md"
    required.update([guide, PLUGIN + guide])
    for theme in ("light", "dark"):
        required.add(f"docs/screenshots/{language}-{theme}.png")
required.update(PLUGIN + item for item in (
    "Update.ps1", "assets/Octicons-LICENSE.txt", "src/Updates.cs", "src/Control.cs", "tests/UpdateTests.cs"
))
if not required.issubset(files):
    raise RuntimeError(f"Missing files: {required - files.keys()}")
files[PLUGIN + "CodexPulse.exe"] = dist / "CodexPulse.exe"
for name, source in files.items():
    if source.is_symlink() or not source.is_file():
        raise ValueError(name)
for path, expected in render("en").items():
    if files[path].read_text(encoding="utf-8") != expected:
        raise ValueError(f"Run python tools/listings.py to update {path}")

for base in ("", PLUGIN):
    for language in LANGUAGES:
        filename = "README.md" if language == "en" else f"README.{language}.md"
        doc = files[base + filename].read_text(encoding="utf-8")
        for path in re.findall(r"\]\(([^)]+)\)", doc):
            if not path.startswith("https://") and base + path not in files:
                raise ValueError(f"Missing link {path} in {base}{filename}")

checksums = []
for language in LANGUAGES:
    suffix = "" if language == "en" else "-" + language
    archive = dist / f"CodexPulse-Windows-x64{suffix}.zip"
    guide = "README.md" if language == "en" else f"README.{language}.md"
    if archive.name not in files[guide].read_text(encoding="utf-8"):
        raise ValueError(f"Missing download link for {language}")
    localized = render(language)
    payload = {name: localized[name].encode("utf-8") if name in localized else source.read_bytes()
               for name, source in files.items()}
    # Only intact release packages can replace themselves. Never overwrite a checkout.
    payload[PLUGIN + "release.json"] = json.dumps({
        "language": language,
        "version": json.loads(payload[PLUGIN + "plugin.json"])["version"],
        "files": {name: hashlib.sha256(data).hexdigest() for name, data in sorted(payload.items())},
    }, indent=2).encode("utf-8")
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as out:
        for name in sorted(payload):
            out.writestr("CodexPulse/" + name, payload[name])
    with zipfile.ZipFile(archive) as bundle:
        if bundle.testzip() or len(bundle.namelist()) != len(payload):
            raise RuntimeError("Archive verification failed")
        for name, content in payload.items():
            if bundle.read("CodexPulse/" + name) != content:
                raise RuntimeError(name)
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    checksums.append(f"{digest}  {archive.name}\n")
    print(archive.name, len(payload), "files", digest)
(dist / "SHA256SUMS.txt").write_text("".join(checksums), encoding="ascii")
notes = (ROOT / "tools/release.md").read_text(encoding="utf-8")
version = json.loads((ROOT / PLUGIN / "plugin.json").read_text(encoding="utf-8"))["version"]
changes = ROOT / "tools" / "releases" / f"v{version}.md"
if changes.is_file():
    notes = changes.read_text(encoding="utf-8").rstrip() + "\n\n" + notes
(dist / "release.md").write_text(notes.replace("{tag}", "v" + version), encoding="utf-8")
