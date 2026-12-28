#!/usr/bin/env python3
"""One set of pictures for everything that stands in the shops: the scanned models of fetch_shop_models.py, each in its own field, and what is drawn here (packets, cartons, notebooks,
cloth, newspapers, tiles, sacks, plain colours). No brand and no real business is on any of it.

    python3 Tools/assets/make_shop_atlas.py /tmp/shop-models        # writes Art/Buildings/Shops/T_Shop_Things_{Albedo,Normal,Mask}.png and /tmp/shop-models/fields.json for make_shops.py
"""
import json, os, random, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from fetch_shop_models import IDS
SRC = sys.argv[1]; ROOT = subprocess.check_output(["git", "-C", os.path.dirname(os.path.abspath(__file__)), "rev-parse", "--show-toplevel"], text=True).strip(); OUT = f"{ROOT}/Game/Assets/_Project/Art/Buildings/Shops"; os.makedirs(OUT, exist_ok=True)
N = 4096; albedo = Image.new("RGB", (N, N), (120, 120, 120)); normal = Image.new("RGB", (N, N), (128, 128, 255)); mask = Image.new("RGBA", (N, N), (0, 255, 0, 90)); fields = {}; rnd = random.Random(4)
BIG = "BarberShopChair_01 bananas ceiling_fan plastic_monobloc_chair_01 painted_wooden_bench wooden_table_02 painted_wooden_table steel_frame_shelves_01 strawberry_chocolate_cake stationery_supplies office_notepads plastic_crate_01 plastic_crate_02 cardboard_box_01 cement_bag wooden_display_shelves_01 tool_cart Barrel_01 Television_01".split()
free = [(x * 512, y * 512, 512) for y in range(8) for x in range(8)]; taken = set()


def place(size):
    for y in range(0, N, size if size >= 512 else 512):
        for x in range(0, N, size if size >= 512 else 512):
            cells = [(x + i, y + j) for i in range(0, max(size, 512), 512) for j in range(0, max(size, 512), 512)]
            if x + size <= N and y + size <= N and not any(c in taken for c in cells):
                taken.update(cells); return x, y
    raise SystemExit("the sheet is full")


quarter = []
def field(name, size):
    if size == 256:
        if not quarter: x, y = place(512); quarter.extend([(x, y), (x + 256, y), (x, y + 256), (x + 256, y + 256)])
        x, y = quarter.pop(0)
    else: x, y = place(size)
    fields[name] = [x / N, 1 - (y + size) / N, size / N]; return x, y          # left, bottom, side: as texture coordinates


# What is drawn: large fields first, so that they fit.
def font(size): return ImageFont.truetype("/tmp/fonts/BalooChettan2.ttf", size)
def drawn(name, size, picture, smooth, metal=0, bumps=None):
    x, y = field(name, size); albedo.paste(picture.convert("RGB").resize((size, size), Image.LANCZOS), (x, y)); a = smooth if isinstance(smooth, Image.Image) else Image.new("L", (size, size), smooth); m = metal if isinstance(metal, Image.Image) else Image.new("L", (size, size), metal)
    mask.paste(Image.merge("RGBA", (m, Image.new("L", (size, size), 255), Image.new("L", (size, size), 0), a)), (x, y))
    if bumps is not None:
        h = np.asarray(bumps.convert("L").resize((size, size)).filter(ImageFilter.GaussianBlur(1))).astype(np.float32) / 255; gx, gy = np.gradient(h, axis=1) * 6, np.gradient(h, axis=0) * 6; n = np.dstack([-gx, gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True); normal.paste(Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)), (x, y))


