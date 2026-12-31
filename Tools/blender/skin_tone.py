"""Skin pictures of a Rocketbox body, repainted for a man or woman of Kerala.

    python3 Tools/blender/skin_tone.py <rocketbox textures folder> <regions.json from make_man.py> <out folder> [tone.json] [--shirt
    <textures folder of the man whose shirt is worn>]

The Microsoft Rocketbox people (MIT) are photographed skin on an artist's body, which is why they read as real. Their skin is
European. This keeps every pore, vein and knuckle and changes only what melanin changes: how much of each colour the skin gives
back. Palms and soles stay lighter, as they are on a brown hand. Hair, brows and stubble go black, eyes dark brown, and the swim
trunks (which carry lettering) become a plain boxer.

Runs in ordinary Python (numpy, Pillow, scipy), not in Blender: it is pictures only.
"""

import glob
import json
import os
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter

SRC, REGIONS, OUT = sys.argv[1], json.loads(Path(sys.argv[2]).read_text(encoding="utf-8")), sys.argv[3]
TONE = {
    "skin": [150, 103, 74],  # the body's average colour afterwards, sRGB: a medium Kerala brown
    "palm": 0.42,  # how far palms and soles go towards the tone (1 would be as dark as the rest)
    "hair": 0.30,
    "iris": [58, 36, 22],
    "boxer": [34, 42, 74],
    "grey": 0.0,  # how grey the hair has gone, 0 to 1 (fair hair only so far: the woman)
    "fair": 0,
}  # 1 where the library's hair is fair (the woman): found by colour and made black
SHIRT = sys.argv[sys.argv.index("--shirt") + 1] if "--shirt" in sys.argv else None
if len(sys.argv) > 4 and not sys.argv[4].startswith("--"):
    TONE.update(json.loads(Path(sys.argv[4]).read_text(encoding="utf-8")))
os.makedirs(OUT, exist_ok=True)


def lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def load(part):
    return np.asarray(Image.open(glob.glob(os.path.join(SRC, f"*_{part}_color.tga"))[0]).convert("RGB")).astype(np.float32) / 255


def save(a, name):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name))
    print("SKIN", name, a.shape[1], "x", a.shape[0])


def region(tris, size, soft=0.0):
    """The triangles of the mesh that lie in a region, drawn into the picture's own layout."""
    im = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(im)
    for t in tris:
        d.polygon([(u * size, (1 - v) * size) for u, v in t], fill=255, outline=255)
    a = np.asarray(im).astype(np.float32) / 255
    return gaussian_filter(a, soft) if soft else a


def is_skin(a, floor):
    return (a[..., 0] > a[..., 1]) & (a[..., 1] > a[..., 2]) & (a[..., 0] - a[..., 2] > 0.08) & (a.max(-1) > floor)


def unstrapped(before, after, where):
    """The thin straps of the library woman's swimsuit, painted on her skin, painted over with the skin beside them: her neck and
    shoulders show above what she wears in the game. Magenta gives back more blue than green; skin never does. The broad cloth of
    the swimsuit is left: it lies under her clothes, where the skin is taken away."""
    strap = (before[..., 0] - before[..., 1] > 0.10) & (before[..., 2] - before[..., 1] > 0.03) & where
    broad = gaussian_filter(strap.astype(np.float32), 14) > 0.42
    thin = strap & ~broad
    grown = gaussian_filter(thin.astype(np.float32), 2.5) > 0.08
    clear = (~grown & ~strap & where).astype(np.float32)
    beside = gaussian_filter(after * clear[..., None], (9, 9, 0)) / np.maximum(gaussian_filter(clear, 9), 1e-3)[..., None]
    soft = np.clip(gaussian_filter(grown.astype(np.float32), 1.5) * 1.6, 0, 1)[..., None]
    print(f"SKIN straps painted over: {100 * float(grown.mean()):.2f}% of the picture")
    return after * (1 - soft) + beside * soft


body, head = load("body"), load("head")
size = body.shape[0]
# One set of gains for head and body, measured on the body, so the neck seam stays as invisible as it was.
gain = lin(np.array(TONE["skin"], np.float32) / 255) / lin(body[is_skin(body, 0.45)].mean(0))
light = gain ** TONE["palm"]
print("SKIN gains", gain.round(3), "palms", light.round(3))

