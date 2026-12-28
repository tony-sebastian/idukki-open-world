#!/usr/bin/env python3
"""The figures of a speedometer (km/h, a 270 degree sweep, zero at lower left) on clear ground: T_Dial_80.png for the auto, T_Dial_120.png for the jeep; and the faces of the two small gauges, T_Dial_Fuel.png and T_Dial_Heat.png.
Usage: make_dial_numbers.py <out dir>"""
import math, sys
from PIL import Image, ImageDraw, ImageFont
N = 512; font = lambda s: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', s)
for full in (80, 120):
    im = Image.new('RGBA', (N, N), (16, 16, 18, 0)); d = ImageDraw.Draw(im)
    for i in range(0, 9, 2):
        a = math.radians(-135 + 270 * i / 8); d.text((N / 2 + math.sin(a) * N * .305, N / 2 - math.cos(a) * N * .305), str(full * i // 8), font=font(56), fill=(16, 16, 18, 255), anchor='mm')
    d.text((N / 2, N * .86), 'km/h', font=font(34), fill=(16, 16, 18, 255), anchor='mm'); im.save(f'{sys.argv[1]}/T_Dial_{full}.png')
for name, low, high, sign in (('Fuel', 'E', 'F', 'FUEL'), ('Heat', 'C', 'H', 'TEMP')):
    im = Image.new('RGBA', (N, N), (16, 16, 18, 0)); d = ImageDraw.Draw(im)
    for t, a in ((low, -50), (high, 50)): a = math.radians(a); d.text((N / 2 + math.sin(a) * N * .27, N / 2 - math.cos(a) * N * .27), t, font=font(92), fill=(16, 16, 18, 255) if t in 'EC' and name == 'Heat' or t == 'F' else (170, 20, 16, 255), anchor='mm')
    d.text((N / 2, N * .76), sign, font=font(62), fill=(16, 16, 18, 255), anchor='mm'); im.save(f'{sys.argv[1]}/T_Dial_{name}.png')
