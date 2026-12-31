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

import math
import os

import bpy
import garments
import numpy as np
from garments import P, new_object, smooth
from mathutils import Vector

TORSO = {
    "Hips": "Hips",
    "Spine": "Spine",
    "Spine1": "Spine1",
    "Spine2": "Spine2",
    "Neck": "Spine2",
    "LeftShoulder": "Spine2",
    "RightShoulder": "Spine2",
    "LeftArm": "Spine2",
    "RightArm": "Spine2",
}
FALLS = os.environ.get("IDUKKI_FALL", "1") != "0"
HOLD = float(os.environ.get("IDUKKI_FALL_HOLD", "0"))
SHOWS = 0.93  # of the cloth's width, what hangs from the waist to the floor; the rest is tucked in


class Rings:
    """Her outline at every height: how far cloth that hangs on her stands from her middle line, in every direction. Cloth hangs
    from what is above it, drawn in a little as it goes down, so below her hips it does not follow her legs in."""

    def __init__(self, man, top, low, keep, step=0.02):
        self.angles = np.linspace(-math.pi, math.pi, 180, endpoint=False)
        self.zs = np.arange(top, low - step, -step)
        raw = [man.outline(z, keep, self.angles, half=0.02) for z in self.zs]
        first = next(r for r in raw if r[0] is not None)
        for k in range(len(raw)):
            if raw[k][0] is None:
                raw[k] = raw[k - 1] if k and raw[k - 1][0] is not None else first
        self.cy = float(np.mean([c[1] for _, c in raw]))
        self.r = []
        for k, z in enumerate(self.zs):
            best = np.zeros(len(self.angles))
            for j in range(k + 1):
                rj, cj = raw[j]
                best = np.maximum(best, (rj + (cj[1] - self.cy) * np.sin(self.angles)) * (1 - 0.18 * (self.zs[j] - z)))
            self.r.append(best)
        self.r = np.array(self.r)

    def radius(self, z, a):
        """At height z, in the direction a (the angle in the ground plane: 0 is her left, -pi/2 her front)."""
        k = float(np.clip((self.zs[0] - z) / (self.zs[0] - self.zs[1]), 0, len(self.zs) - 1))
        k0 = int(k)
        k1 = min(k0 + 1, len(self.zs) - 1)
        f = k - k0
        w = ((a + math.pi) % (2 * math.pi)) / (2 * math.pi) * len(self.angles)
        i0 = int(w) % len(self.angles)
        i1 = (i0 + 1) % len(self.angles)
        g = w - int(w)

        def row(kk):
            return self.r[kk][i0] * (1 - g) + self.r[kk][i1] * g

        return row(k0) * (1 - f) + row(k1) * f


class Laid:
    """What has been laid so far, as the greatest distance from her middle line at each height and direction. Cloth laid later lies
    outside it."""

    def __init__(self, cy, low, top):
        self.cy, self.low = cy, low
        self.far = np.zeros((int((top - low) / 0.02) + 3, 120))

    def cell(self, p):
        return int(np.clip((p[2] - self.low) / 0.02 + 1, 0, self.far.shape[0] - 1)), int(
            ((math.atan2(p[1] - self.cy, p[0]) + math.pi) / (2 * math.pi)) * 120
        ) % 120

    def clear(self, p, by):
        k, i = self.cell(p)
        r = math.hypot(p[0], p[1] - self.cy)
        need = self.far[k, i] + by
        if r >= need or self.far[k, i] == 0:
            return p
        return np.array([p[0] * need / r, self.cy + (p[1] - self.cy) * need / r, p[2]])

    def add(self, pts):
        new = self.far.copy()
        for p in pts:
            k, i = self.cell(p)
            r = math.hypot(p[0], p[1] - self.cy)
            for dk in (-1, 0, 1):
                for di in (-1, 0, 1):
                    kk = min(max(k + dk, 0), new.shape[0] - 1)
                    ii = (i + di) % 120
                    new[kk, ii] = max(new[kk, ii], r)
        self.far = new


