"""Draws the grasses of the roadside in Idukki as pictures for the grass clumps: eight of them on one sheet, T_Grass_Idukki_Albedo.png (2048 x 1024, four across, two up).

Run:  python3 Tools/assets/make_grass_sheet.py <output folder>
Row 1 (bottom): short grass, wiry grass, carpet grass with broad blades, mixed weeds. Row 2: guinea grass, lemongrass, grass in seed, fern.
The foot of every picture is ragged and fades out, so that no straight line shows where a card enters the ground. Colour lies under the holes too, or the edges turn dark far off.
"""
import cairocffi as cairo, math, os, random, sys
import numpy as np
from PIL import Image, ImageFilter
OUT = sys.argv[1]; W, H, S = 2048, 1024, 512; R = random.Random(41)

def mix(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b))
def blade(c, x, y, lean, tall, wide, foot, tip, bend=.35, fold=True):
    """One blade from (x, y) upwards: two curves that meet in a point, light on one side of the middle rib, dark at the foot."""
    ex, ey = x + lean * tall, y - tall * math.sqrt(max(.1, 1 - min(.85, lean * lean * .6))); mx, my = x + lean * tall * bend * .4, y - tall * .62
    for side, shade in ((1, 1.0), (-1, .80)) if fold else ((0, 1.0),):
        c.new_path(); w = wide / 2
        if side: c.move_to(x, y); c.curve_to(x, y - tall * .3, mx, my, ex, ey); c.curve_to(mx + side * w * 1.1, my, x + side * w, y - tall * .3, x + side * w * .7, y)
        else: c.move_to(x - w * .7, y); c.curve_to(x - w, y - tall * .3, mx - w * 1.1, my, ex, ey); c.curve_to(mx + w * 1.1, my, x + w, y - tall * .3, x + w * .7, y)
        c.close_path(); g = cairo.LinearGradient(0, y, 0, ey); k = R.uniform(.88, 1.12); g.add_color_stop_rgb(0, *[v * .45 * shade for v in foot]); g.add_color_stop_rgb(.35, *[v * .85 * shade * k for v in mix(foot, tip, .3)]); g.add_color_stop_rgb(1, *[min(1, v * shade * k) for v in tip]); c.set_source(g); c.fill()

def tuft(c, n, tall, wide, foot, tip, spread, lean, dry=.12):
    order = sorted(range(n), key=lambda i: R.random())
    for i in order:
        t = R.gauss(0, .5); t = max(-1, min(1, t)); x = S / 2 + t * spread * S * .5; h = tall * S * R.uniform(.55, 1) * (1 - .30 * abs(t)); f, p = foot, tip
        if R.random() < dry: f, p = (.42, .36, .16), (.68, .60, .32)
        blade(c, x, S - 4, t * lean + R.uniform(-.22, .22), h, wide * S * R.uniform(.7, 1.2), f, p, R.uniform(.1, .6))

GREEN, LIGHT = (.16, .27, .06), (.40, .52, .16)
def short(c): tuft(c, 95, .62, .016, GREEN, LIGHT, .86, .55)
def wiry(c): tuft(c, 130, .80, .009, (.20, .28, .09), (.46, .53, .22), .70, .75, .2)
def carpet(c): tuft(c, 60, .50, .032, (.14, .27, .06), (.34, .50, .13), .90, .8, .06)
def weeds(c):
    tuft(c, 55, .55, .014, GREEN, LIGHT, .86, .6)
    for _ in range(13):          # touch-me-not and other small herbs among the grass
        x = S * R.uniform(.15, .85); y = S - 6; h = S * R.uniform(.3, .62); lean = R.uniform(-.25, .25); c.set_line_width(3); c.set_source_rgb(.22, .24, .10); c.move_to(x, y); c.line_to(x + lean * h, y - h); c.stroke()
        for k in range(13):
            t = .3 + .7 * k / 13; px, py = x + lean * h * t, y - h * t; s = S * .021 * (1.25 - t * .6)
            for d in (-1, 1): c.save(); c.translate(px, py); c.rotate(d * 1.0 - math.pi / 2); c.scale(s * 1.7, s * .55); c.arc(1, 0, 1, 0, 2 * math.pi); c.restore(); v = R.uniform(.8, 1.15); c.set_source_rgb(.17 * v, .33 * v, .09 * v); c.fill()
        if R.random() < .5: c.arc(x + lean * h, y - h, S * .014, 0, 7); c.set_source_rgb(.80, .48, .70); c.fill()
