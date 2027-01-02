"""The leaves of the trees and shrubs of Idukki: one picture sheet, on which every field is a whole spray (a branch end with its leaves), a
frond or a vine, not a single leaf.

Run:  blender -b -P Tools/blender/make_leaf_sheet.py -- <output folder> [preview.png]
Writes T_Cardamom_Shoot_Albedo.png (a picture of its own),
T_Leaves_Idukki_Albedo.png (4096 x 4096, with transparency) and leaves.json (where each field is: left, bottom, width, height).
make_trees.py puts the fields on cards.
Every leaf here is modelled with its own outline, midrib and fold, and laid out as it grows on that kind; the picture is taken from above.
Sizes and shapes follow the species, from common botanical knowledge.
"""

import json
import os
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from leaf_spray import OUT, REST, SS, UNIT, N, rnd
from leaves import bamboo, bloom, cannabis, cardamom, feathery, fishtail, frond, leafy, pinnate, rosettes, tea, three

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


JACK, MANGO = (0.105, 0.235, 0.055), (0.12, 0.255, 0.065)
FIELDS = {  # name: (width, height in units of 512, drawing)
    "Jackfruit": (2, 2, rosettes(JACK, (0.17, 0.23), 0.46, "obovate", 13, 7, 0.42, (0.30, 0.42, 0.10))),
    "Mango": (2, 2, rosettes(MANGO, (0.23, 0.31), 0.22, "lance", 12, 9, 0.42, (0.36, 0.20, 0.10))),
    "Anjili": (2, 2, leafy((0.13, 0.27, 0.07), (0.16, 0.23), 0.52, "oval", 12, 0.40)),
    "SilverOak": (2, 2, feathery((0.25, 0.33, 0.17), (0.52, 0.55, 0.46))),
    "Murikku": (2, 2, three((0.20, 0.37, 0.09), (0.12, 0.17), 0.86, "rhomb", 9, 0.40, keep=0.62)),
    "Teak": (2, 2, rosettes((0.24, 0.36, 0.12), (0.27, 0.37), 0.56, "oval", 9, 4, 0.42, fine=0.50)),
    "Eucalyptus": (2, 2, leafy((0.26, 0.36, 0.20), (0.19, 0.28), 0.13, "lance", 9, 0.42, (15, 55), 2, 25, 38)),
    "Bamboo": (2, 2, bamboo),
    "RedCedar": (2, 2, pinnate((0.20, 0.34, 0.09), 11, 0.075, 0.32, "lance", 9, (0.24, 0.33), 26)),
    "Karuna": (2, 2, leafy((0.17, 0.31, 0.10), (0.17, 0.25), 0.42, "lance", 12, 0.40, (35, 80))),
    "Gulmohar": (
        2,
        2,
        pinnate(
            (0.17, 0.33, 0.07),
            9,
            0.085,
            0.3,
            "oval",
            7,
            (0.28, 0.38),
            20,
            0.8,
            bloom((0.80, 0.09, 0.02), (0.95, 0.62, 0.15), 0.030, 5, 6, 0.62, 0.45),
            True,
        ),
    ),
    "Jacaranda": (
        2,
        2,
        pinnate(
            (0.20, 0.35, 0.10),
            9,
            0.08,
            0.3,
            "oval",
            6,
            (0.26, 0.36),
            16,
            0.8,
            bloom((0.40, 0.27, 0.78), (0.75, 0.68, 0.92), 0.024, 5, 9, 0.85, 0.2),
            True,
        ),
    ),
    "TulipTree": (
        1,
        1,
        pinnate(
            (0.12, 0.27, 0.06),
            6,
            0.085,
            0.48,
            "oval",
            9,
            (0.22, 0.30),
            12,
            0.8,
            bloom((0.86, 0.20, 0.03), (0.98, 0.66, 0.10), 0.044, 5, 6, 0.30, 0.75),
        ),
    ),
    "Coconut": (1, 2, frond((0.22, 0.37, 0.07), 74, 0.47, 0.020, 2.0, 24)),
    "Arecanut": (1, 2, frond((0.13, 0.29, 0.06), 34, 0.47, 0.050, 2.0, 18)),
    "Fishtail": (1, 2, fishtail),
    "PepperVine": (1, 1, None),  # from photographs, as PepperLeaves
    "Rubber": (1, 1, three((0.15, 0.30, 0.07), (0.22, 0.29), 0.42, "lance", 8, 0.36)),
    "Coffee": (1, 1, leafy((0.08, 0.22, 0.05), (0.24, 0.32), 0.42, "oval", 8, 0.40, (50, 80), 2)),
    "Tea": (1, 1, tea),
    "Cannabis": (1, 1, cannabis),
    "Cocoa": (1, 1, leafy((0.14, 0.28, 0.07), (0.36, 0.46), 0.36, "obovate", 6, 0.36, (30, 70), 2, 0, 30, (0.50, 0.26, 0.12))),
    "Konna": (
        1,
        1,
        pinnate(
            (0.20, 0.36, 0.08),
            5,
            0.13,
            0.5,
            "oval",
            6,
            (0.26, 0.34),
            14,
            0.8,
            bloom((0.92, 0.70, 0.05), (0.98, 0.86, 0.30), 0.030, 5, 9, 0.9, 0.3, 0.16),
        ),
    ),
}


SHADE = {"Gulmohar": 0.88, "Jacaranda": 0.88, "Konna": 0.90, "TulipTree": 0.80, "SilverOak": 0.60}


