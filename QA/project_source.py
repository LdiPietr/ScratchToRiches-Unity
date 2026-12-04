"""Read the actual Unity ScriptableObject catalog and relocated partial C# files.
No generated JSON mirror; only Python's standard library is required.
"""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPT_ROOT = ROOT / "Assets" / "Scripts"
SKILLS_ROOT = ROOT / "Assets" / "Resources" / "Skills"

def read_script(relative):
    name = Path(relative).name
    matches = sorted(SCRIPT_ROOT.rglob(name))
    if len(matches) != 1:
        raise AssertionError(f"Expected one production script {name}, found {matches}")
    main = matches[0]
    parts = [main] + sorted(main.parent.glob(main.stem + ".*.cs"))
    return "\n".join(p.read_text(encoding="utf-8-sig") for p in parts)

def scalar(value):
    value = value.strip()
    if value.startswith('"') and value.endswith('"'):
        return json.loads(value)
    if value.startswith("'") and value.endswith("'"):
        return value[1:-1].replace("''", "'")
    return value

def load_skills():
    result = []
    fields = ("id", "maxLevel", "initialPrice", "prerequisites", "phase",
              "demoEligible", "chapter", "requiredFortunato", "requiredGold", "sortOrder")
    integers = set(fields) - {"id", "prerequisites", "phase", "demoEligible"}
    for path in sorted(SKILLS_ROOT.rglob("*.asset")):
        text = path.read_text(encoding="utf-8-sig")
        match = re.search(r"^  included: ([01])$", text, re.M)
        if not match:
            raise AssertionError(f"Missing included flag in {path}")
        if match[1] == "0":
            continue
        data = {}
        for field in fields:
            item = re.search(r"^    " + field + r": *(.*)$", text, re.M)
            if not item:
                raise AssertionError(f"Missing {field} in {path}")
            value = scalar(item[1])
            data[field] = int(value) if field in integers else bool(int(value)) if field == "demoEligible" else value
        if data["id"] != path.stem:
            raise AssertionError(f"Skill identity mismatch in {path}")
        result.append(data)
    return result
