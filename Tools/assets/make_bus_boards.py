"""Draws the destination boards of the buses: Malayalam above English, black on yellow.
Run:  python3 Tools/assets/make_bus_boards.py <Noto Sans Malayalam, bold or semibold> <output folder>     (Pillow with raqm, which joins the
letters)"""

import sys

from PIL import Image, ImageDraw, ImageFont

W, H = 1024, 136
BOARDS = {
    "Kunnimanikkavu": ("കുന്നിമണിക്കാവ്", "KUNNIMANIKKAVU"),
    "Elathottam": ("ഏലത്തോട്ടം", "ELATHOTTAM"),
    "Vadakkumala": ("വടക്കുമല", "VADAKKUMALA"),
}
for name, (ml, en) in BOARDS.items():
    size = 84
    while True:  # as large as fits
        a, b = (ImageFont.truetype(sys.argv[1], int(k * size), layout_engine=ImageFont.Layout.RAQM) for k in (1, 0.66))
        im = Image.new("RGB", (W, H), (250, 214, 40))
        d = ImageDraw.Draw(im)
        wa, wb = d.textlength(ml, font=a), d.textlength(en, font=b)
        gap = 40
        x = (W - wa - wb - gap) / 2
        if x > 18:
            break
        size -= 2
    d.text((x, H / 2 + 4), ml, font=a, fill=(16, 14, 12), anchor="lm")
    d.text((x + wa + gap, H / 2 + 4), en, font=b, fill=(120, 14, 16), anchor="lm")
    im.save(f"{sys.argv[2]}/T_Bus_Board_{name}.png")
