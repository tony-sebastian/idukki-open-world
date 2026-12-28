"""The leaves of the trees and shrubs of Idukki: one picture sheet, on which every field is a whole spray (a branch end with its leaves), a frond or a vine, not a single leaf.

Run:  blender -b -P Tools/blender/make_leaf_sheet.py -- <output folder> [preview.png]
Writes T_Leaves_Idukki_Albedo.png (4096 x 4096, with transparency) and leaves.json (where each field is: left, bottom, width, height). make_trees.py puts the fields on cards.
Every leaf here is modelled with its own outline, midrib and fold, and laid out as it grows on that kind; the picture is taken from above. Sizes and shapes follow the species, from common botanical knowledge.
"""
import bpy, json, math, os, random, sys
import numpy as np
from mathutils import Matrix, Vector
OUT, *REST = sys.argv[sys.argv.index("--") + 1:]; PI = math.pi; rnd = random.Random(1); N, UNIT, SS = 4096, 512, 2
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene


class Spray:
    """Drawn in a field 1 wide and h high, the cut end of the branch at (0, 0), growing towards +Y. z is only which leaf lies over which, and how light it is."""
    def __init__(self): self.v, self.f, self.c = [], [], []
    def poly(self, pts, colour): i = len(self.v); self.v += [tuple(p) for p in pts]; self.f.append(tuple(range(i, i + len(pts)))); self.c.append(colour)
    def stem(self, a, b, w, colour=(.23, .17, .10), z=0.): d = Vector((b[0] - a[0], b[1] - a[1])).normalized(); n = Vector((-d.y, d.x)); self.poly([(a[0] + n.x * w, a[1] + n.y * w, z), (a[0] - n.x * w, a[1] - n.y * w, z), (b[0] - n.x * w * .6, b[1] - n.y * w * .6, z), (b[0] + n.x * w * .6, b[1] + n.y * w * .6, z)], colour)
    def leaf(self, at, angle, length, width, colour, z, shape="oval", bend=0., vein=(1.25, 1.22, 1.0), tip=0.):
        """angle: 90 is straight up. The two halves catch the light differently, the rib is pale."""
        n = 7; a = math.radians(angle); pts, dirs, p = [], [], Vector(at)
        for i in range(n + 1): t = i / n; d = a + math.radians(bend) * t; dirs.append(Vector((-math.sin(d), math.cos(d)))); pts.append(p.copy()); p = p + Vector((math.cos(d), math.sin(d))) * length / n
        prof = {"oval": lambda t: math.sin(PI * t ** .85) ** .8, "lance": lambda t: math.sin(PI * t ** .7) ** .9, "obovate": lambda t: math.sin(PI * t ** 1.45) ** .8, "round": lambda t: math.sin(PI * t ** .8) ** .55, "heart": lambda t: (1 - t) ** .8 * min(1, t * 9) * 1.35, "strap": lambda t: min(1, t * 6) * (1 - t ** 5) ** .8, "fish": lambda t: t ** .9 * (1.0 if t < .97 else .8), "rhomb": lambda t: min(t / .35, (1 - t) / .65) if t > 0 else 0}[shape]
        w = [max(0., prof(i / n)) * width * .5 for i in range(n + 1)]; light = rnd.uniform(.86, 1.12); side = 1 if math.cos(a) > 0 else -1
        for s in (1, -1):
            k = light * (1.10 if s * side > 0 else .84); q = [(*(pts[i] + dirs[i] * w[i] * s), z) for i in range(n + 1)]
            for i in range(n):
                e = k * (.90 + .16 * i / n); self.poly([(*pts[i], z + .0004), (*pts[i + 1], z + .0004), q[i + 1], q[i]] if s > 0 else [q[i], q[i + 1], (*pts[i + 1], z + .0004), (*pts[i], z + .0004)], tuple(c * e for c in colour))
        r = max(.0012, width * .025); [self.poly([(*(pts[i] + dirs[i] * r), z + .001), (*(pts[i] - dirs[i] * r), z + .001), (*(pts[i + 1] - dirs[i + 1] * r * .6), z + .001), (*(pts[i + 1] + dirs[i + 1] * r * .6), z + .001)], tuple(min(1, c * light * v + .03) for c, v in zip(colour, vein))) for i in range(n)]
        return pts[-1]


