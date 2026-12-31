#!/usr/bin/env python3
"""Painted name boards for shops: ordinary trade words in Malayalam and English, no real business and no brand. One picture, 4 x 8 boards.

    python3 Tools/assets/make_shop_boards.py        # Pillow with raqm; fonts (SIL OFL 1.1: Noto Sans Malayalam, Manjari, Chilanka, Baloo
    Chettan 2) are fetched to /tmp/fonts

Writes Game/Assets/_Project/Art/Signs/T_Sign_Shops.png. BuildingFactory puts one on each shop: row and column are chosen by the shop's seed.
"""

import os
import random
import subprocess

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = subprocess.check_output(["git", "-C", os.path.dirname(os.path.abspath(__file__)), "rev-parse", "--show-toplevel"], text=True).strip()
FONTS = "/tmp/fonts"
URL = {
    "NotoSansMalayalam-VF.ttf": "notosansmalayalam/NotoSansMalayalam%5Bwdth,wght%5D.ttf",
    "BalooChettan2.ttf": "baloochettan2/BalooChettan2%5Bwght%5D.ttf",
    "ManjariBold.ttf": "manjari/Manjari-Bold.ttf",
    "Chilanka.ttf": "chilanka/Chilanka-Regular.ttf",
}
W, H, COLUMNS, ROWS = 512, 128, 4, 8
TRADES = [
    ("ചായക്കട", "TEA SHOP"),
    ("ബേക്കറി", "BAKERY"),
    ("പലചരക്ക് കട", "PROVISION STORE"),
    ("സ്റ്റേഷനറി", "STATIONERY"),
    ("ബാർബർ ഷോപ്പ്", "BARBER SHOP"),
    ("തുണിക്കട", "TEXTILES"),
    ("ഹോട്ടൽ", "HOTEL & MEALS"),
    ("മെഡിക്കൽ സ്റ്റോർ", "MEDICALS"),
    ("ഏലയ്ക്ക വ്യാപാരം", "CARDAMOM TRADERS"),
    ("കുരുമുളക് · കാപ്പി", "PEPPER & COFFEE"),
    ("ഹാർഡ്‌വെയർ", "HARDWARE"),
    ("സ്റ്റുഡിയോ", "PHOTO STUDIO"),
    ("പച്ചക്കറി", "VEGETABLES & FRUITS"),
    ("മീൻ കട", "FISH STALL"),
    ("തയ്യൽക്കട", "TAILORS"),
    ("ചെരുപ്പുകട", "FOOTWEAR"),
    ("വായനശാല", "READING ROOM"),
    ("സൈക്കിൾ വർക്ക്ഷോപ്പ്", "CYCLE WORKS"),
    ("വളം · വിത്ത്", "SEEDS & MANURE"),
    ("സ്വർണ്ണക്കട", "JEWELLERY"),
    ("കൂൾ ബാർ", "COOL BAR"),
    ("ഓട്ടോ വർക്ക്ഷോപ്പ്", "AUTO WORKS"),
    ("പാത്രക്കട", "VESSELS"),
    ("ഫാൻസി സ്റ്റോർ", "FANCY STORE"),
    ("തട്ടുകട", "THATTUKADA"),
    ("അരിമിൽ", "RICE & FLOUR MILL"),
    ("പുസ്തകശാല", "BOOKS"),
    ("ഇലക്ട്രിക്കൽസ്", "ELECTRICALS"),
    ("ഫർണിച്ചർ", "FURNITURE"),
    ("ആയുർവേദം", "AYURVEDA"),
    ("പലഹാരക്കട", "SWEETS & SNACKS"),
    ("മൊബൈൽ സർവീസ്", "MOBILE SERVICE"),
]
SCHEMES = [
    ((196, 24, 32), (255, 236, 60), (255, 255, 255)),
    ((12, 70, 160), (255, 255, 255), (255, 214, 40)),
    ((250, 200, 20), (190, 16, 30), (20, 60, 140)),
    ((0, 120, 70), (255, 255, 255), (255, 226, 70)),
    ((240, 90, 20), (255, 255, 255), (70, 10, 60)),
    ((220, 30, 120), (255, 255, 255), (255, 232, 90)),
    ((250, 246, 230), (190, 20, 40), (10, 80, 150)),
    ((92, 24, 130), (255, 220, 60), (255, 255, 255)),
    ((0, 150, 170), (255, 255, 255), (255, 240, 120)),
    ((30, 30, 34), (255, 120, 30), (255, 255, 255)),
]


