"""Clothes made as cloth, for the people built by make_man.py and make_people.py.

Each garment starts as the shape the cloth would hang in (the outline of the body above it, with ease), is let fall by Blender's
cloth solver against the body, and is then given its edges, its picture and the bones it follows.

Blender space: Z up, the man faces -Y, his left is +X, metres. The body is in its rest pose (arms lowered, legs a little apart).
Nothing here needs MPFB.  docs/CHARACTERS.md says how the result is judged.
"""

import math
import os

import bmesh
import bpy
import numpy as np
from hull import convex
from lap import rises_as_he_sits
from mathutils import Vector
from poses import MOVES, smooth
from press import press_under, press_until_clear
from try_on import halves
from unseen import hidden_under
from wearing import follow, new_object


def close_inside(ob, like, height, wide, spokes=40):
    """Closes a skirt inside, at a height, with its own cloth: who looks up from her hem (she lies on the ground) sees petticoat with her
    legs in it, and
    never her innerwear. `like`: the skirt whose shape and movement it takes, whole; the faces are added to `ob`."""
    at = [like.matrix_world @ v.co for v in like.data.vertices]
    band = [i for i, q in enumerate(at) if abs(q.z - height) < 0.03]
    mid = sum((at[i] for i in band), Vector()) / len(band)
    ring = []
    for k in range(spokes):
        way = 2 * math.pi * k / spokes
        d = Vector((math.cos(way), math.sin(way), 0))
        near = max(band, key=lambda i: (at[i] - mid).normalized().dot(d) - 0.2 * abs(at[i].z - height))
        far = (at[near] - mid).dot(d)
        ring.append(
            (
                Vector((mid.x, mid.y, height)) + d * far * wide,
                {like.vertex_groups[g.group].name: g.weight for g in like.data.vertices[near].groups if g.weight > 0.001},
            )
        )
    centre = {}
    for _, w in ring:
        for bone, x in w.items():
            centre[bone] = centre.get(bone, 0.0) + x / spokes
    names = {g.name: g.index for g in ob.vertex_groups}
    for bone in centre:
        if bone not in names:
            names[bone] = ob.vertex_groups.new(name=bone).index
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    weights = bm.verts.layers.deform.verify()
    uv = bm.loops.layers.uv.active
    bm.faces.ensure_lookup_table()
    one = bm.faces[0].loops[0][uv].uv.copy() if uv else None
    back = ob.matrix_world.inverted()

    def point(q, w):
        v = bm.verts.new(back @ q)
        for bone, x in w.items():
            v[weights][names[bone]] = x
        for key in bm.verts.layers.shape.values():
            v[key] = v.co
        return v

    rim = [point(q, w) for q, w in ring]
    heart = point(Vector((mid.x, mid.y, height)), centre)
    for a, b in zip(rim, rim[1:] + rim[:1], strict=False):
        f = bm.faces.new((b, a, heart))
        f.smooth = True  # it looks down, to where one can look in
        if uv:
            for loop in f.loops:
                loop[uv].uv = one
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
    print(f"GARMENT {ob.name} is closed inside at {height:.2f} m")


def press_layers(rig, layers, deep=()):
    """Everything that is worn, given from the skin outwards. Between garments: what lies over rises as he sits (`rises_as_he_sits`), and
    in the other moves the one under it is pressed in, a few millimetres and only where it is wholly covered (`deep`: an inner, which
    may be pressed as the skin is: under a mundu nobody sees its cloth close). Then the skin is pressed in by all of them, until nothing
    comes through. A shape "Sits" that a garment already has is kept."""
    still = [m for m in MOVES if m != "sitting"]

    def has(o):
        return bool(o.data.shape_keys and "Sits" in o.data.shape_keys.key_blocks)

    for ob in layers[1:]:
        if "lifted_from" in ob and not has(ob):
            (low, ids), (up, _) = halves(ob)
            press_until_clear(low, up, rig, most=0.004, moves=still, only=hidden_under(low, up, rig))
            for i, j in enumerate(ids):
                ob.data.vertices[j].co = low.data.vertices[i].co
            ob.data.update()
            base = int(ob["lifted_from"])
            rises_as_he_sits(ob, [low], rig, points=range(base, len(ob.data.vertices)))
            bpy.data.objects.remove(low)
            bpy.data.objects.remove(up)
    for k in range(len(layers) - 2, 0, -1):
        under = layers[k]
        inner = under in deep
        for over in layers[k + 1 :]:
            if inner:
                press_under(under, over, deep=0.004, through=0.012, reach=0.03)
                press_until_clear(under, over, rig, most=0.007)  # (there is about 9 mm of room under a boxer)
            else:
                press_until_clear(under, over, rig, most=0.008, moves=still, only=hidden_under(under, over, rig))
                if "lifted_from" not in over and not has(over):
                    rises_as_he_sits(over, [under], rig)
    for over in layers[1:]:
        if over not in deep:
            press_under(layers[0], over, deep=0.010, through=0.016, reach=0.03)
    for over in layers[1:]:
        press_until_clear(layers[0], over, rig, most=0.030)