C = [(200, 30, 34), (238, 168, 24), (28, 116, 62), (20, 82, 164), (240, 236, 220), (142, 40, 122), (232, 102, 26), (92, 56, 34), (250, 214, 64), (20, 140, 150), (225, 80, 130), (120, 170, 50)]
shade = lambda c, k: tuple(int(max(0, min(255, v * k))) for v in c)
def grid(cells, size, paint):
    im = Image.new("RGB", (size, size)); s = size // cells
    for i in range(cells * cells): t = Image.new("RGB", (s, s)); paint(ImageDraw.Draw(t), s, i, t); im.paste(t, (i % cells * s, i // cells * s))
    return im


WORDS = "TEA SOAP SALT RICE CHIPS RUSK GHEE DAL COFFEE FLOUR SUGAR SPICE SOAP PAPAD OIL NUTS MILK SEVA OATS RAGI WASH BATHS JAM HONEY".split()
def packet(d, s, i, t):
    g, m = rnd.sample(C, 2); d.rectangle((0, 0, s, s), g); k = i % 5
    if k == 0: d.ellipse((s * .12, s * .3, s * .88, s * .98), shade(m, 1.05)); d.ellipse((s * .26, s * .46, s * .74, s * .86), shade(g, 1.3))
    elif k == 1: d.rectangle((0, s * .36, s, s * .72), m); d.rectangle((0, s * .76, s, s * .8), (250, 245, 230))
    elif k == 2: d.polygon([(0, s), (s, s * .35), (s, s)], m); d.ellipse((s * .55, s * .55, s * .9, s * .9), (250, 240, 200))
    elif k == 3: [d.rectangle((0, s * (.42 + j * .12), s, s * (.47 + j * .12)), m) for j in range(5)]
    else: d.rounded_rectangle((s * .1, s * .34, s * .9, s * .9), s * .1, (248, 244, 232)); [d.ellipse((s * (.2 + .2 * j), s * .5, s * (.36 + .2 * j), s * .7), shade(m, .9 + .1 * j)) for j in range(3)]
    f = font(int(s * .26)); w = WORDS[i % len(WORDS)]; b = d.textbbox((0, 0), w, font=f); d.text(((s - b[2]) / 2, s * .02 - b[1] * .4), w, font=f, fill=(255, 250, 235) if sum(g) < 430 else (120, 16, 20)); d.rectangle((0, 0, s * .03, s), shade(g, 1.25)); d.rectangle((s * .97, 0, s, s), shade(g, .7))
drawn("packets", 1024, grid(8, 1024, packet), 120)
def cloth(d, s, i, t):
    g, m = rnd.sample(C, 2); g = shade(g, .92); a = np.zeros((s, s, 3), np.float32) + g; y, x = np.mgrid[0:s, 0:s] / s; k = i % 6
    if k == 0: a[(np.sin(x * 40) > .3)] = shade(g, .8)
    elif k == 1: a[((x * 8 % 1 - .5) ** 2 + (y * 8 % 1 - .5) ** 2) < .03] = (246, 230, 190)
    elif k == 2: a[(x * 6 % 1 < .14) | (y * 6 % 1 < .14)] = shade(m, .95)
    elif k == 3: a[np.abs((x * 5 % 1) - .5) + np.abs((y * 5 % 1) - .5) < .22] = shade(m, 1.1)
    if k != 4: a[y > .78] = (206, 160, 60); a[(y > .82) & (np.sin(x * 90) > 0) & (y < .95)] = shade(m, .8)
    else: a[:] = (240, 236, 222); a[y > .88] = (196, 150, 56)
    a *= (.9 + .1 * np.sin(y * 26 + np.sin(x * 5)))[..., None]; t.paste(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)))
drawn("cloth", 1024, grid(8, 1024, cloth), 40)
def carton(d, s, i, t):
    m = rnd.choice(C); d.rectangle((0, 0, s, s), (244, 244, 240)); k = i % 4
    if k == 0: d.rectangle((0, s * .7, s, s), m)
    elif k == 1: d.rectangle((0, 0, s * .3, s), m)
    elif k == 2: d.polygon([(0, 0), (s * .7, 0), (0, s * .8)], m)
    else: d.rectangle((0, 0, s, s * .24), m); d.rectangle((0, s * .84, s, s), shade(m, .7))
    [d.rectangle((s * .36, s * (.32 + j * .1), s * rnd.uniform(.6, .92), s * (.36 + j * .1)), (90, 96, 110)) for j in range(3)]; d.rectangle((s * .96, 0, s, s), (190, 190, 186))
drawn("cartons", 512, grid(8, 512, carton), 110)
def book(d, s, i, t):
    g, m = rnd.sample(C, 2); d.rectangle((0, 0, s, s), g); d.rectangle((0, 0, s * .1, s), shade(g, .6)); d.rounded_rectangle((s * .24, s * .14, s * .88, s * .42), s * .04, (248, 246, 236)); [d.line((s * .3, s * (.22 + j * .07), s * .82, s * (.22 + j * .07)), (110, 110, 130), 1) for j in range(3)]
    d.ellipse((s * .36, s * .54, s * .78, s * .92), m) if i % 2 else d.polygon([(s * .2, s * .9), (s * .55, s * .52), (s * .92, s * .9)], m)