# ---------------------------------------------------------------- body
palms = np.clip(region(REGIONS["body"]["palm"] + REGIONS["body"]["sole"], size, 5.0) * 1.25, 0, 1)[..., None]
out = lin(body) * (gain * (1 - palms) + light * palms)
# The trunks: everything in the top band that is cloth, not skin. Their folds are kept (the brightness of the dark cloth, smoothed
# across the lettering), their colour and lettering are not.
inside = region(REGIONS["body"]["all"], size) > 0.5
rows = (np.arange(size) < REGIONS["body"]["trunks_below"] * size)[:, None]
cloth = inside & rows & ~is_skin(body, 0.40)
value = body.max(-1)
plain = cloth & (value < 0.24)
fold = gaussian_filter(np.where(plain, value, 0), 5) / np.maximum(gaussian_filter(plain.astype(np.float32), 5), 1e-3)
wide = gaussian_filter(np.where(plain, value, 0), 70) / np.maximum(gaussian_filter(plain.astype(np.float32), 70), 1e-3)


def unsuited(before, after, where):
    """The broad cloth of the library woman's swimsuit, painted on her skin, painted over with the skin beside it. Her body is
    whole under her clothes (the owner, 2026-12-30: "it should not be something hollow"), and her inners are their own pieces:
    a swimsuit painted on her showed wherever they did not cover it. Returns the picture and where it was painted."""
    cloth = (before[..., 0] - before[..., 1] > 0.10) & (before[..., 2] - before[..., 1] > 0.03) & where
    grown = gaussian_filter(cloth.astype(np.float32), 7) > 0.04
    clear = (~grown & where).astype(np.float32)  # (its white flowers lie inside the magenta and go with it)
    near = gaussian_filter(clear, 40)[..., None]
    beside = gaussian_filter(after * clear[..., None], (40, 40, 0)) / np.maximum(near, 1e-3)
    beside = np.where(
        near > 0.05,
        beside,
        after[clear > 0.5].mean(0),
        # a patch that is swimsuit all over has no skin beside it: it takes her skin's own colour (left to the division, it went black: the
        # strings up her neck)
    )
    soft = np.clip(gaussian_filter(grown.astype(np.float32), 3.0) * 1.5, 0, 1)[..., None]
    print(f"SKIN swimsuit painted over: {100 * float(grown.mean()):.2f}% of the picture")
    return after * (1 - soft) + beside * soft, soft


shade = np.clip(fold / np.maximum(wide, 1e-3), 0.55, 1.7)[..., None] ** 0.9
edge = gaussian_filter(cloth.astype(np.float32), 1.2)[..., None]
if (
    "--bare" in sys.argv
):  # his boxer is a garment of its own: the painted trunks become the skin beside them (a line of their blue stood over the boxer's waist)
    grown = gaussian_filter(cloth.astype(np.float32), 5) > 0.04
    clear = (inside & ~grown).astype(np.float32)
    near = gaussian_filter(clear, 30)[..., None]
    beside = np.where(near > 0.02, gaussian_filter(out * clear[..., None], (30, 30, 0)) / np.maximum(near, 1e-3), out[clear > 0.5].mean(0))
    soft = np.clip(gaussian_filter(grown.astype(np.float32), 3.0) * 1.4, 0, 1)[..., None]
    out = out * (1 - soft) + beside * soft
else:
    out = out * (1 - edge) + lin(np.array(TONE["boxer"], np.float32) / 255) * shade * edge
