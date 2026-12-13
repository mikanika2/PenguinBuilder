from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[2]
required = [
    "Assets/Scripts/PenguinBuilderGame.cs",
    "Assets/Scripts/PenguinBuilderWorldSystems.cs",
    "Assets/Scenes/Main.unity",
    "Assets/Scenes/Main.unity.meta",
    "Packages/manifest.json",
    "ProjectSettings/ProjectVersion.txt",
    "ProjectSettings/ProjectSettings.asset",
]
errors = []
for item in required:
    if not (ROOT / item).is_file():
        errors.append(f"Missing required project file: {item}")

for path in (ROOT / "Assets/Scripts").glob("*.cs"):
    source = path.read_text(encoding="utf-8")
    # Remove comments and string/character literals before checking delimiters.
    clean = re.sub(r'//[^\\n]*|/\\*[\\s\\S]*?\\*/|@?"(?:""|\\\\.|[^"\\\\])*"|\\'(?:\\\\.|[^\\'\\\\])*\\'', " ", source)
    for left, right, label in [("{", "}", "braces"), ("(", ")", "parentheses"), ("[", "]", "brackets")]:
        depth = 0
        for char in clean:
            if char == left:
                depth += 1
            elif char == right:
                depth -= 1
            if depth < 0:
                errors.append(f"{path.relative_to(ROOT)}: unmatched closing {label}")
                break
        if depth > 0:
            errors.append(f"{path.relative_to(ROOT)}: unclosed {label} ({depth})")
    if "PrimitiveType.Cone" in source:
        errors.append(f"{path.relative_to(ROOT)}: unsupported Unity PrimitiveType.Cone")
    if "namespace PenguinBuilder" not in source:
        errors.append(f"{path.relative_to(ROOT)}: expected PenguinBuilder namespace")

if errors:
    print("\\n".join(errors))
    sys.exit(1)

print("Project structure and C# delimiter checks passed.")
print("Note: this is a static check, not a Unity compilation.")