FINE = .62            # how large a leaf is beside its spray: a spray is some 1.6 m of branch
def hue(base, spread=.10): k = rnd.uniform(1 - spread, 1 + spread); return (base[0] * k * rnd.uniform(.9, 1.15), base[1] * k, base[2] * k * rnd.uniform(.85, 1.1))
def deep(i, n): return .30 + .70 * i / max(1, n - 1)           # what lies underneath is in shade
def dim(c, k): return tuple(x * k for x in c)


def twigs(s, count, reach, spread=(28, 62), top=.80, w=.0075):
    """A branch with side twigs left and right. Returns the points along them where leaves sit: (x, y, direction, how far out)."""
    s.stem((0, 0), (rnd.uniform(-.02, .02), top), w); spots = []
    for k in range(count):
        t = .10 + .84 * k / count; side = 1 if k % 2 else -1; a = 90 - side * rnd.uniform(*spread); L = reach * (1.05 - .55 * t) * rnd.uniform(.85, 1.1); a0 = (0, t * top); m = (a0[0] + math.cos(math.radians(a)) * L, a0[1] + math.sin(math.radians(a)) * L); s.stem(a0, m, w * .5)
        for j in range(9): u = .16 + .84 * j / 8; spots.append((a0[0] + (m[0] - a0[0]) * u, a0[1] + (m[1] - a0[1]) * u, a, u))
    for j in range(11): spots.append((0, top * (.15 + .85 * j / 10), 90, j / 10))
    return spots
def leafy(colour, size, width, shape="oval", count=9, reach=.40, open_=(30, 75), per=2, bend=0, droop=0, young=None, spread=(28, 62), h=.80):
    def draw():
        s = Spray(); spots = twigs(s, count, reach, spread, h); rnd.shuffle(spots); n = len(spots) * per; i = 0
        for x, y, a, u in spots:
            for side in ((1, -1) if per == 2 else (rnd.choice((1, -1)),)):
                L = rnd.uniform(*size) * FINE; c = young if young and u > .85 and rnd.random() < .45 else colour; s.leaf((x, y), a + side * rnd.uniform(*open_) - (droop if math.cos(math.radians(a)) > 0 else -droop), L, L * width, dim(hue(c), deep(i, n)), .01 + i * .002, shape, bend * side); i += 1
        return s
    return draw
def rosettes(colour, size, width, shape, count, leaves, reach=.40, young=None, droop=0, colour2=None):
    """Leaves in whorls at the ends of the twigs: mango, jack, teak."""
    def draw():
        s = Spray(); ends = [(x, y, a) for x, y, a, u in twigs(s, count, reach) if u > .97 or (u > .3 and rnd.random() < .42)]; rnd.shuffle(ends); i, n = 0, len(ends) * leaves
        for e, (x, y, a) in enumerate(ends):
            c = young if young and rnd.random() < .09 else colour
            for k in range(leaves): L = rnd.uniform(*size) * FINE; s.leaf((x, y), a + (k - (leaves - 1) / 2) * 300 / leaves + rnd.uniform(-9, 9), L, L * width, dim(hue(c), .5 + .5 * e / max(1, len(ends) - 1) * (.8 + .2 * k / leaves)), .01 + i * .002, shape, rnd.uniform(-14, 14)); i += 1
        return s
    return draw
