"""A fruit has its colour from one spot of the leaf sheet; through a spot between the leaves one would see through the fruit (P-0148)."""

import json
import re
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).parents[2]
LEAVES = ROOT / "Game/Assets/_Project/Art/Vegetation"


def test_the_spot_lies_on_a_leaf():
    named = re.search(r'spot=\("(\w+)", ([\d.]+), ([\d.]+)\)', (ROOT / "Tools/blender/tree_parts.py").read_text(encoding="utf-8"))
    assert named
    x, y, wide, high = json.loads((LEAVES / "Leaves_Idukki.json").read_text(encoding="utf-8"))[named[1]]
    with Image.open(LEAVES / "Textures/T_Leaves_Idukki_Albedo.png") as sheet:
        size = sheet.width
        u, v = (x + wide * float(named[2])) * size, (1 - y - high * float(named[3])) * size
        around = np.asarray(sheet.crop((int(u) - 20, int(v) - 20, int(u) + 20, int(v) + 20)))
    assert around[..., 3].min() > 250
