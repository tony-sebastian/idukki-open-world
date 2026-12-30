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


def saree(man, image, name="Clothes", pleats=6, hand=0.115, across=37, two=False):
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
        # 3 to 5 are not laid by hand: the cloth is put on her the way she puts it on, with the holds she uses, and the cloth
        # solver does the rest (the owner's rule, 2026-12-30: nothing modelled from a guess; docs/briefs/womens-dress.md, "What
        # the three videos show"; the character-cloth skill: pin what is held, solve what hangs).
        # After the pleats the cloth leaves her left hip. It starts here standing clear of her: round her back as a loose
        # tube, then straight out past her right hip. Then, as in the videos: its upper edge is tucked in at her waist round to
        # her right; the lines across it that will lie on her shoulder are folded into pleats and laid there; the end is thrown
        # over the shoulder; the cloth is pulled tight and pinned where her right thigh begins; the end is let go.
        layers = 9; width = (tie - hem) / SHOWS; fold_ = width / layers; step = 0.034; hip_z = man.hips - 0.03; pin_at = 315.0
        start = math.degrees(wide) - 8 + 4; begun = [start, start + 7.5]
        for deg in begun: station(upper, left(deg), left(deg), hem, tie + 0.012, 0.004, 0.004, "back", fold=0.004)
        laid.add([p for r in rows[first:] for p in r]); first = len(rows)
        # the lower edge climbs from the floor at her left hip, round her back, to the pin: that is how long this pass is
        round_ = math.radians(pin_at - begun[-1]); r_body = upper.radius(hip_z, left(200)); loop = math.hypot(round_ * (r_body + 0.02), hip_z - hem) * 1.03; n_loop = int(round(loop / step))
        def tube(r_far):          # where the lines across the cloth stand, at one step of cloth from each other, for a tube of that radius
            a = left(begun[-1]); out = []
            for k in range(1, n_loop + 1):
                r = upper.radius(hip_z, a) + 0.010 + (r_far - upper.radius(hip_z, a) - 0.010) * float(smooth(0, 6, k)); a += step / r; out.append((a, r))
            return out
        lo, hi = 0.15, 0.80
        for _ in range(30):
            mid_ = (lo + hi) / 2; lo, hi = (lo, mid_) if tube(mid_)[-1][0] < left(pin_at) else (mid_, hi)          # (a wider tube turns less)
        stands = tube((lo + hi) / 2); z_of = lambda v: hem + 0.004 + width * v
        for a, r in stands: rows.append([np.array([r * math.cos(a), cy + r * math.sin(a), z_of(v)]) for v in vs]); kinds.append("back")
        a_end, r_end = stands[-1]; origin = np.array([r_end * math.cos(a_end), cy + r_end * math.sin(a_end)]); along_ = np.array([-math.sin(a_end), math.cos(a_end)])
        # (The shoulder is looked for from just over her shoulders, not from over her head: from there the first thing met is her hair.)
        sx = float(man.at("LeftArm")[0]) * 0.70; top_of = lambda x, y: man.tree.ray_cast(Vector((x, y, man.neck + 0.09)), Vector((0, 0, -1)))[0]
        ridge = max((h for h in (top_of(sx, y) for y in np.arange(cy - 0.06, cy + 0.08, 0.01)) if h is not None), key=lambda h: h.z)
        def over(x, y, drop):          # a point on her from above (drop None), or from behind at a height
            if drop is None: h = top_of(x, y); return np.array([x, y, (h.z if h is not None else ridge.z) + 0.010])
            h = man.tree.ray_cast(Vector((x, cy + 0.8, drop)), Vector((0, -1, 0)))[0]; return np.array([x, (h.y if h is not None else cy + 0.12) + 0.016, drop])
        def stacked(y, z):          # the folded cloth: a line across it lying on the shoulder (z None) or hanging against her back
            pts = []          # the lower edge, whose border shows, lies on top and toward her arm; the upper edge is underneath, by her neck (so the videos show it)
            for v in vs:
                w = v * width; layer = min(int(w / fold_ + 1e-6), layers - 1); f = w / fold_ - layer; c = 1 - f if layer % 2 == 0 else f; x = sx - 0.012 + (c - 0.5) * fold_; up = (layers - 1 - layer) * 0.0022
                pts.append(over(x, y, None) + np.array([0, 0, up]) if z is None else over(x, 0, z) + np.array([0, up, 0]))
            return np.array(pts)
        bust_at = on(upper, float(man.at("LeftArm")[2]) - 0.12, left(292), 0.012); reach = float(np.linalg.norm(np.array([ridge.x, ridge.y - 0.05, ridge.z]) - bust_at)) * 1.18; n_reach = int(round(reach / step)); n_grip = 4; n_tail = int(round((back_of_knee(man, knee) + 0.10) / step))
        for k in range(1, n_reach + n_grip + n_tail + 1):
            q = origin + along_ * k * step; rows.append([np.array([q[0], q[1], z_of(v)]) for v in vs]); kinds.append("chest" if k <= n_reach else "grip" if k <= n_reach + n_grip else "pallu")
        n_all = len(rows); loose = range(first, first + n_loop); grips = [j for j in range(n_all) if kinds[j] == "grip"]; last = [n_all - 2, n_all - 1]; back_z = over(sx, ridge.y + 0.06, None)[2]; K = lambda j, i: j * across + i
        tucked = [i for i in range(across) if vs[i] > SHOWS - 0.04]; holds = []; bust_z = float(man.at("LeftArm")[2]) - 0.12; n_tuck = int(round(n_loop * (270 - begun[-1]) / (pin_at - begun[-1])))
        # tucked in at her waist, from her left hip round her back to her right side; this pass is longer than her waist is round, and what is over gathers along it
        idx, to = [], []
        for n, j in enumerate(list(loose)[:n_tuck]):          # (to her right side; from there the upper edge leaves her waist and climbs to under her arm)
            a = left(begun[-1]) + (left(270) - left(begun[-1])) * (n + 1) / n_tuck
            for i in tucked: idx.append(K(j, i)); to.append(on(upper, tie + 0.012 - max(0.0, vs[i] - SHOWS) * width, a, -0.003 if vs[i] > SHOWS else 0.012))
        holds.append((1, 40, idx, np.array(to)))
        # folded on the shoulder: first folded at arm's length in front of it, then laid on it
        idx = [K(j, i) for j in grips for i in range(across)]; onto = np.concatenate([stacked(ridge.y - 0.05 + g * step, None) for g in range(len(grips))])
        holds += [(1, 40, idx, onto + np.array([0.0, -0.22, 0.14])), (40, 80, idx, onto)]
        # pulled tight and pinned where her right thigh begins, the hip pleats gathered into the pin
        j_pin = loose[-1]; i_low, i_mid = int(round(0.04 * (across - 1))), int(round(0.42 * (across - 1)))
        under_arm = on(upper, bust_z, left(292), 0.012)          # and its upper edge pulled up tight under her right arm, from where it goes over her bust to the shoulder (pinned to the blouse there, or held by its own pull)
        holds.append((80, 115, [K(j_pin, i_low), K(j_pin, i_mid), K(j_pin, across - 1)], np.array([on(upper, hip_z, left(pin_at), 0.016), on(upper, (hip_z + bust_z) / 2, left(304), 0.020), under_arm])))
        # the end: lifted in front, taken over the shoulder, let down behind, and let go
        idx = [K(j, i) for j in last for i in range(across)]; down = np.concatenate([stacked(0, back_z - (n_tail - 1 + g) * step * 0.93) for g in range(2)]); r3 = np.array(ridge)
        holds += [(1, 40, idx, down - down.mean(axis=0) + r3 + np.array([0.0, -0.42, 0.50])), (40, 80, idx, down - down.mean(axis=0) + r3 + np.array([0.0, 0.42, 0.34])), (80, 120, idx, down)]
        thrown = dict(holds=holds, let_go=idx, width=width, fixed=[K(j, i) for j in range(first) for i in range(across)])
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