def cotton(name, ground=(0.93, 0.92, 0.88), kara=((0.07, 0.25, 0.15), (0.78, 0.62, 0.22)), size=1024, band=0.030, end=0.018):
    """Mundu cloth: off-white cotton, slightly uneven, the kara along the bottom of the picture (the hem) and down the outer end."""
    rng = np.random.default_rng(11)
    px = np.ones((size, size, 4), np.float32)
    px[..., :3] = ground
    px[..., :3] *= (0.97 + 0.04 * soft_noise(rng, size, 48) + 0.012 * rng.random((size, size)))[..., None]
    y = np.arange(size)[:, None] / size
    x = np.arange(size)[None, :] / size  # y is 0 at the bottom of the picture
    main = ((y < band) & (y > band * 0.25)) | ((x > 1 - end) & (x < 1 - end * 0.2))
    thin = ((y < band * 1.45) & (y > band * 1.2)) | ((x > 1 - end * 1.45) & (x < 1 - end * 1.2))
    px[..., :3] = np.where(main[..., None], np.array(kara[0]), px[..., :3])
    px[..., :3] = np.where(thin[..., None] & ~main[..., None], np.array(kara[1]), px[..., :3])
    return picture(name, px)


def picture(name, px):
    """A picture made here, written to a file and read back: one that lives only in memory comes out black when Blender copies it."""
    import tempfile

    size = px.shape[0]
    image = bpy.data.images.new(name, size, size, alpha=False)
    image.pixels.foreach_set(px.astype(np.float32).ravel())
    path = os.path.join(tempfile.gettempdir(), name + ".png")
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)
    return bpy.data.images.load(path)


def soft_noise(rng, size, cell):
    """Noise without edges: random values every `cell` pixels, blended between."""
    n = size // cell + 2
    g = rng.random((n, n))
    x = np.arange(size) / cell
    i = x.astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    rows = g[:, i] * (1 - f) + g[:, i + 1] * f
    return rows[i, :] * (1 - f)[:, None] + rows[i + 1, :] * f[:, None]


def rubber_and_dust(N, colour, px):
    v, u = np.mgrid[0:N, 0 : N // 2] / float(N)
    tread = v > 0.1
    along = (v - 0.1) / 0.9
    across = u / 0.5
    wave = np.abs(((along * 34 + 0.35 * np.abs(((across * 6) % 1) * 2 - 1)) % 1) - 0.5) * 2
    groove = smooth(0.25, 0.45, wave)
    worn = np.exp(-(((along - 0.14) / 0.10) ** 2 + ((across - 0.5) / 0.30) ** 2)) + np.exp(
        -(((along - 0.72) / 0.13) ** 2 + ((across - 0.5) / 0.34) ** 2)
    )
    rubber = np.array(colour)[None, None] * (0.45 + 0.55 * np.maximum(groove, 0.8 * worn))[..., None]
    dust = np.array((0.36, 0.27, 0.20))
    mix = (0.30 + 0.30 * worn + 0.25 * (1 - groove))[..., None]
    px[:, N // 2 :, :3] = np.where(tread[..., None], rubber * (1 - mix) + dust * mix, px[:, N // 2 :, :3])


def add(faces, uvs, verts, weights, pts, quads, uv, w):
    base = len(verts)
    verts.extend(pts)
    faces.extend([tuple(base + i for i in q) for q in quads])
    uvs.extend(uv if isinstance(uv, list) else [uv] * len(pts))
    weights.extend(w)


def bone(side, toe_y, y):
    return {
        side + "ToeBase": float(smooth(toe_y + 0.015, toe_y - 0.015, y)),
        side + "Foot": 1.0 - float(smooth(toe_y + 0.015, toe_y - 0.015, y)),
    }


def edge(hull, centre, y, s_):
    row = hull[np.abs(hull[:, 1] - y) < 0.03]
    return np.array([(row[:, 0].max() if s_ > 0 else row[:, 0].min()), y]) if len(row) else np.array([centre[0] + s_ * 0.04, y])


def on_foot(floor, man, xy):
    hit = man.tree.ray_cast(Vector((xy[0], xy[1], floor + 0.20)), Vector((0, 0, -1)))
    return (hit[0].z if hit[0] is not None else floor) + 0.0035


def straps_of(side, toe_y, hull, centre, floor, faces, uvs, verts, weights, UC, at_y, man, post):
    for s_ in (1, -1):  # a strap to each side of the sole
        a = edge(hull, centre, at_y, s_) - np.array([s_ * 0.004, 0])
        pts = [a + (post - a) * t for t in np.linspace(0, 1, 9)]
        hs = [on_foot(floor, man, q) for q in pts]
        hs[0] = floor
        tangent = (post - a) / np.linalg.norm(post - a)
        across = np.array([-tangent[1], tangent[0]]) * 0.0065
        strip = []
        for q, h in zip(pts, hs, strict=False):
            strip += [(q[0] + across[0], q[1] + across[1], h), (q[0] - across[0], q[1] - across[1], h)]
        quads = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(8)]
        add(faces, uvs, verts, weights, strip, quads + [q[::-1] for q in quads], UC, [bone(side, toe_y, p[1]) for p in strip])
    add(
        faces,
        uvs,
        verts,
        weights,
        [
            (post[0] + dx, post[1] + dy, z)
            for z in (floor - 0.001, on_foot(floor, man, post))
            for dx, dy in ((0.003, 0), (0, 0.003), (-0.003, 0), (0, -0.003))
        ],
        [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)],
        UC,
        [bone(side, toe_y, post[1])] * 8,
    )  # the post between the toes