drawn("books", 512, grid(8, 512, book), 120)
def paper(d, s, i, t):
    if i < 8:           # a news sheet: a head line, columns, a picture; the writing is only lines
        d.rectangle((0, 0, s, s), (226, 222, 208)); d.rectangle((s * .06, s * .05, s * .94, s * .15), rnd.choice([(150, 20, 24), (24, 40, 110), (30, 30, 30)])); d.rectangle((s * .06, s * .2, s * .8, s * .25), (40, 40, 40)); d.rectangle((s * .06, s * .3, s * .5, s * .58), shade(rnd.choice(C), .7)); d.ellipse((s * .16, s * .34, s * .4, s * .56), (190, 180, 160))
        [d.line((s * a, s * (.3 + j * .028), s * (a + .19), s * (.3 + j * .028)), (110, 108, 104), 1) for j in range(23) for a in (.54, .76)]; [d.line((s * a, s * (.62 + j * .028), s * (a + .19), s * (.62 + j * .028)), (110, 108, 104), 1) for j in range(12) for a in (.06, .3)]
    else:               # a magazine
        g, m = rnd.sample(C, 2); d.rectangle((0, 0, s, s), g); d.ellipse((s * .1, s * .3, s * .9, s * 1.2), m); d.ellipse((s * .3, s * .38, s * .7, s * .82), (232, 190, 150)); d.rectangle((s * .06, s * .05, s * .94, s * .2), (250, 240, 120)); [d.rectangle((s * .06, s * (.72 + j * .08), s * .4, s * (.76 + j * .08)), (255, 255, 255)) for j in range(3)]
drawn("papers", 512, grid(4, 512, paper), 70)
im = Image.new("RGB", (512, 512), (176, 178, 172)); d = ImageDraw.Draw(im); b = Image.new("L", (512, 512), 0); db = ImageDraw.Draw(b)
for j in range(8):
    for i in range(8): k = rnd.uniform(.96, 1.02); d.rectangle((i * 64 + 2, j * 64 + 2, i * 64 + 61, j * 64 + 61), shade((226, 230, 226), k)); db.rounded_rectangle((i * 64 + 2, j * 64 + 2, i * 64 + 61, j * 64 + 61), 4, 255)
drawn("tiles", 512, im, 205, 0, b)
a = np.zeros((512, 512, 3), np.float32) + (188, 164, 118); y, x = np.mgrid[0:512, 0:512]; w = .5 + .25 * np.sin(x * np.pi / 3) + .25 * np.sin(y * np.pi / 3); a *= (.72 + .3 * w)[..., None] * (.9 + .1 * np.random.default_rng(2).random((512, 512)))[..., None]; im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); drawn("jute", 512, im, 20, 0, Image.fromarray((w * 255).astype(np.uint8)))
def wood(ground, seed):
    r = np.random.default_rng(seed); y, x = np.mgrid[0:512, 0:512] / 512; g = np.asarray(Image.fromarray((r.random((6, 90)) * 255).astype(np.uint8)).resize((512, 512), Image.BICUBIC)).astype(np.float32) / 255; fine = np.asarray(Image.fromarray((r.random((20, 512)) * 255).astype(np.uint8)).resize((512, 512), Image.BICUBIC)).astype(np.float32) / 255
    k = .66 + .32 * g + .16 * fine; k *= np.where((x * 4 % 1) < .012, .45, 1); return Image.fromarray(np.clip(np.array(ground)[None, None] * k[..., None], 0, 255).astype(np.uint8)), Image.fromarray((np.clip(k, 0, 1) * 255).astype(np.uint8))
