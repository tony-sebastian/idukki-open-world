"""What the younger women and the women at home wear (docs/briefs/womens-dress.md): the kameez over a churidar, with its dupatta, and the
nightie.

A gown is one cut: a close top like the blouse, which goes over into a skirt that falls from where she is widest (the kameez, open at both
sides from the hip
down) or from under her bust (the nightie). It is cut from a form drawn tight over her and over a block of the shape the skirt falls in. The
churidar is cut
close on the leg and longer than the leg: what is over lies in rings above the ankle."""

import math

import bpy
import garments
import numpy as np
import saree
import womens_wear
from mathutils import Vector
from womens_wear import close_piece, cloth_form, line, lined, smooth, stitches


def trunk_of(b):
    """Her body without arms and head, to measure round."""
    keep = [not (length or h) for length, h in zip(b.limb, b.head, strict=False)]
    faces = [tuple(p.vertices) for p in b.ob.data.polygons if all(keep[i] for i in p.vertices)]
    return womens_wear.new_object("Trunk", [tuple(q) for q in b.co], faces)


def falling(b, cy, top, hem, flare):
    """The outline of a skirt that hangs from `top`: going down it never goes in again, and opens by `flare` for every metre below her
    widest."""
    trunk = trunk_of(b)
    o = saree.Outline([trunk], cy, hem, top + 0.02, even=10)
    bpy.data.objects.remove(trunk)
    np.arange(o.ways) * 2 * math.pi / o.ways
    most = o.r[-1].copy()
    since = np.zeros(o.ways)
    for k in range(len(o.zs) - 1, -1, -1):
        grown = o.r[k] > most + 0.0004
        since = np.where(grown, 0.0, since + 0.01)
        most = np.maximum(most, o.r[k])
        o.r[k] = most + 0.004 + flare * since
    for _ in range(14):
        o.r[1:-1] = 0.25 * o.r[:-2] + 0.5 * o.r[1:-1] + 0.25 * o.r[2:]
    return o


def print_of(tailor, ground, pattern, seed):
    """The print of a cloth as a place in metres: half a metre wide and a metre high, repeated."""
    img = tailor.cloth("T_print", ground, None, pattern, seed=seed)
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)[..., :3].copy()
    bpy.data.images.remove(img)
    return lambda u, v: px[(np.mod(v, 1.0) * h).astype(int) % h, (np.mod(u / 0.5, 1.0) * w).astype(int) % w]