def back_of_knee(man, knee):
    """How far below the top of her shoulder the back of her knee is: the pallu hangs to there, or a hand lower."""
    return float(man.at("LeftArm")[2]) - knee


def throw(ob, man, kinds, along, across, V, t):
    """The last pass of the saree is put on her (see `saree`): everything in `holds` is carried to its place between two frames
    and held there, the end is then let go, and the cloth between falls. Reports how far the cloth that fell is from its own
    lengths when it has come to rest (the character-cloth skill's measure: mean and 99th percentile of length / own length - 1)."""
    n = len(kinds); grid = np.arange(n * across).reshape(n, across); flat = np.array([(along[j], t["width"] * i / (across - 1), 0.0) for j in range(n) for i in range(across)])
    at = V.reshape(-1, 3).copy(); carried = []; held = set(t["fixed"])
    for f0, f1, idx, to in sorted(t["holds"], key=lambda h: h[0]): carried.append((f0, f1, idx, to - at[idx])); at[idx] = to; held.update(int(i) for i in idx)
    cloth = dict(weight=0.25, bend=0.30, stiff=22.0, squeeze=2.0, selfc=True, apart=0.0015, quality=12, flat=flat)
    frames = int(os.environ.get("IDUKKI_FALL_FRAMES", "160")); out = garments.settle(ob, man, sorted(held), frames=frames, carried=carried, **cloth)
    held -= set(int(i) for i in t["let_go"])
    if frames >= 160: out = garments.settle(ob, man, sorted(held), frames=70, **cloth)          # the end is let go
    free = np.ones(len(out), bool); free[sorted(held)] = False
    def strain(a, b):
        a, b = a.ravel(), b.ravel(); keep = free[a] & free[b]; rest = np.linalg.norm(flat[a] - flat[b], axis=1)[keep]; now = np.linalg.norm(out[a] - out[b], axis=1)[keep]; e = np.abs(now / np.maximum(rest, 1e-6) - 1); return 100 * e.mean(), 100 * np.percentile(e, 99)
    print("WOMEN the saree was put on her and fell: %d of %d points free; off its own length by %.0f%% along (99 in 100 under %.0f%%) and %.0f%% across (under %.0f%%)" % ((free.sum(), len(out)) + strain(grid[:-1], grid[1:]) + strain(grid[:, :-1], grid[:, 1:])))
    return out


