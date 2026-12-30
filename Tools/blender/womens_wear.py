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
import bpy, math, os
import numpy as np
from mathutils import Vector
import garments
from garments import smooth, new_object, P

TORSO = {"Hips": "Hips", "Spine": "Spine", "Spine1": "Spine1", "Spine2": "Spine2", "Neck": "Spine2", "LeftShoulder": "Spine2", "RightShoulder": "Spine2", "LeftArm": "Spine2", "RightArm": "Spine2"}
FALLS = os.environ.get("IDUKKI_FALL", "1") != "0"
HOLD = float(os.environ.get("IDUKKI_FALL_HOLD", "0"))
SHOWS = 0.93          # of the cloth's width, what hangs from the waist to the floor; the rest is tucked in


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


def saree(man, image, name="Clothes", pleats=6, hand=0.115, across=33, two=False):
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
    def station(rings, a0, a1, z0, z1, off0, off1, part, fold=0.0, sway=0.0, shows=SHOWS):
        """A line across the cloth from (direction a0, height z0) at the lower edge to (a1, z1) at the upper."""
        pts = []
        for v0 in vs:
            v = min(v0 / shows, 1.0) if FALLS and not two else v0; z = z0 + (z1 - z0) * v; a = a0 + (a1 - a0) * v; hang = 1 - v          # folds grow towards the hem: cloth is never dead flat
            p = on(rings, z, a, off0 + (off1 - off0) * v + fold * hang + sway * hang * hang); p = laid.clear(p, 0.004) if part != "pleats" else p
            if v0 > shows and FALLS and not two: p = on(rings, z1 - (v0 - shows) * (z1 - z0) / shows, a, -0.003)          # the upper edge is tucked into the pavada and hangs inside it: no border shows at her waist
            pts.append(p)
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
    thrown = None
    if FALLS and not two:
        # 3 to 5 are not laid by hand: they are put on her the way she puts them on, and the cloth does the rest (the owner's rule,
        # 2026-12-30: nothing modelled from a guess; the character-cloth skill: pin what is held, solve what hangs).
        # After the pleats the cloth goes round her left hip and her back, its upper edge tucked in, to her right side. What is
        # left, some 1.7 m, she holds out in front of her; she folds the width in four pleats at arm's length, lays the folds on
        # her left shoulder, and throws the end over it. Here: that cloth starts as a flat sheet straight out in front of her
        # right side; the lines across it that will lie on her shoulder are folded and carried there; the end is carried over the
        # shoulder and let go. Everything between falls as cloth, against her and against the rest of the saree.
        layers = 8; width = (tie - hem) / SHOWS; fold_ = width / layers; tuck = (1 - SHOWS) * width; step = 0.034
        def folded(v):          # where a point of the cloth's width lies in the folds: which layer, and how far across it
            w = (1 - v) * width; layer = min(int(w / fold_ + 1e-6), layers - 1); return layer, w / fold_ - layer
        start = math.degrees(wide) - 8 + 4
        for deg in np.arange(start, 270.1, 7.5):
            comes_out = float(smooth(225, 270, deg))          # nearing her right side the upper edge comes out of the tuck, to go up across her
            station(upper, left(deg), left(deg), hem, tie + 0.012 + tuck * comes_out, 0.004, 0.004, "back", fold=0.004 + 0.004 * math.sin(deg * 0.29 + phase * 2), shows=SHOWS + (1 - SHOWS) * comes_out)
        laid.add([p for r in rows[first:] for p in r]); first = len(rows); side = np.array(rows[-1])
        # (The shoulder is looked for from just over her shoulders, not from over her head: from there the first thing met is her hair.)
        sx = float(man.at("LeftArm")[0]) * 0.70; top_of = lambda x, y: man.tree.ray_cast(Vector((x, y, man.neck + 0.09)), Vector((0, 0, -1)))[0]
        ridge = max((h for h in (top_of(sx, y) for y in np.arange(cy - 0.06, cy + 0.08, 0.01)) if h is not None), key=lambda h: h.z)
        def over(x, y, drop):          # a point on her from above (drop None), or from behind at a height
            if drop is None: h = top_of(x, y); return np.array([x, y, (h.z if h is not None else ridge.z) + 0.010])
            h = man.tree.ray_cast(Vector((x, cy + 0.8, drop)), Vector((0, -1, 0)))[0]; return np.array([x, (h.y if h is not None else cy + 0.12) + 0.016, drop])
        def stacked(y, z):          # the folded cloth: a line across it lying on the shoulder (z None) or hanging against her back
            pts = []
            for v in vs:
                layer, f = folded(v); c = f if layer % 2 == 0 else 1 - f; x = sx - 0.012 + (c - 0.5) * fold_; up = (layers - 1 - layer) * 0.0022
                pts.append(over(x, y, None) + np.array([0, 0, up]) if z is None else over(x, 0, z) + np.array([0, up, 0]))
            return np.array(pts)
        reach = float(np.linalg.norm(np.array([ridge.x, ridge.y - 0.05, ridge.z]) - side[-1])) * 1.45; n_reach = int(round(reach / step)); n_grip = 4; n_tail = int(round(0.95 / step))
        for k in range(1, n_reach + n_grip + n_tail + 1):
            rows.append([p + np.array([0, -k * step, 0]) for p in side]); kinds.append("chest" if k <= n_reach else "grip" if k <= n_reach + n_grip else "pallu")
        grips = [j for j in range(len(rows)) if kinds[j] == "grip"]; last = [len(rows) - 2, len(rows) - 1]; back_z = over(sx, ridge.y + 0.06, None)[2]
        on_shoulder = {j: stacked(ridge.y - 0.05 + g * step, None) for g, j in enumerate(grips)}
        hanging = {j: stacked(0, back_z - (n_tail - 1 + g) * step * 0.93) for g, j in enumerate(last)}
        thrown = dict(grips=grips, last=last, on_shoulder=on_shoulder, hanging=hanging, ridge=np.array(ridge), width=width)
    else:
        # 3. On round her left hip and her back to her right side. It is no longer tucked: it lies on the first round, and its lower
        #    edge begins to leave the floor as it comes to her right, where the whole width is about to be lifted.
        start = math.degrees(wide) - 8 + 4
        for deg in (np.arange(start, 270.1, 7.5) if not two else []):
            lift = float(smooth(190, 270, deg)) if not FALLS else 0.0          # (laid without the fall, the lower edge was drawn up by hand; let fall, the cloth lifts it itself)
            station(lower, left(deg), left(deg), hem + (knee + 0.02 - hem) * lift, tie + 0.012, 0.004, 0.004, "back", fold=0.004 + 0.004 * math.sin(deg * 0.29 + phase * 2))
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
        begins, foot = (270, (knee + 0.02) if not FALLS else hem) if not two else (305, tie - 0.30)          # the neriyathu is a narrower cloth, and starts tucked in at the right of her front
        ends = 62 + 360; hangs_to = man.hips - 0.04
        # 5 (worked out first, because the cloth across her chest runs into it). Over the shoulder and down her back: the pallu. It is
        #    folded as it is pinned on the shoulder, in four pleats: eight layers lying on one another, each an eighth of the cloth's
        #    width, the border edge on top and by her neck. Down her back the layers slide out a little from under each other.
        def over(x, y, drop):          # a point on her from above (drop 0), or from behind at a height
            if drop is None: h = top_of(x, y); return np.array([x, y, (h.z if h is not None else ridge.z) + 0.010])
            h = man.tree.ray_cast(Vector((x, cy + 0.8, drop)), Vector((0, -1, 0)))[0]; return np.array([x, (h.y if h is not None else cy + 0.12) + 0.016, drop])
        end = knee + 0.06; path = [(y, None) for y in np.arange(ridge.y - 0.05, ridge.y + 0.075, 0.022)]; back_z = over(sx, ridge.y + 0.075, None)[2]; on_ridge = len(path)
        path += [(None, z) for z in np.arange(back_z - 0.03, end, -0.035)]; layers = 8 if not two else 4; width = ((tie - hem) / SHOWS if FALLS else tie - hem) if not two else 0.62; fold_ = width / layers; pallu = []
        def folded(v):          # where a point of the cloth's width lies in the folds: which layer, and how far across it
            w = (1 - v) * width; layer = min(int(w / fold_ + 1e-6), layers - 1); f = w / fold_ - layer; return layer, f
        for n, (y, z) in enumerate(path):
            slid = float(smooth(on_ridge, len(path), n)); pts = []
            for v in vs:
                layer, f = folded(v); c = f if layer % 2 == 0 else 1 - f          # folded to and fro
                x = sx - 0.012 + (c - 0.5) * fold_ + (layer - (layers - 1) / 2) * 0.020 * slid; up = (layers - 1 - layer) * 0.0018
                p = over(x, y, None) if z is None else over(x, 0, z); pts.append(p + (np.array([0, 0, up]) if z is None else np.array([0, up, 0])))
            pallu.append(pts)
        # 4. Across her chest the folds open like a fan, from the shoulder where they lie on each other to her right hip where the cloth
        #    is flat again. A line across the cloth starts on the upper edge (taut from waist to shoulder) and runs away from it down and
        #    to her left; each fold lies flat on the one under it, pushed out from under it by `opened` of its width.
        for t in np.linspace(0, 1, 23)[(1 if not two else 0):-1]:
            deg = begins + (ends - begins) * t; rise = float(smooth(0.0, 1.0, t)); z1 = (tie + 0.012) + (ridge.z - 0.015 - tie) * rise; a1 = left(deg + 6 * t)
            if not FALLS or two:
                z0 = foot + (hangs_to - foot) * rise ** 1.3; station(upper, left(deg - 10 * (1 - t)), a1, z0, z1, 0.006, 0.006, "chest", fold=0.004 * math.sin(t * 9))
            else:
                opened = (1 - t) ** 1.25; slant = math.radians(38) * float(smooth(0.0, 0.35, t)); tucked = (1 - SHOWS) * width * (1 - float(smooth(0.0, 0.18, t))); pts = []
                for v in vs:
                    layer, f = folded(v); back_ = -(1 - 2 * opened); q = sum(fold_ * (1 if l % 2 == 0 else back_) for l in range(layer)) + f * fold_ * (1 if layer % 2 == 0 else back_) - tucked
                    if q < 0: pts.append(on(upper, z1 + q, a1, -0.003)); continue          # still tucked in at her waist
                    z = max(z1 - q * math.cos(slant), hem); a = a1 + q * math.sin(slant) / max(upper.radius(z, a1), 0.09)
                    pts.append(laid.clear(on(upper, z, a, 0.006 + (layers - 1 - layer) * 0.0025 * (1 - opened)), 0.004))
                rows.append(pts); kinds.append("chest")
            into = float(smooth(0.6, 1.0, t)) ** 1.5          # nearing the shoulder the folds turn onto it
            rows[-1] = [np.array(p) * (1 - into) + q * into for p, q in zip(rows[-1], pallu[0])]
        laid.add([p for r in rows[first:] for p in r]); first = len(rows)
        for pts in pallu: rows.append(pts); kinds.append("pallu")

    V = np.array(rows); n_rows = len(rows)
    # Nothing lies in her: every point clears her skin.
    for j in range(n_rows):
        for i in range(across):
            loc, no, _, _ = man.tree.find_nearest(Vector(V[j, i]))
            if loc is not None and (Vector(V[j, i]) - loc).dot(no) < 0.005: V[j, i] = np.array(loc + no * 0.005)
    # Its picture runs along the cloth: sideways it repeats every half metre, upwards it runs once from the border at the lower edge.
    steps = np.linalg.norm(np.diff(V[:, across // 2], axis=0), axis=1); taut = np.linalg.norm(np.diff(V[:, across - 1], axis=0), axis=1) * 1.04
    steps = np.array([taut[j] if kinds[j + 1] == "chest" and thrown is None else steps[j] for j in range(n_rows - 1)])          # across her chest the cloth is as long as its upper edge, which lies nearly taut from her waist to her shoulder; the rest of the width hangs under it
    along = np.concatenate([[0], np.cumsum(steps)]); length = float(along[-1])
    verts = V.reshape(-1, 3); uvs = [(along[j] / 0.5, vs[i]) for j in range(n_rows) for i in range(across)]
    joined = lambda j: not (two and kinds[j] == "pleats" and kinds[j + 1] == "chest")          # two cloths are two cloths
    faces = [(j * across + i, (j + 1) * across + i, (j + 1) * across + i + 1, j * across + i + 1) for j in range(n_rows - 1) if joined(j) for i in range(across - 1)]
    ob = new_object(name, verts, faces, uvs)
    if thrown is not None: verts = throw(ob, man, kinds, along, across, V, thrown)
    low = garments.mundu_weights(man, verts, tie); high = garments.skin_weights(man, verts, TORSO); weights = []
    for k, p in enumerate(verts):
        up = float(smooth(tie - 0.02, tie + 0.10, p[2])) if kinds[k // across] in ("chest", "grip", "pallu") else 0.0
        w = {b: x * (1 - up) for b, x in low[k].items()}
        for b, x in high[k].items(): w[b] = w.get(b, 0.0) + x * up / (sum(high[k].values()) or 1.0)
        weights.append(w)
    garments.follow(ob, man, garments.blur(ob, weights, 3))
    counts = {k: kinds.count(k) for k in ("round", "pleats", "back", "chest", "grip", "pallu")}
    print("WOMEN %s: %.2f m of cloth, %d stations %s, %d triangles; tied at %.2f m, %d pleats of %.0f cm" % ("set-mundu, two cloths" if two else "saree, one cloth", length, n_rows, counts, 2 * len(faces), tie - floor, pleats, hand * 100))
    return ob, tie


def throw(ob, man, kinds, along, across, V, t):
    """The end of the saree is put on her: folded on the shoulder, thrown over it, and left to fall (see `saree`, 3 to 5).
    Reports how far the cloth that fell is from its own lengths when it has come to rest (the character-cloth skill's measure)."""
    n = len(kinds); grid = np.arange(n * across).reshape(n, across); flat = np.array([(along[j], t["width"] * i / (across - 1), 0.0) for j in range(n) for i in range(across)])
    fixed = [int(k) for j in range(n) if kinds[j] in ("round", "pleats", "back") for k in grid[j]]; grips = [int(k) for j in t["grips"] for k in grid[j]]; last = [int(k) for j in t["last"] for k in grid[j]]
    P = V.reshape(-1, 3); onto = np.concatenate([t["on_shoulder"][j] for j in t["grips"]]); down = np.concatenate([t["hanging"][j] for j in t["last"]]); r = t["ridge"]
    before = onto + np.array([0.0, -0.22, 0.14])          # folded at arm's length in front of the shoulder, then laid on it
    up_front = down - down.mean(axis=0) + r + np.array([0.0, -0.42, 0.50]); up_behind = down - down.mean(axis=0) + r + np.array([0.0, 0.42, 0.34])          # the end: lifted in front, taken over the shoulder, let down behind
    carried = [(1, 45, grips, before - P[grips]), (45, 85, grips, onto - before), (1, 45, last, up_front - P[last]), (45, 85, last, up_behind - up_front), (85, 125, last, down - up_behind)]
    cloth = dict(weight=0.25, bend=0.35, stiff=22.0, squeeze=2.5, selfc=True, apart=0.0015, quality=12, flat=flat)
    frames = int(os.environ.get("IDUKKI_FALL_FRAMES", "150")); out = garments.settle(ob, man, fixed + grips + last, frames=frames, carried=carried, **cloth)
    if frames >= 150: out = garments.settle(ob, man, fixed + grips, frames=60, **cloth)          # the end is let go
    free = np.ones(len(out), bool); free[fixed + grips] = False
    def strain(a, b):
        a, b = a.ravel(), b.ravel(); keep = free[a] | free[b]; rest = np.linalg.norm(flat[a] - flat[b], axis=1)[keep]; now = np.linalg.norm(out[a] - out[b], axis=1)[keep]; e = np.abs(now / np.maximum(rest, 1e-6) - 1); return 100 * e.mean(), 100 * np.percentile(e, 99)
    print("WOMEN the saree was thrown and fell: %d of %d points free; off its own length by %.0f%% along (99 in 100 under %.0f%%) and %.0f%% across (under %.0f%%)" % ((free.sum(), len(out)) + strain(grid[:-1], grid[1:]) + strain(grid[:, :-1], grid[:, 1:])))
    return out


def pavada(man, tie, name="Clothes"):
    """The underskirt: tied at the waist, straight down to above the ankle. The saree's first round lies on it all the way round."""
    rings = Rings(man, tie, man.floor, ~man.arm); zs = np.linspace(tie - 0.005, man.floor + 0.075, 12); angs = np.linspace(-math.pi, math.pi, 32, endpoint=False); verts, uvs = [], []
    for k, z in enumerate(zs):
        for i, a in enumerate(angs): r = rings.radius(z, a) - 0.012 - 0.012 * (k / 11); verts.append((r * math.cos(a), rings.cy + r * math.sin(a), z)); uvs.append((i / 32, 1 - k / 11))
    faces = [(k * 32 + i, k * 32 + (i + 1) % 32, (k + 1) * 32 + (i + 1) % 32, (k + 1) * 32 + i) for k in range(11) for i in range(32)]
    # It is kept a centimetre inside the line the saree hangs on, and nothing lets it out again ("laid"): her skin under it is taken
    # away, so there is nothing for it to clear, and a coarse skirt let out to her skin came through the saree at her hips.
    ob = new_object(name, verts, faces, uvs); garments.follow(ob, man, garments.blur(ob, garments.mundu_weights(man, np.array(verts), tie), 2)); ob["laid"] = 1; return ob
