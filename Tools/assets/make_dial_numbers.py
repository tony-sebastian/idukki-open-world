#!/usr/bin/env python3
"""The figures of a speedometer (km/h, a 270 degree sweep, zero at lower left) on clear ground: T_Dial_80.png for the auto, T_Dial_120.png for the jeep.
Usage: make_dial_numbers.py <out dir>"""
import math, sys
from PIL import Image, ImageDraw, ImageFont
N = 512; font = lambda s: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', s)
for full in (80, 120):
    im = Image.new('RGBA', (N, N), (16, 16, 18, 0)); d = ImageDraw.Draw(im)
    for i in range(0, 9, 2):
        a = math.radians(-135 + 270 * i / 8); d.text((N / 2 + math.sin(a) * N * .305, N / 2 - math.cos(a) * N * .305), str(full * i // 8), font=font(56), fill=(16, 16, 18, 255), anchor='mm')
    d.text((N / 2, N * .86), 'km/h', font=font(34), fill=(16, 16, 18, 255), anchor='mm'); im.save(f'{sys.argv[1]}/T_Dial_{full}.png')