def pinnate(colour, pairs, leaflet, width, shape="lance", count=7, L=(.30, .42), droop=8, top=.8, flowers=None, twice=False, reach=.26):
    """Feather leaves: neem and red cedar; with twice, the fern-fine ones of gulmohar and jacaranda."""
    def draw():
        s = Spray(); spots = [q for q in twigs(s, count, reach, h if False else (30, 60), top) if q[3] > .3]; rnd.shuffle(spots); spots = spots[:count * 4]; n = len(spots); i = 0
        for e, (x, y, a, u) in enumerate(spots):
            side = rnd.choice((1, -1)); a2 = a + side * rnd.uniform(15, 65); l = rnd.uniform(*L); k0 = deep(e, n); p = Vector((x, y)); step = l / pairs; d = math.radians(a2)
            for j in range(pairs):
                d -= math.radians(droop / pairs) * (1 if math.cos(d) > 0 else -1); q = p + Vector((math.cos(d), math.sin(d))) * step; s.stem(p, q, .0018, dim((.42, .46, .20), k0), .01 + e * .02); size = leaflet * math.sin(PI * (.18 + .74 * j / pairs)) ** .6
                for sd in (1, -1):
                    if twice:
                        m, dd = q.copy(), d + sd * math.radians(62)
                        for _ in range(6): r = m + Vector((math.cos(dd), math.sin(dd))) * size / 6; [s.leaf(m, math.degrees(dd) + w * 60, size * .20, size * .085, dim(hue(colour), k0), .012 + e * .02, "oval") for w in (1, -1)]; m = r
                    else: s.leaf(q, math.degrees(d) + sd * rnd.uniform(48, 66), size, size * width, dim(hue(colour), k0), .012 + e * .02 + j * .0005, shape, -sd * 10)
                p = q
        if flowers: flowers(s, spots, n)
        return s
    return draw
def three(colour, size, width, shape="rhomb", count=8, reach=.38, flowers=None, h=.8, keep=.75):
    """Leaves of three: murikku and rubber."""
    def draw():
        s = Spray(); spots = [q for q in twigs(s, count, reach, (30, 60), h) if q[3] > .15 and rnd.random() < keep]; rnd.shuffle(spots); n = len(spots)
        for i, (x, y, a, u) in enumerate(spots):
            a2 = a + rnd.choice((1, -1)) * rnd.uniform(20, 70); l = rnd.uniform(*size) * FINE; q = (x + math.cos(math.radians(a2)) * l * .55, y + math.sin(math.radians(a2)) * l * .55); s.stem((x, y), q, .002, dim((.40, .44, .20), deep(i, n)), .01 + i * .006)
            for k in (1, -1, 0): s.leaf(q, a2 + k * 72, l * (1 if k == 0 else .88), l * width, dim(hue(colour), deep(i, n)), .012 + i * .006 + (.002 if k == 0 else 0), shape)
        if flowers: flowers(s, spots, n)
        return s
    return draw
def bloom(colour, centre, size, petals=5, per=5, share=.55, ends=.0, hang=0):
    def draw(s, spots, n):
        for x, y, a, u in spots:
            if u < ends or rnd.random() > share: continue
            for k in range(per): b = (x + rnd.gauss(0, .034) , y + rnd.gauss(0, .034) - hang * k / per); t = rnd.uniform(0, 360); z = .8 + rnd.random() * .1; l = size * rnd.uniform(.8, 1.2); c = hue(colour, .14); [s.leaf(b, t + j * 360 / petals, l, l * .62, c, z + j * .0003, "obovate", 0, (1.1, 1.05, 1.0)) for j in range(petals)]; s.leaf(b, t, l * .3, l * .3, centre, z + .004, "round")
    return draw
def feathery(colour, back):          # silver oak: fern-like leaves, silver beneath
    def draw():
        s = Spray(); spots = [q for q in twigs(s, 8, .34, (26, 55), .82) if q[3] > .2]; rnd.shuffle(spots); n = len(spots)
        for i, (x, y, a, u) in enumerate(spots):
            a2 = a + rnd.choice((1, -1)) * rnd.uniform(15, 60); l = rnd.uniform(.20, .29); c = back if rnd.random() < .30 else colour; d = math.radians(a2); p = Vector((x, y))
            for j in range(9):
                q = p + Vector((math.cos(d), math.sin(d))) * l / 9; s.stem(p, q, .002, dim(c, deep(i, n)), .01 + i * .01); m = l * .34 * math.sin(PI * (.14 + .8 * j / 9))
                for sd in (1, -1): e = s.leaf(q, a2 + sd * 48, m, m * .16, dim(hue(c), deep(i, n)), .012 + i * .01, "lance", -sd * 12); s.leaf(q + (e - q) * .45, a2 + sd * 20, m * .5, m * .10, dim(hue(c), deep(i, n)), .012 + i * .01, "lance")
                p = q
        return s
    return draw
