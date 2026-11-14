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

# Every player-facing source literal and authored document has an English entry.
catalogue=json.loads((root / "Assets/_Game/Resources/Localization/English.json").read_text())["entries"]
translations={entry["source"]:entry["english"] for entry in catalogue}
assert len(translations)==len(catalogue), "Duplicate translation source"
for source,english in translations.items():
    assert english.strip(), f"Empty translation: {source}"
    assert not re.search("[А-Яа-яЁё]",english), f"Russian text in English translation: {source}"
for path in (root / "Assets/_Game/Scripts/Runtime").rglob("*.cs"):
    if path.stem.endswith("Checks") or path.stem.startswith("Development"):
        continue
    for match in re.finditer(r'"(?:[^"\\]|\\.)*"',path.read_text()):
        if not re.search("[А-Яа-яЁё]",match.group()):
            continue
        value=json.loads(match.group())
        if not re.search("[А-Яа-яЁё]",value):
            continue
        if value in {"Русский","ПУ-0","Лишний сигнал/Station settings"}:
            continue
        assert value in translations, f"Missing translation in {path.name}: {value}"
for name,section in [("IntroScript","beats"),("ExpeditionDossiers","people")]:
    document=json.loads((root / f"Assets/_Game/Resources/Settings/{name}.json").read_text())
    for entry in document[section]:
        for value in entry.values():
            if isinstance(value,str) and re.search("[А-Яа-яЁё]",value):
                assert value in translations, f"Missing translation in {name}: {value}"
print(f"PASS: {len(translations)} English translations; UI, room literals, intro and dossiers covered")

# The optional notebook export has a strict ciphertext-only schema. Author packs stay external.
import base64
notebook=json.loads((root / "Assets/_Game/Resources/Settings/SecretNotebook.json").read_text())
assert set(notebook)=={"version","pages","sealedK5"} and notebook["version"]==1
assert len(notebook["pages"])==4
for index,page in enumerate(notebook["pages"],1):
    assert set(page)=={"id","ciphertext","proofHash"}, "Unexpected notebook field: keep author data outside Git"
    assert page["id"]==f"K{index}" and len(page["ciphertext"])>100
    assert re.fullmatch("[0-9a-f]{64}",page["proofHash"]), "Invalid random proof-code verifier"
envelope=notebook["sealedK5"]
assert set(envelope)=={"iv","ciphertext","mac"}
iv,ciphertext,mac=[base64.b64decode(envelope[field],validate=True) for field in ("iv","ciphertext","mac")]
assert len(iv)==16 and len(ciphertext)>0 and len(ciphertext)%16==0 and len(mac)==32
print("PASS: ciphertext-only notebook export and sealed fifth-record structure")
