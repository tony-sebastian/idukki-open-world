"""Women's clothes made as they are worn (docs/briefs/womens-dress.md), on the tools of garments.py.

The saree is ONE cloth, as long as a saree is, laid round her the way it is draped (the common drape, Nivi):
  1. its plain end tucked in at the right of her waist and taken once round her, the lower edge at the floor;
  2. five to seven pleats, a hand wide, folded one on another, tucked in at the navel and fanning out to the floor;
  3. on round her left hip and her back to her right side;
  4. up across her chest to her left shoulder, the width of the cloth gathered as it rises;
  5. over the shoulder, the end (pallu) folded narrow and hanging down her back.
Under it she wears a blouse (make_people.py's sewn top) and a pavada, the underskirt everything is tucked into.

The cloth is built station by station along its length. A station is a line across the cloth's width from its lower edge (v = 0,
where the border is woven) to its upper edge (v = 1). Layers never pass through each other: every point is kept clear of whatever
was laid before it at that height and direction (`Laid`), and of her body.

Blender space as in garments.py: Z up, she faces -Y, her left is +X, metres.
"""
import bpy, math
import numpy as np
from mathutils import Vector
import garments
from garments import smooth, new_object, P

TORSO = {"Hips": "Hips", "Spine": "Spine", "Spine1": "Spine1", "Spine2": "Spine2", "Neck": "Spine2", "LeftShoulder": "Spine2", "RightShoulder": "Spine2", "LeftArm": "Spine2", "RightArm": "Spine2"}


class Rings:
    """Her outline at every height: how far cloth that hangs on her stands from her middle line, in every direction. Cloth hangs
    from what is above it, drawn in a little as it goes down, so below her hips it does not follow her legs in."""
    def __init__(self, man, top, low, keep, step=0.02):
        self.angles = np.linspace(-math.pi, math.pi, 180, endpoint=False); self.zs = np.arange(top, low - step, -step); raw = [man.outline(z, keep, self.angles, half=0.02) for z in self.zs]
        first = next(r for r in raw if r[0] is not None)
        for k in range(len(raw)):
            if raw[k][0] is None: raw[k] = raw[k - 1] if k and raw[k - 1][0] is not None else first
        self.cy = float(np.mean([c[1] for _, c in raw])); self.r = []
        for k, z in enumerate(self.zs):
            best = np.zeros(len(self.angles))
            for j in range(k + 1): rj, cj = raw[j]; best = np.maximum(best, (rj + (cj[1] - self.cy) * np.sin(self.angles)) * (1 - 0.18 * (self.zs[j] - z)))
            self.r.append(best)
        self.r = np.array(self.r)

    def radius(self, z, a):
        """At height z, in the direction a (the angle in the ground plane: 0 is her left, -pi/2 her front)."""
        k = float(np.clip((self.zs[0] - z) / (self.zs[0] - self.zs[1]), 0, len(self.zs) - 1)); k0 = int(k); k1 = min(k0 + 1, len(self.zs) - 1); f = k - k0
        w = ((a + math.pi) % (2 * math.pi)) / (2 * math.pi) * len(self.angles); i0 = int(w) % len(self.angles); i1 = (i0 + 1) % len(self.angles); g = w - int(w)
        row = lambda kk: self.r[kk][i0] * (1 - g) + self.r[kk][i1] * g
        return row(k0) * (1 - f) + row(k1) * f


