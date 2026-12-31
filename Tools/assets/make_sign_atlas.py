#!/usr/bin/env python3
"""Road sign lettering: one picture with every place name (Malayalam over English), arrows and figures, white on the green of a state
highway board.

    python3 Tools/assets/make_sign_atlas.py            # needs Pillow with raqm (Malayalam letters join and stack) and the two Noto fonts,
    fetched below

Reads WorldData/kunnimanikkavu/world.json (names of our own), writes Game/Assets/_Project/Art/Signs/T_Sign_Names.png and SignNames.json
(where each name
is in the picture). Run it again when the world gets new places. Fonts: Noto Sans and Noto Sans Malayalam, SIL Open Font License 1.1.
"""

import json
import os
import subprocess
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = subprocess.check_output(["git", "-C", os.path.dirname(os.path.abspath(__file__)), "rev-parse", "--show-toplevel"], text=True).strip()
FONTS, OUT = "/tmp/fonts", f"{ROOT}/Game/Assets/_Project/Art/Signs"
URL = "https://raw.githubusercontent.com/google/fonts/main/ofl/"
FILES = {
    "NotoSansMalayalam-VF.ttf": "notosansmalayalam/NotoSansMalayalam%5Bwdth,wght%5D.ttf",
    "NotoSans-VF.ttf": "notosans/NotoSans%5Bwdth,wght%5D.ttf",
}
SIZE, NAME, CELL, GREEN, WHITE = 4096, (400, 80), (88, 88), (0, 84, 52), (244, 246, 240)


def font(file, size, weight):
    path = f"{FONTS}/{file}"
    if not os.path.exists(path):
        os.makedirs(FONTS, exist_ok=True)
        subprocess.check_call(["curl", "-fsSL", "-o", path, URL + FILES[file]])
    f = ImageFont.truetype(path, size, layout_engine=ImageFont.Layout.RAQM)
    f.set_variation_by_axes([weight, 100] if (f.get_variation_axes()[0]["maximum"] or 0) > 200 else [100, weight])
    return f


def write(d, text, box, file, size, weight, language=None):
    """As large as it fits, centred in height, from the left."""
    while True:
        f = font(file, size, weight)
        x0, y0, x1, y1 = d.textbbox((0, 0), text, font=f, language=language)
        if x1 - x0 <= box[2] - box[0] and y1 - y0 <= box[3] - box[1]:
            break
        size -= 1
    d.text((box[0] - x0, (box[1] + box[3]) / 2 - (y0 + y1) / 2), text, font=f, fill=WHITE, language=language)


def main():
    world = json.loads(Path(f"{ROOT}/WorldData/kunnimanikkavu/world.json").read_text(encoding="utf-8"))
    best = {}
    for p in world["places"]:
        if p["kind"] in ("town", "village", "hamlet") and p["ml"] and "colony" not in p["name"].lower():
            best.setdefault(p["name"], p["ml"])
    im = Image.new("RGB", (SIZE, SIZE), GREEN)
    d = ImageDraw.Draw(im)
    entries = []
    w, h = NAME
    across = SIZE // w
    for i, name in enumerate(sorted(best)):
        x, y = i % across * w, i // across * h
        write(d, best[name], (x + 8, y + 4, x + w - 8, y + 43), "NotoSansMalayalam-VF.ttf", 38, 700, "ml")
        write(d, name, (x + 8, y + 47, x + w - 8, y + 76), "NotoSans-VF.ttf", 31, 600)
        entries.append({"name": name, "x": x, "y": y, "w": w, "h": h})
    top = (len(best) + across - 1) // across * h
    assert top + 2 * 88 <= SIZE, "the names no longer fit: make the picture larger"
    c = CELL[0]
    for k, (name, points) in enumerate(
        {
            "left": [(8, 44), (40, 14), (40, 33), (80, 33), (80, 55), (40, 55), (40, 74)],
            "right": [(80, 44), (48, 14), (48, 33), (8, 33), (8, 55), (48, 55), (48, 74)],
            "ahead": [(44, 8), (74, 40), (55, 40), (55, 80), (33, 80), (33, 40), (14, 40)],
        }.items()
    ):
        big = Image.new("RGB", (c * 4, c * 4), GREEN)
        ImageDraw.Draw(big).polygon([(px * 4, py * 4) for px, py in points], fill=WHITE)
        im.paste(big.resize((c, c), Image.Resampling.LANCZOS), (k * c, top))
        entries.append({"name": "#" + name, "x": k * c, "y": top, "w": c, "h": c})
    for k, figure in enumerate("0123456789."):
        x, y = k * 44, top + c
        fw = 20 if figure == "." else 44
        f = font("NotoSans-VF.ttf", 60, 600)
        box = d.textbbox((0, 0), figure, font=f)
        base = d.textbbox((0, 0), "0", font=f)
        d.text((x + fw / 2 - (box[0] + box[2]) / 2, y + 44 - (base[1] + base[3]) / 2), figure, font=f, fill=WHITE)
        entries.append({"name": "#" + figure, "x": x, "y": y, "w": fw, "h": c})
    d.rectangle((SIZE - 64, SIZE - 64, SIZE, SIZE), fill=WHITE)
    d.rectangle((SIZE - 256, SIZE - 64, SIZE - 192, SIZE), fill=(120, 123, 124))
    entries += [
        {"name": "#grey", "x": SIZE - 240, "y": SIZE - 48, "w": 32, "h": 32},
        {"name": "#white", "x": SIZE - 48, "y": SIZE - 48, "w": 32, "h": 32},
        {"name": "#green", "x": SIZE - 144, "y": SIZE - 48, "w": 32, "h": 32},
    ]
    os.makedirs(OUT, exist_ok=True)
    im.save(f"{OUT}/T_Sign_Names.png")
    Path(f"{OUT}/SignNames.json").write_text(json.dumps({"size": SIZE, "entries": entries}, ensure_ascii=False, indent=0), encoding="utf-8")
    print(len(best), "names, used to row", top + 2 * c)


if __name__ == "__main__":
    main()