def close_piece(tailor, b, name, title, colour, level, sewn, off=0.0022, band=0.010, thick=0.0014, size=(2048, 768)):
    """A piece worn tight on the skin (an inner): the part of her surface where level(point, bone) is above zero, made finer,
    cut along the line where it is zero (points are moved onto that line, so the edge is a clean curve and not the zigzag of
    her skin's faces), moved off her skin and never nearer to it than that, with an elastic's width along every edge standing a
    little prouder, and with edges that have thickness. It follows her bones exactly as the skin under it does.
    Its picture is its own: laid round her (across: the direction round her upright line; up: height), and `sewn(P, rim)` says
    how light or dark every point of it is, from where the point is on her (P, metres) and how far it is from the piece's edge:
    that is where its seams, stitches and fastenings are drawn, tone on tone, in the one colour it is made of."""
    import bmesh
    from mathutils import kdtree
    from mathutils.bvhtree import BVHTree
    ob = b.ob.copy(); ob.data = b.ob.data.copy(); bpy.context.collection.objects.link(ob); ob.name = name
    if ob.data.shape_keys: ob.shape_key_clear()          # (the copy of her skin brought her face's shapes with it)
    for m in list(ob.modifiers):
        if m.type != "ARMATURE": ob.modifiers.remove(m)
    names = {g.index: g.name.replace("mixamorig:", "") for g in ob.vertex_groups}; mw = ob.matrix_world; bm = bmesh.new(); bm.from_mesh(ob.data); deform = bm.verts.layers.deform.verify()
    her = bm.copy(); her.faces.ensure_lookup_table(); her_deform = her.verts.layers.deform.verify(); skin = BVHTree.FromBMesh(her)
    bone = lambda v: names.get(max(v[deform].items(), key=lambda kv: kv[1])[0], "") if len(v[deform]) else ""
    value = lambda v: level(mw @ v.co, bone(v))
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(value(v) < -0.05 for v in f.verts)], context="FACES")
    bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if any(value(v) > -0.03 for v in e.verts)], cuts=1, use_grid_fill=True)          # finer than her skin, for a clean edge and an elastic's width
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); vals = {v: value(v) for v in bm.verts}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not any(vals[v] > 0 for v in f.verts)], context="FACES"); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    moved = {}
    for v in bm.verts:
        if vals[v] > 0: continue
        on = [u.co + (v.co - u.co) * (vals[u] / (vals[u] - vals[v])) for u in (e.other_vert(v) for e in v.link_edges) if vals[u] > 0]
        if on: moved[v] = sum(on, Vector()) / len(on)
    for v, c in moved.items(): v.co = c
    # The edge is evened along itself (what is left of her skin's zigzag goes) without drawing the opening together, and laid back on her skin.
    beside = {v: [e.other_vert(v) for e in v.link_edges if e.is_boundary] for v in bm.verts if v.is_boundary}; beside = {v: n for v, n in beside.items() if len(n) == 2}
    for step_ in [0.5, -0.52] * 14: to = {v: v.co + ((n[0].co + n[1].co) * 0.5 - v.co) * step_ for v, n in beside.items()}; [setattr(v, "co", c) for v, c in to.items()]
    for v in beside: v.co = skin.find_nearest(v.co)[0]
    for _ in range(2): bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if not v.is_boundary and any(e.other_vert(v).is_boundary for e in v.link_edges)], factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    for v in bm.verts:
        if not v.is_boundary: v.co = skin.find_nearest(v.co)[0]
    bm.normal_update(); scale = 1 / mw.to_scale().x; rim = [v.co.copy() for v in bm.verts if v.is_boundary]
    tree = kdtree.KDTree(len(rim)); [tree.insert(c, i) for i, c in enumerate(rim)]; tree.balance(); edge = {}
    for v in bm.verts: edge[v] = tree.find(v.co)[2] / scale; v.co += v.normal * (off + 0.0009 * float(smooth(band, band * 0.55, edge[v]))) * scale          # off her skin, the elastic along the edge a little more
    for v in bm.verts:          # and nowhere nearer to her skin than most of that: nothing of her comes through it
        loc, no, _, _ = skin.find_nearest(v.co); d = (v.co - loc).dot(no) / scale
        if d < 0.8 * off: v.co += no * (0.8 * off - d) * scale
    if bridge := getattr(level, "bridge", None):          # where the piece spans a hollow of her body (between her breasts) it lies straight across it, as cloth does
        inv = mw.inverted()
        for v in bm.verts:
            to = bridge(mw @ v.co, lambda a, d: (lambda h: None if h[0] is None else mw @ h[0])(skin.ray_cast(inv @ Vector(a), inv.to_3x3() @ Vector(d))))
            if to is not None: v.co = inv @ Vector(to); v.tag = True
        spans = [v for v in bm.verts if not v.is_boundary and bridge(mw @ v.co, lambda a, d: (lambda h: None if h[0] is None else mw @ h[0])(skin.ray_cast(inv @ Vector(a), inv.to_3x3() @ Vector(d)))) is not None or getattr(v, "tag", False)]
        for _ in range(3): bmesh.ops.smooth_vert(bm, verts=[v for v in spans if not v.is_boundary], factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    # It goes exactly as the skin under it goes: every point takes the weights of the skin nearest to where it has come to lie.
    from mathutils.interpolate import poly_3d_calc
    for v in bm.verts:
        loc, _, fi, _ = skin.find_nearest(v.co); f = her.faces[fi]; share = poly_3d_calc([q.co for q in f.verts], loc); w = {}
        for q, s_ in zip(f.verts, share):
            for g, x in q[her_deform].items(): w[g] = w.get(g, 0.0) + x * s_
        v[deform].clear()
        for g, x in w.items():
            if x > 0.002: v[deform][g] = x
    her.free()
    # its own picture, laid round her
    W, H = size; pts = {v: mw @ v.co for v in bm.verts}; zs = [q.z for q in pts.values()]; z0, z1 = min(zs) - 0.004, max(zs) + 0.004; cy = float(np.mean([q.y for q in pts.values()]))
    U = lambda q: (math.atan2(q.x, -(q.y - cy)) / (2 * math.pi)) % 1.0          # 0 at her front, growing to her left, right round
    uv = bm.loops.layers.uv.verify(); P = np.full((H, W, 3), np.nan, np.float32); R = np.zeros((H, W), np.float32)
    for f in bm.faces:
        us = [U(pts[l.vert]) for l in f.loops]
        if max(us) - min(us) > 0.5: us = [u + 1.0 if u < 0.5 else u for u in us]          # a face across the line at her front
        tri = []
        for l, u in zip(f.loops, us): vv = (pts[l.vert].z - z0) / (z1 - z0); l[uv].uv = (u, vv); tri.append((u * W, (1 - vv) * H, pts[l.vert], edge[l.vert]))
        (x0, y0, p0, e0), (x1, y1, p1, e1), (x2, y2, p2, e2) = tri; den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(den) < 1e-9: continue
        xa, xb, ya, yb = int(min(x0, x1, x2)) - 1, int(max(x0, x1, x2)) + 2, max(int(min(y0, y1, y2)) - 1, 0), min(int(max(y0, y1, y2)) + 2, H)
        gy, gx = np.mgrid[ya:yb, xa:xb]; l0 = ((y1 - y2) * (gx + 0.5 - x2) + (x2 - x1) * (gy + 0.5 - y2)) / den; l1 = ((y2 - y0) * (gx + 0.5 - x2) + (x0 - x2) * (gy + 0.5 - y2)) / den; l2 = 1 - l0 - l1
        ok = (l0 >= -0.08) & (l1 >= -0.08) & (l2 >= -0.08)          # (a little over the face's own edge, so no texel between two faces is left bare)
        for c in range(3): P[gy[ok], gx[ok] % W, c] = (l0 * p0[c] + l1 * p1[c] + l2 * p2[c])[ok]
        R[gy[ok], gx[ok] % W] = (l0 * e0 + l1 * e1 + l2 * e2)[ok]
    bm.to_mesh(ob.data); bm.free()
    bare = np.isnan(P[..., 0]); P = np.nan_to_num(P); grain = (np.sin(P[..., 0] * 9123.0 + P[..., 1] * 7411.0 + P[..., 2] * 8377.0) * 43758.5453) % 1.0          # the grain of knitted cotton, the same size everywhere on her
    tone = np.where(bare, 1.0, sewn(P, R) * (0.985 + 0.03 * grain))
    img = bpy.data.images.new("T_" + title, W, H); px = np.ones((H, W, 4), np.float32); px[..., :3] = np.clip(np.array(colour, np.float32) * tone[..., None], 0, 1)[::-1]; img.pixels.foreach_set(px.ravel())
    ob.data.materials.clear(); ob.data.materials.append(tailor.material("M_" + title, img))
    for poly in ob.data.polygons: poly.use_smooth = True; poly.material_index = 0
    m = ob.modifiers.new("Thick", "SOLIDIFY"); m.thickness = thick; m.offset = 1.0; bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_move_to_index(modifier=m.name, index=0); bpy.ops.object.modifier_apply(modifier=m.name)
    ob["laid"] = 1          # it lies on her skin and is not let out; what is worn over it clears her skin by more than it stands off it
    return ob


def line(d, wide=0.0011, dark=0.80):
    """A seam drawn on cloth: dark along the line where d (metres from it) is zero, a hair of light beside it where the cloth rises."""
    return 1 - (1 - dark) * np.clip(1.5 - np.abs(d) / (wide / 2), 0, 1) + 0.03 * np.clip(1.5 - np.abs(d - wide * 1.3) / (wide / 2), 0, 1)


def stitches(d, s, wide=0.0008, each=0.0032, dark=0.74):
    """A row of stitches: along the line where d is zero, a stitch every `each` metres of s (how far along the line a point is)."""
    return 1 - (1 - dark) * np.clip(1.5 - np.abs(d) / (wide / 2), 0, 1) * ((s / each) % 1.0 < 0.68)


def unstring(body, rig):
    """The library woman wears a swimsuit top that is part of her own surface (cups drawn to a knot, strings up her neck, a band
    tied at her back): where it lies she has no body of her own, her chest is the swimsuit's shape (`docs/PROBLEMS.md` P-0032,
    with what was tried and failed; the owner chose to go on repairing her, 2026-12-30). The sheet is joined to her skin all
    round, so it is kept and made her skin: its cups are drawn straight back onto a real chest (the MakeHuman woman, CC0, made
    at her height and set so that its breastbone lies on hers and its breasts stand as far forward as the cups did), coming
    back to her own skin at the sheet's edge; its strings, band and knot are drawn as even as skin stretched between the skin
    on either side."""
    import bmesh, addon_utils
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(body.data); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table(); uv = bm.loops.layers.uv.active; W = body.matrix_world; inv = W.inverted(); S = rig.matrix_world @ rig.data.bones[P + "LeftArm"].head_local
    sheet = {f for f in bm.faces if all(0.25 < l[uv].uv.x < 0.75 and l[uv].uv.y < 0.25 for l in f.loops)}; on_sheet = {v for f in sheet for v in f.verts}; at = lambda v: W @ v.co
    free = [v for v in on_sheet if all(f in sheet for f in v.link_faces)]; joined = [at(v).copy() for v in on_sheet if any(f not in sheet for f in v.link_faces)]          # where the sheet is her skin's own edge
    front = [at(v) for v in on_sheet if at(v).y < S.y - 0.03 and 0.05 < abs(at(v).x) < 0.13 and at(v).z < S.z - 0.08]; tips = [min((q for q in front if q.x * side > 0), key=lambda q: q.y).copy() for side in (1, -1)]; tip = tips[0]
    others = [f for f in bm.faces if f not in sheet]; hers = BVHTree.FromPolygons([at(v) for v in bm.verts], [tuple(v.index for v in f.verts) for f in others])          # her skin without the sheet
    addon_utils.enable("bl_ext.user_default.mpfb", default_set=True)
    from bl_ext.user_default.mpfb.services.humanservice import HumanService
    from bl_ext.user_default.mpfb.services.targetservice import TargetService
    macro = TargetService.get_default_macro_info_dict(); macro.update(gender=0.0, age=0.5, muscle=0.55, weight=0.45, height=0.5, proportions=0.5); macro["race"] = {"asian": 0.34, "caucasian": 0.42, "african": 0.24}
    seen = set(bpy.data.objects); real = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=True, feet_on_ground=True, scale=0.1, macro_detail_dict=macro); bpy.context.view_layer.update()
    ev = real.evaluated_get(bpy.context.evaluated_depsgraph_get()); R = np.array([real.matrix_world @ v.co for v in ev.data.vertices]); faces = [tuple(f.vertices) for f in ev.data.polygons]
    mine = np.array([at(v) for v in bm.verts]); floor = mine[:, 2].min(); H = mine[:, 2].max() - floor; R *= H / (R[:, 2].max() - R[:, 2].min()); R[:, 2] += floor - R[:, 2].min()
    bust = R[(R[:, 0] > 0.04) & (R[:, 0] < 0.15) & (R[:, 2] > floor + 0.66 * H) & (R[:, 2] < floor + 0.80 * H)]; point = bust[np.argmin(bust[:, 1])].copy()
    R[:, 0] *= abs(tip.x) / point[0]; R[:, 2] += tip.z - point[2]          # across and up: the point of its breast where the cup's was
    trunk = [f for f in faces if all(abs(R[i][0]) < 0.165 for i in f)]; form = BVHTree.FromPolygons([Vector(q) for q in R], trunk)          # (without its arms)
    def breastbone(tree):          # how far forward the middle of the chest lies at the height of the breasts' points: taken from above and below them, where no breast is
        ys = [tree.ray_cast(Vector((0.0, -1.0, z)), Vector((0, 1, 0)))[0].y for z in (tip.z + 0.125, tip.z - 0.125)]; return (ys[0] + ys[1]) / 2
    mine_y, real_y = breastbone(hers), breastbone(form); stands = point[1] - real_y; gain = float(np.clip((tip.y - mine_y) / stands, 0.8, 1.7))
    R[:, 1] += mine_y - real_y; R[:, 1] = np.where(R[:, 1] < mine_y, mine_y + (R[:, 1] - mine_y) * gain, R[:, 1]); form = BVHTree.FromPolygons([Vector(q) for q in R], trunk)          # its breastbone on hers; its breasts as far forward as the cups were
    for o in [o for o in bpy.data.objects if o not in seen]: bpy.data.objects.remove(o, do_unlink=True)
    cup = lambda q: q.y < S.y - 0.02 and min(math.hypot(q.x - t.x, q.z - t.z) for t in tips) < 0.105
    cups = [v for v in free if cup(at(v))]; cords = [v for v in free if not cup(at(v))]
    def drawn(v):          # straight back onto the real chest from in front of her, so nothing folds over; at her own skin's edge it stays with her skin
        q = at(v); on = form.ray_cast(Vector((q.x, q.y - 0.6, q.z)), Vector((0, 1, 0)))[0]
        if on is not None: near = min((q - r).length for r in joined); v.co = inv @ Vector((q.x, q.y + (on.y - q.y) * float(smooth(0.0, 0.03, near)), q.z))
    for _ in range(120): bmesh.ops.smooth_vert(bm, verts=cords, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    for round_ in range(3):
        for v in cups: drawn(v)
        bmesh.ops.smooth_vert(bm, verts=cups, factor=0.25, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    for v in cups: drawn(v)
    # The sheet has a few slits of its own (where its strings ran through the cups' edges): they are closed.
    slits = [e for e in bm.edges if e.is_boundary and all(v in on_sheet for v in e.verts)]; faces_before = set(bm.faces)
    if slits: bmesh.ops.holes_fill(bm, edges=slits, sides=0)
    closed = [f for f in bm.faces if f not in faces_before]; sheet |= set(closed)
    for f in closed:
        f.smooth = True
        for l in f.loops: l[uv].uv = (0.5, 0.12)          # within the sheet's own patch of the picture, which is coloured below
    if closed: bmesh.ops.recalc_face_normals(bm, faces=list(sheet))
    # Its colour: the swimsuit's patch of her skin picture is painted from the skin it is joined to. Every point where the sheet
    # meets her skin takes the colour her skin has there; the colour spreads evenly across the sheet from those points; and the
    # patch is painted with it. (One plain colour for the whole patch showed as a pale swimsuit against her neck and back.)
    image = next(n.image for slot in body.material_slots if "Body" in slot.material.name for n in slot.material.node_tree.nodes if n.type == "TEX_IMAGE" and n.image and n.image.colorspace_settings.name != "Non-Color")
    Wd, Ht = image.size; px = np.empty(Wd * Ht * 4, np.float32); image.pixels.foreach_get(px); px = px.reshape(Ht, Wd, 4); tint = {}
    for v in on_sheet:
        got = [px[min(int(l[uv].uv.y * Ht), Ht - 1), min(int(l[uv].uv.x * Wd), Wd - 1), :3] for l in v.link_loops if l.face not in sheet]
        if got: tint[v] = np.mean(got, axis=0)
    fixed = set(tint); mean_ = np.mean(list(tint.values()), axis=0)
    for v in on_sheet: tint.setdefault(v, mean_.copy())
    for _ in range(300):
        for v in on_sheet:
            if v not in fixed: tint[v] = np.mean([tint[e.other_vert(v)] for e in v.link_edges if e.other_vert(v) in tint], axis=0)
    for f in sheet:
        loops = list(f.loops)
        for k in range(1, len(loops) - 1):
            (x0, y0, c0), (x1, y1, c1), (x2, y2, c2) = [(l[uv].uv.x * Wd, l[uv].uv.y * Ht, tint[l.vert]) for l in (loops[0], loops[k], loops[k + 1])]; den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
            if abs(den) < 1e-9: continue
            xa, xb, ya, yb = max(int(min(x0, x1, x2)) - 2, 0), min(int(max(x0, x1, x2)) + 3, Wd), max(int(min(y0, y1, y2)) - 2, 0), min(int(max(y0, y1, y2)) + 3, Ht)
            gy, gx = np.mgrid[ya:yb, xa:xb]; l0 = ((y1 - y2) * (gx + 0.5 - x2) + (x2 - x1) * (gy + 0.5 - y2)) / den; l1 = ((y2 - y0) * (gx + 0.5 - x2) + (x0 - x2) * (gy + 0.5 - y2)) / den; l2 = 1 - l0 - l1
            ok = (l0 >= -0.25) & (l1 >= -0.25) & (l2 >= -0.25); a_, b__, c_ = np.clip(l0, 0, 1)[ok], np.clip(l1, 0, 1)[ok], np.clip(l2, 0, 1)[ok]; t_ = a_ + b__ + c_
            px[gy[ok], gx[ok], :3] = (a_[:, None] * c0 + b__[:, None] * c1 + c_[:, None] * c2) / t_[:, None]
    image.pixels.foreach_set(px.ravel()); image.update()
    bm.to_mesh(body.data); bm.free(); body.data.update()
    print("WOMEN her chest's colour painted from the skin it joins (%d points of her own skin's colour, %d slits closed)" % (len(fixed), len(closed)))
    print("WOMEN her chest made a body's: of the swimsuit top's %d points, %d on the cups drawn onto a real chest (breastbone hers %.3f, its %.3f; its breasts stand %.1f cm, hers %.1f cm: made %.2f times as full), %d of strings, band and knot evened into her skin" % (len(on_sheet), len(cups), mine_y, real_y, -100 * stands, -100 * (tip.y - mine_y), gain, len(cords)))


def inners(tailor, b, colour=(0.87, 0.84, 0.79)):
    """Her inners: a brassiere and a brief, each its own piece on her skin, of one plain colour, sewn as the real ones are.
    The owner, 2026-12-30: "Inner should be there, always. It should not be something hollow, even from under. No compromise for
    the characters"; "a single colour like the real ones; don't do it by halves because it is an inner"; every piece 95 in 100
    by our own rating before it goes forward. So her body stays whole under her clothes, and these are on it.
    The brassiere: two cups, each with its seam across and a dart below, a centre piece between them, a band under them that
    goes round to the hooks at her back, side seams, straps with their sliders, every edge elastic and stitched. The brief: an
    elastic at the waist and at each leg, stitched, side seams, and the seams of the middle panel. (Men wear a boxer only.)"""
    S, hip = b.at("LeftArm"), b.at("LeftUpLeg"); trunk = b.co[~b.limb & ~b.head]; ease = tailor.ease
    breast = trunk[(np.abs(np.abs(trunk[:, 0]) - 0.085) < 0.04) & (trunk[:, 2] > b.waist + 0.08) & (trunk[:, 2] < S.z - 0.03) & (trunk[:, 1] < S.y)]
    tip = breast[np.argmin(breast[:, 1])]; apex, apex_x = float(tip[2]), abs(float(tip[0])); under, cup = apex - 0.078, apex + 0.062; strap = 0.60 * S.x; top = hip.z + 0.085; mid = float(S.y)
    def bra(c, m):
        if m in ("Head", "Neck") or (("Arm" in m or "Hand" in m) and "Shoulder" not in m): return -0.02
        x = abs(c.x); round_ = math.degrees(math.atan2(x, -(c.y - S.y))); behind = ease(38.0, 96.0, round_)          # 0 in front, 1 behind: going round her side the cup's height comes down evenly to the band's
        edge = (cup - 0.050 * (1 - ease(0.012, 0.085, x))) * (1 - behind) + (under + 0.046) * behind          # the upper edge: low between the cups, low again at her back
        rises = ease(cup - 0.03, cup + 0.10, c.z); centre = 0.085 + (strap - 0.085) * rises          # the straps go up from the cups to her shoulders, and down her back
        return min(c.z - under, max(edge - c.z, 0.0095 - abs(x - (centre * (1 - behind) + strap * behind))))
    def between(c, ray, half=0.034):          # between the cups the cloth goes straight across from one to the other
        if abs(c.x) >= half or c.z > cup or abs(c.y - S.y) < 0.04: return None
        way = 1.0 if c.y < S.y else -1.0          # in front, between the cups; behind, across the hollow of her spine
        hit = ray((half, c.y - 0.5 * way, c.z), (0, way, 0)); other = ray((-half, c.y - 0.5 * way, c.z), (0, way, 0))
        if hit is None or other is None: return None
        flat = (hit.y + other.y) / 2 - 0.0022 * way; w = 1 - (abs(c.x) / half) ** 2; return (c.x, c.y + (flat - c.y) * w, c.z) if (flat - c.y) * way < 0 else None
    bra.bridge = between
    def bra_sewn(P, rim):
        x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]; front = y < mid - 0.02; round_ = np.arctan2(P[..., 0], -(y - mid)) * 0.14; cups = front & (z < cup + 0.01) & (x > 0.013)
        t = np.where((rim < 0.0085) & (z < cup + 0.02), 0.965, 1.0) * stitches(rim - 0.0036, round_ + z)          # the elastic along every edge, and its row of stitches
        t *= np.where(z < under + 0.019, 0.965, 1.0) * stitches(z - (under + 0.0165), round_)          # the band under the cups
        t *= np.where(cups, line(z - (apex + 0.35 * (x - apex_x))), 1.0)          # the seam across each cup, rising a little to the strap
        t *= np.where(cups & (z < apex), line(x - apex_x - 0.10 * (apex - z)), 1.0)          # and the dart under it
        t *= np.where(front & (z < cup - 0.035), line(x - 0.012), 1.0)          # the centre piece
        t *= np.where((z < under + 0.05) | ((z < cup - 0.02) & (y < mid)), line(y - (mid - 0.02), dark=0.86), 1.0)          # the side seams, under her arms
        hooks = ~front & (x < 0.017) & (z < under + 0.046)          # the fastening at her back: one end laid over the other, three hooks high, two rows
        t *= np.where(hooks, 0.94 * line(P[..., 0] - 0.017, dark=0.72) * line(P[..., 0] + 0.004, dark=0.84), 1.0)
        for hx in (-0.008, 0.007):
            for hz in (0.011, 0.023, 0.035): t *= np.where(hooks & (np.hypot(P[..., 0] - hx, (z - under - hz)) < 0.0019), 0.62, 1.0)
        slider = front & (np.abs(z - (cup + 0.055)) < 0.0045) & (rim > 0.0012)          # the slider on each strap
        t = t * np.where(slider, 0.70, 1.0) * np.where(front & (np.abs(z - (cup + 0.055)) < 0.0016) & (rim > 0.004), 1.35, 1.0)
        return np.where(z > S.z - 0.045, 1.0, t)          # (over the top of her shoulder the strap is plain: a picture laid round her upright line has no room there)
    crotch = hip.z - 0.085
    def brief(c, m):
        if not m.startswith(("Hips", "Spine", "LeftUpLeg", "RightUpLeg")): return -0.02
        legs = min(-(c.x - side * hip.x) * side * 0.70 + (c.z - (hip.z - 0.03)) * 0.71 for side in (1, -1)) + 0.040 * ease(mid - 0.02, mid + 0.07, c.y)          # cut fuller over her seat than in front
        return min(top - c.z, legs, c.z - (hip.z - 0.17))
    def brief_sewn(P, rim):
        x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]; front = y < mid; round_ = np.arctan2(P[..., 0], -(y - mid)) * 0.16; waist = z > top - 0.013
        t = np.where(waist, 0.955 * stitches(z - (top - 0.0035), round_) * stitches(z - (top - 0.0105), round_), 1.0)          # the elastic at her waist, two rows of stitches
        t *= np.where(~waist, stitches(rim - 0.0038, round_ * 2 + z), 1.0)          # and at each leg
        t *= np.where(~waist, line(y - (mid + 0.005), dark=0.86), 1.0)          # the side seams
        t *= np.where(front & (x < 0.05), line(z - (crotch + 0.050)), 1.0)          # the middle panel's seam, low in front
        return t
    made = [close_piece(tailor, b, "Clothes", "Bra", colour, bra, bra_sewn), close_piece(tailor, b, "Clothes", "Brief", colour, brief, brief_sewn)]
    print("WOMEN inners: brassiere from %.2f to %.2f m with straps, brief to %.2f m; %d and %d triangles" % (under - b.co[:, 2].min(), cup - b.co[:, 2].min(), top - b.co[:, 2].min(), len(made[0].data.polygons), len(made[1].data.polygons)))
    return made