def churidar(tailor, b, rig, brief, colour):
    hip, ankle, _knee = b.at("LeftUpLeg"), b.at("LeftFoot"), b.at("LeftLeg")
    low, top = ankle.z + 0.012, hip.z + 0.070
    float(b.at("LeftArm").y)

    def level(c, m):
        return (
            min(top - c.z, c.z - low)
            if m.startswith(("Hips", "Spine", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot"))
            else -0.02
        )

    def sewn(P, rim):
        x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]
        return np.where((rim < 0.03) & (z < low + 0.05), stitches(rim - 0.012, x * 2 + y * 2), 1.0) * np.where(
            z < hip.z - 0.12, line(x - 0.030 - 0.10 * (z - ankle.z), dark=0.86), 1.0
        )

    form, _ = cloth_form(b, low - 0.03, top + 0.03, cell=0.0075, off=0.0046, pulls=12, over=[brief])
    ob = close_piece(tailor, b, form, "Clothes", "Churidar", colour, level, sewn, band=0.006, size=(1024, 1024))
    bpy.data.objects.remove(form)
    me = ob.data
    W = ob.matrix_world
    inv = W.inverted()
    for v in me.vertices:  # the spare length, gathered in rings
        q = W @ v.co
        up = q.z - low
        if 0 < up < 0.17:
            side = 1 if q.x > 0 else -1
            out = Vector((q.x - side * ankle.x, q.y - ankle.y, 0))
            much = float(smooth(0.17, 0.10, up)) * float(smooth(0.0, 0.012, up))
            ring = math.sin(up / 0.0245 * 2 * math.pi + 0.9 * math.sin(math.atan2(out.y, out.x) + side))
            v.co = inv @ (q + out.normalized() * much * (0.0045 + 0.0042 * ring))
    me.update()
    garments.press_under(b.ob, ob)
    garments.press_until_clear(brief, ob, rig, most=0.003)
    garments.press_until_clear(b.ob, ob, rig, most=0.012)
    return ob


def as_it_goes(under, points, man, near=6):
    """The weights of the garment under it at each of these points: a kameez goes as the legs of the churidar go, or its lap would lie in
    her thighs when she sits."""
    from mathutils import kdtree

    names = {g.index: g.name.replace("mixamorig:", "") for g in under.vertex_groups}
    W = under.matrix_world
    tree = kdtree.KDTree(len(under.data.vertices))
    own = []
    said = []
    for v in under.data.vertices:
        tree.insert(W @ v.co, v.index)
        own.append({names[g.group]: g.weight for g in v.groups if names[g.group] in man.moved})
    tree.balance()
    for q in points:
        found = tree.find_n(Vector(q), near)
        share = [1 / max(d, 0.004) for _, _, d in found]
        w = {}
        for (_, i, _), h in zip(found, share, strict=False):
            for bone, x in own[i].items():
                w[bone] = w.get(bone, 0.0) + x * h / sum(share)
        said.append(w)
    return said


def gown(tailor, b, man, rig, under, cloth, home=False, second=None):
    """under: what she has on already, from her skin outwards. home: the nightie; otherwise the kameez."""
    ground, border, pattern = cloth
    edge = (border or [(0, 0, tuple(0.8 * c for c in ground))])[0][2]
    S, E = b.at("LeftArm"), b.at("LeftForeArm")
    floor, mid = float(b.co[:, 2].min()), float(S.y)
    trunk = b.co[~b.limb & ~b.head]
    breast = trunk[
        (np.abs(np.abs(trunk[:, 0]) - 0.085) < 0.04) & (trunk[:, 2] > b.waist + 0.08) & (trunk[:, 2] < S.z - 0.03) & (trunk[:, 1] < S.y)
    ]
    tip = breast[np.argmin(breast[:, 1])]
    apex, apex_x = float(tip[2]), abs(float(tip[0]))
    bust, cup = apex - 0.078, apex + 0.062
    hem = floor + (0.075 if home else 0.0) if home else b.knee - 0.045
    top, half = S.z + 0.030, (0.34 if home else 0.33) * S.x
    front_low, back_low = cup + (0.020 if home else 0.010), S.z - 0.045
    hip = b.at("LeftUpLeg").z
    ways = [(Vector((s_ * S.x, S.y, S.z)), Vector((s_ * (E.x - S.x), E.y - S.y, E.z - S.z))) for s_ in (1, -1)]
    long_ = ways[0][1].length * (0.80 if home else 0.92)
    origins, dirs = [w[0] for w in ways], [w[1].normalized() for w in ways]
    cy = float(np.mean(trunk[(trunk[:, 2] > hip - 0.02) & (trunk[:, 2] < hip + 0.1), 1]))

    def along(c):
        return (Vector(c) - origins[0 if c[0] > 0 else 1]).dot(dirs[0 if c[0] > 0 else 1])

    def level(c, m):
        if m == "Head":
            return -0.02
        if abs(c.x) > S.x and c.z > b.waist and along(c) > 0.02 and (("Arm" in m and "Shoulder" not in m) or "Hand" in m):
            return long_ - along(c)
        deep = top - (front_low if c.y < mid else back_low)
        down = max(0.0, top - c.z) / deep
        open_ = ((abs(c.x) / half) ** 2.5 + down**2.5) ** 0.4 - 1.0
        v = min(c.z - hem, open_ * half, S.z + 0.075 - c.z)
        if not home and c.z < hip - 0.02:
            deg = abs(math.degrees(math.atan2(c.x, -(c.y - cy))))
            v = min(v, (abs(deg - 90) - 0.5 - 7.0 * (hip - 0.02 - c.z) / (hip - hem)) * 0.003)  # open at both sides from the hip down
        return v

    figured = print_of(tailor, ground, pattern, seed=11 if home else 5)
    o0, d0 = np.array(origins[0]), np.array(dirs[0])

    def on_sleeve(P):
        x = np.abs(P[..., 0])
        down = (x - o0[0]) * d0[0] + (P[..., 1] - o0[1]) * d0[1] + (P[..., 2] - o0[2]) * d0[2]
        aside = (x - o0[0] - down * d0[0]) ** 2 + (P[..., 1] - o0[1] - down * d0[1]) ** 2 + (P[..., 2] - o0[2] - down * d0[2]) ** 2
        return down, (down > 0.0) & (x > 0.8 * S.x) & (aside < (0.072 - 0.05 * np.clip(down, 0, 0.3)) ** 2)

    def dyed(P, rim):
        down, sleeve = on_sleeve(P)
        round_ = np.arctan2(P[..., 0], -(P[..., 1] - cy))
        a = np.where(sleeve[..., None], figured(P[..., 1] * 1.6 + P[..., 2] * 0.35 + 3.3, down), figured(round_ / (2 * math.pi), P[..., 2]))
        e = np.array(edge, np.float32)
        a = np.where(((~sleeve) & (P[..., 2] < hem + (0.030 if home else 0.045)))[..., None], e, a)
        a = np.where((sleeve & (down > long_ - 0.022))[..., None], e, a)
        return np.where(((rim < 0.009) & (P[..., 2] > cup - 0.05) & ~sleeve)[..., None], e, a)

    def sewn(P, rim):
        X, x, y, z = P[..., 0], np.abs(P[..., 0]), P[..., 1], P[..., 2]
        front = y < mid
        round_ = np.arctan2(X, -(y - mid)) * 0.14
        down, sleeve = on_sleeve(P)
        body = ~sleeve
        t = (
            np.where(rim < 0.0030, 0.90, 1.0)
            * stitches(rim - 0.0085, round_ + z)
            * np.where(body, stitches(z - (hem + (0.030 if home else 0.045)), round_), 1.0)
        )
        if home:
            t = (
                t
                * np.where(body, line(z - (bust + 0.004), wide=0.0016, dark=0.74), 1.0)
                * np.where(body & front & (z > bust), line(X - 0.010, dark=0.76) * line(X + 0.010, dark=0.76), 1.0)
            )  # the yoke, and the button band on it
        else:
            t = (
                t
                * np.where(body & front & (z < apex - 0.016) & (z > b.waist - 0.03), line(x - apex_x + 0.06 * (apex - z)), 1.0)
                * np.where(body & front & (x > apex_x + 0.018), line(z - (apex - 0.010) + 0.35 * (x - apex_x)), 1.0)
            )
        if home:
            for h in np.arange(bust + 0.02, front_low - 0.01, 0.036):
                t = t * np.where(body & front & (np.hypot(X, z - h) < 0.0052), 0.62, 1.0)
        return (
            t
            * np.where(body & (z < S.z - 0.075), line(y - (cy if False else mid - 0.004), dark=0.88) * (z > b.waist) + (z <= b.waist), 1.0)
            * np.where(x > 0.72 * S.x, np.where(z > b.waist, line(down - 0.004, dark=0.78), 1.0), 1.0)
        )

    fall = falling(b, cy, (bust + 0.010) if home else (b.waist + 0.01), hem - 0.03, 0.10 if home else 0.075)
    block = saree.solid(fall, hem - 0.028, fall.zs[-1] - 0.02)
    shape = bpy.data.objects.new("Shape", b.ob.data.copy())
    shape.matrix_world = b.ob.matrix_world
    bpy.context.collection.objects.link(shape)
    if shape.data.shape_keys:
        shape.shape_key_clear()
    form, bm, _ = saree.tight_form(
        [shape, block, *list(under)], hem - 0.02, S.z + 0.12, E.x + 0.01, b.waist, off=0.0058, cell=0.0085, pulls=26 if not home else 14
    )
    bm.to_mesh(form.data)
    bm.free()
    ob = close_piece(
        tailor, b, form, "Clothes", "Gown", ground, level, sewn, band=0.006, size=(2048, 2048), arms=(origins, dirs, long_), dyed=dyed
    )
    [bpy.data.objects.remove(o) for o in (form, block, shape)]
    womens_wear.neck_on_her(ob, b, cup - 0.03, S)
    # Soft folds in the skirt, growing to the hem.
    W = ob.matrix_world
    inv = W.inverted()
    ob.data.update()
    begins = bust if home else hip - 0.03
    rng = np.random.default_rng(3)
    ph = rng.uniform(0, 6.28, 3)
    new = []
    for v in ob.data.vertices:
        q = W @ v.co
        f = float(smooth(begins, hem, q.z))
        a = math.atan2(q.x, -(q.y - cy))
        amp = (0.020 if home else 0.011) * f
        w = amp * (0.6 * math.sin((9 if home else 7) * a + ph[0] + math.sin(2 * a + ph[1])) + 0.4 * math.sin(14 * a + ph[2]) + 0.35)
        w = max(w, 0.0)
        r = max(math.hypot(q.x, q.y - cy), 0.05)
        new.append(
            inv @ Vector((q.x * (1 + w / r), cy + (q.y - cy) * (1 + w / r), q.z)) if q.z < begins and abs(q.x) < 0.45 else v.co.copy()
        )
    for v, c in zip(ob.data.vertices, new, strict=False):
        v.co = c
    # Above her hip it goes as her skin goes; below, as a skirt.
    pts = np.array([W @ v.co for v in ob.data.vertices])
    names = {g.index: g.name.replace("mixamorig:", "") for g in ob.vertex_groups}
    own = [{names[g.group]: g.weight for g in v.groups if names[g.group] in man.moved} for v in ob.data.vertices]
    hangs = garments.mundu_weights(man, pts, b.waist) if home else as_it_goes(under[-1], pts, man)
    seat = hip - 0.02
    weights = []
    for q, h, t in zip(pts, hangs, own, strict=False):
        up = float(smooth(seat - 0.12, seat + 0.03, q[2]))
        w = {}
        for part, share in ((h, 1 - up), (t, up)):
            total = sum(part.values()) or 1.0
            for bone, x in part.items():
                w[bone] = w.get(bone, 0.0) + share * x / total
        weights.append(w)
    ob.vertex_groups.clear()
    [ob.modifiers.remove(m) for m in list(ob.modifiers)]
    garments.follow(ob, man, garments.blur(ob, weights, 5 if home else 9))
    ob["laid"] = 1
    for i in range(len(under) - 1, -1, -1):
        garments.press_until_clear(
            under[i], ob, rig, most=0.005 if i else 0.004
        )  # (little: a lined piece pressed deep crumples, and comes out beside where it was pressed)
    garments.press_under(b.ob, ob, deep=0.006, through=0.010)
    garments.press_until_clear(b.ob, ob, rig, most=0.030)
    lined(ob)
    print(f"WOMEN {'nightie' if home else 'kameez'}: hem {hem - floor:.2f} m, sleeves {long_:.2f} m, {len(ob.data.polygons)} faces")
    return ob


def off_her(ob, over, mid, top, room=0.006):
    """Between its own points the shawl is flat, and her breast is round: wherever a point of the gown comes nearer to it than room, the
    face over it is raised."""
    from mathutils.bvhtree import BVHTree

    raised = 0
    for _ in range(4):
        me = ob.data
        tree = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
        up, again = {}, 0
        for v in over.data.vertices:
            c = over.matrix_world @ v.co
            if c.z > top - 0.002:
                continue
            way = -1.0 if c.y < mid else 1.0
            hit, _n, face, _d = tree.ray_cast(Vector((c.x, mid + way * 0.6, c.z)), Vector((0, -way, 0)), 0.6)
            if hit is None or (hit.y - mid) * way < 0:
                continue
            short = room - (hit.y - c.y) * way
            if short <= 0.0002:
                continue
            again += 1
            for i in me.polygons[face].vertices:
                up[i] = way * max(short, abs(up.get(i, 0.0)))
        for i, d in up.items():
            me.vertices[i].co.y += d
        raised += again
        if not again:
            break
    return raised


def dupatta(tailor, b, man, over, colour, edge):
    """The long shawl of the churidar, folded lengthwise and laid over her left shoulder: it lies on the shoulder and from there hangs
    straight down by its weight,
    in front from her breast to her hip, behind from her shoulder blade to below the seat."""
    from mathutils.bvhtree import BVHTree

    S = b.at("LeftArm")
    mx, hand, mid = S.x * 0.66, 0.050, float(S.y)
    points, faces = [], []
    for o in (b.ob, over):
        n = len(points)
        points += [o.matrix_world @ v.co for v in o.data.vertices]
        faces += [tuple(i + n for i in p.vertices) for p in o.data.polygons]
    tree = BVHTree.FromPolygons(points, faces)
    front_end, back_end = b.at("LeftUpLeg").z - 0.02, b.at("LeftUpLeg").z - 0.16
    up_f, up_b = S.z - 0.005, S.z - 0.005
    folds, per = 5, 7

    def line_at(x, slope):
        """Points from the front end up, over the shoulder and down to the end behind, with the way out at each."""

        def side(way, low, high):
            out, last = [], None
            for z in np.arange(high, low - 0.001, -0.022):
                u = high - z
                at = x + slope * u * (1.0 if way < 0 else 0.55)
                hit = tree.ray_cast(Vector((at, mid + way * 0.6, z)), Vector((0, -way, 0)), 0.75)[0]
                y = hit.y if hit is not None else (last if last is not None else mid + way * 0.05)
                if last is not None:
                    y = min(y, last + 0.0018) if way < 0 else max(y, last - 0.0018)  # it hangs: it goes back in towards her only a little
                last = y
                out.append((np.array([at, y, z]), np.array([0.0, way, 0.0])))
            return out

        front, back = side(-1, front_end, up_f), side(1, back_end, up_b)
        y0, y1 = front[0][0][1], back[0][0][1]
        ridge = []
        for t in np.linspace(0, 1, 9)[1:-1]:
            y = y0 + (y1 - y0) * t
            hit = tree.ray_cast(Vector((x, y, man.neck + 0.09)), Vector((0, 0, -1)), 0.4)[0]
            z = hit.z if hit is not None else up_f
            a = math.pi * t
            ridge.append((np.array([x, y, max(z, up_f)]), np.array([0.0, -math.cos(a), math.sin(a)])))
        return front[::-1] + ridge + back

    rows, uvs = [], []
    for k in range(folds * per + 1):
        s = k / (folds * per)
        q = (s * folds) % 1.0 if k < folds * per else 1.0
        rise = float(smooth(0, 1, q / 0.8 if q < 0.8 else (1 - q) / 0.2))
        x = mx + hand - 2 * hand * s
        path = line_at(x, 0.10 * (1 - s) + 0.05)
        pts, tx, gone = [], [], 0.0
        total = sum(float(np.linalg.norm(path[i + 1][0] - path[i][0])) for i in range(len(path) - 1))
        for i, (p, n) in enumerate(path):
            if i:
                gone += float(np.linalg.norm(p - path[i - 1][0]))
            pts.append(tuple(p + n * (0.0085 + 0.0055 * rise)))
            tx.append((s, min(gone, total - gone)))
        rows.append(pts)
        uvs.append(tx)
    for _ in range(2):
        rows = (
            [rows[0]]
            + [
                [
                    tuple(np.array(rows[k - 1][i]) * 0.2 + np.array(rows[k][i]) * 0.6 + np.array(rows[k + 1][i]) * 0.2)
                    for i in range(len(rows[k]))
                ]
                for k in range(1, len(rows) - 1)
            ]
            + [rows[-1]]
        )
    for row in rows:  # evened, it is laid clear of her once more
        for i, p in enumerate(row):
            if p[2] > up_f - 0.001:
                continue
            way = -1 if p[1] < mid else 1
            hit = tree.ray_cast(Vector((p[0], mid + way * 0.6, p[2])), Vector((0, -way, 0)), 0.75)[0]
            if hit is not None and (p[1] - hit.y) * way < 0.0085:
                row[i] = (p[0], hit.y + way * 0.0085, p[2])
    ob = saree.sheet(
        rows, uvs, "Clothes", tailor.material("M_Dupatta", tailor.cloth("T_dupatta", colour, [(0.0, 0.035, edge), (0.045, 0.006, edge)]))
    )
    front = [q for q in ob.data.polygons if q.center.y < mid and q.center.z < up_f - 0.05]
    if sum(q.normal.y * q.area for q in front) > 0:
        # its outer side looks away from her: Blender lights both sides alike, the game does not, and it was dark there
        ob.data.flip_normals()
    print(f"WOMEN dupatta raised over {int(off_her(ob, over, mid, up_f))} points of the gown")
    pts = np.array([v.co for v in ob.data.vertices])
    garments.follow(ob, man, garments.blur(ob, garments.skin_weights(man, pts, womens_wear.TORSO), 3))
    ob["laid"] = 1
    print(f"WOMEN dupatta: {len(ob.data.polygons)} faces")
    return ob
