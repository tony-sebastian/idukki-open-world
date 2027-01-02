"""Paints the picture of the cardamom plant: leaves, cane, runners with their pods, and whole shoots for the simpler shapes.

blender -b --factory-startup -P Tools/blender/make_cardamom_sheet.py -- <out.png>
Everything is made here: the leaves are painted by rule, the runners and shoots are built and photographed from the side.
No photograph is used; photographs were only looked at.
"""

import math
import random
import sys
from itertools import pairwise
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
from cardamom import LEAFY_FROM, PLACES, SHOOT_HIGH, SHOOT_WIDE, SIDE, leaves

OUT = sys.argv[sys.argv.index("--") + 1]
TMP = "/tmp/cardamom_part.png"
SS = 3  # everything is made so many times larger and then made smaller


def noise(rng, h, w, coarse):
    """Soft unevenness between about -1 and 1, its spots `coarse` (down, across) points large."""
    a = rng.normal(0, 1, (h // coarse[0] + 2, w // coarse[1] + 2))
    y, x = np.linspace(0, a.shape[0] - 1.001, h), np.linspace(0, a.shape[1] - 1.001, w)
    yi, xi = y.astype(int), x.astype(int)
    fy, fx = (y - yi)[:, None], (x - xi)[None]
    return (a[yi][:, xi] * (1 - fx) + a[yi][:, xi + 1] * fx) * (1 - fy) + (a[yi + 1][:, xi] * (1 - fx) + a[yi + 1][:, xi + 1] * fx) * fy


def painted_leaf(seed, green, tip, dry):
    """One leaf, foot down: pale rib, fine veins that run from it slantwise to the edge, one half a little lighter."""
    rng = np.random.default_rng(seed)
    w, h = PLACES["dark"][2] * SS, PLACES["dark"][3] * SS
    v = np.linspace(1, 0, h)[:, None]  # 0 at the foot
    u = np.linspace(-1, 1, w)[None] + 0.05 * np.sin(v * 5 + seed)
    half = 0.93 * np.clip(np.sin(np.pi * np.clip(v, 0.0, 1) ** 0.85), 0, 1) ** 0.62 * (1 - 0.35 * v**5)
    half = np.maximum(half, 0.06 * (v < 0.06)) * (1 + 0.012 * noise(rng, h, 1, (70, 1)))
    a = (np.abs(u) < half).astype(np.float32)
    vein = np.sin((v * 46 - np.abs(u) * 7.5) * 2 * np.pi)
    colour = np.array(green)[None, None] * (1 + 0.055 * vein + 0.06 * np.sign(u) + 0.10 * noise(rng, h, w, (90, 40)))[..., None]
    colour = colour * (1 - 0.16 * np.exp(-((np.abs(u) - 0.11) ** 2) / 0.004))[..., None]
    gone = np.clip(
        (v - tip) * 3.2 + (np.abs(u) / np.maximum(half, 0.05) - 0.8) * 0.9 * (v > tip * 0.55) + 0.22 * noise(rng, h, w, (50, 30)), 0, 1
    )
    yellow, brown = np.array((0.50, 0.44, 0.10)), np.array((0.34, 0.20, 0.09))
    gone = np.maximum(gone, dry)[..., None]
    colour = colour * (1 - gone) + (yellow * (1 - gone) + brown * gone) * gone * (1 + 0.25 * noise(rng, h, w, (160, 9)))[..., None]
    rib = np.exp(-((u / (0.055 * (1.15 - v))) ** 2))[..., None]
    colour = colour * (1 - rib * 0.75) + np.array((0.36, 0.45, 0.17)) * rib * 0.75 * (1 - 0.4 * gone)
    return np.dstack([np.clip(colour, 0, 1), a])


def painted_cane(seed):
    """Green going to straw, with the dry brown edges of the sheaths that are wrapped round it. In the middle it is lightest."""
    rng = np.random.default_rng(seed)
    w, h = PLACES["cane"][2] * SS, PLACES["cane"][3] * SS
    v, u = np.linspace(1, 0, h)[:, None], np.linspace(0, 1, w)[None]
    n = noise(rng, h, w, (400, 14))
    green, straw, brown, foot = (
        np.array(c)[None, None] for c in ((0.24, 0.34, 0.07), (0.42, 0.40, 0.14), (0.28, 0.16, 0.07), (0.36, 0.24, 0.17))
    )
    t = np.clip(0.55 - v * 0.9 + 0.35 * n, 0, 1)[..., None]
    colour = green * (1 - t) + straw * t
    edge = np.clip(noise(rng, h, w, (300, 7)) * 1.6 - 1.5 + 0.5 * (0.5 - v), 0, 1)[..., None]
    colour = colour * (1 - edge) + brown * edge
    low = np.clip(1 - v / 0.05, 0, 1)[..., None]
    colour = (colour * (1 - low) + foot * low) * (0.80 + 0.28 * u)[..., None] * (1 + 0.06 * noise(rng, h, w, (30, 3)))[..., None]
    return np.dstack([np.clip(colour, 0, 1), np.ones((h, w))])


class Shapes:
    """Small coloured bodies, for the runners."""

    def __init__(self):
        self.v, self.f, self.c = [], [], []

    def body(self, at, along, long_, wide, colour, ridges=0.0, rings=9, sides=18):
        along = along.normalized()
        r = along.orthogonal().normalized()
        q, base = along.cross(r), len(self.v)
        for i in range(rings + 1):
            t = i / rings
            half = wide * math.sin(math.pi * (0.03 + 0.94 * t)) ** 0.7
            for k in range(sides):
                a = k * 2 * math.pi / sides
                h = half * (1 + ridges * math.cos(3 * a))
                self.v.append(at + along * long_ * t + (r * math.cos(a) + q * math.sin(a)) * h)
        for i in range(rings):
            for k in range(sides):
                b = base + i * sides
                self.f.append((b + k, b + (k + 1) % sides, b + sides + (k + 1) % sides, b + sides + k))
                shade = 1 - 0.18 * (i / rings) + ridges * 1.5 * math.cos(3 * k * 2 * math.pi / sides)
                self.c.append([x * shade for x in colour])

    def stick(self, line, thick, colour):
        for p, q in pairwise(line):
            self.body(p - (q - p) * 0.04, q - p, (q - p).length * 1.08, thick, colour, rings=4, sides=8)


def runner_body(seed, high, wide):
    """One runner as it lies there: green, jointed; at every joint a short brown branch with two to five pods, and now and then a flower."""
    rnd = random.Random(seed)
    S = Shapes()
    line = [Vector((0, 0, 0))]
    steps = 24
    line += [Vector((0.012 * math.sin(i * 0.8 + seed), 0, high * 0.97 * (i + 1) / steps)) for i in range(steps)]
    S.stick(line, 0.0050, (0.25, 0.36, 0.10))
    for i, p in enumerate(line[1:-1]):
        for turn in (-1, 1):
            if rnd.random() < 0.06:
                continue
            size = (1 - 0.5 * i / steps) * (0.75 + 0.3 * min(1, i / 2))
            d = Vector((turn * rnd.uniform(0.7, 1), rnd.uniform(-0.8, 0.8), rnd.uniform(0.1, 0.9))).normalized()
            knots = [p]
            for _ in range(3):
                d = (d + Vector((rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), rnd.uniform(-0.2, 0.5)))).normalized()
                knots.append(knots[-1] + d * wide * 0.10 * size)
            S.stick(knots, 0.0030, (0.33, 0.24, 0.12))
            for k in knots[1:]:
                for _ in range(rnd.choice((1, 2, 2))):
                    e = Vector((turn * rnd.uniform(-0.2, 1), rnd.uniform(-1, 0.6), rnd.uniform(-0.7, 0.8))).normalized()
                    green = rnd.choice(((0.27, 0.42, 0.10), (0.33, 0.47, 0.13), (0.22, 0.37, 0.08), (0.42, 0.49, 0.18)))
                    S.stick([k, k + e * 0.006], 0.0018, (0.32, 0.36, 0.14))
                    S.body(k + e * 0.005, e, 0.0215 * (0.75 + 0.35 * size), 0.0084, green, 0.03)
                    S.stick([k + e * 0.024, k + e * 0.032], 0.0014, (0.38, 0.27, 0.15))
            if rnd.random() < 0.16:
                e = Vector((turn * 0.6, -0.7, 0.3)).normalized()
                S.body(knots[-1], e, 0.020, 0.0085, (0.80, 0.78, 0.74), sides=6)
                S.body(knots[-1] + Vector((0, -0.007, 0.004)), e, 0.012, 0.003, (0.45, 0.16, 0.32), sides=6)
    return S


def material(image=None):
    """Lit by the sky alone, so that only what lies deep is dark; with the picture, or with the colours of the corners."""
    m = bpy.data.materials.new("m")
    m.use_nodes = True
    t, b = m.node_tree, m.node_tree.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value, b.inputs["Specular IOR Level"].default_value = 0.6, 0.25
    if image:
        x = t.nodes.new("ShaderNodeTexImage")
        x.image = image
        t.links.new(x.outputs["Alpha"], b.inputs["Alpha"])
    else:
        x = t.nodes.new("ShaderNodeVertexColor")
        x.layer_name = "Col"
    t.links.new(x.outputs["Color"], b.inputs["Base Color"])
    return m


def photographed(ob, name, wide, high):
    """The thing seen from the front, its foot at the bottom edge in the middle."""
    sc = bpy.context.scene
    w, h = PLACES[name][2] * SS, PLACES[name][3] * SS
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    cam.data.type, cam.data.sensor_fit, cam.data.ortho_scale = "ORTHO", "HORIZONTAL", wide
    cam.location, cam.rotation_euler = (0, -8, high / 2), (math.pi / 2, 0, 0)
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.pixel_aspect_x, sc.render.pixel_aspect_y = 1, 1
    sc.render.pixel_aspect_y = max(1.0, (high / h) / (wide / w))
    sc.render.pixel_aspect_x = max(1.0, (wide / w) / (high / h))
    sc.render.filepath = TMP
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(TMP)
    a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)[::-1]
    bpy.data.images.remove(im)
    bpy.data.objects.remove(cam)
    bpy.data.objects.remove(ob)
    return a


