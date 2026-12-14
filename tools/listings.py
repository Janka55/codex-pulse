"""Render localized Codex install-time text. The program itself follows Codex."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PLUGIN = "plugins/codex-lyrics/"
LANGUAGES = ("en", "zh-CN", "zh-TW", "ja", "ko", "ru")
LISTINGS = json.loads(Path(__file__).with_name("listings.json").read_text(encoding="utf-8"))


def render(language):
    if tuple(LISTINGS) != LANGUAGES:
        raise ValueError("Expected six locales in display order")
    data = LISTINGS[language]
    prompts = data["defaultPrompt"]
    if (len(data["shortDescription"]) > 30 or len(prompts) != 3
            or any(not text.strip() for text in [*prompts, *(v for v in data.values() if isinstance(v, str))])):
        raise ValueError(f"Invalid listing for {language}")
    result = {}

    def read(path):
        item = json.loads((ROOT / path).read_text(encoding="utf-8"))
        result[path] = item
        return item

    market = read(".agents/plugins/marketplace.json")
    market["interface"]["displayName"] = data["marketplace"]
    read(PLUGIN + "hooks/hooks.json")["description"] = data["hook"]
    portable = read(PLUGIN + "plugin.json")
    compat = read(PLUGIN + ".codex-plugin/plugin.json")
    portable["description"] = compat["description"] = data["description"]
    ui = portable["extensions"]["com.openai"]["interface"]
    for key in ("displayName", "shortDescription", "longDescription", "defaultPrompt"):
        ui[key] = data[key]
    compat["interface"] = ui
    files = {path: json.dumps(obj, ensure_ascii=False, indent=2) + "\n" for path, obj in result.items()}

    def quote(value):
        return json.dumps(value, ensure_ascii=False)

    skill = PLUGIN + "skills/codex-lyrics/"
    files[skill + "agents/openai.yaml"] = (
        "interface:\n"
        f'  display_name: {quote(data["displayName"])}\n'
        f'  short_description: {quote(data["shortDescription"])}\n'
        f"  default_prompt: {quote(prompts[0])}\n"
        "policy:\n  allow_implicit_invocation: true\n"
    )
    path = skill + "SKILL.md"
    header, body = (ROOT / path).read_text(encoding="utf-8").split("\n---\n", 1)
    if not header.startswith("---\nname: codex-lyrics\n"):
        raise ValueError("Unexpected skill header")
    files[path] = f'---\nname: codex-lyrics\ndescription: {quote(data["description"])}\n---\n{body}'
    return files


if __name__ == "__main__":
    # Only regenerate the English defaults. Other languages are built in memory.
    for name, text in render("en").items():
        (ROOT / name).write_text(text, encoding="utf-8")
