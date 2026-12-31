"""The pavada, the underskirt a saree is worn over."""

import math

import bmesh
import cloth_solver
import numpy as np
import wearing
from poses import smooth
from wearing import new_object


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


def lay_folds(angs, phases, zs, V, past, fall, flare, tie, band, cy, heights, hem):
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


def tie_the_bow(front, bow_at, rings, tie, band, cy, name, image, man):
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
    wearing.follow(bow, man, [{"Hips": 1.0}] * len(bv))
    bow["laid"] = 1
    return bf, bow


# Her form, evened round and up and down, and let out to where it clears her everywhere. (Taking the widest place for each direction on its
# own made it jump from her belly to her hip between two neighbours: corners at the hips and a hard crease down the front.)
def even_round(t, ways):
    return sum(np.roll(t, k, axis=1) * w for k, w in ways) / sum(w for _, w in ways)


def grid(around, j, i):
    return j * around + i % around


def form_of_the_skirt(heights, angs, rings, wide_ways, around):
    raw = np.array([[rings.radius(z, a) for a in angs] for z in heights])
    form = even_round(raw, wide_ways)
    for _ in range(6):
        up = np.vstack([form[:1], form[:-1]])
        low = np.vstack([form[1:], form[-1:]])
        form = 0.25 * up + 0.5 * form + 0.25 * low
    lack = np.maximum(0.0, raw - form)
    form = form + np.maximum(even_round(lack, wide_ways), lack)
    fall = np.maximum.accumulate(form, axis=0)
    for _ in range(18):
        up = np.vstack([fall[:1], fall[:-1]])
        low = np.vstack([fall[1:], fall[-1:]])
        fall = np.maximum(form, 0.25 * up + 0.5 * fall + 0.25 * low)  # cloth rounds her hip, it does not turn a corner there
    past = np.array(
        [[heights[int(np.argmax(form[: j + 1, i]))] for i in range(around)] for j in range(len(heights))]
    )  # below her widest it does not go in again
    return fall, past


def turn_up_the_hem(ob, around, zs, cy, girth):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    low = [bm.verts[grid(around, len(zs) - 1, i)] for i in range(around)]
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


def hang_the_pavada(man, pts, tie, ob):
    # Over her hips and seat it is tight and goes exactly as her skin goes there (so nothing under it can come through when she
    # moves); below, it hangs free of her and goes with her legs as a skirt does.
    hangs = wearing.mundu_weights(man, pts, tie)
    tight = wearing.skin_weights(man, pts, {k: k for k in ("Hips", "Spine", "Spine1", "LeftUpLeg", "RightUpLeg")})
    seat = man.hips - 0.06
    weights = []
    for q, h, t_ in zip(pts, hangs, tight, strict=False):
        up = float(smooth(seat - 0.10, seat + 0.02, q[2]))
        total = sum(t_.values()) or 1.0
        w = {k: x * (1 - up) for k, x in h.items()}
        for k, x in t_.items():
            w[k] = w.get(k, 0.0) + up * x / total
        weights.append(w)
    wearing.follow(ob, man, wearing.blur(ob, weights, 2))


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

    wide_ways = [(k, math.exp(-((k * 360 / around / 11.0) ** 2) / 2)) for k in range(-around // 8, around // 8 + 1)]
    fall, past = form_of_the_skirt(heights, angs, rings, wide_ways, around)
    V = np.zeros((len(zs), around, 3))
    rng = np.random.default_rng(11)
    phases = rng.uniform(0, 6.28, 4)
    lay_folds(angs, phases, zs, V, past, fall, flare, tie, band, cy, heights, hem)
    girth = float(np.linalg.norm(np.diff(np.vstack([V[-1], V[-1][:1]]), axis=0), axis=1).sum())
    verts = V.reshape(-1, 3)

    faces = [
        (grid(around, j, i), grid(around, j, i + 1), grid(around, j + 1, i + 1), grid(around, j + 1, i))
        for j in range(len(zs) - 1)
        for i in range(around)
    ]
    uvs = [(i / around * round(girth / 0.5), (zs[j] - hem) / (tie - hem)) for j in range(len(zs)) for i in range(around)]
    ob = new_object(name, verts, faces, uvs)
    ob.data.materials.append(image)
    out = cloth_solver.settle(
        ob, man, [grid(around, j, i) for j in range(3) for i in range(around)], frames=45, weight=0.28, bend=1.1, stiff=20.0, quality=8
    )
    # the hem turned under: the cloth comes up again inside for two centimetres, so the edge has thickness

    turn_up_the_hem(ob, around, zs, cy, girth)
    pts = np.array([v.co for v in ob.data.vertices])
    hang_the_pavada(man, pts, tie, ob)
    ob["laid"] = 1
    bf, bow = tie_the_bow(front, bow_at, rings, tie, band, cy, name, image, man)
    print(
        f"WOMEN pavada: tied at {tie - man.floor:.2f} m, hem {100 * (hem - man.floor):.1f} cm above the floor and {girth:.2f} m round, "
        f"{int(2 * len(ob.data.polygons))} triangles; fell {100 * float(np.linalg.norm(out - verts, axis=1).max()):.1f} cm at most; a bow "
        f"of {int(2 * len(bf))} triangles"
    )
    return [ob, bow]