def smaller(a):
    h, w = a.shape[0] // SS, a.shape[1] // SS
    a = a.astype(np.float32).copy()
    a[..., :3] *= a[..., 3:]
    a = a.reshape(h, SS, w, SS, 4).mean((1, 3))
    a[..., :3] /= np.maximum(a[..., 3:], 1e-4)
    return a


def filled(a):
    """Under what is seen through goes the colour of the nearest leaves, or the edges would turn dark far off."""
    c, m = a[..., :3] * a[..., 3:], a[..., 3:].copy()
    out = a.copy()
    for k in (1, 2, 4, 8, 16, 32, 64, 128):
        for axis in (0, 1):
            c, m = (x + np.roll(x, k, axis) + np.roll(x, -k, axis) for x in (c, m))
        new = (out[..., 3:] < 0.5) & (m > 1e-3) & (out[..., :1] < 0)
        if k == 1:
            out[..., :3] = np.where(out[..., 3:] < 0.5, -1, out[..., :3])
            new = (a[..., 3:] < 0.5) & (m > 1e-3)
        out[..., :3] = np.where(new, c / np.maximum(m, 1e-6), out[..., :3])
    out[..., :3] = np.where(out[..., :3] < 0, (0.2, 0.3, 0.1), out[..., :3])
    return out