if TONE.get("fair"):
    out = unstrapped(body, out, inside)
    # Her swimsuit top has a patch of its own at the foot of the picture: the cups, which lie under her clothes, and the strings,
    # which are part of her surface and run up her neck (taken out of the mesh they left holes). All of it becomes plain skin.
    top = (body[..., 0] - body[..., 1] > 0.10) & (body[..., 2] - body[..., 1] > 0.03) & (np.arange(size) > 0.75 * size)[:, None]
    top = gaussian_filter(top.astype(np.float32), 2.0)[..., None]
    chest = np.zeros((size, size), bool)
    chest[int(0.30 * size) : int(0.46 * size), int(0.38 * size) : int(0.62 * size)] = True
    plain = out[is_skin(body, 0.45) & chest & ~(top[..., 0] > 0.05)].mean(
        0
    )  # the colour of her chest, where this patch lies on her (the mean of all her skin was paler: it showed as a pale swimsuit)
    out = out * (1 - np.clip(top * 2.5, 0, 1)) + plain * np.clip(top * 2.5, 0, 1)
    Image.fromarray((np.clip(gaussian_filter(top[..., 0], 2.0) * 4.0, 0, 1) * 255).astype(np.uint8)).save(
        os.path.join(OUT, "body_suit.png")
        # where the swimsuit's top was painted in its own patch: womens_wear.unstring paints only there (round its strings the patch is her
        # skin
        # already)
    )
    out, SUIT = unsuited(body, out, inside)
save(srgb(out), "body.png")

# ---------------------------------------------------------------- head
eye = region(REGIONS["head"]["eye"], size) > 0.5
inner = region(REGIONS["head"]["inner"], size) > 0.5
# The regions count every shell that is not the outer skin as "inside the mouth": on the woman that takes in her bun and a patch
# of each shoulder. What really is the inside of a mouth is red; the rest is flesh like any other.
if TONE.get("fair"):
    inner = inner & (head[..., 0] > 1.6 * head[..., 1])
flesh = ~(eye | inner)
out = lin(head) * gain
# Hair, brows and stubble: whatever is much darker than his skin was. Black, with the strands kept.
value = head.max(-1)
skin_value = np.median(value[is_skin(head, 0.62)])
hairy = np.clip((0.74 * skin_value - value) / (0.24 * skin_value), 0, 1)
hairy = (hairy * hairy * (3 - 2 * hairy))[..., None]
grey = (lin(head) @ np.array([0.2126, 0.7152, 0.0722], np.float32))[..., None]
out = np.where(flesh[..., None], out * (1 - hairy) + grey * TONE["hair"] * np.array([1.0, 0.93, 0.88], np.float32) * hairy, lin(head))
# Fair hair (the library's woman is blonde): it is not darker than the skin, so it is found by its colour instead. Yellow gives
# back far less blue than green; pale skin and lips do not. It goes black with its strands kept: each strand's brightness against
# the hair's own average, on a black that is not quite black.
if TONE.get("fair"):
    # Looked for everywhere but in the eyes: her bun is a shell of its own, which the regions count with the inside of the mouth.
    yellow = (head[..., 1] - head[..., 2]) / np.maximum(head[..., 0], 1e-3)
    fair = np.clip((yellow - 0.20) / 0.10, 0, 1) * ~eye
    fair = np.clip(gaussian_filter(fair, 2.0) * 1.3, 0, 1)[..., None]
    mean = float((grey[..., 0] * fair[..., 0]).sum() / max(fair.sum(), 1.0))
    strands = np.clip(grey / max(mean, 1e-3), 0.40, 1.7) * 0.020 * np.array([1.0, 0.93, 0.88], np.float32)
    # Hair gone grey with age: the same strands, on silver, by the share asked for.
    strands = (
        strands * (1 - TONE["grey"])
        + np.clip(grey / max(mean, 1e-3), 0.55, 1.5) * 0.36 * np.array([1.0, 0.99, 0.97], np.float32) * TONE["grey"]
    )
    out = out * (1 - fair) + strands * fair
    print(f"SKIN fair hair made black over {100 * float(fair.mean()):.0f}% of the head's picture")
# Irises: in the eye's own patch, what is neither the white nor the red flesh round it.
iris = eye & (value < 0.80) & (head[..., 0] < 1.22 * head[..., 1])
soft = gaussian_filter(iris.astype(np.float32), 1.0)[..., None]
out = (
    out * (1 - soft)
    + grey / max(float(grey[iris].mean()) if iris.any() else 1.0, 1e-3) * lin(np.array(TONE["iris"], np.float32) / 255) * soft
)
if TONE.get("fair"):
    out = unstrapped(head, out, flesh)
save(srgb(out), "head.png")