def one_chappal(man, side, sole, faces, uvs, verts, weights, UT, UC, sgn):
    foot = man.co[np.array([side in m and ("Foot" in m or "Toe" in m) for m in man.main])]
    floor = foot[:, 2].min()
    low = foot[foot[:, 2] < floor + 0.035]
    hull = convex(low[:, :2])
    centre = hull.mean(0)
    hull = centre + (hull - centre) * 1.0 + (hull - centre) / np.linalg.norm(hull - centre, axis=1)[:, None] * 0.008
    toe_y = float(np.array(man.at(side + "ToeBase"))[1])
    front = hull[:, 1].min()
    back = hull[:, 1].max()
    n = len(hull)

    ring_top = [(p[0], p[1], floor - 0.0006) for p in hull]
    ring_low = [(p[0], p[1], floor - sole) for p in hull]
    mid_top = (centre[0], centre[1], floor - 0.0006)
    mid_low = (centre[0], centre[1], floor - sole)
    wide = max(1e-6, np.ptp(hull[:, 0]))
    under = [(0.51 + 0.48 * (p[0] - hull[:, 0].min()) / wide, 0.11 + 0.88 * (back - p[1]) / (back - front)) for p in [*ring_low, mid_low]]
    add(
        faces,
        uvs,
        verts,
        weights,
        [*ring_top, mid_top],
        [(i, (i + 1) % n, n) for i in range(n)],
        UT,
        [bone(side, toe_y, p[1]) for p in ring_top] + [bone(side, toe_y, centre[1])],
    )  # what the foot stands on
    add(
        faces,
        uvs,
        verts,
        weights,
        [*ring_low, mid_low],
        [((i + 1) % n, i, n) for i in range(n)],
        under,
        [bone(side, toe_y, p[1]) for p in ring_low] + [bone(side, toe_y, centre[1])],
    )  # what the road sees
    add(
        faces,
        uvs,
        verts,
        weights,
        ring_top + ring_low,
        [((i + 1) % n, i, n + i, n + (i + 1) % n) for i in range(n)],
        UC,
        [bone(side, toe_y, p[1]) for p in ring_top + ring_low],
    )  # the edge
    toes = foot[foot[:, 1] < front + 0.045]
    inner = toes[:, 0].min() if sgn > 0 else toes[:, 0].max()
    outer = toes[:, 0].max() if sgn > 0 else toes[:, 0].min()
    post = np.array([inner + 0.30 * (outer - inner), front + 0.050])
    at_y = front + 0.56 * (back - front)

    straps_of(side, toe_y, hull, centre, floor, faces, uvs, verts, weights, UC, at_y, man, post)


# ------------------------------------------------------------------------------------------------ chappals
def chappals(man, name="Shoes", sole=0.013, colour=(0.10, 0.17, 0.42), top=(0.90, 0.89, 0.84)):
    """Rubber chappals: a flat sole the shape of the foot, a post between the first two toes and a strap from it to each side."""
    # Left half of the picture: what the foot stands on. Right half: the rubber; its upper part is the tread, a sole's length of it, worn
    # pale at heel and ball where he treads. Kept small: nobody sees it but from behind a lifted heel.
    N = 512
    px = np.ones((N, N, 4), np.float32)
    px[:, : N // 2, :3] = top
    px[:, N // 2 :, :3] = colour
    UT, UC = (0.25, 0.5), (0.75, 0.04)
    rubber_and_dust(N, colour, px)
    image = picture("T_chappal", px)
    verts, faces, uvs, weights = [], [], [], []

    for side, sgn in (("Left", 1), ("Right", -1)):
        one_chappal(man, side, sole, faces, uvs, verts, weights, UT, UC, sgn)
    ob = new_object(name, verts, faces, uvs)
    mat = bpy.data.materials.new("Human_" + name)
    mat.use_nodes = True
    nd = mat.node_tree.nodes
    t = nd.new("ShaderNodeTexImage")
    t.image = image
    mat.node_tree.links.new(t.outputs[0], nd["Principled BSDF"].inputs["Base Color"])
    nd["Principled BSDF"].inputs["Roughness"].default_value = 0.6
    ob.data.materials.append(mat)
    for p in ob.data.polygons:
        p.use_smooth = False
    follow(ob, man, weights)
    print(f"GARMENT chappals: {len(verts)} points")
    return ob