def bamboo():
    s = Spray(); spots = twigs(s, 9, .42, (24, 60), .84, .005); rnd.shuffle(spots); n = len(spots) * 2
    for i in range(n): x, y, a, u = spots[i // 2]; s.leaf((x, y), a + rnd.uniform(-55, 55) - 22 * (1 if math.cos(math.radians(a)) > 0 else -1), rnd.uniform(.13, .22), rnd.uniform(.016, .024), dim(hue((.30, .44, .13), .16), deep(i, n)), .01 + i * .002, "lance", rnd.uniform(-20, 20))
    return s
def frond(colour, count, leaflet, width, h, droop, thick=.011, stiff=1.):          # palm fronds: long narrow fields
    def draw():
        s = Spray(); L = h * .97; s.stem((0, 0), (0, L), thick, (.42, .46, .18), .5)
        for i in range(count):
            t = .10 + .895 * i / count; l = leaflet * math.sin(PI * (.16 + .80 * t)) ** .55; y = t * L
            for sd in (1, -1): a = 90 - sd * (66 - 40 * t ** 2.2) * stiff + rnd.uniform(-4, 4); s.leaf((sd * .003, y), a, l * rnd.uniform(.93, 1.05), width, dim(hue(colour, .13), .74 + .26 * (sd * .5 + .5)), .1 + i * .001 + sd * .0003, "strap", -sd * droop, (1.3, 1.25, 1.1))
        return s
    return draw
def fishtail():
    s = Spray(); h = 2.0; s.stem((0, 0), (0, h * .95), .011, (.34, .40, .15), .4)
    for i in range(11):
        t = .12 + .82 * i / 11; l = .50 * math.sin(PI * (.2 + .72 * t)); y = t * h * .95
        for sd in (1, -1):
            a = 90 - sd * rnd.uniform(46, 58); p = Vector((0, y)); d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)))); s.stem(p, p + d * l, .004, (.34, .42, .15), .2 + i * .01)
            for j in range(6):
                q = p + d * l * (.2 + .8 * j / 5)
                for w in (1, -1): s.leaf(q, a + w * rnd.uniform(24, 46), .125, .085, dim(hue((.13, .30, .07), .12), rnd.uniform(.75, 1.05)), .21 + i * .01 + j * .001, "fish", 0, (1.15, 1.15, 1.1))
    return s
def vine():             # pepper on a trunk: heart leaves lying over one another like tiles, green strings of berries
    s = Spray(); spots = [(rnd.uniform(-.40, .40), rnd.uniform(.0, .93)) for _ in range(150)]; spots.sort(key=lambda p: -p[1])
    for i, (x, y) in enumerate(spots):
        s.leaf((x, y + .07), rnd.uniform(-130, -50), rnd.uniform(.11, .15), rnd.uniform(.085, .11), dim(hue((.12, .29, .08), .16), .6 + .4 * rnd.random()), .01 + i * .002, "heart")
        if rnd.random() < .16: [s.leaf((x + .02 + rnd.uniform(-.004, .004), y + .02 - k * .009), 0, .011, .011, hue((.30, .42, .10)), .5 + i * .001, "round") for k in range(9)]
    return s
def cannabis():         # hands of narrow leaflets, and pale heads at the tips
    s = Spray(); spots = [q for q in twigs(s, 8, .36, (30, 58), .86) if rnd.random() < .5]; rnd.shuffle(spots); n = len(spots)
    for i, (x, y, a, u) in enumerate(spots):
        a2 = a + rnd.choice((1, -1)) * rnd.uniform(10, 55); l = rnd.uniform(.11, .17)
        for k in (3, -3, 2, -2, 1, -1, 0): s.leaf((x, y), a2 + k * 27, l * (1 - .13 * abs(k)), l * .15, dim(hue((.15, .31, .08)), deep(i, n)), .01 + i * .006 + (3 - abs(k)) * .0005, "lance")
        if u > .85: [s.leaf((x + rnd.gauss(0, .010), y + rnd.gauss(.012, .02)), rnd.uniform(40, 140), .04, .018, hue((.36, .42, .16)), .7 + j * .002, "oval") for j in range(12)]
    return s
def tea():
    s = Spray(); n = 170
    for i in range(n): x = rnd.uniform(-.45, .45); y = rnd.uniform(.02, .86) * (1 - abs(x) * .25); young = y > .66 or rnd.random() < .2; s.leaf((x, y), 90 + rnd.uniform(-70, 70), rnd.uniform(.08, .12), rnd.uniform(.03, .042), dim(hue((.34, .50, .12) if young else (.10, .25, .07), .12), .55 + .45 * i / n), .01 + i * .002, "oval")
    return s


