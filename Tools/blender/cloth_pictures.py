"""The woven pictures of cloth: its ground, its border and its pattern."""

import math
import random

import bpy
import numpy as np


# ------------------------------------------------------------------ cloth: pictures that repeat sideways every half metre and run once from
# hem (bottom) to top
def cloth(name, ground, border=None, pattern=None, seed=1, w=512, h=1024):
    """border: [(height above the hem 0..1, thickness, colour)]; pattern: ('checks'|'stripes'|'flowers'|'dots', colour, colour2)."""
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    up = 1 - (y + 0.5) / h
    a = np.ones((h, w, 3), np.float32) * np.array(ground, np.float32)
    u = x / w
    if pattern:
        kind, c1, c2 = pattern
        c1, c2 = np.array(c1, np.float32), np.array(c2, np.float32)
        if kind == "checks":
            for period, thick, c in ((8, 0.30, c1), (8, 0.07, c2)):
                on = (((u * period) % 1) < thick).astype(np.float32) * 0.55 + (((up * period * 2) % 1) < thick).astype(np.float32) * 0.55
                a = a * (1 - on[..., None].clip(0, 0.9)) + c * on[..., None].clip(0, 0.9)
        elif kind == "stripes":
            on = (((u * 14) % 1) < 0.22)[..., None]
            a = np.where(on, c1, a)
            on = (((u * 14 + 0.5) % 1) < 0.06)[..., None]
            a = np.where(on, c2, a)
        elif kind in ("flowers", "dots"):
            r0 = random.Random(seed)
            n = 70 if kind == "flowers" else 160
            for _ in range(n):
                cx, cy, r = r0.random() * w, r0.random() * h, (r0.uniform(16, 34) if kind == "flowers" else r0.uniform(5, 8))
                c = c1 if r0.random() < 0.6 else c2
                turn = r0.random() * 6.3
                for ox in (-w, 0, w):
                    x0, x1, y0, y1 = int(max(0, cx + ox - r)), int(min(w, cx + ox + r)), int(max(0, cy - r)), int(min(h, cy + r))
                    if x1 <= x0 or y1 <= y0:
                        continue
                    dx, dy = x[y0:y1, x0:x1] - cx - ox, y[y0:y1, x0:x1] - cy
                    d = np.hypot(dx, dy) / r
                    petals = 0.62 + 0.38 * np.cos(5 * np.arctan2(dy, dx) + turn) if kind == "flowers" else 1.0
                    on = (d < petals)[..., None]
                    part = a[y0:y1, x0:x1]
                    a[y0:y1, x0:x1] = np.where(on, c * (0.82 + 0.18 * d[..., None]), part)
                    if kind == "flowers":
                        a[y0:y1, x0:x1] = np.where((d < 0.2)[..., None], np.array((0.98, 0.85, 0.3)), a[y0:y1, x0:x1])
    for low, thick, c in border or []:
        a = np.where(((up >= low) & (up < low + thick))[..., None], np.array(c, np.float32), a)
    weave = 0.955 + 0.045 * np.sin(x * math.pi) * np.sin(y * math.pi / 2) + rng.normal(0, 0.012, (h, w))
    a *= weave[..., None]
    img = bpy.data.images.new(name, w, h)
    px = np.ones((h, w, 4), np.float32)
    px[..., :3] = np.clip(a, 0, 1)[::-1]
    img.pixels.foreach_set(px.ravel())
    return img


def material(name, image, alpha=False):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n = m.node_tree.nodes
    t = n.new("ShaderNodeTexImage")
    t.image = image
    m.node_tree.links.new(t.outputs["Color"], n["Principled BSDF"].inputs["Base Color"])
    n["Principled BSDF"].inputs["Roughness"].default_value = 0.85
    return m