def guinea(c): tuft(c, 62, .97, .026, (.17, .29, .07), (.42, .55, .17), .62, .8, .1)
def lemon(c): tuft(c, 95, .96, .015, (.24, .33, .13), (.52, .60, .30), .46, .95, .14)
def seeding(c):
    tuft(c, 60, .62, .012, (.20, .28, .08), (.45, .51, .19), .72, .6, .22)
    for _ in range(17):
        x = S * R.uniform(.22, .78); h = S * R.uniform(.62, .96); lean = R.uniform(-.28, .28); ex, ey = x + lean * h, S - 4 - h; c.set_line_width(2.4); c.set_source_rgb(.45, .46, .20); c.move_to(x, S - 4); c.curve_to(x, S - h * .5, x + lean * h * .5, S - h * .8, ex, ey); c.stroke()
        for k in range(24): t = k / 24; a = R.uniform(-.9, .9); px, py = x + lean * h * (1 - t * .25), S - 4 - h * (1 - t * .25); c.set_line_width(3.2); v = R.uniform(.85, 1.15); c.set_source_rgb(.62 * v, .53 * v, .30 * v); c.move_to(px, py); c.line_to(px + math.sin(a) * S * .022, py - math.cos(a) * S * .02); c.stroke()
def fern(c):
    for j in sorted(range(11), key=lambda i: R.random()):
        lean = -1.15 + 2.3 * j / 10 + R.uniform(-.08, .08); h = S * R.uniform(.72, .95) * (1 - .18 * abs(lean)); v = R.uniform(.72, 1.1); x0, y0 = S / 2 + lean * 14, S - 4; n = 26; last = None
        for k in range(n):
            t = k / (n - 1); a = lean * (.55 + .75 * t); last = (x0, y0) if last is None else (last[0] + math.sin(a) * h / n, last[1] - math.cos(a) * h / n); s = S * .115 * math.sin(math.pi * min(1, .12 + t * .88)) ** .8
            for d in (-1, 1):
                c.save(); c.translate(*last); c.rotate(a + d * 1.25); c.move_to(-3.2, 0); c.curve_to(-6, -s * .5, -2, -s * .9, 0, -s); c.curve_to(3, -s * .8, 6, -s * .4, 3.2, 0); c.close_path(); w = v * R.uniform(.86, 1.1) * (.55 + .45 * t); c.set_source_rgb(.19 * w, .37 * w, .10 * w); c.fill(); c.restore()

sheet = np.zeros((H, W, 4), np.float32)
for i, draw in enumerate((short, wiry, carpet, weeds, guinea, lemon, seeding, fern)):
    im = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S); c0 = cairo.Context(im); c0.translate(S * .10, 0); c0.scale(.80, 1); draw(c0); a = np.frombuffer(im.get_data(), np.uint8).reshape(S, S, 4)[..., [2, 1, 0, 3]].astype(np.float32) / 255; al = a[..., 3:]; rgb = a[..., :3] / np.maximum(al, 1e-3)
    y, x = np.mgrid[0:S, 0:S]; rag = np.interp(x[0], np.arange(0, S + 1, 8), np.random.default_rng(i).uniform(6, 46, S // 8 + 1)); al = al * np.clip((S - y - rag[None, :] * .5) / 40, 0, 1)[..., None]          # the foot
    img = Image.fromarray((np.concatenate([rgb * (al > .3), (al > .3)], 2).clip(0, 1) * 255).astype(np.uint8), "RGBA"); fill = np.zeros((S, S, 3), np.float32); got = np.zeros((S, S, 1), np.float32)
    for r in (3, 9, 30, 120): b = np.asarray(img.filter(ImageFilter.GaussianBlur(r)), np.float32) / 255; w = b[..., 3:]; new = (got < .5) & (w > .02); fill = np.where(new, b[..., :3] / np.maximum(w, 1e-3), fill); got = np.where(new, 1, got)
    rgb = np.where(al > .5, rgb, fill); c, r0 = i % 4, 1 - i // 4; sheet[r0 * S:(r0 + 1) * S, c * S:(c + 1) * S] = np.concatenate([rgb, al], 2)
Image.fromarray((sheet.clip(0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "T_Grass_Idukki_Albedo.png")); print("GRASS ok", [round(float((sheet[(1 - i // 4) * S:(2 - i // 4) * S, (i % 4) * S:(i % 4 + 1) * S, 3] > .4).mean()), 2) for i in range(8)])
