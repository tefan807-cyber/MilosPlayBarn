#!/usr/bin/env python3
"""Check the source archive without opening Unity."""
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
RESOURCES = ASSETS / "Resources"
rows = json.loads((RESOURCES / "English.json").read_text(encoding="utf-8"))["text"]
keys = {row["key"] for row in rows}
assert len(rows) == len(keys), "Duplicate localisation key"
assert all(row["value"].strip() for row in rows), "Empty localisation text"

source = "\n".join(path.read_text(encoding="utf-8") for path in (ASSETS / "Scripts").rglob("*.cs"))
lookups = set(re.findall(r'Words\.(?:Get|Format)\("([a-zA-Z0-9_.]+)"', source))
lookups -= {"item.", "hide.", "archive.1.", "story.pickup."}
for item in ("Tape", "Fuse", "Doll", "Drawing", "Key"):
    lookups.update((f"item.{item}", f"where.1.{item}", f"beat.1.{item}", f"story.pickup.{item}"))
lookups.update(f"hide.{item}" for item in ("locker", "table", "curtain"))
lookups.update(f"archive.1.{index}" for index in range(3))
lookups.update(f"reel.comment.{index}" for index in range(3))
lookups.update(f"ending.{stage}.{result}.{line}"
               for stage in ("arcade", "office")
               for result in ("filed", "incomplete")
               for line in ("first", "second"))
for prefix in ("sign.", "memo.", "gate.", "cabinet.", "testimony.", "report.", "office.guide."):
    lookups.update(re.findall(r'"(' + re.escape(prefix) + r'[a-zA-Z0-9_.]+)"', source))
assert lookups <= keys, f"Missing text: {sorted(lookups - keys)}"

assets = [path for path in ASSETS.rglob("*") if not path.name.endswith(".meta")]
guids = set()
for asset in assets:
    meta = asset.with_name(asset.name + ".meta")
    assert meta.is_file(), f"Missing Unity metadata: {asset.relative_to(ROOT)}"
    identifier = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(), re.M)
    assert identifier, f"Invalid GUID in {meta.relative_to(ROOT)}"
    assert identifier[1] not in guids, f"Duplicate Unity GUID: {identifier[1]}"
    guids.add(identifier[1])

audio = {path.stem for path in (RESOURCES / "Audio").glob("*.ogg")}
expected = {"drawer", "door", "bar", "can", "plate", "pickup", "switch", "fabric",
            "stinger", "static", "roomtone", "showloop"}
expected.update(f"tell_{id}" for id in ("Barnaby", "Pip", "Hollow", "Milo"))
expected.update(f"foot_{kind}{foot}" for kind in ("Tile", "Carpet", "Steel", "Wood", "Glass")
                for foot in range(2))
assert expected == audio, f"Unexpected audio resource set: {sorted(expected ^ audio)}"
for clip in (RESOURCES / "Audio").glob("*.ogg"):
    assert clip.read_bytes()[:4] == b"OggS", f"Unreadable audio container: {clip.name}"

scene_guid = re.search(r"guid: ([0-9a-f]{32})", (ASSETS / "Scenes/PlayBarn.unity.meta").read_text())[1]
assert scene_guid in (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text()
print(f"Content checks passed for {len(keys)} text entries, {len(audio)} clips and {len(guids)} asset GUIDs.")