def draw(name, w, h, make):
    rnd.seed(sum(map(ord, name)) * 7)
    s = make()
    me = bpy.data.meshes.new(name)
    me.from_pydata(s.v, [], s.f)
    layer = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    data = np.ones((len(me.loops), 4), np.float32)
    i = 0
    for p, c in zip(me.polygons, s.c, strict=False):
        data[i : i + p.loop_total, :3] = c
        i += p.loop_total
    layer.data.foreach_set("color", data.ravel())
    me.color_attributes.active_color = layer
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    sc.render.resolution_x, sc.render.resolution_y = w * UNIT * SS, h * UNIT * SS
    cam.data.ortho_scale = max(w, h) / w
    cam.location = (0, h / w * 0.5, 20)
    path = f"/tmp/leaf_{name}.png"
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    a = np.empty(img.size[0] * img.size[1] * 4, np.float32)
    img.pixels.foreach_get(a)
    a = a.reshape(img.size[1], img.size[0], 4)
    # A little unevenness, as leaves have, and less of the paint-box: darker, not so pure a green.
    g = np.random.default_rng(3)
    H, W = a.shape[:2]
    spots = np.repeat(np.repeat(g.normal(0, 0.035, (H // 8, W // 8)), 8, 0), 8, 1) + np.repeat(
        np.repeat(g.normal(0, 0.022, (H // 2, W // 2)), 2, 0), 2, 1
    )
    grey = a[..., :3].mean(2, keepdims=True)
    a[..., :3] = np.clip((a[..., :3] * 0.84 + grey * 0.16) * SHADE.get(name, 0.84) * (1 + spots[..., None]), 0, 1)
    a[..., :3] *= a[..., 3:]
    a = a.reshape(h * UNIT, SS, w * UNIT, SS, 4).mean((1, 3))
    a[..., :3] /= np.maximum(a[..., 3:], 1e-4)
    bpy.data.objects.remove(o)
    bpy.data.images.remove(img)
    # Under what is transparent goes the colour of the nearest leaves, or far off the edges would turn dark.
    low = [(a[..., :3] * a[..., 3:], a[..., 3:])]
    while min(low[-1][0].shape[:2]) > 1:
        c, m = low[-1]
        H, W = c.shape[0] // 2, c.shape[1] // 2
        low.append((c[: H * 2, : W * 2].reshape(H, 2, W, 2, 3).sum((1, 3)), m[: H * 2, : W * 2].reshape(H, 2, W, 2, 1).sum((1, 3))))
    fill = low[-1][0] / np.maximum(low[-1][1], 1e-6)
    for c, m in reversed(low[:-1]):
        up = np.repeat(np.repeat(fill, 2, 0), 2, 1)[: c.shape[0], : c.shape[1]]
        fill = np.where(m > 0.02 * m.max(), c / np.maximum(m, 1e-6), up)
    a[..., :3] = np.where(a[..., 3:] > 0.5, a[..., :3], fill)
    return a


cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
cam.data.type = "ORTHO"
cam.data.clip_end = 50
bpy.context.collection.objects.link(cam)
sc.camera = cam
sc.render.engine = "BLENDER_WORKBENCH"
sc.render.film_transparent = True
sc.display.shading.light = "FLAT"
sc.display.shading.color_type = "VERTEX"
sc.display.render_aa = "OFF"
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.color_mode = "RGBA"
sc.display.shading.show_backface_culling = False
sheet = np.zeros((N, N, 4), np.float32)
sheet[..., :3] = (0.2, 0.3, 0.12)
taken = np.zeros((8, 8), bool)
where = {}
for name, (w, h, make) in sorted(FIELDS.items(), key=lambda q: -q[1][0] * q[1][1]):
    r, c = next(
        (r, c) for r in range(9 - h) for c in range(9 - w) if not taken[r : r + h, c : c + w].any() and (w < 2 or c % 2 == 0) and r % h == 0
    )
    taken[r : r + h, c : c + w] = True
    if make:
        sheet[r * UNIT : (r + h) * UNIT, c * UNIT : (c + w) * UNIT] = draw(name, w, h, make)
    where[name] = [c / 8, r / 8, w / 8, h / 8]
    print("LEAVES", name, round(float((sheet[r * UNIT : (r + h) * UNIT, c * UNIT : (c + w) * UNIT, 3] > 0.4).mean()), 2), flush=True)


def from_photographs():
    """The pepper vine: its leaves, a bunch, a spike and its bark, cut from the owner's own photographs (pepper.py)."""
    img = bpy.data.images.load(str(Path(__file__).parent / "data/pepper_parts.png"))
    a = np.empty(img.size[0] * img.size[1] * 4, np.float32)
    img.pixels.foreach_get(a)
    a = a.reshape(img.size[1], img.size[0], 4)
    where["PepperLeaves"] = [6 / 8, 7 / 8, 2 / 8, 1 / 8]  # the last free place
    for name, part in (("PepperLeaves", a[:, : 2 * UNIT]), ("PepperVine", a[:, 2 * UNIT :])):
        left, low = (int(q * N) for q in where[name][:2])
        sheet[low : low + UNIT, left : left + part.shape[1]] = part


def save(px, path):
    im = bpy.data.images.new("out", px.shape[1], px.shape[0], alpha=True)
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(px.astype(np.float32).ravel())
    im.filepath_raw = path
    im.file_format = "PNG"
    im.save()


from_photographs()
os.makedirs(OUT, exist_ok=True)
save(draw("Cardamom", 1, 2, cardamom), os.path.join(OUT, "T_Cardamom_Shoot_Albedo.png"))
save(sheet, os.path.join(OUT, "T_Leaves_Idukki_Albedo.png"))
Path(os.path.join(OUT, "leaves.json")).write_text(json.dumps(where, indent=1), encoding="utf-8")
if REST:
    p = sheet[::3, ::3].copy()
    p[..., :3] = p[..., :3] * p[..., 3:] + 0.42 * (1 - p[..., 3:])
    p[..., 3] = 1
    save(p, REST[0])