def font(name, size, weight=None):
    path = f"{FONTS}/{name}"
    if not os.path.exists(path):
        os.makedirs(FONTS, exist_ok=True)
        subprocess.check_call(["curl", "-fsSL", "-o", path, "https://raw.githubusercontent.com/google/fonts/main/ofl/" + URL[name]])
    f = ImageFont.truetype(path, size, layout_engine=ImageFont.Layout.RAQM)
    if weight and name.startswith("Baloo"):
        f.set_variation_by_axes([weight])  # its Malayalam does not join doubled letters: used for English only
    if name.startswith("Noto"):
        f.set_variation_by_axes([900, 100] if (f.get_variation_axes()[0]["maximum"] or 0) > 200 else [100, 900])
    return f


def text(im, words, box, name, colour, shade, size, language=None):
    d = ImageDraw.Draw(im)
    while True:
        f = font(name, size, 800)
        b = d.textbbox((0, 0), words, font=f, language=language)
        if b[2] - b[0] <= box[2] - box[0] and b[3] - b[1] <= box[3] - box[1]:
            break
        size -= 1
    x, y = (box[0] + box[2] - b[0] - b[2]) / 2, (box[1] + box[3] - b[1] - b[3]) / 2
    d.text((x + 3, y + 3), words, font=f, fill=shade, language=language)
    d.text((x, y), words, font=f, fill=colour, language=language)


def board(i):
    random.Random(100 + i)
    ground, main, second = SCHEMES[i * 7 % len(SCHEMES)]
    im = Image.new("RGB", (W, H), ground)
    d = ImageDraw.Draw(im)
    dark = tuple(int(c * 0.45) for c in ground)
    style = i % 4
    if style == 0:
        d.rectangle((6, 6, W - 7, H - 7), outline=main, width=4)
    elif style == 1:
        [d.polygon([(x, H), (x + 22, H), (x + 32, H - 10), (x + 10, H - 10)], fill=second) for x in range(-20, W, 44)]
    elif style == 2:
        d.rectangle((0, H - 34, W, H), fill=second)
        d.rectangle((0, 0, W, 7), fill=second)
    else:
        [d.ellipse((x - 9, y - 9, x + 9, y + 9), fill=second) for x in (22, W - 22) for y in (22, H - 22)]
    malayalam, english = TRADES[i]
    text(
        im,
        malayalam,
        (36, 6, W - 36, 84),
        ("NotoSansMalayalam-VF.ttf", "ManjariBold.ttf", "NotoSansMalayalam-VF.ttf", "Chilanka.ttf")[i % 4],
        main,
        dark,
        74,
        "ml",
    )
    text(
        im,
        english,
        (60, 88, W - 60, H - (14 if style == 1 else 8)),
        "BalooChettan2.ttf",
        ground if style == 2 else second if style == 0 else main,
        dark if style != 2 else second,
        32,
    )
    a = np.asarray(im).astype(np.float32)
    noise = np.random.default_rng(i)
    fade = (
        np.asarray(Image.fromarray((noise.random((8, 24)) * 255).astype(np.uint8)).resize((W, H), Image.Resampling.BICUBIC)).astype(
            np.float32
        )
        / 255
    )  # sun and rain
    a = a * (0.86 + 0.14 * fade[..., None]) + 14 * (1 - fade[..., None])
    a *= 1 - 0.25 * np.clip(1 - np.arange(H)[:, None, None] / 10, 0, 1)
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


sheet = Image.new("RGB", (W * COLUMNS, H * ROWS))
for i in range(COLUMNS * ROWS):
    sheet.paste(board(i), (i % COLUMNS * W, i // COLUMNS * H))
sheet.save(os.environ.get("OUT", f"{ROOT}/Game/Assets/_Project/Art/Signs/T_Sign_Shops.png"))
