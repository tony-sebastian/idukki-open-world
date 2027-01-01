#!/usr/bin/env python3
"""The figures of a speedometer (km/h, a 270 degree sweep, zero at lower left) on clear ground: T_Dial_80.png for the auto, T_Dial_120.png
for the jeep, T_Dial_160.png for the motorcycle; and the faces of the small gauges, T_Dial_Fuel, _Heat, _Charge and _Oil;
and number plates, T_Plate_1.png to T_Plate_8.png in one line for the front, T_PlateBack_ in two for the back: Idukki's 06, in a series with
the letter O, which is never given out, so none is anybody's number.
Usage: make_dial_numbers.py <out dir>"""

import math
import sys

from PIL import Image, ImageDraw, ImageFont

N = 512


def font(s):
    return ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", s)


for full in (80, 120, 160):
    im = Image.new("RGBA", (N, N), (16, 16, 18, 0))
    d = ImageDraw.Draw(im)
    for i in range(0, 9, 2):
        a = math.radians(-135 + 270 * i / 8)
        d.text(
            (N / 2 + math.sin(a) * N * 0.305, N / 2 - math.cos(a) * N * 0.305),
            str(full * i // 8),
            font=font(56),
            fill=(16, 16, 18, 255),
            anchor="mm",
        )
    d.text((N / 2, N * 0.86), "km/h", font=font(34), fill=(16, 16, 18, 255), anchor="mm")
    im.save(f"{sys.argv[1]}/T_Dial_{full}.png")
for name, low, high, sign in (
    ("Fuel", "E", "F", "FUEL"),
    ("Heat", "C", "H", "TEMP"),
    ("Charge", "-", "+", "AMP"),
    ("Oil", "L", "H", "OIL"),
):
    im = Image.new("RGBA", (N, N), (16, 16, 18, 0))
    d = ImageDraw.Draw(im)
    for t, degrees in ((low, -50), (high, 50)):
        a = math.radians(degrees)
        d.text(
            (N / 2 + math.sin(a) * N * 0.27, N / 2 - math.cos(a) * N * 0.27),
            t,
            font=font(92),
            fill=(16, 16, 18, 255)
            if (name, t) in (("Heat", "C"), ("Fuel", "F"), ("Charge", "+"), ("Charge", "-"), ("Oil", "H"))
            else (170, 20, 16, 255),
            anchor="mm",
        )
    d.text((N / 2, N * 0.76), sign, font=font(62), fill=(16, 16, 18, 255), anchor="mm")
    im.save(f"{sys.argv[1]}/T_Dial_{name}.png")
for i, number in enumerate(("4417", "1986", "2051", "7730", "3364", "9012", "5528", "6149"), 1):
    im = Image.new("RGBA", (512, 128), (16, 16, 18, 0))
    ImageDraw.Draw(im).text((256, 66), "KL 06 O " + number, font=font(68), fill=(16, 16, 18, 255), anchor="mm")
    im.save(f"{sys.argv[1]}/T_Plate_{i}.png")
    im = Image.new("RGBA", (512, 320), (16, 16, 18, 0))
    d = ImageDraw.Draw(im)
    d.text((256, 88), "KL 06", font=font(124), fill=(16, 16, 18, 255), anchor="mm")
    d.text((256, 232), "O " + number, font=font(124), fill=(16, 16, 18, 255), anchor="mm")
    im.save(f"{sys.argv[1]}/T_PlateBack_{i}.png")
