"""The long shawl of the churidar."""

import math

import cloth_pictures
import numpy as np
import saree_pleats
import wearing
import womens_wear
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from poses import smooth


def off_her(ob, over, mid, top, room=0.006):
    """Between its own points the shawl is flat, and her breast is round: wherever a point of the gown comes nearer to it than room, the
    face over it is raised."""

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


def line_at(back_end, front_end, man, mid, tree, up_b, up_f, x, slope):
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


def pleats(back_end, front_end, man, mid, tree, up_b, up_f, folds, per, mx, hand):
    rows, uvs = [], []
    for k in range(folds * per + 1):
        s = k / (folds * per)
        q = (s * folds) % 1.0 if k < folds * per else 1.0
        rise = float(smooth(0, 1, q / 0.8 if q < 0.8 else (1 - q) / 0.2))
        x = mx + hand - 2 * hand * s
        path = line_at(back_end, front_end, man, mid, tree, up_b, up_f, x, 0.10 * (1 - s) + 0.05)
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
    return rows, uvs


def dupatta(b, man, over, colour, edge):
    """The long shawl of the churidar, folded lengthwise and laid over her left shoulder: it lies on the shoulder and from there hangs
    straight down by its weight,
    in front from her breast to her hip, behind from her shoulder blade to below the seat."""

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

    rows, uvs = pleats(back_end, front_end, man, mid, tree, up_b, up_f, folds, per, mx, hand)
    for row in rows:  # evened, it is laid clear of her once more
        for i, p in enumerate(row):
            if p[2] > up_f - 0.001:
                continue
            way = -1 if p[1] < mid else 1
            hit = tree.ray_cast(Vector((p[0], mid + way * 0.6, p[2])), Vector((0, -way, 0)), 0.75)[0]
            if hit is not None and (p[1] - hit.y) * way < 0.0085:
                row[i] = (p[0], hit.y + way * 0.0085, p[2])
    ob = saree_pleats.sheet(
        rows,
        uvs,
        "Clothes",
        cloth_pictures.material("M_Dupatta", cloth_pictures.cloth("T_dupatta", colour, [(0.0, 0.035, edge), (0.045, 0.006, edge)])),
    )
    front = [q for q in ob.data.polygons if q.center.y < mid and q.center.z < up_f - 0.05]
    if sum(q.normal.y * q.area for q in front) > 0:
        # its outer side looks away from her: Blender lights both sides alike, the game does not, and it was dark there
        ob.data.flip_normals()
    print(f"WOMEN dupatta raised over {int(off_her(ob, over, mid, up_f))} points of the gown")
    pts = np.array([v.co for v in ob.data.vertices])
    wearing.follow(ob, man, wearing.blur(ob, wearing.skin_weights(man, pts, womens_wear.TORSO), 3))
    ob["laid"] = 1
    print(f"WOMEN dupatta: {len(ob.data.polygons)} faces")
    return ob
