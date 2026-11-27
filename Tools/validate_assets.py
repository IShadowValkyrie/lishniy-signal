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
        data = path.read_bytes()
        # Unity's generated LightingData is binary even with ForceText enabled.
        # Its GUID/meta is checked above; Unity validates binary references on build.
        if path.name == "LightingData.asset" and not data.startswith(b"%YAML"):
            assert len(data) > 20, f"Empty lighting data: {path}"
            continue
        for guid in re.findall(r"guid: ([a-f0-9]{32})", data.decode("utf-8")):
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

# Investigation dialogue is authored data and must have full localization and stable keys.
mimic=json.loads((root / "Assets/_Game/Resources/Settings/MimicScript.json").read_text())
assert mimic["version"]==1 and len(mimic["lines"])>100
line_ids=set()
for line in mimic["lines"]:
    assert set(line)=={"id","speaker","text"} and line["id"] not in line_ids
    line_ids.add(line["id"])
    assert -1<=line["speaker"]<=6 and line["text"] in translations
    assert set(re.findall(r"\{([^{}]+)\}",line["text"]))<= {"H","M","C","W","Hsite","Msite","minutes","Cname","Wname","A","B"}
for identity in range(3):
    for group in ["open0","open1","open2","open3","history","objects","memory","meetTrue","meetMimic","secondTrue","secondMimic","medical"]:
        assert f"c{identity}.{group}.0" in line_ids
print(f"PASS: {len(line_ids)} localized investigation lines, three cases and both first meetings")

beresta=json.loads((root / "Assets/_Game/Resources/Settings/BerestaScript.json").read_text())
assert beresta["version"]==1
beresta_ids=set()
for line in beresta["lines"]:
    assert set(line)=={"id","speaker","text"} and line["id"] not in beresta_ids
    beresta_ids.add(line["id"])
    assert -1<=line["speaker"]<=7 and line["text"] in translations
check_ids=set()
for check in beresta["checks"]:
    assert set(check)=={"id","menu","minutes","label"} and check["id"] not in check_ids
    check_ids.add(check["id"])
    assert check["menu"] in {"route","post","lab","station","internal"} and 0<=check["minutes"]<=180
    assert check["label"] in translations
    if check["menu"]!="internal":
        assert check["id"]+".0" in beresta_ids or all(
            case+"."+check["id"]+".0" in beresta_ids for case in ("scientist","agent")
        ), f'No dialogue for: {check["id"]}'
for cause in ("Rescue","Agent","Archive","Cold","Breach","Shared","Quarantine","Handover"):
    assert all(f"ending{cause}.{index}" in beresta_ids for index in range(3)), cause
print(f"PASS: {len(beresta_ids)} localized Beresta lines, checks and eight three-frame endings")

assert "c1.match.0" in line_ids
for name in ["MimicGoodArrival","MimicGoodTea","MimicNeutralRooms","MimicNeutralWindow","MimicBadEntry","MimicBadOutside","MimicBadRadio"]:
    assert (root / f"Assets/_Game/Resources/Art/Endings/{name}.png").exists()
print("PASS: seven ending illustrations and the additional Owl evidence check")

# English puzzles have their own ciphertexts and sealed K5, never translated at display time.
english_notebook=json.loads((root / "Assets/_Game/Resources/Settings/SecretNotebookEnglish.json").read_text())
assert set(english_notebook)=={"version","pages","sealedK5"} and english_notebook["version"]==1
assert len(english_notebook["pages"])==4
for i,page in enumerate(english_notebook["pages"]):
    assert set(page)=={"id","language","ciphertext","proofHash"}
    assert page["id"]==f"K{i+1}" and page["language"]=="en"
    assert len(page["proofHash"])==64 and re.fullmatch("[0-9a-f]{64}",page["proofHash"])
    assert re.fullmatch("[A-Z0-9 \n]+",page["ciphertext"])
assert set(english_notebook["sealedK5"])=={"iv","ciphertext","mac"}
assert english_notebook["sealedK5"]!=json.loads((root / "Assets/_Game/Resources/Settings/SecretNotebook.json").read_text())["sealedK5"]
print("PASS: separate English ciphertext-only notebook and independent sealed fifth record")
