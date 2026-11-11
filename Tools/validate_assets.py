#!/usr/bin/env python3
"""Check Unity scene references, GUID uniqueness and core project assets."""
from pathlib import Path
import json
import re

root = Path(__file__).resolve().parents[1]
guids = {}
for meta in (root / "Assets").rglob("*.meta"):
    assert Path(str(meta)[:-5]).exists(), f"Orphan metadata: {meta}"
    match = re.search(r"^guid: ([a-f0-9]{32})$", meta.read_text(), re.M)
    assert match, f"Invalid metadata: {meta}"
    guid = match[1]
    assert guid not in guids, f"Duplicate GUID: {meta}, {guids.get(guid)}"
    guids[guid] = meta

for path in (root / "Assets").rglob("*"):
    if path.suffix == ".meta":
        continue
    assert Path(str(path) + ".meta").exists(), f"Missing metadata: {path}"
    if path.is_file() and path.suffix in {".unity", ".asset", ".prefab", ".mat"}:
        for guid in re.findall(r"guid: ([a-f0-9]{32})", path.read_text()):
            assert guid in {"0" * 32, "0000000000000000e000000000000000", "0000000000000000f000000000000000"} or guid in guids, f"Unresolved GUID {guid}: {path}"

scenes = root / "Assets/_Game/Scenes"
for name in ["Bootstrap", "Title", "Dispatch"]:
    path = scenes / (name + ".unity")
    assert path.exists(), f"Missing scene: {name}"
    assert path.read_text().startswith("%YAML 1.1"), f"Invalid scene header: {name}"
manifest = json.loads((root / "Packages/manifest.json").read_text())
assert "com.unity.modules.uielements" in manifest["dependencies"]
assert "6000.6.8f1" in (root / "ProjectSettings/ProjectVersion.txt").read_text()
assert (root / "Assets/_Game/Resources/Shaders/CRT.shader").exists()
assert (root / "Assets/_Game/Resources/Shaders/Atmosphere.shader").exists()
print(f"PASS: {len(guids)} unique asset GUIDs, scene references and project structure")