# The relief maps go with them unchanged, as PNG like every other picture of the game.
for part in ("body", "head"):
    relief = np.asarray(Image.open(glob.glob(os.path.join(SRC, f"*_{part}_normal.tga"))[0]).convert("RGB"), np.float32)
    if part == "body" and TONE.get("fair"):
        relief = relief * (1 - SUIT) + np.array([128, 128, 255], np.float32) * SUIT
        n_ = relief.shape[0]
        relief[int(0.75 * n_) :, int(0.25 * n_) : int(0.75 * n_)] = (
            128,
            128,
            255,
            # and the whole patch of the swimsuit's top: its cups, knot, strings and band were pressed into the relief there (P-0032)
            # #
            # the swimsuit's edge was pressed into her skin's relief too
        )
    Image.fromarray(np.clip(relief + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(OUT, part + "_normal.png"))
    print("SKIN", part + "_normal.png")

# ---------------------------------------------------------------- his shirt
# The library's half-sleeve shirt is dark olive. Its folds, seams, placket and pocket are kept as light and shade; its colour becomes
# plain white cotton, which the game tints: light blue as he comes, other colours from the shop. Buttons stay buttons.
if SHIRT:
    # The top of the shirt (yoke and collar) is drawn on that man's head picture; make_man.py moved those triangles to a free corner of
    # the body's picture and says here which patch goes where (boxes as u0, v0, u1, v1).
    atlas = json.loads(Path(sys.argv[sys.argv.index("--atlas") + 1]).read_text(encoding="utf-8")) if "--atlas" in sys.argv else None

    def whole(kind):
        base = Image.open(glob.glob(os.path.join(SHIRT, f"*_body_{kind}.tga"))[0]).convert("RGB")
        W, H = base.size
        if atlas:
            top = Image.open(glob.glob(os.path.join(SHIRT, f"*_head_{kind}.tga"))[0]).convert("RGB")
            w, h = top.size
            a, b = atlas["from"], atlas["to"]
            patch = top.crop((int(a[0] * w), int((1 - a[3]) * h), int(a[2] * w), int((1 - a[1]) * h))).resize(
                (int(b[2] * W) - int(b[0] * W), int((1 - b[1]) * H) - int((1 - b[3]) * H)), Image.Resampling.LANCZOS
            )
            base.paste(patch, (int(b[0] * W), int((1 - b[3]) * H)))
        return base

    src = np.asarray(whole("color")).astype(np.float32) / 255
    r, g, b = src[..., 0], src[..., 1], src[..., 2]
    value = src.max(-1)
    cloth = ~((r > g) & (g > b) & (r - b > 0.08) & (value > 0.40)) & ~(b > r * 1.08) & (value < 0.55) & (value > 0.015)
    cover = gaussian_filter(cloth.astype(np.float32), 2.0)
    light = gaussian_filter(lin(src) @ np.array([0.2126, 0.7152, 0.0722], np.float32), 1.2)
    mean = gaussian_filter(np.where(cloth, light, 0), 45) / np.maximum(gaussian_filter(cloth.astype(np.float32), 45), 1e-3)
    ratio = light / np.maximum(mean, 1e-4)
    shade = np.clip(ratio, 0.62, 1.45) ** 0.62  # (what is darker than that is his belt showing at the hem, not a fold)
    ground = lin(np.array(TONE.get("shirt", [240, 241, 243]), np.float32) / 255)  # bleached white; the game gives each shirt its colour
    # Plain cotton. Checks would need every patch of this picture to run the same way up the cloth, and they do not: a check drawn
    # here comes out crooked across the seams. The game tints this one shirt for the others in the shop.
    out = ground * shade[..., None]
    button = np.clip((ratio - 1.9) / 0.8, 0, 1)[..., None] * (cover[..., None] > 0.9)
    out = out * (1 - button) + lin(np.array([226, 224, 216], np.float32) / 255) * button
    out = np.where(cover[..., None] > 0.02, out, ground)  # past the cloth's edge: cloth colour, so no dark line creeps in at a seam
    save(srgb(out), "shirt.png")
    whole("normal").save(os.path.join(OUT, "shirt_normal.png"))
    print("SKIN shirt_normal.png")
