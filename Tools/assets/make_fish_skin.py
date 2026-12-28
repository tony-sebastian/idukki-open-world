#!/usr/bin/env python3
"""Draws the skin of the fish of the reservoirs, seen from the side: head on the left, tail on the right (Art/Animals/Fish/T_Fish_Albedo.png, alpha cuts the fins).
Two rows: a carp (rohu, mahseer: big scales with dark edges, reddish fins) and a tilapia (small scales, upright bars). Unity gives each fish its own tint and size.
The outline here and the mesh made in Editor/World/FishFactory use the same curves. Needs numpy and Pillow."""
import numpy as np
from PIL import Image

W, H = 1024, 512; y, x = np.mgrid[0:H, 0:W]; u = x / W; v = 1 - y / H * 2                    # v: -1 belly side to 1 back side, over the height of the picture with fins
out = np.zeros((2 * H, W, 4), np.float32); rng = np.random.default_rng(3)


def noise(n, seed):
    f = np.fft.fft2(np.random.default_rng(seed).standard_normal((H, W))); k = np.hypot(*np.meshgrid(np.fft.fftfreq(W) * W, np.fft.fftfreq(H) * H)); a = np.fft.ifft2(np.where(k < n, f, 0)).real; return (a - a.mean()) / a.std()


for row, (deep, scale, back, side, belly, fin) in enumerate((((.40, .34), 21, (.16, .17, .10), (.56, .50, .34), (.86, .82, .70), (.55, .26, .16)), ((.56, .42), 13, (.13, .14, .12), (.42, .42, .36), (.78, .76, .66), (.22, .22, .20)))):
    t = np.clip((u - .03) / .78, 0, 1); shape = np.sin(np.pi * t ** .62) ** .85 * (1 - .0 * t) + .20 * np.clip(t * 1.6, 0, 1) * (t < 1); top, low = deep[0] * shape, -deep[1] * shape; body = (u > .03) & (u < .82) & (v < top) & (v > low)
    tail = (u >= .80) & (np.abs(v) < .10 + (u - .80) * 2.6) & (np.abs(v) > (u - .90) * 2.4) & (u < .995)
    dorsal = (u > .33) & (u < .66) & (v >= top - .02) & (v < top + .30 * np.sin(np.pi * np.clip((u - .33) / .33, 0, 1) ** .55)); anal = (u > .58) & (u < .74) & (v <= low + .02) & (v > low - .24 * np.sin(np.pi * np.clip((u - .58) / .16, 0, 1) ** .6)); pelvic = (u > .40) & (u < .50) & (v <= low + .02) & (v > low - .17 * np.sin(np.pi * np.clip((u - .40) / .10, 0, 1) ** .6)); fins = (tail | dorsal | anal | pelvic) & ~body
    h = np.clip((v - low) / np.maximum(top - low, .01), 0, 1)[..., None]; c = np.where(h > .5, np.array(side) + (np.array(back) - side) * ((h - .5) * 2) ** 1.3, np.array(belly) + (np.array(side) - belly) * (h * 2) ** .8)
    gx, gy = u * W / scale, y / scale; r = np.floor(gy); q = np.hypot(((gx + (r % 2) * .5) % 1) - .15, (gy % 1 - .5) * 1.05); edge = np.clip((q - .55) * 5, 0, 1); shine = np.clip(1 - q * 1.6, 0, 1); on = np.clip((u - .24) * 30, 0, 1); c = c * (1 - (.42 * edge * on)[..., None]) + (.13 * shine * on)[..., None]
    if row == 1: c *= (1 - .30 * np.clip(np.sin((u - .22) * 2 * np.pi * 11), 0, 1) * on * np.clip(h[..., 0] * 2 - .3, 0, 1))[..., None]
    gill = np.abs(np.hypot((u - .10) * 2.0, v * .55) - .235) < .008; c = np.where((gill & (u > .15) & (np.abs(v) < .25))[..., None], c * .45, c); mouth = (np.abs(v + .02) < .012) & (u < .065); c = np.where(mouth[..., None], .10, c)
    ey = np.hypot((u - .105) * 2, v - .085); c = np.where((ey < .052)[..., None], np.array([.80, .66, .30]), c); c = np.where((ey < .030)[..., None], .02, c); c = np.where((np.hypot((u - .1005) * 2, v - .098) < .009)[..., None], 1, c)
    rays = .72 + .28 * np.sin(np.where(tail, v / np.maximum(u - .70, .05) * 60, u * 420)); c = np.where(fins[..., None], np.array(fin) * rays[..., None], c); c *= (1 + .06 * noise(60, row + 5))[..., None]
    a = np.where(body, 1, np.where(fins, .85, 0)); full = np.where((body | fins)[..., None], c, np.array(side) * .7); out[row * H:(row + 1) * H] = np.dstack([full, a])
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save("Game/Assets/_Project/Art/Animals/Fish/T_Fish_Albedo.png")