def saved(sheet, path):
    im = bpy.data.images.new("out", SIDE, SIDE, alpha=True)
    im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.ascontiguousarray(sheet[::-1]).astype(np.float32).ravel())
    im.filepath_raw, im.file_format = path, "PNG"
    im.save()
    return im


def coloured(shapes):
    me = bpy.data.meshes.new("runner")
    me.from_pydata([tuple(p) for p in shapes.v], [], shapes.f)
    layer = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    data = np.repeat(np.array([[*c, 1] for c in shapes.c], np.float32), 4, 0)
    layer.data.foreach_set("color", data.ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.materials.append(material())
    ob = bpy.data.objects.new("runner", me)
    bpy.context.collection.objects.link(ob)
    return ob


def whole_shoot(seed, image):
    """The leafy part of one cane, made as the close shape makes it."""
    from cane_card import card_mesh

    rnd = random.Random(seed)
    long_ = (SHOOT_HIGH - 0.38) / (1 - LEAFY_FROM + 0.10)
    foot = -long_ * (LEAFY_FROM - 0.10)
    line = [Vector((0, 0, foot + long_ * i / 5)) for i in range(6)]
    return card_mesh(lambda B: leaves(B, rnd, line, Vector((1, 0, 0)), 15, 6, 1.3), line, material(image))


def put(sheet, name, a):
    x, y, w, h = PLACES[name]
    sheet[y : y + h, x : x + w] = filled(smaller(a))


def main():
    sc = bpy.context.scene
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.transparent_max_bounces = 24, False, 32
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    sc.render.image_settings.color_mode = "RGBA"
    sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (1, 1, 1, 1)
    sheet = np.zeros((SIDE, SIDE, 4), np.float32)
    srgb = lambda a: np.dstack([np.clip(a[..., :3], 0, 1) ** (1 / 2.2), a[..., 3]])  # noqa: E731
    for name, seed, green, tip, dry in (
        ("dark", 3, (0.060, 0.155, 0.030), 0.97, 0),
        ("green", 5, (0.095, 0.215, 0.038), 0.99, 0),
        ("young", 8, (0.175, 0.310, 0.055), 1.05, 0),
        ("old", 11, (0.150, 0.220, 0.040), 0.60, 0.12),
        ("dry", 14, (0.150, 0.220, 0.040), 0.05, 0.85),
    ):
        put(sheet, name, srgb(painted_leaf(seed, green, tip, dry)))
    put(sheet, "cane", srgb(painted_cane(2)))
    for name, seed in (("runner", 4), ("runner2", 9)):
        w, h = PLACES[name][2:]
        high = 0.80
        put(sheet, name, photographed(coloured(runner_body(seed, high, high * w / h)), name, high * w / h, high))
    image = saved(sheet, TMP.replace("part", "half"))
    for name, seed in (("shoot", 21), ("shoot2", 34)):
        put(sheet, name, photographed(whole_shoot(seed, image), name, SHOOT_WIDE, SHOOT_HIGH))
    saved(sheet, OUT)


main()