JACK, MANGO = (.105, .235, .055), (.12, .255, .065)
FIELDS = {           # name: (width, height in units of 512, drawing)
    "Jackfruit": (2, 2, rosettes(JACK, (.17, .23), .50, "obovate", 13, 8, .40, (.30, .42, .10))), "Mango": (2, 2, rosettes(MANGO, (.23, .31), .235, "lance", 12, 11, .38, (.36, .20, .10))), "Anjili": (2, 2, leafy((.13, .27, .07), (.16, .23), .52, "oval", 12, .40)), "SilverOak": (2, 2, feathery((.25, .33, .17), (.52, .55, .46))),
    "Murikku": (2, 2, three((.20, .37, .09), (.12, .17), .86, "rhomb", 9, .40, keep=.62)), "Teak": (2, 2, rosettes((.24, .36, .12), (.27, .37), .60, "oval", 10, 5, .36)), "Eucalyptus": (2, 2, leafy((.26, .36, .20), (.19, .28), .13, "lance", 9, .42, (15, 55), 2, 25, 38)), "Bamboo": (2, 2, bamboo),
    "RedCedar": (2, 2, pinnate((.20, .34, .09), 11, .075, .32, "lance", 9, (.24, .33), 26)), "Karuna": (2, 2, leafy((.17, .31, .10), (.17, .25), .42, "lance", 12, .40, (35, 80))), "Gulmohar": (2, 2, pinnate((.17, .33, .07), 9, .085, .3, "oval", 7, (.28, .38), 20, .8, bloom((.80, .09, .02), (.95, .62, .15), .030, 5, 6, .62, .45), True)), "Jacaranda": (2, 2, pinnate((.20, .35, .10), 9, .08, .3, "oval", 6, (.26, .36), 16, .8, bloom((.40, .27, .78), (.75, .68, .92), .024, 5, 9, .85, .2), True)),
    "TulipTree": (1, 1, pinnate((.12, .27, .06), 6, .085, .48, "oval", 9, (.22, .30), 12, .8, bloom((.86, .20, .03), (.98, .66, .10), .044, 5, 6, .30, .75))),
    "Coconut": (1, 2, frond((.22, .37, .07), 74, .47, .020, 2.0, 24)), "Arecanut": (1, 2, frond((.13, .29, .06), 34, .47, .050, 2.0, 18)), "Fishtail": (1, 2, fishtail), "PepperVine": (1, 1, vine), "Rubber": (1, 1, three((.15, .30, .07), (.22, .29), .42, "lance", 8, .36)), "Coffee": (1, 1, leafy((.08, .22, .05), (.24, .32), .42, "oval", 8, .40, (50, 80), 2)), "Tea": (1, 1, tea), "Cannabis": (1, 1, cannabis), "Cocoa": (1, 1, leafy((.14, .28, .07), (.36, .46), .36, "obovate", 6, .36, (30, 70), 2, 0, 30, (.50, .26, .12))),
    "Konna": (1, 1, pinnate((.20, .36, .08), 5, .13, .5, "oval", 6, (.26, .34), 14, .8, bloom((.92, .70, .05), (.98, .86, .30), .030, 5, 9, .9, .3, .16))),
}