for name, ground, smooth in (("wood", (128, 82, 48), 90), ("plank", (158, 134, 104), 40), ("blue", (58, 112, 150), 80)): im, b = wood(ground, len(name)); drawn(name, 512, im, smooth, 0, b)
# Plain colours, 16 x 16: rows 0-5 dull, 6-10 glossy, 11-15 bare metal.
PLAIN = [(245, 243, 236), (200, 200, 196), (120, 122, 124), (34, 34, 36), (196, 24, 30), (232, 104, 26), (244, 190, 34), (110, 160, 44), (24, 104, 58), (24, 140, 150), (26, 86, 170), (92, 40, 130), (220, 70, 130), (104, 62, 36), (206, 164, 116), (232, 206, 170)]
im = Image.new("RGB", (512, 512)); sm = Image.new("L", (512, 512)); me = Image.new("L", (512, 512)); METAL = [(196, 198, 200), (150, 152, 156), (206, 152, 70), (176, 96, 60), (90, 92, 96)]
for r in range(16):
    for c in range(16): box = (c * 32, r * 32, c * 32 + 31, r * 32 + 31); ImageDraw.Draw(im).rectangle(box, shade(PLAIN[c], 1 - (r % 6) * .1) if r < 11 else METAL[c % 5]); ImageDraw.Draw(sm).rectangle(box, 50 if r < 6 else 200 if r < 11 else 175 + (c // 5) * 20); ImageDraw.Draw(me).rectangle(box, 0 if r < 11 else 255)
drawn("plain", 512, im, sm, me)
# Produce and grain seen from above: heaps are domes with this on them.
def heap(colours, size, count, seed):
    r = random.Random(seed); im = Image.new("RGB", (512, 512), shade(colours[0], .45)); d = ImageDraw.Draw(im); b = Image.new("L", (512, 512), 0); db = ImageDraw.Draw(b)
    for _ in range(count):
        x, y, a, c = r.uniform(0, 512), r.uniform(0, 512), size * r.uniform(.8, 1.2), shade(r.choice(colours), r.uniform(.8, 1.1)); e = a * r.uniform(.55, 1)
        for ox in (-512, 0, 512): d.ellipse((x - a + ox, y - e, x + a + ox, y + e), shade(c, .72)); d.ellipse((x - a * .82 + ox, y - e * .88, x + a * .7 + ox, y + e * .66), c); db.ellipse((x - a + ox, y - e, x + a + ox, y + e), 90 + r.randrange(60)); db.ellipse((x - a * .5 + ox, y - e * .5, x + a * .5 + ox, y + e * .5), 220)
    return im, b
for name, colours, size, count in (("chilli", [(170, 22, 18), (196, 34, 22), (138, 16, 14)], 16, 1500), ("greens", [(40, 110, 36), (64, 140, 44), (28, 84, 30)], 22, 900), ("cardamom", [(150, 176, 84), (126, 152, 66), (172, 190, 104)], 11, 3200), ("pepper", [(44, 34, 28), (62, 48, 38), (30, 24, 22)], 7, 7000), ("rice", [(232, 224, 204), (244, 238, 222), (214, 204, 180)], 6, 9000), ("coffee", [(120, 74, 40), (142, 92, 52), (96, 56, 30)], 9, 4500)):
    im, b = heap(colours, size, count, 7); x, y = field(name, 256); albedo.paste(im.resize((256, 256), Image.LANCZOS), (x, y)); mask.paste((0, 255, 0, 60), (x, y, x + 256, y + 256)); h = np.asarray(b.resize((256, 256)).filter(ImageFilter.GaussianBlur(1))).astype(np.float32) / 255; n = np.dstack([-np.gradient(h, axis=1) * 5, np.gradient(h, axis=0) * 5, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True); normal.paste(Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)), (x, y))
# The scanned models.
for i in IDS:
    size = 512 if i in BIG else 256; g = json.load(open(f"{SRC}/{i}/model.gltf")); m = g["materials"][0]; p = m["pbrMetallicRoughness"]; image = lambda t: Image.open(f"{SRC}/{i}/" + g["images"][g["textures"][t["index"]]["source"]]["uri"]).convert("RGB").resize((size, size), Image.LANCZOS)
    x, y = field(i, size); albedo.paste(image(p["baseColorTexture"]) if "baseColorTexture" in p else Image.new("RGB", (size, size), tuple(int(255 * v ** (1 / 2.2)) for v in p.get("baseColorFactor", [1, 1, 1])[:3])), (x, y))
    if "normalTexture" in m: normal.paste(image(m["normalTexture"]), (x, y))
    if "metallicRoughnessTexture" in p: r = image(p["metallicRoughnessTexture"]).split(); mask.paste(Image.merge("RGBA", (r[2], r[0], Image.new("L", (size, size)), r[1].point(lambda v: 255 - v))), (x, y))
albedo.save(f"{OUT}/T_Shop_Things_Albedo.png"); normal.resize((2048, 2048), Image.LANCZOS).save(f"{OUT}/T_Shop_Things_Normal.png"); mask.resize((2048, 2048), Image.BILINEAR).save(f"{OUT}/T_Shop_Things_Mask.png"); json.dump(fields, open(f"{SRC}/fields.json", "w")); print(len(fields), "fields", len(taken), "of 64")