def tube(path, radius=0.0022, sides=6):
    """A cord along a line of points: the points of its surface and their faces."""
    path = [np.array(q, float) for q in path]; verts, faces = [], []
    for k, q in enumerate(path):
        t = path[min(k + 1, len(path) - 1)] - path[max(k - 1, 0)]; t = t / (np.linalg.norm(t) + 1e-9); u = np.cross(t, [0.0, 0.0, 1.0] if abs(t[2]) < 0.9 else [1.0, 0.0, 0.0]); u /= np.linalg.norm(u); w = np.cross(t, u)
        verts += [q + radius * (math.cos(2 * math.pi * i / sides) * u + math.sin(2 * math.pi * i / sides) * w) for i in range(sides)]
    for k in range(len(path) - 1): faces += [(k * sides + i, k * sides + (i + 1) % sides, (k + 1) * sides + (i + 1) % sides, (k + 1) * sides + i) for i in range(sides)]
    return verts, faces


def pavada(man, tie, image, name="Clothes", around=72, flare=0.085, bow_at=332.0):
    """The pavada, the underskirt a saree is worn over (docs/briefs/womens-dress.md; reference pictures looked at 2026-12-30).
    One tube of cotton. A narrow waistband with a string run through it, drawn tight on her waist and tied in a bow at her right
    front. Close over her hips; from where she is widest it opens evenly to the hem, a hand above the floor at her ankle. The hem
    is turned under and stitched. It is let hang as cloth from the waistband (the character-cloth skill: what is tied is fixed,
    the rest falls). Returns its pieces: the skirt, and the bow."""
    rings = Rings(man, tie, man.floor, ~man.arm); cy = rings.cy; front = -math.pi / 2; angs = np.linspace(-math.pi, math.pi, around, endpoint=False); hem = man.floor + 0.075; band = 0.026
    zs = np.concatenate([[tie, tie - band / 2, tie - band], np.arange(tie - band - 0.022, hem + 0.011, -0.022), [hem]]); heights = np.arange(tie, man.knee, -0.01)
    V = np.zeros((len(zs), around, 3)); rng = np.random.default_rng(11); phase = rng.uniform(0, 6.28)
    for i, a in enumerate(angs):
        out = np.array([rings.radius(z, a) for z in heights]); k = int(np.argmax(out)); wide, z_wide = float(out[k]), float(heights[k])          # where she is widest in this direction: her hip, her seat
        for j, z in enumerate(zs):
            if z >= z_wide: r = rings.radius(z, a) + 0.004 + 0.005 * float(smooth(tie - band, z_wide, z))          # tight in the band, close over her hips
            else: r = wide + 0.009 + flare * (z_wide - z) + 0.010 * float(smooth(z_wide - 0.15, hem, z)) * math.sin(6 * a + phase)          # opening evenly below; a cut cloth this wide at the hem hangs in a few soft flutes
            if z > tie - band: r += 0.0012 * math.sin(26 * a)          # the string gathers the band a little
            V[j, i] = (r * math.cos(a), cy + r * math.sin(a), z)
    girth = float(np.linalg.norm(np.diff(np.vstack([V[-1], V[-1][:1]]), axis=0), axis=1).sum())
    verts = V.reshape(-1, 3); grid = lambda j, i: j * around + i % around
    faces = [(grid(j, i), grid(j, i + 1), grid(j + 1, i + 1), grid(j + 1, i)) for j in range(len(zs) - 1) for i in range(around)]
    uvs = [(i / around * round(girth / 0.5), (zs[j] - hem) / (tie - hem)) for j in range(len(zs)) for i in range(around)]
    ob = new_object(name, verts, faces, uvs); ob.data.materials.append(image)
    out = garments.settle(ob, man, [grid(j, i) for j in range(3) for i in range(around)], frames=45, weight=0.28, bend=1.1, stiff=20.0, quality=8)
    # the hem turned under: the cloth comes up again inside for two centimetres, so the edge has thickness
    import bmesh
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.verts.ensure_lookup_table(); low = [bm.verts[grid(len(zs) - 1, i)] for i in range(around)]; inner = []
    for v in low: x, y = v.co.x, v.co.y - cy; r = math.hypot(x, y); q = bm.verts.new((x * (r - 0.0025) / r, cy + y * (r - 0.0025) / r, v.co.z + 0.020)); inner.append(q)
    uv = bm.loops.layers.uv.verify()
    for i in range(around):
        f = bm.faces.new((low[i], inner[i], inner[(i + 1) % around], low[(i + 1) % around])); f.smooth = True
        for loop in f.loops: loop[uv].uv = (i / around * round(girth / 0.5), 0.0)
    bm.to_mesh(ob.data); bm.free(); pts = np.array([v.co for v in ob.data.vertices])
    # Over her hips and seat it is tight and goes exactly as her skin goes there (so nothing under it can come through when she
    # moves); below, it hangs free of her and goes with her legs as a skirt does.
    hangs = garments.mundu_weights(man, pts, tie); tight = garments.skin_weights(man, pts, {k: k for k in ("Hips", "Spine", "Spine1", "LeftUpLeg", "RightUpLeg")}); seat = man.hips - 0.06; weights = []
    for q, h, t_ in zip(pts, hangs, tight):
        up = float(smooth(seat - 0.10, seat + 0.02, q[2])); total = sum(t_.values()) or 1.0; w = {k: x * (1 - up) for k, x in h.items()}
        for k, x in t_.items(): w[k] = w.get(k, 0.0) + up * x / total
        weights.append(w)
    garments.follow(ob, man, garments.blur(ob, weights, 2)); ob["laid"] = 1
    # the bow of the string, at her right front: two loops and two ends
    a = front + math.radians(bow_at); r = rings.radius(tie - band / 2, a) + 0.004 + 0.0045; o = np.array([r * math.cos(a), cy + r * math.sin(a), tie - band / 2]); n = np.array([math.cos(a), math.sin(a), 0.0]); t = np.array([-math.sin(a), math.cos(a), 0.0]); d = np.array([0.0, 0.0, -1.0])
    cords = []
    for side in (-1, 1):
        u = side * 0.78 * t + 0.62 * d; w = np.cross(n, u); w /= np.linalg.norm(w)
        cords.append([o + u * 0.026 * (1 - math.cos(th)) + w * 0.011 * math.sin(th) + n * 0.0035 * math.sin(th / 2) for th in np.linspace(0, 2 * math.pi, 15)])          # a loop
        length = 0.10 if side < 0 else 0.13; cords.append([o + d * length * q + t * side * (0.004 + 0.008 * q) + n * (0.0015 + 0.002 * math.sin(3 * q)) for q in np.linspace(0, 1, 8)])          # an end, hanging
    cords.append([o - t * 0.006, o + n * 0.002, o + t * 0.006])          # the knot
    bv, bf = [], []
    for c in cords: v_, f_ = tube(c, 0.0036 if len(c) == 3 else 0.0022); bf += [tuple(k + len(bv) for k in f) for f in f_]; bv += v_
    bow = new_object(name, bv, bf, [(0.5, 0.5)] * len(bv)); bow.data.materials.append(image); garments.follow(bow, man, [{"Hips": 1.0}] * len(bv)); bow["laid"] = 1
    print("WOMEN pavada: tied at %.2f m, hem %.1f cm above the floor and %.2f m round, %d triangles; fell %.1f cm at most; a bow of %d triangles" % (tie - man.floor, 100 * (hem - man.floor), girth, 2 * len(ob.data.polygons), 100 * float(np.linalg.norm(out - verts, axis=1).max()), 2 * len(bf)))
    return [ob, bow]
