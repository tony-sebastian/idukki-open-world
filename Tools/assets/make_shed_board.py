#!/usr/bin/env python3
"""Draws the board over the waiting shed (Art/Signs/T_Shed_Board.png): blue enamel, Malayalam and English. Needs Pillow with raqm."""

import numpy as np
from make_sign_atlas import font
from PIL import Image, ImageDraw

W, H = 1024, 144  # two metres by 28 centimetres
BLUE, WHITE = (18, 44, 120), (238, 238, 228)
rng = np.random.default_rng(5)
board = Image.new("RGB", (W, H), BLUE)
draw = ImageDraw.Draw(board)
draw.rectangle((6, 6, W - 7, H - 7), outline=WHITE, width=4)


def line(text: str, file: str, size: int, middle: int) -> None:
    letters = font(file, size, 700)
    left, top, right, bottom = draw.textbbox((0, 0), text, font=letters)
    draw.text(((W - left - right) / 2, middle - (top + bottom) / 2), text, font=letters, fill=WHITE)


line("കാത്തിരിപ്പ് കേന്ദ്രം", "NotoSansMalayalam-VF.ttf", 66, 52)
line("WAITING SHED", "NotoSans-VF.ttf", 34, 111)
paint = np.asarray(board).astype(float)
# The enamel has chipped along the edges and dulled.
y, x = np.mgrid[0:H, 0:W]
edge = np.minimum(np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y))
rough = np.asarray(Image.fromarray(rng.integers(0, 255, (H // 8, W // 8), dtype=np.uint8)).resize((W, H), Image.Resampling.BICUBIC)) / 255.0
chipped = (rough > 0.55 + edge / 22.0)[..., None]
paint = np.where(chipped, np.array([86, 52, 34]), paint * (0.86 + 0.18 * rough[..., None]))
Image.fromarray(np.clip(paint, 0, 255).astype(np.uint8)).save("Game/Assets/_Project/Art/Signs/T_Shed_Board.png")
