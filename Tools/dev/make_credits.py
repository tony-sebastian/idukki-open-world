#!/usr/bin/env python3
"""Writes the game's credits page (UI/Menu/Credits.txt) from the records the project already keeps: docs/ATTRIBUTION.md for libraries and
data,
bird_sources.json for the bird recordists. Every licence that asks for a name (CC BY, ODbL, Copernicus) is named here.
Run it after adding anything to those files:  python3 Tools/dev/make_credits.py"""

import json
import os
import re
from pathlib import Path

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../..")
P = ROOT + "/Game/Assets/_Project/"
doc = Path(ROOT + "/docs/ATTRIBUTION.md").read_text(encoding="utf-8")


def plain(t):
    return re.sub(r"\s+", " ", re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", t).replace("`", "").replace("**", "")).strip()


# Who makes the game (the owner, 2027-01-01).
TEAM = [
    "Game Developer: Tony Sebastian",
    "3D Modeler and Animator: Caleb Thomas",
    "The land is invented; it looks like the hills of Kerala.",
]
out = ["# {game}", *TEAM, "", "# Map and land"]
head = doc[: doc.index("|")]
items = re.split(r"\n- ", head)[1:]
out += [p for p in (plain(i.split("\n\n")[0]) for i in items) if "/skills" not in p]
out += ["", "# Models, pictures, movement and sound"]
for row in re.findall(r"^\|(.+)\|\s*$", doc, re.M):
    c = [plain(x) for x in row.split("|")]
    if (
        len(c) < 5
        or set(c[0]) <= set("- :")
        or c[0].lower() in ("asset", "what")
        or (c[2].startswith("this project") and "kalhan" not in row and "MOSS" not in row)
    ):
        continue
    what = c[0] if len(c[0]) < 170 else re.sub(r" \([^)]*$", "", c[0][:165])
    out.append(f"{what}: {c[2]} ({c[3]})")
birds = {}
for b in json.loads(Path(P + "Audio/Nature/Birds/bird_sources.json").read_text(encoding="utf-8")):
    birds.setdefault((re.sub(r"^\(c\) |, (some|no) rights reserved.*$", "", b["recordist"]).strip(), b["licence"]), set()).add(b["species"])
out += ["", "# Birds recorded by"] + [f"{n} ({length}): {', '.join(sorted(s))}" for (n, length), s in sorted(birds.items())]
out += [
    "",
    "# Licences",
    "CC BY 4.0: creativecommons.org/licenses/by/4.0. CC0 1.0: creativecommons.org/publicdomain/zero/1.0. ODbL 1.0: "
    "opendatacommons.org/licenses/odbl/1-0. SIL OFL 1.1: openfontlicense.org.",
    "Recordings, pictures and movements were cut, cleaned, levelled or fitted to the game's characters.",
]
out = [re.sub("[\U0001f000-\U0001ffff\u2600-\u27bf\ufe0f\u200d]", "", line).strip() for line in out]
Path(P + "UI/Menu/Credits.txt").write_text("\n".join(out) + "\n", encoding="utf-8")
print(len(out), "lines,", len(birds), "bird recordists")