def saree(man, image, name="Clothes", pleats=6, hand=0.115, across=37, two=False):
    """The saree as one cloth. Returns the object, bound to her skeleton, and the height it is tied at.
    `two`: the set-mundu of Kerala (mundum neriyathum) instead, which is two cloths: a mundu wrapped and pleated at the front like
    the saree's first round, and the neriyathu, a second cloth tucked in at the right of her waist and laid over her left shoulder.
    There is then no second pass round her back, and the two are not joined."""
    floor = man.floor
    tie = man.waist + 0.005
    hem = floor + 0.018
    knee = man.knee
    front = -math.pi / 2

    def left(deg):
        return front + math.radians(deg)  # degrees round from her front towards her left

    trunk = ~np.array([any(k in m for k in ("Arm", "ForeArm", "Hand")) and "Shoulder" not in m for m in man.main]) & ~man.head
    lower = Rings(man, tie, floor, ~man.arm)
    upper = Rings(man, man.neck + 0.02, floor, trunk)
    laid = Laid(lower.cy, floor, man.neck + 0.1)
    cy = lower.cy

    def on(rings, z, a, off):
        r = rings.radius(z, a) + off
        return np.array([r * math.cos(a), cy + r * math.sin(a), z])

    rows, kinds = [], []  # every station's points from the lower edge to the upper, and which part of the drape it belongs to
    vs = np.linspace(0, 1, across)

    def station(rings, a0, a1, z0, z1, off0, off1, part, fold=0.0, sway=0.0, shows=SHOWS):
        """A line across the cloth from (direction a0, height z0) at the lower edge to (a1, z1) at the upper."""
        pts = []
        for v0 in vs:
            v = min(v0 / shows, 1.0) if FALLS and not two else v0
            z = z0 + (z1 - z0) * v
            a = a0 + (a1 - a0) * v
            hang = 1 - v  # folds grow towards the hem: cloth is never dead flat
            p = on(rings, z, a, off0 + (off1 - off0) * v + fold * hang + sway * hang * hang)
            p = laid.clear(p, 0.004) if part != "pleats" else p
            if v0 > shows and FALLS and not two:
                p = on(
                    rings, z1 - (v0 - shows) * (z1 - z0) / shows, a, -0.003
                )  # the upper edge is tucked into the pavada and hangs inside it: no border shows at her waist
            pts.append(p)
        rows.append(pts)
        kinds.append(part)

    # 1. Once round her from the right of her navel, going to her left: the plain end, tucked into the pavada all the way.
    rng = np.random.default_rng(7)
    phase = rng.uniform(0, 6.28)
    for deg in np.arange(-22, 338.1, 7.5):
        station(
            lower, left(deg), left(deg), hem, tie, 0.007, 0.004, "round", fold=0.004 + 0.004 * math.sin(deg * 0.33 + phase)
        )  # folds stand out from her, never in: under them is the pavada
    laid.add([p for r in rows for p in r])
    # 2. The pleats: folded one on another at the navel, each a hand wide, opening to her left; they fan out as they fall.
    girth = lower.radius(tie, front)
    wide = hand / girth
    fan = 0.030 / max(lower.radius(hem, front), 0.05)
    first = len(rows)
    for m in range(2 * pleats + 1):
        edge = (m % 2) * wide
        open_ = (
            m // 2 + (m % 2) * 0.5
        ) * fan  # at the waist the folds lie on each other; at the hem each has moved on a little to her left
        for part_ in (0.0, 0.5) if m < 2 * pleats else (0.0,):
            e = edge + ((1 - 2 * (m % 2)) * wide * part_)
            o = open_ + fan * 0.5 * part_
            station(
                lower, left(-8) + e * 0.55 + o, left(-8) + e, hem, tie, 0.016 + 0.0016 * m, 0.006 + 0.0015 * m, "pleats"
            )  # a bundle two centimetres thick at the waist: stood further off, it threw a hand's width of shadow
    laid.add([p for r in rows[first:] for p in r])
    first = len(rows)
    thrown = None
    if FALLS and not two:
        # 3 to 5 are not laid by hand: the cloth is put on her the way she puts it on, with the holds she uses, and the cloth
        # solver does the rest (the owner's rule, 2026-12-30: nothing modelled from a guess; docs/briefs/womens-dress.md, "What
        # the three videos show"; the character-cloth skill: pin what is held, solve what hangs).
        # After the pleats the cloth leaves her left hip. It starts here standing clear of her: round her back as a loose
        # tube, then straight out past her right hip. Then, as in the videos: its upper edge is tucked in at her waist round to
        # her right; the lines across it that will lie on her shoulder are folded into pleats and laid there; the end is thrown
        # over the shoulder; the cloth is pulled tight and pinned where her right thigh begins; the end is let go.
        layers = 9
        width = (tie - hem) / SHOWS
        fold_ = width / layers
        step = 0.034
        hip_z = man.hips - 0.03
        pin_at = 315.0
        start = math.degrees(wide) - 8 + 4
        begun = [start, start + 7.5]
        for deg in begun:
            station(upper, left(deg), left(deg), hem, tie + 0.012, 0.004, 0.004, "back", fold=0.004)
        laid.add([p for r in rows[first:] for p in r])
        first = len(rows)
        # the lower edge climbs from the floor at her left hip, round her back, to the pin: that is how long this pass is
        round_ = math.radians(pin_at - begun[-1])
        r_body = upper.radius(hip_z, left(200))
        loop = math.hypot(round_ * (r_body + 0.02), hip_z - hem) * 1.03
        n_loop = round(loop / step)

        def tube(r_far):  # where the lines across the cloth stand, at one step of cloth from each other, for a tube of that radius
            a = left(begun[-1])
            out = []
            for k in range(1, n_loop + 1):
                r = upper.radius(hip_z, a) + 0.010 + (r_far - upper.radius(hip_z, a) - 0.010) * float(smooth(0, 6, k))
                a += step / r
                out.append((a, r))
            return out

        lo, hi = 0.15, 0.80
        for _ in range(30):
            mid_ = (lo + hi) / 2
            lo, hi = (lo, mid_) if tube(mid_)[-1][0] < left(pin_at) else (mid_, hi)  # (a wider tube turns less)
        stands = tube((lo + hi) / 2)

        def z_of(v):
            return hem + 0.004 + width * v

        for a, r in stands:
            rows.append([np.array([r * math.cos(a), cy + r * math.sin(a), z_of(v)]) for v in vs])
            kinds.append("back")
        a_end, r_end = stands[-1]
        origin = np.array([r_end * math.cos(a_end), cy + r_end * math.sin(a_end)])
        along_ = np.array([-math.sin(a_end), math.cos(a_end)])
        # (The shoulder is looked for from just over her shoulders, not from over her head: from there the first thing met is her hair.)
        sx = float(man.at("LeftArm")[0]) * 0.70

        def top_of(x, y):
            return man.tree.ray_cast(Vector((x, y, man.neck + 0.09)), Vector((0, 0, -1)))[0]

        ridge = max((h for h in (top_of(sx, y) for y in np.arange(cy - 0.06, cy + 0.08, 0.01)) if h is not None), key=lambda h: h.z)

        def over(x, y, drop):  # a point on her from above (drop None), or from behind at a height
            if drop is None:
                h = top_of(x, y)
                return np.array([x, y, (h.z if h is not None else ridge.z) + 0.010])
            h = man.tree.ray_cast(Vector((x, cy + 0.8, drop)), Vector((0, -1, 0)))[0]
            return np.array([x, (h.y if h is not None else cy + 0.12) + 0.016, drop])

        def stacked(y, z):  # the folded cloth: a line across it lying on the shoulder (z None) or hanging against her back
            # the lower edge, whose border shows, lies on top and toward her arm; the upper edge is underneath, by her neck (so the videos
            # show it)
            pts = []
            for v in vs:
                w = v * width
                layer = min(int(w / fold_ + 1e-6), layers - 1)
                f = w / fold_ - layer
                c = 1 - f if layer % 2 == 0 else f
                x = sx - 0.012 + (c - 0.5) * fold_
                up = (layers - 1 - layer) * 0.0022
                pts.append(over(x, y, None) + np.array([0, 0, up]) if z is None else over(x, 0, z) + np.array([0, up, 0]))
            return np.array(pts)

        bust_at = on(upper, float(man.at("LeftArm")[2]) - 0.12, left(292), 0.012)
        reach = float(np.linalg.norm(np.array([ridge.x, ridge.y - 0.05, ridge.z]) - bust_at)) * 1.18
        n_reach = round(reach / step)
        n_grip = 4
        n_tail = round((back_of_knee(man, knee) + 0.10) / step)
        for k in range(1, n_reach + n_grip + n_tail + 1):
            q = origin + along_ * k * step
            rows.append([np.array([q[0], q[1], z_of(v)]) for v in vs])
            kinds.append("chest" if k <= n_reach else "grip" if k <= n_reach + n_grip else "pallu")
        n_all = len(rows)
        loose = range(first, first + n_loop)
        grips = [j for j in range(n_all) if kinds[j] == "grip"]
        last = [n_all - 2, n_all - 1]
        back_z = over(sx, ridge.y + 0.06, None)[2]

        def keyed(j, i):
            return j * across + i

        tucked = [i for i in range(across) if vs[i] > SHOWS - 0.04]
        holds = []
        bust_z = float(man.at("LeftArm")[2]) - 0.12
        n_tuck = round(n_loop * (270 - begun[-1]) / (pin_at - begun[-1]))
        # tucked in at her waist, from her left hip round her back to her right side; this pass is longer than her waist is round, and what
        # is over gathers along it
        idx, to = [], []
        for n, j in enumerate(
            list(loose)[:n_tuck]
        ):  # (to her right side; from there the upper edge leaves her waist and climbs to under her arm)
            a = left(begun[-1]) + (left(270) - left(begun[-1])) * (n + 1) / n_tuck
            for i in tucked:
                idx.append(keyed(j, i))
                to.append(on(upper, tie + 0.012 - max(0.0, vs[i] - SHOWS) * width, a, -0.003 if vs[i] > SHOWS else 0.012))
        holds.append((1, 40, idx, np.array(to)))
        # folded on the shoulder: first folded at arm's length in front of it, then laid on it
        idx = [keyed(j, i) for j in grips for i in range(across)]
        onto = np.concatenate([stacked(ridge.y - 0.05 + g * step, None) for g in range(len(grips))])
        holds += [(1, 40, idx, onto + np.array([0.0, -0.22, 0.14])), (40, 80, idx, onto)]
        # pulled tight and pinned where her right thigh begins, the hip pleats gathered into the pin
        j_pin = loose[-1]
        i_low, i_mid = round(0.04 * (across - 1)), round(0.42 * (across - 1))
        under_arm = on(
            upper,
            bust_z,
            left(292),
            0.012,
            # and its upper edge pulled up tight under her right arm, from where it goes over her bust to the shoulder (pinned to the blouse
            # there, or held by its own pull)
        )
        holds.append(
            (
                80,
                115,
                [keyed(j_pin, i_low), keyed(j_pin, i_mid), keyed(j_pin, across - 1)],
                np.array([on(upper, hip_z, left(pin_at), 0.016), on(upper, (hip_z + bust_z) / 2, left(304), 0.020), under_arm]),
            )
        )
        # the end: lifted in front, taken over the shoulder, let down behind, and let go
        idx = [keyed(j, i) for j in last for i in range(across)]
        down = np.concatenate([stacked(0, back_z - (n_tail - 1 + g) * step * 0.93) for g in range(2)])
        r3 = np.array(ridge)
        holds += [
            (1, 40, idx, down - down.mean(axis=0) + r3 + np.array([0.0, -0.42, 0.50])),
            (40, 80, idx, down - down.mean(axis=0) + r3 + np.array([0.0, 0.42, 0.34])),
            (80, 120, idx, down),
        ]
        thrown = {"holds": holds, "let_go": idx, "width": width, "fixed": [keyed(j, i) for j in range(first) for i in range(across)]}
    else:
        # 3. On round her left hip and her back to her right side. It is no longer tucked: it lies on the first round, and its lower
        #    edge begins to leave the floor as it comes to her right, where the whole width is about to be lifted.
        start = math.degrees(wide) - 8 + 4
        for deg in np.arange(start, 270.1, 7.5) if not two else []:
            lift = (
                float(smooth(190, 270, deg)) if not FALLS else 0.0
            )  # (laid without the fall, the lower edge was drawn up by hand; let fall, the cloth lifts it itself)
            station(
                lower,
                left(deg),
                left(deg),
                hem + (knee + 0.02 - hem) * lift,
                tie + 0.012,
                0.004,
                0.004,
                "back",
                fold=0.004 + 0.004 * math.sin(deg * 0.29 + phase * 2),
            )
        laid.add([p for r in rows[first:] for p in r])
        first = len(rows)
        # 4. Up across her chest to her left shoulder. The upper edge climbs to the shoulder by her neck; the lower edge climbs after it,
        #    and the width between them is gathered: by the shoulder a metre of cloth lies in a hand's width.
        # (Looked for from just over her shoulders, not from over her head: from there the first thing met is her hair.)
        sx = float(man.at("LeftArm")[0]) * 0.70

        def top_of(x, y):
            return man.tree.ray_cast(Vector((x, y, man.neck + 0.09)), Vector((0, 0, -1)))[0]

        ridge = max((h for h in (top_of(sx, y) for y in np.arange(cy - 0.06, cy + 0.08, 0.01)) if h is not None), key=lambda h: h.z)
        reach = math.degrees(math.atan2(ridge.y - cy, ridge.x)) + 90 + 360  # the shoulder's direction, in degrees round from her front
        # As the reference pictures show it (looked at 2026-12-30, after the owner said the first one left her front open): the cloth
        # covers her front. Its upper edge, where the border shows, runs straight from her right waist to her left shoulder; below
        # that line the whole width hangs, over her chest and her waist down to her hip, so no skin shows in front on her left. Only
        # at the shoulder is the width gathered: what hangs from there down her left side is that gathering opening out.
        begins, foot = (
            (270, (knee + 0.02) if not FALLS else hem) if not two else (305, tie - 0.30)
        )  # the neriyathu is a narrower cloth, and starts tucked in at the right of her front
        ends = 62 + 360
        hangs_to = man.hips - 0.04

        # 5 (worked out first, because the cloth across her chest runs into it). Over the shoulder and down her back: the pallu. It is
        #    folded as it is pinned on the shoulder, in four pleats: eight layers lying on one another, each an eighth of the cloth's
        #    width, the border edge on top and by her neck. Down her back the layers slide out a little from under each other.
        def over(x, y, drop):  # a point on her from above (drop 0), or from behind at a height
            if drop is None:
                h = top_of(x, y)
                return np.array([x, y, (h.z if h is not None else ridge.z) + 0.010])
            h = man.tree.ray_cast(Vector((x, cy + 0.8, drop)), Vector((0, -1, 0)))[0]
            return np.array([x, (h.y if h is not None else cy + 0.12) + 0.016, drop])

        end = knee + 0.06
        path = [(y, None) for y in np.arange(ridge.y - 0.05, ridge.y + 0.075, 0.022)]
        back_z = over(sx, ridge.y + 0.075, None)[2]
        on_ridge = len(path)
        path += [(None, z) for z in np.arange(back_z - 0.03, end, -0.035)]
        layers = 8 if not two else 4
        width = ((tie - hem) / SHOWS if FALLS else tie - hem) if not two else 0.62
        fold_ = width / layers
        pallu = []

        def folded(v):  # where a point of the cloth's width lies in the folds: which layer, and how far across it
            w = (1 - v) * width
            layer = min(int(w / fold_ + 1e-6), layers - 1)
            f = w / fold_ - layer
            return layer, f

        for n, (y, z) in enumerate(path):
            slid = float(smooth(on_ridge, len(path), n))
            pts = []
            for v in vs:
                layer, f = folded(v)
                c = f if layer % 2 == 0 else 1 - f  # folded to and fro
                x = sx - 0.012 + (c - 0.5) * fold_ + (layer - (layers - 1) / 2) * 0.020 * slid
                up = (layers - 1 - layer) * 0.0018
                p = over(x, y, None) if z is None else over(x, 0, z)
                pts.append(p + (np.array([0, 0, up]) if z is None else np.array([0, up, 0])))
            pallu.append(pts)
        # 4. Across her chest the folds open like a fan, from the shoulder where they lie on each other to her right hip where the cloth
        #    is flat again. A line across the cloth starts on the upper edge (taut from waist to shoulder) and runs away from it down and
        #    to her left; each fold lies flat on the one under it, pushed out from under it by `opened` of its width.
        for t in np.linspace(0, 1, 23)[(1 if not two else 0) : -1]:
            deg = begins + (ends - begins) * t
            rise = float(smooth(0.0, 1.0, t))
            z1 = (tie + 0.012) + (ridge.z - 0.015 - tie) * rise
            a1 = left(deg + 6 * t)
            if not FALLS or two:
                z0 = foot + (hangs_to - foot) * rise**1.3
                station(upper, left(deg - 10 * (1 - t)), a1, z0, z1, 0.006, 0.006, "chest", fold=0.004 * math.sin(t * 9))
            else:
                opened = (1 - t) ** 1.25
                slant = math.radians(38) * float(smooth(0.0, 0.35, t))
                tucked = (1 - SHOWS) * width * (1 - float(smooth(0.0, 0.18, t)))
                pts = []
                for v in vs:
                    layer, f = folded(v)
                    back_ = -(1 - 2 * opened)
                    q = (
                        sum(fold_ * (1 if length % 2 == 0 else back_) for length in range(layer))
                        + f * fold_ * (1 if layer % 2 == 0 else back_)
                        - tucked
                    )
                    if q < 0:
                        pts.append(on(upper, z1 + q, a1, -0.003))
                        continue  # still tucked in at her waist
                    z = max(z1 - q * math.cos(slant), hem)
                    a = a1 + q * math.sin(slant) / max(upper.radius(z, a1), 0.09)
                    pts.append(laid.clear(on(upper, z, a, 0.006 + (layers - 1 - layer) * 0.0025 * (1 - opened)), 0.004))
                rows.append(pts)
                kinds.append("chest")
            into = float(smooth(0.6, 1.0, t)) ** 1.5  # nearing the shoulder the folds turn onto it
            rows[-1] = [np.array(p) * (1 - into) + q * into for p, q in zip(rows[-1], pallu[0], strict=False)]
        laid.add([p for r in rows[first:] for p in r])
        first = len(rows)
        for pts in pallu:
            rows.append(pts)
            kinds.append("pallu")

    V = np.array(rows)
    n_rows = len(rows)
    # Nothing lies in her: every point clears her skin.
    for j in range(n_rows):
        for i in range(across):
            loc, no, _, _ = man.tree.find_nearest(Vector(V[j, i]))
            if loc is not None and (Vector(V[j, i]) - loc).dot(no) < 0.005:
                V[j, i] = np.array(loc + no * 0.005)
    # Its picture runs along the cloth: sideways it repeats every half metre, upwards it runs once from the border at the lower edge.
    steps = np.linalg.norm(np.diff(V[:, across // 2], axis=0), axis=1)
    taut = np.linalg.norm(np.diff(V[:, across - 1], axis=0), axis=1) * 1.04
    steps = np.array(
        [taut[j] if kinds[j + 1] == "chest" and thrown is None else steps[j] for j in range(n_rows - 1)]
        # across her chest the cloth is as long as its upper edge, which lies nearly taut from her waist to her shoulder; the rest of the
        # width
        # hangs under it
    )
    along = np.concatenate([[0], np.cumsum(steps)])
    length = float(along[-1])
    verts = V.reshape(-1, 3)
    uvs = [(along[j] / 0.5, vs[i]) for j in range(n_rows) for i in range(across)]

    def joined(j):
        return not (two and kinds[j] == "pleats" and kinds[j + 1] == "chest")  # two cloths are two cloths

    faces = [
        (j * across + i, (j + 1) * across + i, (j + 1) * across + i + 1, j * across + i + 1)
        for j in range(n_rows - 1)
        if joined(j)
        for i in range(across - 1)
    ]
    ob = new_object(name, verts, faces, uvs)
    if thrown is not None:
        verts = throw(ob, man, kinds, along, across, V, thrown)
    low = garments.mundu_weights(man, verts, tie)
    high = garments.skin_weights(man, verts, TORSO)
    weights = []
    for k, p in enumerate(verts):
        up = float(smooth(tie - 0.02, tie + 0.10, p[2])) if kinds[k // across] in ("chest", "grip", "pallu") else 0.0
        w = {b: x * (1 - up) for b, x in low[k].items()}
        for b, x in high[k].items():
            w[b] = w.get(b, 0.0) + x * up / (sum(high[k].values()) or 1.0)
        weights.append(w)
    garments.follow(ob, man, garments.blur(ob, weights, 3))
    counts = {k: kinds.count(k) for k in ("round", "pleats", "back", "chest", "grip", "pallu")}
    print(
        f"WOMEN {'set-mundu, two cloths' if two else 'saree, one cloth'}: {length:.2f} m of cloth, {int(n_rows)} stations {counts}, "
        f"{int(2 * len(faces))} triangles; tied at {tie - floor:.2f} m, {int(pleats)} pleats of {hand * 100:.0f} cm"
    )
    return ob, tie


def back_of_knee(man, knee):
    """How far below the top of her shoulder the back of her knee is: the pallu hangs to there, or a hand lower."""
    return float(man.at("LeftArm")[2]) - knee


def throw(ob, man, kinds, along, across, V, t):
    """The last pass of the saree is put on her (see `saree`): everything in `holds` is carried to its place between two frames
    and held there, the end is then let go, and the cloth between falls. Reports how far the cloth that fell is from its own
    lengths when it has come to rest (the character-cloth skill's measure: mean and 99th percentile of length / own length - 1)."""
    n = len(kinds)
    grid = np.arange(n * across).reshape(n, across)
    flat = np.array([(along[j], t["width"] * i / (across - 1), 0.0) for j in range(n) for i in range(across)])
    at = V.reshape(-1, 3).copy()
    carried = []
    held = set(t["fixed"])
    for f0, f1, idx, to in sorted(t["holds"], key=lambda h: h[0]):
        carried.append((f0, f1, idx, to - at[idx]))
        at[idx] = to
        held.update(int(i) for i in idx)
    cloth = {"weight": 0.25, "bend": 0.30, "stiff": 22.0, "squeeze": 2.0, "selfc": True, "apart": 0.0015, "quality": 12, "flat": flat}
    frames = int(os.environ.get("IDUKKI_FALL_FRAMES", "160"))
    out = garments.settle(ob, man, sorted(held), frames=frames, carried=carried, **cloth)
    held -= {int(i) for i in t["let_go"]}
    if frames >= 160:
        out = garments.settle(ob, man, sorted(held), frames=70, **cloth)  # the end is let go
    free = np.ones(len(out), bool)
    free[sorted(held)] = False

    def strain(a, b):
        a, b = a.ravel(), b.ravel()
        keep = free[a] & free[b]
        rest = np.linalg.norm(flat[a] - flat[b], axis=1)[keep]
        now = np.linalg.norm(out[a] - out[b], axis=1)[keep]
        e = np.abs(now / np.maximum(rest, 1e-6) - 1)
        return 100 * e.mean(), 100 * np.percentile(e, 99)

    along, along_most = strain(grid[:-1], grid[1:])
    across, across_most = strain(grid[:, :-1], grid[:, 1:])
    print(
        f"WOMEN the saree was put on her and fell: {int(free.sum())} of {len(out)} points free; off its own length by "
        f"{along:.0f}% along (99 in 100 under {along_most:.0f}%) and {across:.0f}% across (under {across_most:.0f}%)"
    )
    return out


def flush_strings(body):
    """The library woman's swimsuit top is part of her own surface, and its strings (up from the cups round her neck, and the
    band across her back) stand up from it as ridges. They showed at her neck beside her clothes, and every piece cut from her
    surface took the ridge with it: a creased band, ragged straps, skin coming through (PROBLEMS P-0032). Only the strings are
    touched: their points are laid even with the skin on either side of them and take that skin's place in her picture. Her
    shape and the cups, which her inners cover, stay as they are."""
    import bmesh

    me = body.data
    own = next(i for i, m in enumerate(body.material_slots) if "ody" in m.material.name)
    W = body.matrix_world
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    uv = bm.loops.layers.uv.active
    at = [W @ v.co for v in bm.verts]
    sheet = {
        f for f in bm.faces if f.material_index == own and all(0.25 < loop[uv].uv.x < 0.75 and loop[uv].uv.y < 0.25 for loop in f.loops)
    }
    on = {v for f in sheet for v in f.verts}
    ys = [at[v.index].y for v in on]
    front = min(ys)
    cups = [at[v.index] for v in on if at[v.index].y < front + 0.05]
    max(q.z for q in cups)
    # a string is narrow: every point of it is near skin on both sides. Going over the sheet from the cups' tips, all that is above them or
    # behind them.
    tip = [min((q for q in cups if q.x * side > 0), key=lambda q: q.y) for side in (1, -1)]
    top = tip[0].z + 0.058
    string = {v for v in on if at[v.index].z > top or at[v.index].y > tip[0].y + 0.115}
    string |= {
        v for v in on if abs(at[v.index].x) < 0.024 and at[v.index].y < tip[0].y + 0.09
    }  # and the knot between the cups: laid as a hollow, from cup to cup
    free = list(string)
    {v: i for i, v in enumerate(free)}
    # even: the bend of the surface made as small as it can be over the strings, the skin round them held where it is
    rows = set(free) | {e.other_vert(v) for v in free for e in v.link_edges}
    everyone = {}
    [everyone.setdefault(u, len(everyone)) for v in rows for u in [v] + [e.other_vert(v) for e in v.link_edges]]
    A = np.zeros((len(rows), len(everyone)))
    X = np.zeros((len(everyone), 3))
    for u, k in everyone.items():
        X[k] = u.co
    for r, v in enumerate(rows):
        nb = [(e.other_vert(v), 1.0 / max(e.calc_length(), 0.002)) for e in v.link_edges]
        whole = sum(w for _, w in nb)
        A[r, everyone[v]] += 1.0
        for u, w in nb:
            A[r, everyone[u]] -= (
                w / whole
            )  # (a near neighbour counts more: else the points slide along her towards where the faces are small)
    fi = [everyone[v] for v in free]
    held = [k for k in range(len(everyone)) if k not in set(fi)]
    Y = np.linalg.lstsq(np.vstack([A[:, fi], 0.02 * np.eye(len(fi))]), np.vstack([-A[:, held] @ X[held], 0.02 * X[fi]]), rcond=None)[0]
    move = {v.index: Vector(Y[i] - X[fi[i]]) for i, v in enumerate(free)}
    for v in on:  # the knot between the cups is pressed back a little: it stood out through whatever is worn over it
        q = at[v.index]
        if abs(q.x) < 0.022 and q.y < tip[0].y + 0.09 and v.index not in move:
            move[v.index] = Vector((0, 0.009 * (1 - abs(q.x) / 0.022) ** 0.5, 0))
    if os.environ.get("IDUKKI_THROUGH"):
        print(
            "  strings:",
            [
                (round(at[i].x, 2), round(at[i].y, 2), round(at[i].z, 2), round(1000 * d.length))
                for i, d in move.items()
                if d.length > 0.008
            ],
        )
    # the picture: each string face takes the place in her picture of the skin beside it
    strips = [f for f in sheet if sum(v in string for v in f.verts) >= 2]
    set(strips)
    side_uv = {}
    for v in string:
        got = [loop[uv].uv.copy() for loop in v.link_loops if loop.face not in sheet and loop.face.material_index == own]
        if got:
            side_uv[v] = got[0]
    for f in strips:
        c = f.calc_center_median()
        near = sorted(side_uv, key=lambda v: (v.co - c).length_squared)[:1]
        if not near:
            continue
        base = near[0]
        skin = min(
            (g for g in base.link_faces if g not in sheet and g.material_index == own),
            key=lambda g: (g.calc_center_median() - c).length_squared,
        )
        L = list(skin.loops)
        # the skin face's own way of lying in the picture, carried on over the string beside it and folded back, so that it stays on skin
        o, a, d = L[0].vert.co, L[1].vert.co, L[2].vert.co
        ua, ud, uo = L[1][uv].uv - L[0][uv].uv, L[2][uv].uv - L[0][uv].uv, L[0][uv].uv
        e1, e2 = a - o, d - o
        g11, g12, g22 = e1.dot(e1), e1.dot(e2), e2.dot(e2)
        det = g11 * g22 - g12 * g12
        centre = sum((loop[uv].uv for loop in L), Vector((0, 0))) / len(L)
        for loop in f.loops:
            q = loop.vert.co + move.get(loop.vert.index, Vector()) - o
            b1, b2 = q.dot(e1), q.dot(e2)
            s1, s2 = (g22 * b1 - g12 * b2) / det, (g11 * b2 - g12 * b1) / det
            to = uo + ua * s1 + ud * s2
            to = side_uv[loop.vert] if loop.vert in side_uv and (side_uv[loop.vert] - to).length < 0.03 else centre + (to - centre) * 0.6
            loop[uv].uv = to
    for f in sheet:
        f.smooth = True
        for e in f.edges:
            e.smooth = True  # (the swimsuit's outline is marked as a hard edge: it broke the light in a line on her skin)
    bm.to_mesh(me)
    bm.free()
    for k in me.shape_keys.key_blocks if me.shape_keys else []:
        for i, d in move.items():
            k.data[i].co += d
    for i, d in move.items():
        me.vertices[i].co += d
    if me.has_custom_normals:
        bpy.context.view_layer.objects.active = body
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    me.update()
    print(
        f"WOMEN strings laid even with her skin: {len(move)} points, moved {1000 * np.mean([d.length for d in move.values()]):.1f} mm on "
        f"the whole, {1000 * max(d.length for d in move.values()):.1f} at most"
    )


def even_hips(body, rig, times=10):
    """How much of her hip goes with her thigh changes in steps on the library's body, from one of its large faces to the next:
    as she sat, her hip and the elastic lying on it went in stairs. It is evened in her own weights, round her hips only, and
    the cloth takes hers as before. (Evening the cloth alone was tried: cloth and skin parted and she came through it in five
    places as she sat, 2026-12-30. Cloth and skin must have one and the same weights.)"""
    import bmesh

    if "weights" in os.environ.get("IDUKKI_BREAK", ""):
        return
    W = body.matrix_world
    hip = rig.matrix_world @ rig.data.bones[P + "LeftUpLeg"].head_local
    bones = {g.index for g in body.vertex_groups if g.name in rig.data.bones}
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.verts.ensure_lookup_table()
    deform = bm.verts.layers.deform.verify()
    z = np.array([(W @ v.co).z for v in bm.verts])
    x = np.array([abs((W @ v.co).x) for v in bm.verts])
    share = np.array(
        [
            float(smooth(hip.z - 0.10, hip.z - 0.02, a) * smooth(hip.z + 0.24, hip.z + 0.14, a)) if b_ < 0.21 else 0.0
            for a, b_ in zip(z, x, strict=False)
        ]
    )[:, None]
    hands = np.array(
        [
            any(
                "Arm" in body.vertex_groups[g].name or "Hand" in body.vertex_groups[g].name
                for g, w in v[deform].items()
                if g in bones and w > 0.05
            )
            for v in bm.verts
        ]
    )
    share[hands] = 0
    kinds = sorted({g for v in bm.verts for g in v[deform] if g in bones})
    col = {g: i for i, g in enumerate(kinds)}
    M = np.zeros((len(bm.verts), len(kinds)))
    for v in bm.verts:
        for g, w in v[deform].items():
            if g in col:
                M[v.index, col[g]] = w
    ends = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges])
    count = np.maximum(np.bincount(ends.ravel(), minlength=len(M)), 1)[:, None]
    for _ in range(times):
        A = np.zeros_like(M)
        np.add.at(A, ends[:, 0], M[ends[:, 1]])
        np.add.at(A, ends[:, 1], M[ends[:, 0]])
        M = M + share * 0.6 * (A / count - M)
    for v in bm.verts:
        if share[v.index, 0] <= 0:
            continue
        row = M[v.index]
        best = np.argsort(-row)[:4]
        whole = row[best].sum()  # (four bones to a point, as the game reads them)
        for g in [g for g in v[deform] if g in col]:
            del v[deform][g]
        for i in best:
            if row[i] > 0.004 * whole:
                v[deform][kinds[i]] = float(row[i] / whole)
    bm.to_mesh(body.data)
    bm.free()
    body.data.update()
    print(f"WOMEN hips evened: {int((share > 0).sum())} points")


def cloth_form(b, low, high, cell=0.0065, off=0.0032, pulls=40, reach=0.26, over=(), room=0.0030, taut=None):
    """What stretch cloth makes of her: an even skin of small squares over her trunk between two heights, drawn tight again and
    again and each time kept `off` clear of her. So it runs straight across a hollow (between the breasts, down the spine) and
    has no trace of the large flat faces she is made of. Every tight piece is cut from this, never from her own surface.
    over: what she has on already; the cloth is kept `room` clear of that as well."""
    import bmesh
    from mathutils.bvhtree import BVHTree

    me = b.ob.data.copy()
    ob = bpy.data.objects.new("Form", me)
    ob.matrix_world = b.ob.matrix_world
    bpy.context.collection.objects.link(ob)
    if me.shape_keys:
        ob.shape_key_clear()
    bm = bmesh.new()
    bm.from_mesh(me)
    todo = set(bm.verts)
    biggest = []
    while todo:  # her eyes are pieces of their own: only her one closed surface is wanted
        piece = [todo.pop()]
        for v in piece:
            for e in v.link_edges:
                u = e.other_vert(v)
                if u in todo:
                    todo.discard(u)
                    piece.append(u)
        biggest = max(biggest, piece, key=len)
    bmesh.ops.delete(bm, geom=list(set(bm.verts) - set(biggest)), context="VERTS")
    bm.transform(ob.matrix_world)
    bm.normal_update()
    skin = BVHTree.FromBMesh(bm)
    bm.to_mesh(me)
    bm.free()
    ob.matrix_world.identity()
    m = ob.modifiers.new("Even", "REMESH")
    m.mode = "VOXEL"
    m.voxel_size = cell
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.modifier_apply(modifier=m.name)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not low - 0.03 < v.co.z < high + 0.03 or abs(v.co.x) > reach], context="VERTS")
    bm.verts.ensure_lookup_table()
    bm.verts.index_update()
    X = np.array([v.co for v in bm.verts])
    E = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges])
    deg = np.bincount(E.ravel(), minlength=len(X)).astype(float)
    rim = np.array([v.is_boundary for v in bm.verts])
    F = [[v.index for v in f.verts] for f in bm.faces]
    Q = np.array([f if len(f) == 4 else f + f[-1:] for f in F])

    def even(Y, w):
        A = np.zeros_like(Y)
        np.add.at(A, E[:, 0], Y[E[:, 1]])
        np.add.at(A, E[:, 1], Y[E[:, 0]])
        return Y + w * (A / np.maximum(deg, 1).reshape((-1,) + (1,) * (Y.ndim - 1)) - Y)

    def outward(Y):
        c = np.cross(Y[Q[:, 2]] - Y[Q[:, 0]], Y[Q[:, 3]] - Y[Q[:, 1]])
        n = np.zeros_like(Y)
        [np.add.at(n, Q[:, k], c) for k in range(4)]
        for _ in range(4):
            n = even(n, 0.6)
        return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]

    dressed = [
        BVHTree.FromPolygons([o.matrix_world @ v.co for v in o.data.vertices], [tuple(p_.vertices) for p_ in o.data.polygons]) for o in over
    ]

    def clear(Y):
        """Clear of the outermost of her along the cloth's own outward direction. (Clear of the nearest of her was tried: in a fold of her
        surface the nearest side changes from point to point, and the cloth puckered there.)"""
        n = outward(Y)
        need = np.zeros(len(Y))
        for i, (q, d) in enumerate(zip(Y, n, strict=False)):
            hit, no, _, far = skin.ray_cast(Vector(q + d * 0.022), Vector(-d), 0.034)
            if hit is not None and no.dot(Vector(d)) > 0.15:
                need[i] = off - (far - 0.022)
            for worn in dressed:
                hit, no, _, far = worn.ray_cast(Vector(q + d * 0.022), Vector(-d), 0.034)
                if hit is not None and no.dot(Vector(d)) > 0.15:
                    need[i] = max(need[i], room - (far - 0.022))
        return Y + n * np.maximum(need, 0)[:, None]

    X = clear(X)
    held = X.copy()
    for _ in range(pulls):
        X = even(X, 0.6)
        X[rim] = held[rim]
        X = clear(X)
    for _ in range(3):
        X = even(X, 0.5)
        X[rim] = held[rim]
    X = clear(X)
    # (from height, to height, how far to either side, before which y): woven cloth is drawn straight across the hollow between her breasts,
    # it does not go down into it
    if taut:
        z0, z1, wide, y0 = taut
        mine = np.nonzero((X[:, 1] < y0) & (np.abs(X[:, 0]) < wide) & (X[:, 2] > z0 - 0.03) & (X[:, 2] < z1 + 0.03))[0]
        new = X.copy()
        for i in mine:
            x, _, z = X[i]
            row = mine[np.abs(X[mine, 2] - z) < 0.005]
            length, r_ = row[X[row, 0] <= x], row[X[row, 0] > x]
            if not len(length) or not len(r_):
                continue
            xl, yl, xr, yr = X[length, 0][:, None], X[length, 1][:, None], X[r_, 0][None], X[r_, 1][None]
            line_ = yl + (yr - yl) * (x - xl) / np.maximum(xr - xl, 1e-6)
            share = 0.85 * float(smooth(z0 - 0.03, z0, z)) * float(smooth(z1 + 0.03, z1, z))
            new[i, 1] = min(X[i, 1], X[i, 1] + (float(line_.min()) - X[i, 1]) * share)
        X = new
        soft = np.zeros(len(X))
        soft[mine] = [
            float(smooth(z0 - 0.02, z0, X[i, 2])) * float(smooth(z1 + 0.02, z1, X[i, 2])) * float(smooth(wide, wide * 0.6, abs(X[i, 0])))
            for i in mine
        ]
        for k in range(70):
            X = (
                X + (even(X, 0.5) - X) * (soft * (np.abs(X[:, 0]) < (0.2 if k < 12 else 0.035)))[:, None]
            )  # (longest in the middle, where the squares had crowded together)
    for v, q in zip(bm.verts, X, strict=False):
        v.co = q
    bm.to_mesh(ob.data)
    bm.free()
    ob.hide_render = True
    print(f"WOMEN form: {len(X)} points")
    return ob, skin