SHADE = {"Gulmohar": .88, "Jacaranda": .88, "Konna": .90, "TulipTree": .80, "SilverOak": .60}
def draw(name, w, h, make):
    rnd.seed(sum(map(ord, name)) * 7); s = make(); me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); layer = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER"); data = np.ones((len(me.loops), 4), np.float32); i = 0
    for p, c in zip(me.polygons, s.c): data[i:i + p.loop_total, :3] = c; i += p.loop_total
    layer.data.foreach_set("color", data.ravel()); me.color_attributes.active_color = layer; o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    sc.render.resolution_x, sc.render.resolution_y = w * UNIT * SS, h * UNIT * SS; cam.data.ortho_scale = max(w, h) / w; cam.location = (0, h / w * .5, 20); path = f"/tmp/leaf_{name}.png"; sc.render.filepath = path; bpy.ops.render.render(write_still=True); img = bpy.data.images.load(path); a = np.empty(img.size[0] * img.size[1] * 4, np.float32); img.pixels.foreach_get(a); a = a.reshape(img.size[1], img.size[0], 4)
    # A little unevenness, as leaves have, and less of the paint-box: darker, not so pure a green.
    g = np.random.default_rng(3); H, W = a.shape[:2]; spots = np.repeat(np.repeat(g.normal(0, .055, (H // 8, W // 8)), 8, 0), 8, 1) + np.repeat(np.repeat(g.normal(0, .05, (H // 2, W // 2)), 2, 0), 2, 1); grey = a[..., :3].mean(2, keepdims=True); a[..., :3] = np.clip((a[..., :3] * .84 + grey * .16) * SHADE.get(name, .84) * (1 + spots[..., None]), 0, 1)
    a[..., :3] *= a[..., 3:]; a = a.reshape(h * UNIT, SS, w * UNIT, SS, 4).mean((1, 3)); a[..., :3] /= np.maximum(a[..., 3:], 1e-4); bpy.data.objects.remove(o); bpy.data.images.remove(img)
    # Under what is transparent goes the colour of the nearest leaves, or far off the edges would turn dark.
    low = [(a[..., :3] * a[..., 3:], a[..., 3:])]
    while min(low[-1][0].shape[:2]) > 1: c, m = low[-1]; H, W = c.shape[0] // 2, c.shape[1] // 2; low.append((c[:H * 2, :W * 2].reshape(H, 2, W, 2, 3).sum((1, 3)), m[:H * 2, :W * 2].reshape(H, 2, W, 2, 1).sum((1, 3))))
    fill = low[-1][0] / np.maximum(low[-1][1], 1e-6)
    for c, m in reversed(low[:-1]): up = np.repeat(np.repeat(fill, 2, 0), 2, 1)[:c.shape[0], :c.shape[1]]; fill = np.where(m > .02 * m.max(), c / np.maximum(m, 1e-6), up)
    a[..., :3] = np.where(a[..., 3:] > .5, a[..., :3], fill); return a


cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); cam.data.type = "ORTHO"; cam.data.clip_end = 50; bpy.context.collection.objects.link(cam); sc.camera = cam; sc.render.engine = "BLENDER_WORKBENCH"; sc.render.film_transparent = True; sc.display.shading.light = "FLAT"; sc.display.shading.color_type = "VERTEX"; sc.display.render_aa = "OFF"; sc.view_settings.view_transform = "Standard"; sc.render.image_settings.color_mode = "RGBA"; sc.display.shading.show_backface_culling = False
sheet = np.zeros((N, N, 4), np.float32); sheet[..., :3] = (.2, .3, .12); taken = np.zeros((8, 8), bool); where = {}
for name, (w, h, make) in sorted(FIELDS.items(), key=lambda q: -q[1][0] * q[1][1]):
    r, c = next((r, c) for r in range(0, 9 - h) for c in range(0, 9 - w) if not taken[r:r + h, c:c + w].any() and (w < 2 or c % 2 == 0) and r % h == 0); taken[r:r + h, c:c + w] = True; sheet[r * UNIT:(r + h) * UNIT, c * UNIT:(c + w) * UNIT] = draw(name, w, h, make); where[name] = [c / 8, r / 8, w / 8, h / 8]; print("LEAVES", name, round(float((sheet[r * UNIT:(r + h) * UNIT, c * UNIT:(c + w) * UNIT, 3] > .4).mean()), 2), flush=True)
def save(px, path): im = bpy.data.images.new("out", px.shape[1], px.shape[0], alpha=True); im.alpha_mode = "CHANNEL_PACKED"; im.pixels.foreach_set(px.astype(np.float32).ravel()); im.filepath_raw = path; im.file_format = "PNG"; im.save()
os.makedirs(OUT, exist_ok=True); save(sheet, os.path.join(OUT, "T_Leaves_Idukki_Albedo.png")); json.dump(where, open(os.path.join(OUT, "leaves.json"), "w"), indent=1)
if REST: p = sheet[::3, ::3].copy(); p[..., :3] = p[..., :3] * p[..., 3:] + .42 * (1 - p[..., 3:]); p[..., 3] = 1; save(p, REST[0])