class Laid:
    """What has been laid so far, as the greatest distance from her middle line at each height and direction. Cloth laid later lies
    outside it."""
    def __init__(self, cy, low, top): self.cy, self.low = cy, low; self.far = np.zeros((int((top - low) / 0.02) + 3, 120))
    def cell(self, p): return int(np.clip((p[2] - self.low) / 0.02 + 1, 0, self.far.shape[0] - 1)), int(((math.atan2(p[1] - self.cy, p[0]) + math.pi) / (2 * math.pi)) * 120) % 120
    def clear(self, p, by):
        k, i = self.cell(p); r = math.hypot(p[0], p[1] - self.cy); need = self.far[k, i] + by
        if r >= need or self.far[k, i] == 0: return p
        return np.array([p[0] * need / r, self.cy + (p[1] - self.cy) * need / r, p[2]])
    def add(self, pts):
        new = self.far.copy()
        for p in pts:
            k, i = self.cell(p); r = math.hypot(p[0], p[1] - self.cy)
            for dk in (-1, 0, 1):
                for di in (-1, 0, 1):
                    kk = min(max(k + dk, 0), new.shape[0] - 1); ii = (i + di) % 120; new[kk, ii] = max(new[kk, ii], r)
        self.far = new


def saree(man, image, name="Clothes", pleats=6, hand=0.115, across=30, two=False):
    """The saree as one cloth. Returns the object, bound to her skeleton, and the height it is tied at.
    `two`: the set-mundu of Kerala (mundum neriyathum) instead, which is two cloths: a mundu wrapped and pleated at the front like
    the saree's first round, and the neriyathu, a second cloth tucked in at the right of her waist and laid over her left shoulder.
    There is then no second pass round her back, and the two are not joined."""
    floor = man.floor; tie = man.waist + 0.005; hem = floor + 0.018; knee = man.knee; front = -math.pi / 2; left = lambda deg: front + math.radians(deg)          # degrees round from her front towards her left
    trunk = ~np.array([any(k in m for k in ("Arm", "ForeArm", "Hand")) and "Shoulder" not in m for m in man.main]) & ~man.head
    lower = Rings(man, tie, floor, ~man.arm); upper = Rings(man, man.neck + 0.02, floor, trunk); laid = Laid(lower.cy, floor, man.neck + 0.1); cy = lower.cy
    def on(rings, z, a, off): r = rings.radius(z, a) + off; return np.array([r * math.cos(a), cy + r * math.sin(a), z])
    rows, kinds = [], []          # every station's points from the lower edge to the upper, and which part of the drape it belongs to
    vs = np.linspace(0, 1, across)
    def station(rings, a0, a1, z0, z1, off0, off1, part, fold=0.0, sway=0.0):
        """A line across the cloth from (direction a0, height z0) at the lower edge to (a1, z1) at the upper."""
        pts = []
        for v in vs:
            z = z0 + (z1 - z0) * v; a = a0 + (a1 - a0) * v; hang = 1 - v          # folds grow towards the hem: cloth is never dead flat
            p = on(rings, z, a, off0 + (off1 - off0) * v + fold * hang + sway * hang * hang); pts.append(laid.clear(p, 0.004) if part != "pleats" else p)
        rows.append(pts); kinds.append(part)

    # 1. Once round her from the right of her navel, going to her left: the plain end, tucked into the pavada all the way.
    rng = np.random.default_rng(7); phase = rng.uniform(0, 6.28)
    for deg in np.arange(-22, 338.1, 7.5):
        station(lower, left(deg), left(deg), hem, tie, 0.007, 0.004, "round", fold=0.004 + 0.004 * math.sin(deg * 0.33 + phase))          # folds stand out from her, never in: under them is the pavada
    laid.add([p for r in rows for p in r])
    # 2. The pleats: folded one on another at the navel, each a hand wide, opening to her left; they fan out as they fall.
    girth = lower.radius(tie, front); wide = hand / girth; fan = 0.030 / max(lower.radius(hem, front), 0.05); first = len(rows)
    for m in range(2 * pleats + 1):
        edge = (m % 2) * wide; open_ = (m // 2 + (m % 2) * 0.5) * fan          # at the waist the folds lie on each other; at the hem each has moved on a little to her left
        for part_ in (0.0, 0.5) if m < 2 * pleats else (0.0,):
            e = edge + ((1 - 2 * (m % 2)) * wide * part_); o = open_ + fan * 0.5 * part_
            station(lower, left(-8) + e * 0.55 + o, left(-8) + e, hem, tie, 0.016 + 0.0016 * m, 0.006 + 0.0015 * m, "pleats")          # a bundle two centimetres thick at the waist: stood further off, it threw a hand's width of shadow
    laid.add([p for r in rows[first:] for p in r]); first = len(rows)
    # 3. On round her left hip and her back to her right side. It is no longer tucked: it lies on the first round, and its lower
    #    edge begins to leave the floor as it comes to her right, where the whole width is about to be lifted.
    start = math.degrees(wide) - 8 + 4
    for deg in (np.arange(start, 270.1, 7.5) if not two else []):
        lift = float(smooth(190, 270, deg)); station(lower, left(deg), left(deg), hem + (knee + 0.02 - hem) * lift, tie + 0.012, 0.004, 0.004, "back", fold=0.004 + 0.004 * math.sin(deg * 0.29 + phase * 2))
    laid.add([p for r in rows[first:] for p in r]); first = len(rows)
    # 4. Up across her chest to her left shoulder. The upper edge climbs to the shoulder by her neck; the lower edge climbs after it,
    #    and the width between them is gathered: by the shoulder a metre of cloth lies in a hand's width.
    # (Looked for from just over her shoulders, not from over her head: from there the first thing met is her hair.)
    sx = float(man.at("LeftArm")[0]) * 0.70; top_of = lambda x, y: man.tree.ray_cast(Vector((x, y, man.neck + 0.09)), Vector((0, 0, -1)))[0]
    ridge = max((h for h in (top_of(sx, y) for y in np.arange(cy - 0.06, cy + 0.08, 0.01)) if h is not None), key=lambda h: h.z); gather = 0.11
    reach = math.degrees(math.atan2(ridge.y - cy, ridge.x)) + 90 + 360          # the shoulder's direction, in degrees round from her front
    # As the reference pictures show it (looked at 2026-12-30, after the owner said the first one left her front open): the cloth
    # covers her front. Its upper edge, where the border shows, runs straight from her right waist to her left shoulder; below
    # that line the whole width hangs, over her chest and her waist down to her hip, so no skin shows in front on her left. Only
    # at the shoulder is the width gathered: what hangs from there down her left side is that gathering opening out.
    begins, foot = (270, knee + 0.02) if not two else (305, tie - 0.30)          # the neriyathu is a narrower cloth, and starts tucked in at the right of her front
    ends = 62 + 360; hangs_to = man.hips - 0.04
    for t in np.linspace(0, 1, 19)[(1 if not two else 0):]:
        deg = begins + (ends - begins) * t; rise = float(smooth(0.0, 1.0, t)); z1 = (tie + 0.012) + (ridge.z - 0.015 - tie) * rise; z0 = foot + (hangs_to - foot) * rise ** 1.3
        station(upper, left(deg - 10 * (1 - t)), left(deg + 6 * t), z0, z1, 0.006, 0.006, "chest", fold=0.004 * math.sin(t * 9))
    laid.add([p for r in rows[first:] for p in r]); first = len(rows)
    # 5. Over the shoulder and down her back: the pallu, folded narrow. Its upper edge is by her neck, its lower edge by her arm.
    def over(x, y, drop):          # a point on her from above (drop 0), or from behind at a height
        if drop is None: h = top_of(x, y); return np.array([x, y, (h.z if h is not None else ridge.z) + 0.010])
        h = man.tree.ray_cast(Vector((x, cy + 0.8, drop)), Vector((0, -1, 0)))[0]; return np.array([x, (h.y if h is not None else cy + 0.12) + 0.016, drop])
    end = knee + 0.06; path = [(y, None) for y in np.arange(ridge.y - 0.05, ridge.y + 0.075, 0.022)]; back_z = over(sx, ridge.y + 0.075, None)[2]
    path += [(None, z) for z in np.arange(back_z - 0.03, end, -0.035)]
    for n, (y, z) in enumerate(path):
        open_ = gather + 0.17 * float(smooth(0, len(path), n)); pts = []          # on the shoulder it lies between her neck and the shoulder's point; down her back it opens to a foot wide, and hangs to her knee
        for v in vs:
            x = sx + (0.5 - v) * open_ - 0.012 - 0.03 * float(smooth(0, len(path), n)); pleat_ = 0.006 * math.sin(v * math.pi * 7)          # folded: three pleats across what hangs
            p = over(x, y, None) if z is None else over(x, 0, z); p = p + (np.array([0, 0, pleat_]) if z is None else np.array([0, pleat_ + 0.004, 0])); pts.append(p)
        rows.append(pts); kinds.append("pallu")

    V = np.array(rows); n_rows = len(rows)
    # Nothing lies in her: every point clears her skin.
    for j in range(n_rows):
        for i in range(across):
            loc, no, _, _ = man.tree.find_nearest(Vector(V[j, i]))
            if loc is not None and (Vector(V[j, i]) - loc).dot(no) < 0.005: V[j, i] = np.array(loc + no * 0.005)
    # Its picture runs along the cloth: sideways it repeats every half metre, upwards it runs once from the border at the lower edge.
    mid = V[:, across // 2]; along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(mid, axis=0), axis=1))]); length = float(along[-1])
    verts = V.reshape(-1, 3); uvs = [(along[j] / 0.5, vs[i]) for j in range(n_rows) for i in range(across)]
    joined = lambda j: not (two and kinds[j] == "pleats" and kinds[j + 1] == "chest")          # two cloths are two cloths
    faces = [(j * across + i, (j + 1) * across + i, (j + 1) * across + i + 1, j * across + i + 1) for j in range(n_rows - 1) if joined(j) for i in range(across - 1)]
    ob = new_object(name, verts, faces, uvs)
    low = garments.mundu_weights(man, verts, tie); high = garments.skin_weights(man, verts, TORSO); weights = []
    for k, p in enumerate(verts):
        up = float(smooth(tie - 0.02, tie + 0.10, p[2])) if kinds[k // across] in ("chest", "pallu") else 0.0
        w = {b: x * (1 - up) for b, x in low[k].items()}
        for b, x in high[k].items(): w[b] = w.get(b, 0.0) + x * up / (sum(high[k].values()) or 1.0)
        weights.append(w)
    garments.follow(ob, man, garments.blur(ob, weights, 3))
    counts = {k: kinds.count(k) for k in ("round", "pleats", "back", "chest", "pallu")}
    print("WOMEN %s: %.2f m of cloth, %d stations %s, %d triangles; tied at %.2f m, %d pleats of %.0f cm" % ("set-mundu, two cloths" if two else "saree, one cloth", length, n_rows, counts, 2 * len(faces), tie - floor, pleats, hand * 100))
    return ob, tie


def pavada(man, tie, name="Clothes"):
    """The underskirt: tied at the waist, straight down to above the ankle. The saree's first round lies on it all the way round."""
    rings = Rings(man, tie, man.floor, ~man.arm); zs = np.linspace(tie - 0.005, man.floor + 0.075, 12); angs = np.linspace(-math.pi, math.pi, 32, endpoint=False); verts, uvs = [], []
    for k, z in enumerate(zs):
        for i, a in enumerate(angs): r = rings.radius(z, a) - 0.012 - 0.012 * (k / 11); verts.append((r * math.cos(a), rings.cy + r * math.sin(a), z)); uvs.append((i / 32, 1 - k / 11))
    faces = [(k * 32 + i, k * 32 + (i + 1) % 32, (k + 1) * 32 + (i + 1) % 32, (k + 1) * 32 + i) for k in range(11) for i in range(32)]
    # It is kept a centimetre inside the line the saree hangs on, and nothing lets it out again ("laid"): her skin under it is taken
    # away, so there is nothing for it to clear, and a coarse skirt let out to her skin came through the saree at her hips.
    ob = new_object(name, verts, faces, uvs); garments.follow(ob, man, garments.blur(ob, garments.mundu_weights(man, np.array(verts), tie), 2)); ob["laid"] = 1; return ob