def fits_in_every_move(body, rig, ob, least=0.0009, rounds=3, most=0.0008, say="piece"):
    """Tight cloth is tried on her in every one of garments.MOVES, and wherever she would come through it the cloth is let out
    there by what was missing, until she does not. (Cloth and skin with the same weights still part by a millimetre or two in a
    bent joint: the cloth has points where her skin has none.)"""
    import garments
    from mathutils.bvhtree import BVHTree

    garments.rest(rig)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    d0 = body.evaluated_get(dg).data
    v0 = [body.matrix_world @ v.co for v in d0.vertices]
    f0 = [tuple(p_.vertices) for p_ in d0.polygons]
    t0 = BVHTree.FromPolygons(v0, f0)
    homes = [garments.own_place(t0, f0, v0, ob.matrix_world @ v.co) for v in ob.data.vertices]
    given = np.zeros(
        len(ob.data.vertices)
    )  # never more than `most` in all: cloth let out further stands off her as a frill (the brief's front, 2026-12-30)
    for r in range(rounds):
        need = np.zeros(len(ob.data.vertices))
        for aims in garments.MOVES.values():
            garments.rest(rig)
            for bone, child, to in aims:
                garments.aim(rig, P + bone, P + child, to)
            dg = bpy.context.evaluated_depsgraph_get()
            dg.update()
            ev = body.evaluated_get(dg)
            W = body.matrix_world
            now = [W @ v.co for v in ev.data.vertices]
            tree = BVHTree.FromPolygons(now, [tuple(p_.vertices) for p_ in ev.data.polygons])
            eo = ob.evaluated_get(dg)
            for i, v in enumerate(eo.data.vertices):
                q = ob.matrix_world @ v.co
                loc, no, _, dist = tree.find_nearest(q, 0.05)
                if loc is None:
                    continue
                d = (q - loc).dot(no)
                if d < least and dist >= least:
                    d = -dist if garments.inside(tree, q) else dist
                if (
                    d < least
                    and tree.ray_cast(loc + no * 0.0008, no, 0.03)[0] is None
                    and not (d < 0 and garments.pressed(tree, now, homes[i], q, f0, v0))
                ):
                    need[i] = max(need[i], min(least + 0.0004 - d, 0.004))  # (in a crease of her, nothing)
            cloth = BVHTree.FromPolygons(
                [ob.matrix_world @ v.co for v in eo.data.vertices], [tuple(p_.vertices) for p_ in eo.data.polygons]
            )
            R = W.to_3x3().normalized()
            for v in ev.data.vertices:  # and her points that stand out between the cloth's
                q, no = W @ v.co, R @ v.normal
                hit, cn, fi, far = cloth.ray_cast(q + no * least, -no, 0.012)
                if (
                    hit is None
                    or abs(cn.dot(no)) < 0.4
                    or tree.ray_cast(q + no * 0.0008, no, 0.03)[0] is not None
                    or not garments.inside(tree, (q + hit) / 2)
                ):
                    continue
                for i in ob.data.polygons[fi].vertices:
                    need[i] = max(need[i], min(far + 0.0004, 0.004))
        garments.rest(rig)
        if not need.any():
            break
        me = ob.data
        near = [[] for _ in me.vertices]
        for e in me.edges:
            a, c = e.vertices
            near[a].append(c)
            near[c].append(a)
        give = need.copy()
        for _ in range(5):
            give = np.maximum(
                give, [0.80 * max([give[j] for j in nb], default=0) for nb in near]
            )  # let out softly round about, not in a point
        give = np.minimum(give, most - given)
        given += give
        no = [v.normal.copy() for v in me.vertices]
        for v, g, n_ in zip(me.vertices, give, no, strict=False):
            v.co += n_ * float(g)
        me.update()
        print(f"WOMEN {say} let out for her moves, round {int(r + 1)}: {int((need > 0).sum())} points, up to {1000 * need.max():.1f} mm")


def close_piece(tailor, b, form, name, title, colour, level, sewn, band=0.010, size=(2048, 768), arms=None, dyed=None):
    """A piece worn tight on the skin (an inner): the part of her surface where level(point, bone) is above zero, made finer,
    cut along the line where it is zero (points are moved onto that line, so the edge is a clean curve and not the zigzag of
    her skin's faces), moved off her skin and never nearer to it than that, with an elastic's width along every edge standing a
    little prouder, and with edges that have thickness. It follows her bones exactly as the skin under it does.
    Its picture is its own: laid round her (across: the direction round her upright line; up: height), and `sewn(P, rim)` says
    how light or dark every point of it is, from where the point is on her (P, metres) and how far it is from the piece's edge:
    that is where its seams, stitches and fastenings are drawn, tone on tone, in the one colour it is made of.
    arms: (where her left and right arm begin, which way each goes, how far the sleeves reach): then each sleeve has a part of the picture
    of its own, below the
    trunk's, laid round the arm (a sleeve and her side below it lie in the same direction from her middle and would share one place)."""
    import bmesh
    from mathutils import kdtree
    from mathutils.bvhtree import BVHTree

    ob = b.ob.copy()
    ob.data = b.ob.data.copy()
    bpy.context.collection.objects.link(ob)
    ob.name = name
    if ob.data.shape_keys:
        ob.shape_key_clear()  # (the copy of her skin brought her face's shapes with it)
    for m in list(ob.modifiers):
        if m.type != "ARMATURE":
            ob.modifiers.remove(m)
    names = {g.index: g.name.replace("mixamorig:", "") for g in ob.vertex_groups}
    mw = ob.matrix_world
    inv = mw.inverted()
    her = bmesh.new()
    her.from_mesh(ob.data)
    her.faces.ensure_lookup_table()
    her_deform = her.verts.layers.deform.verify()
    skin = BVHTree.FromBMesh(her)
    main = {
        f.index: names.get(max(((g, x) for v in f.verts for g, x in v[her_deform].items()), key=lambda kv: kv[1], default=(None, 0))[0], "")
        for f in her.faces
    }

    def skin_bone(q):
        return main[skin.find_nearest(q)[2]]

    bm = bmesh.new()
    bm.from_mesh(form.data)
    bm.transform(inv)
    deform = bm.verts.layers.deform.verify()

    def value(v):
        return level(mw @ v.co, main[skin.find_nearest(v.co)[2]])

    vals = {v: value(v) for v in bm.verts}
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if any(vals[v] > 0 for v in f.verts) and any(vals[v] <= 0 for v in f.verts)])
    # Cut along the line where the level is nought, exactly: a point is set on every side the line crosses, and what lies beyond is taken
    # off.
    for v in bm.verts:
        if abs(vals[v]) < 0.0006:
            vals[v] = 0.0
    for e in [e for e in bm.edges if vals[e.verts[0]] * vals[e.verts[1]] < 0]:
        a, c = e.verts
        t = vals[a] / (vals[a] - vals[c])
        _, n = bmesh.utils.edge_split(e, a, t)
        vals[n] = 0.0
    for f in [f for f in bm.faces if min(vals[v] for v in f.verts) < 0 < max(vals[v] for v in f.verts)]:
        on = [v for v in f.verts if vals[v] == 0.0]
        if len(on) == 2 and not any(e.other_vert(on[0]) is on[1] for e in on[0].link_edges):
            bmesh.utils.face_split(f, *on)
    bmesh.ops.delete(
        bm, geom=[f for f in bm.faces if min(vals[v] for v in f.verts) < 0 or max(vals[v] for v in f.verts) == 0.0], context="FACES"
    )
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    beside = {v: [e.other_vert(v) for e in v.link_edges if e.is_boundary] for v in bm.verts if v.is_boundary}
    beside = {v: n for v, n in beside.items() if len(n) == 2}
    for step_ in [0.5, -0.52] * 10:
        to = {v: v.co + ((n[0].co + n[1].co) * 0.5 - v.co) * step_ for v, n in beside.items()}
        [setattr(v, "co", c) for v, c in to.items()]
    bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if v.is_boundary], dist=0.0012)
    bmesh.ops.dissolve_degenerate(bm, dist=0.0003, edges=bm.edges[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    todo = set(bm.verts)
    pieces = []  # a crumb cut off by the line is no part of it
    while todo:
        piece = [todo.pop()]
        for v in piece:
            for e in v.link_edges:
                u = e.other_vert(v)
                if u in todo:
                    todo.discard(u)
                    piece.append(u)
        pieces.append(piece)
    bmesh.ops.delete(bm, geom=[v for q in pieces if len(q) < 0.1 * max(map(len, pieces)) for v in q], context="VERTS")
    bm.normal_update()
    scale = 1 / mw.to_scale().x
    rim = [e.verts[0].co.lerp(e.verts[1].co, k / 4) for e in bm.edges if e.is_boundary for k in range(4)]
    tree = kdtree.KDTree(len(rim))
    [tree.insert(c, i) for i, c in enumerate(rim)]
    tree.balance()
    edge = {v: tree.find(v.co)[2] / scale for v in bm.verts}
    for v, n in [(v, v.normal.copy()) for v in bm.verts]:
        v.co += n * 0.0007 * float(smooth(band, band * 0.55, edge[v])) * scale  # the elastic along every edge stands a little prouder
    # It goes exactly as the skin under it goes: every point takes the weights of the skin nearest to where it has come to lie.
    from mathutils.interpolate import poly_3d_calc

    for v in bm.verts:
        loc, _, fi, _ = skin.find_nearest(v.co)
        f = her.faces[fi]
        share = poly_3d_calc([q.co for q in f.verts], loc)
        w = {}
        for q, s_ in zip(f.verts, share, strict=False):
            for g, x in q[her_deform].items():
                w[g] = w.get(g, 0.0) + x * s_
        v[deform].clear()
        for g, x in w.items():
            if x > 0.002:
                v[deform][g] = x
    share_ = 0.72 if arms else 1.0
    chart = {}
    for f in bm.faces:
        q = mw @ f.calc_center_median()
        bone = skin_bone(f.calc_center_median())
        k = 0 if q.x > 0 else 1
        if arms and bone in ("LeftArm", "RightArm") and (q - arms[0][k]).dot(arms[1][k]) > 0.0:
            chart[f] = k
    her.free()
    # its own picture, laid round her
    W, H = size
    pts = {v: mw @ v.co for v in bm.verts}
    zs = [q.z for q in pts.values()]
    z0, z1 = min(zs) - 0.004, max(zs) + 0.004
    cy = float(np.mean([q.y for q in pts.values()]))

    def across_(q):
        return (math.atan2(q.x, -(q.y - cy)) / (2 * math.pi)) % 1.0  # 0 at her front, growing to her left, right round

    uv = bm.loops.layers.uv.verify()
    P = np.full((H, W, 3), np.nan, np.float32)
    R = np.zeros((H, W), np.float32)
    for f in bm.faces:
        us = [across_(pts[loop.vert]) for loop in f.loops]
        if max(us) - min(us) > 0.5:
            us = [u + 1.0 if u < 0.5 else u for u in us]  # a face across the line at her front
        tri = []
        high = {}
        if f in chart:
            k = chart[f]
            o, d = arms[0][k], arms[1][k]
            over = (Vector((0, 0, 1)) - d * d.z).normalized()
            fore = d.cross(over)
            us = []
            for loop in f.loops:
                q = pts[loop.vert] - o
                h = q.dot(d)
                q = q - d * h
                us.append((math.atan2(q.dot(fore), q.dot(over)) / (2 * math.pi) + 0.5) % 1.0)
                high[loop] = 0.01 + 0.25 * min(1.0, max(0.0, (h + 0.03) / (arms[2] + 0.04)))  # the seam is under the arm
            if max(us) - min(us) > 0.5:
                us = [u + 1.0 if u < 0.5 else u for u in us]
            us = [0.01 + 0.5 * k + 0.44 * u for u in us]
        for loop, u in zip(f.loops, us, strict=False):
            vv = high[loop] if high else 1 - share_ + share_ * (pts[loop.vert].z - z0) / (z1 - z0)
            loop[uv].uv = (u, vv)
            tri.append((u * W, (1 - vv) * H, pts[loop.vert], edge[loop.vert]))
        (x0, y0, p0, e0), (x1, y1, p1, e1), (x2, y2, p2, e2) = tri
        den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(den) < 1e-9:
            continue
        xa, xb, ya, yb = (
            int(min(x0, x1, x2)) - 1,
            int(max(x0, x1, x2)) + 2,
            max(int(min(y0, y1, y2)) - 1, 0),
            min(int(max(y0, y1, y2)) + 2, H),
        )
        gy, gx = np.mgrid[ya:yb, xa:xb]
        l0 = ((y1 - y2) * (gx + 0.5 - x2) + (x2 - x1) * (gy + 0.5 - y2)) / den
        l1 = ((y2 - y0) * (gx + 0.5 - x2) + (x0 - x2) * (gy + 0.5 - y2)) / den
        l2 = 1 - l0 - l1
        ok = (
            (l0 >= -0.08) & (l1 >= -0.08) & (l2 >= -0.08)
        )  # (a little over the face's own edge, so no texel between two faces is left bare)
        for c in range(3):
            P[gy[ok], gx[ok] % W, c] = (l0 * p0[c] + l1 * p1[c] + l2 * p2[c])[ok]
        R[gy[ok], gx[ok] % W] = (l0 * e0 + l1 * e1 + l2 * e2)[ok]
    bm.to_mesh(ob.data)
    bm.free()
    bare = np.isnan(P[..., 0])
    P = np.nan_to_num(P)
    grain = (
        np.sin(P[..., 0] * 9123.0 + P[..., 1] * 7411.0 + P[..., 2] * 8377.0) * 43758.5453
    ) % 1.0  # the grain of knitted cotton, the same size everywhere on her
    tone = np.where(bare, 1.0, sewn(P, R) * (0.985 + 0.03 * grain))
    ground = (
        np.array(colour, np.float32) if dyed is None else np.where(bare[..., None], np.array(colour, np.float32), dyed(P, R))
    )  # dyed: a colour for every place (a print, a border)
    img = bpy.data.images.new("T_" + title, W, H)
    px = np.ones((H, W, 4), np.float32)
    px[..., :3] = np.clip(ground * tone[..., None], 0, 1)[::-1]
    img.pixels.foreach_set(px.ravel())
    ob.data.materials.clear()
    ob.data.materials.append(tailor.material("M_" + title, img))
    cotton_look(ob.data.materials[0], 2 * math.pi * float(np.mean([math.hypot(q.x, q.y - cy) for q in pts.values()])), (z1 - z0) / share_)
    for poly in ob.data.polygons:
        poly.use_smooth = True
        poly.material_index = 0
    ob["laid"] = 1  # it lies on her skin and is not let out; what is worn over it clears her skin by more than it stands off it
    return ob


def lined(ob, thick=0.0014, seen=0.030):
    """Gives cloth its thickness, and an inside: the cut edge as wide as the cloth is thick, and within `seen` of every edge a
    face on the inner side too, turned inwards, so whoever looks up a leg opening or down a neck sees cloth lit as cloth (the
    owner, 2026-12-30: both sides). Further in nobody can look, and nothing is built there. Done last, after the fitting."""
    import bmesh
    from mathutils import kdtree

    bm = bmesh.new()
    bm.from_mesh(ob.data)
    mark = bm.faces.layers.int.new("lining")
    bm.normal_update()
    rim = [e.verts[0].co.lerp(e.verts[1].co, k / 4) for e in bm.edges if e.is_boundary for k in range(4)]
    tree = kdtree.KDTree(len(rim))
    [tree.insert(c, i) for i, c in enumerate(rim)]
    tree.balance()
    near = [f for f in bm.faces if min(tree.find(v.co)[2] for v in f.verts) < seen]
    outer = [e for e in bm.edges if e.is_boundary]
    # which faces are not the cloth's outer side, written on the faces: their order changes when they are cut into triangles
    ours = set(bm.faces)
    made = bmesh.ops.duplicate(bm, geom=near + list({v for f in near for v in f.verts}) + list({e for f in near for e in f.edges}))
    twin = made["vert_map"]
    for v in list({v for f in near for v in f.verts}):
        twin[v].co = v.co - v.normal * thick
    inner = [g for g in made["geom"] if isinstance(g, bmesh.types.BMFace)]
    bmesh.ops.reverse_faces(bm, faces=inner)
    uv = bm.loops.layers.uv.active
    for e in outer:
        a, c = e.verts
        f = e.link_faces[0]
        first = next(loop for loop in f.loops if loop.edge == e)
        a, c = first.vert, first.link_loop_next.vert
        ua, uc = first[uv].uv.copy(), first.link_loop_next[uv].uv.copy()
        q = bm.faces.new((c, a, twin[a], twin[c]))
        q.smooth = True
        q.material_index = f.material_index
        for loop, u in zip(q.loops, (uc, ua, ua, uc), strict=False):
            loop[uv].uv = u
        e.smooth = False
        for x in q.edges:
            if x.verts[0] in (twin[a], twin[c]) and x.verts[1] in (twin[a], twin[c]):
                x.smooth = False
    for f in inner:
        f.smooth = True
    for f in bm.faces:
        f[mark] = int(f not in ours)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def knit(name="T_knit", size=256, wales=16, courses=22):
    """The relief of knitted cotton (what innerwear is made of: cotton jersey with a little elastic yarn), as a normal map that repeats:
    upright rows of stitches, each a small V. One repeat is 16 mm of cloth."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    u = (x * wales) % 1.0
    arm = np.abs(u - 0.5) * 2
    h = 0.75 * np.abs(np.sin(math.pi * u)) ** 0.7 + 0.45 * (0.5 + 0.5 * np.cos(2 * math.pi * (y * courses - 0.55 * arm)))
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.8
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.8
    n = np.stack([-dx, dy, np.ones_like(dx)], 2)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    px = np.ones((size, size, 4), np.float32)
    px[..., :3] = n * 0.5 + 0.5
    img = bpy.data.images.new(name, size, size)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(px[::-1].ravel())
    return img


def cotton_look(mat, round_her, high, relief=0.55):
    """Cotton jersey: its knit felt as relief, no gloss, and the soft light along its edges that fine fibres give (sheen)."""
    t = mat.node_tree
    n = t.nodes
    p = n["Principled BSDF"]
    p.inputs["Roughness"].default_value = 0.88
    p.inputs["Sheen Weight"].default_value = 0.25
    p.inputs["Sheen Roughness"].default_value = 0.5
    c, m, i, b = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeMapping"), n.new("ShaderNodeTexImage"), n.new("ShaderNodeNormalMap")
    i.image = bpy.data.images.get("T_knit") or knit()
    m.inputs["Scale"].default_value = (round(round_her / 0.016), high / 0.016, 1)
    b.inputs[0].default_value = relief
    t.links.new(c.outputs["UV"], m.inputs["Vector"])
    t.links.new(m.outputs["Vector"], i.inputs["Vector"])
    t.links.new(i.outputs[0], b.inputs["Color"])
    t.links.new(b.outputs[0], p.inputs["Normal"])
    mat["fine"] = 1
    mat["knit"] = [round(round_her / 0.016), high / 0.016]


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
    import addon_utils
    import bmesh
    from mathutils.bvhtree import BVHTree

    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    uv = bm.loops.layers.uv.active
    W = body.matrix_world
    inv = W.inverted()
    S = rig.matrix_world @ rig.data.bones[P + "LeftArm"].head_local
    SPARE = (
        0.262,
        0.125,
        # a place in the swimsuit's patch of her picture that no face uses: faces made to close a hole, with no place of their own, are
        # given
        # it, and it is painted with their colour
    )
    own = next(
        i
        for i, m in enumerate(body.material_slots)
        if "ody" in m.material.name
        # faces of her body's own picture only: her head has a second picture laid out the same way, and its chin, neck and eyes were being
        # taken for swimsuit (measured 2026-12-30: that is what tore every earlier attempt)
    )
    sheet = {
        f for f in bm.faces if f.material_index == own and all(0.25 < loop[uv].uv.x < 0.75 and loop[uv].uv.y < 0.25 for loop in f.loops)
    }
    on_sheet = {v for f in sheet for v in f.verts}

    def at(v):
        return W @ v.co

    free = [v for v in on_sheet if all(f in sheet for f in v.link_faces)]
    [at(v).copy() for v in on_sheet if any(f not in sheet for f in v.link_faces)]  # where the sheet is her skin's own edge
    front = [at(v) for v in on_sheet if at(v).y < S.y - 0.03 and 0.05 < abs(at(v).x) < 0.13 and at(v).z < S.z - 0.08]
    tips = [min((q for q in front if q.x * side > 0), key=lambda q: q.y).copy() for side in (1, -1)]
    tip = tips[0]

    # The knot between the cups is a ring the cups are drawn through: a loop of surface with a way through it. No evening closes
    # a loop. It is cut out, and the two openings it leaves are closed flat.
    def in_knot(q):
        return abs(q.x) < 0.030 and q.y < S.y - 0.03 and tip.z - 0.050 < q.z < tip.z + 0.035

    # The same holds for every part of the top that does not lie on her but stands off her skin with her own skin under it (a
    # string running free from a cup to her neck, the ends of the bow at her back): evened, such a piece shrinks to a fin. A
    # point of the sheet stands off her when her own skin is found within 3.5 cm straight under it, or straight over it for
    # the piece's under side.
    bm.normal_update()
    bm.verts.index_update()
    under = BVHTree.FromPolygons([at(v) for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces if f not in sheet])
    Wn = W.to_3x3()

    def stands_off(v):
        n = (Wn @ v.normal).normalized()
        below = under.ray_cast(at(v) - n * 0.003, -n, 0.035)
        above = under.ray_cast(at(v) + n * 0.0005, n, 0.02)
        return (below[0] is not None and below[1].dot(n) > 0.3) or (above[0] is not None and above[1].dot(n) < -0.3)

    off = {v for v in on_sheet if all(f in sheet for f in v.link_faces) and stands_off(v)}
    loose = [f for f in sheet if sum(1 for v in f.verts if v in off) >= 2 and not all(in_knot(at(v)) for v in f.verts)]
    knot = [f for f in sheet if all(in_knot(at(v)) for v in f.verts)]
    was = set(bm.faces)
    print(
        f"WOMEN pieces of the top standing off her skin: {len(loose)} faces (heights "
        f"{sorted({round(at(v).z, 1) for f in loose for v in f.verts})})"
    )
    knot += loose
    if knot:
        bmesh.ops.delete(bm, geom=knot, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        gaps = [e for e in bm.edges if e.is_boundary and any(g.material_index == own for g in e.link_faces)]
        if gaps:
            bmesh.ops.holes_fill(bm, edges=gaps, sides=0)
        closed_ = [f for f in bm.faces if f not in was]
        bmesh.ops.poke(bm, faces=closed_)
        closed_ = [f for f in bm.faces if f not in was]  # each closing given a middle point, so it can be shaped like the skin round it
        for f in closed_:
            f.smooth = True
            f.material_index = own
        for f in closed_:  # and a place in her picture between the places of the points round it
            for loop in f.loops:
                round_it = [
                    m[uv].uv.copy()
                    for m in loop.vert.link_loops
                    if m.face not in closed_ and m.face in was and 0.25 < m[uv].uv.x < 0.75 and m[uv].uv.y < 0.25
                ]
                loop[uv].uv = round_it[0] if round_it else Vector(SPARE)
        for f in closed_:
            given = [loop[uv].uv.copy() for loop in f.loops if tuple(loop[uv].uv) != tuple(Vector(SPARE))]
            for loop in f.loops:
                if tuple(loop[uv].uv) == tuple(Vector(SPARE)) and given:
                    loop[uv].uv = sum(given, Vector((0, 0))) / len(given)
        bmesh.ops.recalc_face_normals(bm, faces=closed_)
        bm.verts.ensure_lookup_table()
        bm.faces.ensure_lookup_table()
        bm.verts.index_update()
        bm.faces.index_update()
        sheet = {f for f in sheet if f.is_valid} | set(closed_)
        on_sheet = {v for f in sheet for v in f.verts}
        free = [v for v in on_sheet if all(f in sheet for f in v.link_faces)]
        [at(v).copy() for v in on_sheet if any(f not in sheet for f in v.link_faces)]
        print(
            f"WOMEN the knot's ring cut out: {len(knot)} faces off, {len(gaps)} open edges closed with {len(closed_)} faces, "
            f"{sum(1 for e in bm.edges if e.is_boundary)} edges still open in all"
        )
    others = [f for f in bm.faces if f not in sheet]
    hers = BVHTree.FromPolygons([at(v) for v in bm.verts], [tuple(v.index for v in f.verts) for f in others])  # her skin without the sheet
    addon_utils.enable("bl_ext.user_default.mpfb", default_set=True)
    from bl_ext.user_default.mpfb.services.humanservice import HumanService
    from bl_ext.user_default.mpfb.services.targetservice import TargetService

    mine = np.array([at(v) for v in bm.verts])
    floor = mine[:, 2].min()
    H = mine[:, 2].max() - floor

    def breastbone(
        tree,
        # how far forward the middle of the chest lies at the height of the breasts' points: taken from above and below them, where no
        # breast is
    ):
        ys = [tree.ray_cast(Vector((0.0, -1.0, z)), Vector((0, 1, 0)))[0].y for z in (tip.z + 0.125, tip.z - 0.125)]
        return (ys[0] + ys[1]) / 2

    mine_y = breastbone(hers)
    wanted = (mine_y - tip.y) - 0.004  # as far as her cups stood, less the cloth

    def real_chest(cupsize):
        macro = TargetService.get_default_macro_info_dict()
        macro.update(gender=0.0, age=0.5, muscle=0.55, weight=0.45, height=0.5, proportions=0.5, cupsize=cupsize, firmness=0.62)
        macro["race"] = {"asian": 0.34, "caucasian": 0.42, "african": 0.24}
        seen = set(bpy.data.objects)
        real = HumanService.create_human(
            mask_helpers=True, detailed_helpers=False, extra_vertex_groups=True, feet_on_ground=True, scale=0.1, macro_detail_dict=macro
        )
        bpy.context.view_layer.update()
        ev = real.evaluated_get(bpy.context.evaluated_depsgraph_get())
        R = np.array([real.matrix_world @ v.co for v in ev.data.vertices])
        faces = [tuple(f.vertices) for f in ev.data.polygons]
        for o in [o for o in bpy.data.objects if o not in seen]:
            bpy.data.objects.remove(o, do_unlink=True)
        R *= H / (R[:, 2].max() - R[:, 2].min())
        R[:, 2] += floor - R[:, 2].min()
        bust = R[(R[:, 0] > 0.04) & (R[:, 0] < 0.15) & (R[:, 2] > floor + 0.66 * H) & (R[:, 2] < floor + 0.80 * H)]
        point = bust[np.argmin(bust[:, 1])].copy()
        R[:, 0] *= abs(tip.x) / point[0]
        R[:, 2] += tip.z - point[2]  # across and up: the point of its breast where the cup's was
        trunk = [f for f in faces if all(abs(R[i][0]) < 0.165 for i in f)]
        tree = BVHTree.FromPolygons([Vector(q) for q in R], trunk)  # (without its arms)
        return tree, breastbone(tree) - point[1]

    for cupsize in (0.50, 0.60, 0.70, 0.80, 0.90):
        form, real_stands = real_chest(cupsize)
        if real_stands >= wanted:
            break
    print(
        f"WOMEN the real chest: cup size {cupsize:.2f}, its breasts stand {100 * real_stands:.1f} cm before its breastbone (her cups stood "
        f"{100 * (mine_y - tip.y):.1f} cm, less the cloth {100 * wanted:.1f})"
    )

    def cup(q):
        return q.y < S.y - 0.02 and min(math.hypot(q.x - t.x, q.z - t.z) for t in tips) < 0.105

    def in_patch(f):
        return f.material_index == own and all(0.25 < loop[uv].uv.x < 0.75 and loop[uv].uv.y < 0.25 for loop in f.loops)

    # the sheet as it stands (its faces are made anew each time it is cut finer), and what of it may be moved: all that is not her skin's
    # own edge, and round the cups the edge too (the ledge under them is points it shares with her skin)
    def sets():
        sh = {f for f in bm.faces if in_patch(f)}
        on = {v for f in sh for v in f.verts}
        return sh, on, [v for v in on if all(f in sh for f in v.link_faces) or cup(at(v))]

    def even(verts, times, by=0.5):
        for _ in range(times):
            bmesh.ops.smooth_vert(bm, verts=verts, factor=by, use_axis_x=True, use_axis_y=True, use_axis_z=True)

    def fall(r, full, none):
        t = min(max((none - r) / (none - full), 0.0), 1.0)
        return t * t * (3 - 2 * t)

    # 1. COVERED WITH SKIN. The whole sheet is drawn as even as skin stretched between the skin it is joined to: cups, knot,
    # strings and band are gone, and a chest without breasts is left ("cover it with the skin first, smoothen it", the owner).
    sheet, on_sheet, free = sets()
    even(free, 150)
    # Her skin itself was shaped round the swimsuit: it stands up along the cups' edge, and the band is pressed into her sides and
    # back as a groove ("the strap is tightening the body", the owner). So her trunk at that height is evened a little as a
    # whole, skin and sheet together, arms left out.
    names_ = {g.index: g.name for g in body.vertex_groups}
    deform_ = bm.verts.layers.deform.verify()

    def on_arm(v):
        return "Arm" in names_.get(max(v[deform_].items(), key=lambda kv: kv[1])[0], "") if len(v[deform_]) else False

    low_ = min(at(v).z for v in on_sheet) - 0.05
    band_ = [
        v
        for v in bm.verts
        if low_ < at(v).z < S.z - 0.03 and abs(at(v).x) < 0.21 and not on_arm(v) and any(f.material_index == own for f in v.link_faces)
    ]
    even(band_, 12)
    # The knot was many small faces wound on each other; evened, they still lie folded over one another. What has come to lie
    # within half a centimetre is made one point (between the cups only: done on the band at her back, it opened her back).
    bmesh.ops.remove_doubles(
        bm, verts=[v for v in free if v.is_valid and abs(at(v).x) < 0.05 and at(v).y < S.y - 0.03], dist=0.004 / W.to_scale().x
    )
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    sheet, on_sheet, free = sets()
    even([v for v in free if abs(at(v).x) < 0.07 and at(v).y < S.y - 0.03], 30)
    # 2. CUT FINER where the breasts will be, so that their roundness is in her surface and not only in the light.
    finer = list({e for f in sheet for e in f.edges if all(cup(at(v)) for v in e.verts) and all(g in sheet for g in e.link_faces)})
    bmesh.ops.subdivide_edges(bm, edges=finer, cuts=1, use_grid_fill=True)
    bm.verts.ensure_lookup_table()
    bm.edges.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    sheet, on_sheet, free = sets()
    cups = [v for v in free if cup(at(v))]
    even(cups, 40)
    # 3. THE BREASTS, from a real chest. On the real chest the same piece of surface is taken as her sheet covers, seen from in
    # front; it is stretched even between its edge in the same way; and what the real chest has above that even skin (its
    # breasts, and nothing else) is laid on hers. It is nothing at the sheet's edge by the way it is made, so no line is left
    # there; it is one height for every point in front of her, so nothing folds. (Drawing the cups straight onto the real chest
    # left a pocket at each cup's outer side and a crease where the two ways of drawing met: PROBLEMS P-0032.)
    bm.verts.index_update()
    bm.faces.index_update()
    every = list(bm.faces)
    whole = BVHTree.FromPolygons([at(v) for v in bm.verts], [tuple(v.index for v in f.verts) for f in every])
    h = 0.002
    xs = np.arange(-0.17, 0.1701, h)
    zs = np.arange(tip.z - 0.15, tip.z + 0.1501, h)
    Ym = np.full((len(zs), len(xs)), np.nan)
    Yh = Ym.copy()
    M = np.zeros(Ym.shape, bool)
    for i, z in enumerate(zs):
        for j, x in enumerate(xs):
            on = form.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))[0]
            if on is not None:
                Ym[i, j] = on.y
            on, _, k, _ = whole.ray_cast(Vector((x, -1.0, z)), Vector((0, 1, 0)))
            if on is not None and on.y < S.y + 0.02:
                Yh[i, j] = on.y
                M[i, j] = every[k] in sheet and min(math.hypot(x - t.x, z - t.z) for t in tips) < 0.105

    def around(a):
        return 0.25 * (np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1))

    bad = ~(np.isfinite(Ym) & np.isfinite(Yh))
    bad[[0, -1], :] = True
    bad[:, [0, -1]] = True
    for _ in range(3):
        bad = bad | np.roll(bad, 1, 0) | np.roll(bad, -1, 0) | np.roll(bad, 1, 1) | np.roll(bad, -1, 1)
    M &= ~bad
    Ym = np.where(np.isfinite(Ym), Ym, np.nanmax(Ym))
    Yh = np.where(np.isfinite(Yh), Yh, np.nanmax(Yh))
    flat_m, flat_h = Ym.copy(), Yh.copy()
    for _ in range(16000):
        flat_m[M] = around(flat_m)[M]
        flat_h[M] = around(flat_h)[M]
    d = np.where(M, np.clip(flat_m - Ym, 0, None), 0.0)
    zz, xx = np.meshgrid(zs, xs, indexing="ij")
    for side in (
        1,
        -1,
    ):  # the real chest's own nipple is taken out of it (hers is made below, at her own measure): that small round is closed even
        N = (np.hypot(xx - side * abs(tip.x), zz - tip.z) < 0.011) & M
        for _ in range(600):
            d[N] = around(d)[N]
    for _ in range(2):
        d = np.where(M, around(d) * 0.5 + d * 0.5, 0.0)
    new_y = flat_h - d
    soft = M.astype(float)
    for _ in range(3):
        soft = around(soft) * 0.5 + soft * 0.5

    def from_grid(a, x, z):
        fx, fz = (x - xs[0]) / h, (z - zs[0]) / h
        j, i = int(fx), int(fz)
        if not (0 <= j < len(xs) - 1 and 0 <= i < len(zs) - 1):
            return 0.0
        a_, b_ = fx - j, fz - i
        return float(a[i, j] * (1 - a_) * (1 - b_) + a[i, j + 1] * a_ * (1 - b_) + a[i + 1, j] * (1 - a_) * b_ + a[i + 1, j + 1] * a_ * b_)

    moved = 0
    for v in cups:
        q = at(v)
        w_ = from_grid(soft, q.x, q.z)
        if q.y < S.y - 0.02 and w_ > 0.02:
            v.co = inv @ Vector((q.x, q.y * (1 - w_) + from_grid(new_y, q.x, q.z) * w_, q.z))
            moved += 1
    stood = mine_y - tip.y
    stands_now = mine_y - float(new_y[M].min())
    gain = 1.0
    print(
        f"WOMEN breasts laid on her even skin: {int(moved)} of {len(cups)} cup points set ({int(M.sum())} cells of her sheet seen from in "
        f"front); the real form rises up to {100 * d.max():.1f} cm over its even skin; her breasts now stand {100 * stands_now:.1f} cm "
        f"before her breastbone (her cups stood {100 * stood:.1f})"
    )
    even(cups, 2, 0.25)
    # 4. NIPPLE AND AREOLA, as part of the breast's own form (owner, 2026-12-30: what a woman's body has, so that cloth worn on
    # it shows it by itself). Cut finer there twice; the areola a low dome, the nipple on it, standing along the breast's own
    # direction at its point.
    points = []
    print(
        f"WOMEN before the nipples: {len(cups)} cup points, {sum(1 for v in cups if v.is_valid)} still there, x from "
        f"{min(at(v).x for v in cups if v.is_valid):.3f} to {max(at(v).x for v in cups if v.is_valid):.3f}, y from "
        f"{min(at(v).y for v in cups if v.is_valid):.3f} to {max(at(v).y for v in cups if v.is_valid):.3f}"
    )
    for side in (1, -1):
        sheet, on_sheet, free = sets()
        hers_ = [v for v in free if cup(at(v)) and at(v).x * side > 0]
        print(f"WOMEN side {int(side)}: {len(hers_)} points ({len(free)} free, {sum(1 for v in free if cup(at(v)))} of them at the cups)")
        apex = min(hers_, key=lambda v: at(v).y)
        a_ = at(apex).copy()
        for reach in (0.024, 0.013):
            near_ = list({e for f in sheet if f.is_valid and all((at(v) - a_).length < reach for v in f.verts) for e in f.edges})
            if near_:
                bmesh.ops.subdivide_edges(bm, edges=near_, cuts=1, use_grid_fill=True)
                bm.verts.ensure_lookup_table()
                bm.edges.ensure_lookup_table()
                bm.faces.ensure_lookup_table()
                sheet, on_sheet, free = sets()
        round_ = [v for v in on_sheet if (at(v) - a_).length < 0.026 and all(f in sheet for f in v.link_faces)]
        even(round_, 3, 0.3)
        bm.normal_update()
        apex = min(round_, key=lambda v: at(v).y)
        a_ = at(apex).copy()
        n_ = (W.to_3x3() @ apex.normal).normalized()
        n_ = (n_ + Vector((0.25 * side, -1.0, 0.0)).normalized()).normalized() if n_.y < 0 else Vector((0, -1, 0))
        for v in round_:
            rel = at(v) - a_
            r = (rel - rel.dot(n_) * n_).length
            v.co = inv @ (at(v) + n_ * (0.0012 * fall(r, 0.008, 0.019) + 0.0042 * fall(r, 0.0026, 0.0064)))
        points.append((a_, n_))
    sheet, on_sheet, free = sets()
    cups = [v for v in free if cup(at(v))]
    cords = [v for v in free if not cup(at(v))]
    # The sheet has a few slits of its own (where its strings ran through the cups' edges): they are closed.
    slits = [e for e in bm.edges if e.is_boundary and all(v in on_sheet for v in e.verts)]
    faces_before = set(bm.faces)
    if slits:
        bmesh.ops.holes_fill(bm, edges=slits, sides=0)
    closed = [f for f in bm.faces if f not in faces_before]
    sheet |= set(closed)
    for f in closed:
        f.smooth = True
        f.material_index = own
        for loop in f.loops:
            loop[uv].uv = SPARE  # within the sheet's own patch of the picture, which is coloured below
    if closed:
        bmesh.ops.recalc_face_normals(bm, faces=list(sheet))
    # The library marked the swimsuit's outline as an edge where the light breaks (measured 2026-12-30 in plain clay: the pale
    # bands up to her shoulders and the hard line round the cups were this, not paint and not shape). On skin there is none.
    for e in bm.edges:
        if not e.smooth and any(v in on_sheet for v in e.verts):
            e.smooth = True
    # Its colour: the swimsuit's patch of her skin picture is painted from the skin it is joined to. Every point where the sheet
    # meets her skin takes the colour her skin has two steps out (right at the edge her picture was itself painted over); the
    # colour spreads evenly across the sheet from those points; the areolas are painted darker in it; and it is given the fine
    # grain her skin has elsewhere, taken from her belly. (One plain colour for the whole patch showed as a pale swimsuit.)
    image = next(
        n.image
        for slot in body.material_slots
        if "Body" in slot.material.name
        for n in slot.material.node_tree.nodes
        if n.type == "TEX_IMAGE" and n.image and n.image.colorspace_settings.name != "Non-Color"
    )
    Wd, Ht = image.size
    px = np.empty(Wd * Ht * 4, np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(Ht, Wd, 4)
    as_it_was = px.copy()

    def texel(loop):
        return (min(int(loop[uv].uv.y * Ht), Ht - 1), min(int(loop[uv].uv.x * Wd), Wd - 1))

    def skin_at(u):
        return [as_it_was[texel(loop)][:3] for loop in u.link_loops if loop.face not in sheet and loop.face.material_index == own]

    order = list(on_sheet)
    place = {v: k for k, v in enumerate(order)}
    T = np.zeros((len(order), 3))
    known = np.zeros(len(order), bool)
    for v in order:
        if not any(f not in sheet for f in v.link_faces):
            continue
        near_ = {e.other_vert(v) for e in v.link_edges if e.other_vert(v) not in on_sheet}
        far_ = {e.other_vert(u) for u in near_ for e in u.link_edges if e.other_vert(u) not in on_sheet} - near_
        got = [c for u in (far_ or near_) for c in skin_at(u)] or skin_at(v)
        if got:
            T[place[v]] = np.median(got, axis=0)
            known[place[v]] = True
    T[~known] = T[known].mean(axis=0)
    pairs = np.array([(place[e.verts[0]], place[e.verts[1]]) for e in bm.edges if e.verts[0] in place and e.verts[1] in place])
    count = np.bincount(pairs.ravel(), minlength=len(order)).astype(float)
    for _ in range(4000):
        acc = np.zeros_like(T)
        np.add.at(acc, pairs[:, 0], T[pairs[:, 1]])
        np.add.at(acc, pairs[:, 1], T[pairs[:, 0]])
        T[~known] = (acc / np.maximum(count, 1)[:, None])[~known]
    for v in order:  # the areola and the nipple: her own skin's colour, deeper
        q = at(v)
        deep = max(
            fall(((q - a_) - (q - a_).dot(n_) * n_).length, 0.0105, 0.0165) * (1.0 if (q - a_).length < 0.03 else 0.0) for a_, n_ in points
        )
        tipw = max(
            fall(((q - a_) - (q - a_).dot(n_) * n_).length, 0.0035, 0.0070) * (1.0 if (q - a_).length < 0.03 else 0.0) for a_, n_ in points
        )
        T[place[v]] *= (1 - deep) + deep * np.array([0.74, 0.62, 0.60]) * (1 - 0.08 * tipw)
    painted = np.zeros((Ht, Wd), bool)
    for f in sheet:
        loops = list(f.loops)
        for k in range(1, len(loops) - 1):
            (x0, y0, c0), (x1, y1, c1), (x2, y2, c2) = [
                (loop[uv].uv.x * Wd, loop[uv].uv.y * Ht, T[place[loop.vert]]) for loop in (loops[0], loops[k], loops[k + 1])
            ]
            den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
            if abs(den) < 1e-9:
                continue
            xa, xb, ya, yb = (
                max(int(min(x0, x1, x2)) - 2, 0),
                min(int(max(x0, x1, x2)) + 3, Wd),
                max(int(min(y0, y1, y2)) - 2, 0),
                min(int(max(y0, y1, y2)) + 3, Ht),
            )
            gy, gx = np.mgrid[ya:yb, xa:xb]
            l0 = ((y1 - y2) * (gx + 0.5 - x2) + (x2 - x1) * (gy + 0.5 - y2)) / den
            l1 = ((y2 - y0) * (gx + 0.5 - x2) + (x0 - x2) * (gy + 0.5 - y2)) / den
            l2 = 1 - l0 - l1
            ok = (l0 >= -0.04) & (l1 >= -0.04) & (l2 >= -0.04)
            a_, b__, c_ = np.clip(l0, 0, 1)[ok], np.clip(l1, 0, 1)[ok], np.clip(l2, 0, 1)[ok]
            t_ = a_ + b__ + c_
            px[gy[ok], gx[ok], :3] = (a_[:, None] * c0 + b__[:, None] * c1 + c_[:, None] * c2) / t_[:, None]
            painted[gy[ok], gx[ok]] = True
    r_ = 56
    best = None
    for v in (
        bm.verts
    ):  # the piece of her trunk's skin with the least in it (no seam of the picture, no navel, no fold): only its fine grain is taken
        q = at(v)
        if v in on_sheet or abs(q.x) > 0.09 or not (tip.z - 0.32 < q.z < tip.z - 0.10) or on_arm(v):
            continue
        for loop in v.link_loops:
            if loop.face.material_index != own or in_patch(loop.face):
                continue
            by, bx = texel(loop)
            if not (r_ <= by < Ht - r_ and r_ <= bx < Wd - r_):
                continue
            block = as_it_was[by - r_ : by + r_, bx - r_ : bx + r_, :3].astype(np.float64)
            soft_ = block.copy()
            for _ in range(10):
                soft_ = around(soft_) * 0.5 + soft_ * 0.5
            fine = (block - soft_)[8:-8, 8:-8]
            worst = float(np.abs(fine).max())
            if best is None or worst < best[0]:
                best = (worst, fine)
            break
    grain = np.clip(best[1], -3 * best[1].std(), 3 * best[1].std())
    grain = np.concatenate([grain, grain[::-1]], 0)
    grain = np.concatenate([grain, grain[:, ::-1]], 1)
    tiles = np.tile(grain, (Ht // grain.shape[0] + 1, Wd // grain.shape[1] + 1, 1))[:Ht, :Wd]
    sy, sx = int(SPARE[1] * Ht), int(SPARE[0] * Wd)
    lone = [f for f in sheet if all(abs(loop[uv].uv.x - SPARE[0]) < 1e-5 and abs(loop[uv].uv.y - SPARE[1]) < 1e-5 for loop in f.loops)]
    if lone:
        px[sy - 6 : sy + 7, sx - 6 : sx + 7, :3] = np.mean([T[place[v]] for f in lone for v in f.verts], axis=0)
        px[sy - 6 : sy + 7, sx - 6 : sx + 7, 3] = 1.0
    px[..., :3] = np.where(painted[..., None], np.clip(px[..., :3] + tiles, 0, 1), px[..., :3])
    image.pixels.foreach_set(px.ravel())
    image.update()
    whole_ = os.path.join(os.path.dirname(bpy.path.abspath(image.filepath)), "body_whole.png")
    image.filepath_raw = whole_
    image.file_format = "PNG"
    # kept as a file: what is delivered is read from the file, and the picture changed only in memory was not the one she was drawn with
    image.save()
    fixed = known.nonzero()[0]
    bm.to_mesh(body.data)
    bm.free()
    body.data.update()
    # the library gave her surface its own directions for the light, point by point: with those she went on being lit as the swimsuit's
    # folds and knot although her chest was even
    if body.data.has_custom_normals:
        bpy.context.view_layer.objects.active = body
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
        print("WOMEN the library's own light directions taken off her surface")
    for poly in body.data.polygons:
        poly.use_smooth = True
    print(
        f"WOMEN her chest's colour painted from the skin it joins ({len(fixed)} points of her own skin's colour, {len(closed)} slits "
        "closed)"
    )
    print(
        f"WOMEN her chest made a body's: the swimsuit top's sheet ({len(on_sheet)} points now) covered with skin, then the breasts of a "
        f"real chest laid on it (its breasts stand {100 * real_stands:.1f} cm, her cups stood {100 * stood:.1f} cm; x{gain:.2f}), nipples "
        f"and areolas formed; {len(cords)} points of strings and band evened into her skin"
    )


def inners(tailor, b, rig, colour=(0.87, 0.84, 0.79)):
    """Her inners: a brassiere and a brief, each its own piece on her skin, of one plain colour, sewn as the real ones are.
    The owner, 2026-12-30: "Inner should be there, always. It should not be something hollow, even from under. No compromise for
    the characters"; "a single colour like the real ones; don't do it by halves because it is an inner"; every piece 95 in 100
    by our own rating before it goes forward. So her body stays whole under her clothes, and these are on it.
    The brassiere: two cups, each with its seam across and a dart below, a centre piece between them, a band under them that
    goes round to the hooks at her back, side seams, straps with their sliders, every edge elastic and stitched. The brief: an
    elastic at the waist and at each leg, stitched, side seams, and the seams of the middle panel. (Men wear a boxer only.)"""
    S, hip = b.at("LeftArm"), b.at("LeftUpLeg")
    trunk = b.co[~b.limb & ~b.head]
    ease = tailor.ease
    breast = trunk[
        (np.abs(np.abs(trunk[:, 0]) - 0.085) < 0.04) & (trunk[:, 2] > b.waist + 0.08) & (trunk[:, 2] < S.z - 0.03) & (trunk[:, 1] < S.y)
    ]
    tip = breast[np.argmin(breast[:, 1])]
    apex, apex_x = float(tip[2]), abs(float(tip[0]))
    under, cup = apex - 0.078, apex + 0.062
    strap = 0.60 * S.x
    top = hip.z + 0.085
    mid = float(S.y)

    def bra(c, m):
        if m in ("Head", "Neck") or (("Arm" in m or "Hand" in m) and "Shoulder" not in m):
            return -0.02
        x = abs(c.x)
        round_ = math.degrees(math.atan2(x, -(c.y - S.y)))
        behind = ease(38.0, 96.0, round_)  # 0 in front, 1 behind: going round her side the cup's height comes down evenly to the band's
        edge = (cup - 0.050 * (1 - ease(0.012, 0.085, x))) * (1 - behind) + (
            under + 0.046
        ) * behind  # the upper edge: low between the cups, low again at her back
        rises = ease(cup - 0.03, cup + 0.10, c.z)
        centre = 0.085 + (strap - 0.085) * rises  # the straps go up from the cups to her shoulders, and down her back
        up, over = edge - c.z, 0.0095 - abs(x - (centre * (1 - behind) + strap * behind))
        return min(c.z - under, (up + over + math.hypot(up - over, 0.012)) / 2 - 0.0012)  # (the cup runs over into its strap in a curve)

    def bra_sewn(P, rim):
        x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]
        front = y < mid - 0.02
        round_ = np.arctan2(P[..., 0], -(y - mid)) * 0.14
        cups = front & (z < cup + 0.01) & (x > 0.013)
        t = np.where((rim < 0.0085) & (z < cup + 0.02), 0.965, 1.0) * stitches(
            rim - 0.0036, round_ + z
        )  # the elastic along every edge, and its row of stitches
        t *= np.where(z < under + 0.019, 0.965, 1.0) * stitches(z - (under + 0.0165), round_)  # the band under the cups
        t *= np.where(cups, line(z - (apex + 0.35 * (x - apex_x))), 1.0)  # the seam across each cup, rising a little to the strap
        t *= np.where(cups & (z < apex), line(x - apex_x - 0.10 * (apex - z)), 1.0)  # and the dart under it
        t *= np.where(front & (z < cup - 0.035), line(x - 0.012), 1.0)  # the centre piece
        t *= np.where(
            (z < under + 0.05) | ((z < cup - 0.02) & (y < mid)), line(y - (mid - 0.02), dark=0.86), 1.0
        )  # the side seams, under her arms
        hooks = (
            ~front & (x < 0.017) & (z < under + 0.046)
        )  # the fastening at her back: one end laid over the other, three hooks high, two rows
        t *= np.where(hooks, 0.94 * line(P[..., 0] - 0.017, dark=0.72) * line(P[..., 0] + 0.004, dark=0.84), 1.0)
        for hx in (-0.008, 0.007):
            for hz in (0.011, 0.023, 0.035):
                t *= np.where(hooks & (np.hypot(P[..., 0] - hx, (z - under - hz)) < 0.0019), 0.62, 1.0)
        slider = front & (np.abs(z - (cup + 0.055)) < 0.0045) & (rim > 0.0012)  # the slider on each strap
        t = t * np.where(slider, 0.70, 1.0) * np.where(front & (np.abs(z - (cup + 0.055)) < 0.0016) & (rim > 0.004), 1.35, 1.0)
        fades = np.clip((S.z - 0.030 - z) / 0.045, 0, 1)
        return (
            1 + (t - 1) * fades
        )  # (over the top of her shoulder the strap is plain: a picture laid round her upright line has no room there)

    crotch = hip.z - 0.085

    def brief(c, m):
        if not m.startswith(("Hips", "Spine", "LeftUpLeg", "RightUpLeg")):
            return -0.02
        legs = min(-(c.x - side * hip.x) * side * 0.70 + (c.z - (hip.z - 0.03)) * 0.71 for side in (1, -1)) + 0.040 * ease(
            mid - 0.02, mid + 0.07, c.y
        )  # cut fuller over her seat than in front
        return min(top - c.z, legs, c.z - (hip.z - 0.17))

    def brief_sewn(P, rim):
        x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]
        front = y < mid
        round_ = np.arctan2(P[..., 0], -(y - mid)) * 0.16
        waist = z > top - 0.013
        t = np.where(
            waist, 0.955 * stitches(z - (top - 0.0035), round_) * stitches(z - (top - 0.0105), round_), 1.0
        )  # the elastic at her waist, two rows of stitches
        t *= np.where(~waist, stitches(rim - 0.0038, round_ * 2 + z), 1.0)  # and at each leg
        t *= np.where(~waist, line(y - (mid + 0.005), dark=0.86), 1.0)  # the side seams
        t *= np.where(
            front & (rim > 0.004), line(z - (crotch + 0.046) - 0.9 * x * x / 0.05, dark=0.86) * (z < top - 0.013) + (z >= top - 0.013), 1.0
        )  # the middle panel's seam, low in front
        return t

    form, _ = cloth_form(b, crotch - 0.10, S.z + 0.10)
    made = [
        close_piece(tailor, b, form, "Clothes", "Bra", colour, bra, bra_sewn),
        close_piece(tailor, b, form, "Clothes", "Brief", colour, brief, brief_sewn),
    ]
    bpy.data.objects.remove(form)
    for o, what in zip(made, ("bra", "brief"), strict=False):
        garments.press_under(b.ob, o)
        fits_in_every_move(b.ob, rig, o, say=what)
        garments.press_until_clear(b.ob, o, rig, rounds=3, most=0.002, spare=0.0009, edge_free=0.0)
        lined(o)
    print(
        f"WOMEN inners: brassiere from {under - b.co[:, 2].min():.2f} to {cup - b.co[:, 2].min():.2f} m with straps, brief to "
        f"{top - b.co[:, 2].min():.2f} m; {len(made[0].data.polygons)} and {len(made[1].data.polygons)} triangles"
    )
    return made


def neck_on_her(ob, b, from_z, S, wide=0.032, off=0.0030):
    """A neckline lies on the skin: drawn tight across the hollow of the collar bone it stands off, and one looks in beside it, at a
    strap."""
    from mathutils import kdtree
    from mathutils.bvhtree import BVHTree

    skin = BVHTree.FromPolygons([b.ob.matrix_world @ v.co for v in b.ob.data.vertices], [tuple(p_.vertices) for p_ in b.ob.data.polygons])
    W = ob.matrix_world
    inv = W.inverted()
    me = ob.data
    used = {}
    for p_ in me.polygons:
        for k in p_.edge_keys:
            used[k] = used.get(k, 0) + 1
    at = [W @ v.co for v in me.vertices]
    rim = [
        at[i].lerp(at[j], t / 3) for (i, j), n in used.items() if n == 1 for t in range(3) if at[i].z > from_z and abs(at[i].x) < 0.75 * S.x
    ]
    tree = kdtree.KDTree(max(1, len(rim)))
    [tree.insert(q, i) for i, q in enumerate(rim)]
    tree.balance()
    for v, q in zip(me.vertices, at, strict=False):
        if not rim or q.z < from_z - wide or abs(q.x) > S.x:
            continue
        far = tree.find(q)[2]
        f = float(smooth(wide, wide * 0.45, far))
        if f <= 0:
            continue
        loc, no, _, _d = skin.find_nearest(q, 0.05)
        here = 0.0007 + (off - 0.0007) * float(
            smooth(0.003, 0.014, far)
        )  # the very edge touches her: beside a gap of three millimetres one looks in at a strap, seen from the other side
        if loc is not None and (q - loc).dot(no) > here:
            v.co = inv @ q.lerp(loc + no * here, f)
    me.update()


def blouse(tailor, b, rig, bra, colour):
    """The blouse under a saree: short, close, ending a hand's breadth above the pavada; sewn as the real one is. Hooked down its front, the
    edge of the hook band
    laid over; a dart up to each breast and one in from each side; sleeves set in at the shoulder, to the middle of the upper arm; a round
    neck in front, a
    rounder one behind, piped; every edge turned under and stitched. Cut from an even form, like the inners (never from her own surface
    moved out), and wide enough at the neck to
    hide the brassiere's straps and cups. What is under it is pressed in; it is not let out."""
    S, E = b.at("LeftArm"), b.at("LeftForeArm")
    mid = float(S.y)
    trunk = b.co[~b.limb & ~b.head]
    breast = trunk[
        (np.abs(np.abs(trunk[:, 0]) - 0.085) < 0.04) & (trunk[:, 2] > b.waist + 0.08) & (trunk[:, 2] < S.z - 0.03) & (trunk[:, 1] < S.y)
    ]
    tip = breast[np.argmin(breast[:, 1])]
    apex, apex_x = float(tip[2]), abs(float(tip[0]))
    under, cup = apex - 0.078, apex + 0.062
    low, top, half = under - 0.030, S.z + 0.030, 0.36 * S.x
    front_low, back_low = cup + 0.010, cup - 0.004
    ways = [(Vector((s_ * S.x, S.y, S.z)), Vector((s_ * (E.x - S.x), E.y - S.y, E.z - S.z))) for s_ in (1, -1)]
    long_ = ways[0][1].length * 0.56
    origins, dirs = [w[0] for w in ways], [w[1].normalized() for w in ways]

    def along(c):
        return (Vector(c) - origins[0 if c[0] > 0 else 1]).dot(dirs[0 if c[0] > 0 else 1])

    def level(c, m):
        if m == "Head" or "ForeArm" in m or "Hand" in m:
            return -0.02
        if m in ("LeftArm", "RightArm") and along(c) > 0.02:
            return long_ - along(c)
        deep = top - (front_low if c.y < mid else back_low)
        down = max(0.0, top - c.z) / deep
        open_ = ((abs(c.x) / half) ** 2.5 + down**2.5) ** 0.4 - 1.0
        return min(c.z - low, open_ * half, S.z + 0.075 - c.z)

    def sewn(P, rim):
        X, x, y, z = P[..., 0], np.abs(P[..., 0]), P[..., 1], P[..., 2]
        front = y < mid
        round_ = np.arctan2(X, -(y - mid)) * 0.14
        o, d = np.array(origins[0]), np.array(dirs[0])
        down = (x - o[0]) * d[0] + (y - o[1]) * d[1] + (z - o[2]) * d[2]
        sleeve = (down > 0.0) & (x > 0.8 * S.x)
        t = np.where(rim < 0.0030, 0.88, 1.0) * stitches(rim - 0.0065, round_ + z)  # piped, turned under and stitched
        body = ~sleeve
        t = t * np.where(
            body & front, line(X - 0.009, dark=0.70) * np.where(X < 0.009, stitches(X + 0.006, z), 1.0), 1.0
        )  # the hook band, her right side laid over her left
        for h in np.arange(low + 0.018, front_low - 0.006, 0.026):
            t = t * np.where(body & front & (np.hypot(X - 0.0045, (z - h) * 1.0) < 0.0016), 0.70, 1.0)  # a stitch where each hook sits
        t = t * np.where(body & front & (z < apex - 0.016), line(x - apex_x + 0.10 * (apex - z)), 1.0)  # the dart from below
        t = t * np.where(body & front & (x > apex_x + 0.018), line(z - (apex - 0.010) + 0.35 * (x - apex_x)), 1.0)  # the dart from the side
        t = t * np.where(body & ~front & (z < apex + 0.01), line(x - 0.070), 1.0)  # the darts at her back
        t = t * np.where(body & (z < S.z - 0.075), line(y - (mid - 0.004), dark=0.86), 1.0)  # side seams
        t = t * np.where(body & (z > S.z - 0.01), line(y - (mid + 0.004), dark=0.86), 1.0)  # shoulder seams
        return t * np.where((x > 0.72 * S.x), line(down - 0.004, dark=0.76) * stitches(down + 0.003, y + z), 1.0)  # the sleeves, set in

    form, _ = cloth_form(
        b, low - 0.04, S.z + 0.12, off=0.0038, pulls=40, reach=E.x - 0.01, over=[bra], taut=(under + 0.012, apex + 0.012, 0.10, mid - 0.03)
    )
    ob = close_piece(tailor, b, form, "Clothes", "Blouse", colour, level, sewn, band=0.007, size=(2048, 1408), arms=(origins, dirs, long_))
    bpy.data.objects.remove(form)
    neck_on_her(ob, b, cup - 0.03, S)
    garments.press_until_clear(
        bra,
        ob,
        rig,
        most=0.004,
        # (cut with room for the brassiere: pressed in as deep as under a mundu, the brassiere pressed her skin, and that folded over itself
        # in
        # the hollow between her breasts and came out)
    )
    garments.press_under(b.ob, ob, deep=0.006, through=0.010)
    garments.press_until_clear(b.ob, bra, rig, most=0.004)
    garments.press_until_clear(b.ob, ob, rig, most=0.010)
    lined(ob)
    print(
        f"WOMEN blouse: from {low - b.co[:, 2].min():.2f} to {S.z - b.co[:, 2].min():.2f} m, neck to {front_low - b.co[:, 2].min():.2f} in "
        f"front and {back_low - b.co[:, 2].min():.2f} behind, sleeves {long_:.2f} m, "
        f"{sum(len(p_.vertices) - 2 for p_ in ob.data.polygons)} triangles"
    )
    return [ob]


def tube(path, radius=0.0022, sides=6):
    """A cord along a line of points: the points of its surface and their faces."""
    path = [np.array(q, float) for q in path]
    verts, faces = [], []
    for k, q in enumerate(path):
        t = path[min(k + 1, len(path) - 1)] - path[max(k - 1, 0)]
        t = t / (np.linalg.norm(t) + 1e-9)
        u = np.cross(t, [0.0, 0.0, 1.0] if abs(t[2]) < 0.9 else [1.0, 0.0, 0.0])
        u /= np.linalg.norm(u)
        w = np.cross(t, u)
        verts += [q + radius * (math.cos(2 * math.pi * i / sides) * u + math.sin(2 * math.pi * i / sides) * w) for i in range(sides)]
    for k in range(len(path) - 1):
        faces += [
            (k * sides + i, k * sides + (i + 1) % sides, (k + 1) * sides + (i + 1) % sides, (k + 1) * sides + i) for i in range(sides)
        ]
    return verts, faces


def pavada(man, tie, image, name="Clothes", around=132, flare=0.085, bow_at=332.0):
    """The pavada, the underskirt a saree is worn over (docs/briefs/womens-dress.md; reference pictures looked at 2026-12-30).
    One tube of cotton. A narrow waistband with a string run through it, drawn tight on her waist and tied in a bow at her right
    front. Close over her hips; from where she is widest it opens evenly to the hem, a hand above the floor at her ankle. The hem
    is turned under and stitched. It is let hang as cloth from the waistband (the character-cloth skill: what is tied is fixed,
    the rest falls). Returns its pieces: the skirt, and the bow."""
    rings = Rings(man, tie, man.floor, ~man.arm)
    cy = rings.cy
    front = -math.pi / 2
    angs = np.linspace(-math.pi, math.pi, around, endpoint=False)
    hem = man.floor + 0.075
    band = 0.026
    zs = np.concatenate([[tie, tie - band / 2, tie - band], np.arange(tie - band - 0.022, hem + 0.011, -0.022), [hem]])
    heights = np.arange(tie, man.knee, -0.01)

    # Her form, evened round and up and down, and let out to where it clears her everywhere. (Taking the widest place for each direction on
    # its own made it jump
    # from her belly to her hip between two neighbours: corners at the hips and a hard crease down the front.)
    def even(t, ways):
        return sum(np.roll(t, k, axis=1) * w for k, w in ways) / sum(w for _, w in ways)

    wide_ways = [(k, math.exp(-((k * 360 / around / 11.0) ** 2) / 2)) for k in range(-around // 8, around // 8 + 1)]
    raw = np.array([[rings.radius(z, a) for a in angs] for z in heights])
    form = even(raw, wide_ways)
    for _ in range(6):
        up = np.vstack([form[:1], form[:-1]])
        low = np.vstack([form[1:], form[-1:]])
        form = 0.25 * up + 0.5 * form + 0.25 * low
    lack = np.maximum(0.0, raw - form)
    form = form + np.maximum(even(lack, wide_ways), lack)
    fall = np.maximum.accumulate(form, axis=0)
    for _ in range(18):
        up = np.vstack([fall[:1], fall[:-1]])
        low = np.vstack([fall[1:], fall[-1:]])
        fall = np.maximum(form, 0.25 * up + 0.5 * fall + 0.25 * low)  # cloth rounds her hip, it does not turn a corner there
    past = np.array(
        [[heights[int(np.argmax(form[: j + 1, i]))] for i in range(around)] for j in range(len(heights))]
    )  # below her widest it does not go in again
    V = np.zeros((len(zs), around, 3))
    rng = np.random.default_rng(11)
    phases = rng.uniform(0, 6.28, 4)
    folds = [
        math.sin(11 * a + phases[0] + 0.7 * math.sin(2 * a + phases[1])) + 0.45 * math.sin(7 * a + phases[2]) for a in angs
    ]  # the string's gathers, falling as soft folds, no two alike
    for i, a in enumerate(angs):
        for j, z in enumerate(zs):
            k = min(len(heights) - 1, max(0, round((tie - z) / 0.01)))
            z_wide = float(past[-1, i])
            r = float(fall[k, i])
            r += (
                0.004 + 0.005 * float(smooth(tie - band, z_wide, z)) + flare * max(0.0, z_wide - z)
            )  # tight in the band, close over her hips, opening evenly below
            r += folds[i] * (0.0012 * float(smooth(tie - band, tie - band - 0.03, z)) + 0.0125 * float(smooth(tie - 0.16, hem, z)))
            if z > tie - band:
                r += 0.0014 * math.sin(36 * a)  # the string gathers the band a little
            V[j, i] = (r * math.cos(a), cy + r * math.sin(a), z)
    girth = float(np.linalg.norm(np.diff(np.vstack([V[-1], V[-1][:1]]), axis=0), axis=1).sum())
    verts = V.reshape(-1, 3)

    def grid(j, i):
        return j * around + i % around

    faces = [(grid(j, i), grid(j, i + 1), grid(j + 1, i + 1), grid(j + 1, i)) for j in range(len(zs) - 1) for i in range(around)]
    uvs = [(i / around * round(girth / 0.5), (zs[j] - hem) / (tie - hem)) for j in range(len(zs)) for i in range(around)]
    ob = new_object(name, verts, faces, uvs)
    ob.data.materials.append(image)
    out = garments.settle(
        ob, man, [grid(j, i) for j in range(3) for i in range(around)], frames=45, weight=0.28, bend=1.1, stiff=20.0, quality=8
    )
    # the hem turned under: the cloth comes up again inside for two centimetres, so the edge has thickness
    import bmesh

    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    low = [bm.verts[grid(len(zs) - 1, i)] for i in range(around)]
    inner = []
    for v in low:
        x, y = v.co.x, v.co.y - cy
        r = math.hypot(x, y)
        q = bm.verts.new((x * (r - 0.0025) / r, cy + y * (r - 0.0025) / r, v.co.z + 0.020))
        inner.append(q)
    uv = bm.loops.layers.uv.verify()
    for i in range(around):
        f = bm.faces.new((low[i], inner[i], inner[(i + 1) % around], low[(i + 1) % around]))
        f.smooth = True
        for loop in f.loops:
            loop[uv].uv = (i / around * round(girth / 0.5), 0.0)
    bm.normal_update()
    if sum((f.normal.x * f.calc_center_median().x + f.normal.y * (f.calc_center_median().y - cy)) * f.calc_area() for f in bm.faces) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])  # its outer side out: light, and what is pressed in under a saree, go by it
    bm.to_mesh(ob.data)
    bm.free()
    pts = np.array([v.co for v in ob.data.vertices])
    # Over her hips and seat it is tight and goes exactly as her skin goes there (so nothing under it can come through when she
    # moves); below, it hangs free of her and goes with her legs as a skirt does.
    hangs = garments.mundu_weights(man, pts, tie)
    tight = garments.skin_weights(man, pts, {k: k for k in ("Hips", "Spine", "Spine1", "LeftUpLeg", "RightUpLeg")})
    seat = man.hips - 0.06
    weights = []
    for q, h, t_ in zip(pts, hangs, tight, strict=False):
        up = float(smooth(seat - 0.10, seat + 0.02, q[2]))
        total = sum(t_.values()) or 1.0
        w = {k: x * (1 - up) for k, x in h.items()}
        for k, x in t_.items():
            w[k] = w.get(k, 0.0) + up * x / total
        weights.append(w)
    garments.follow(ob, man, garments.blur(ob, weights, 2))
    ob["laid"] = 1
    # the bow of the string, at her right front: two loops and two ends
    a = front + math.radians(bow_at)
    r = rings.radius(tie - band / 2, a) + 0.004 + 0.0045
    o = np.array([r * math.cos(a), cy + r * math.sin(a), tie - band / 2])
    n = np.array([math.cos(a), math.sin(a), 0.0])
    t = np.array([-math.sin(a), math.cos(a), 0.0])
    d = np.array([0.0, 0.0, -1.0])
    cords = []
    for side in (-1, 1):
        u = side * 0.78 * t + 0.62 * d
        w = np.cross(n, u)
        w /= np.linalg.norm(w)
        cords.append(
            [
                o + u * 0.026 * (1 - math.cos(th)) + w * 0.011 * math.sin(th) + n * 0.0035 * math.sin(th / 2)
                for th in np.linspace(0, 2 * math.pi, 15)
            ]
        )  # a loop
        length = 0.040 if side < 0 else 0.052
        cords.append(
            [o + d * length * q + t * side * (0.004 + 0.008 * q) + n * (0.0015 + 0.002 * math.sin(3 * q)) for q in np.linspace(0, 1, 8)]
        )  # an end, hanging
    cords.append([o - t * 0.006, o + n * 0.002, o + t * 0.006])  # the knot
    bv, bf = [], []
    for c in cords:
        v_, f_ = tube(c, 0.0036 if len(c) == 3 else 0.0022)
        bf += [tuple(k + len(bv) for k in f) for f in f_]
        bv += v_
    bow = new_object(name, bv, bf, [(0.5, 0.5)] * len(bv))
    bow.data.materials.append(image)
    garments.follow(bow, man, [{"Hips": 1.0}] * len(bv))
    bow["laid"] = 1
    print(
        f"WOMEN pavada: tied at {tie - man.floor:.2f} m, hem {100 * (hem - man.floor):.1f} cm above the floor and {girth:.2f} m round, "
        f"{int(2 * len(ob.data.polygons))} triangles; fell {100 * float(np.linalg.norm(out - verts, axis=1).max()):.1f} cm at most; a bow "
        f"of {int(2 * len(bf))} triangles"
    )
    return [ob, bow]
