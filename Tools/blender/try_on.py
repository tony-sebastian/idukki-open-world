"""The see-through test: what comes through what, by numbers and by pictures."""

import json
import math
import os
from pathlib import Path

import bmesh
import bpy
import numpy as np
from cloth_sides import between, hands, inside, middle, open_edge, outer, own_place, pressed
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from poses import MOVES, P, aim, rest, sit


def halves(ob):
    """A cloth folded over itself (a mundu folded up) as two: the half that hangs, and the half lifted over it. Each knows its points'
    numbers in the whole."""
    base = int(ob["lifted_from"])
    two = []
    for name, wanted in (("hanging half", lambda i: i < base), ("lifted half", lambda i: i >= base)):
        part = ob.copy()
        part.data = ob.data.copy()
        part.name = ob.name + " " + name
        bpy.context.scene.collection.objects.link(part)
        del part["lifted_from"]
        bm = bmesh.new()
        bm.from_mesh(part.data)
        tag = bm.verts.layers.int.new("whole")
        bm.verts.ensure_lookup_table()
        for v in bm.verts:
            v[tag] = v.index
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not wanted(v.index)], context="VERTS")
        bm.verts.ensure_lookup_table()
        part_of = [v[tag] for v in bm.verts]
        bm.to_mesh(part.data)
        bm.free()
        two.append((part, part_of))
    return two


class Tally:
    """How often, and how deep, one garment is come through in one move."""

    def __init__(self, say, move, name):
        self.say, self.move, self.name = say, move, name
        self.n = 0
        self.deep = 0.0

    def add(self, q, d, how):
        self.n += 1
        self.deep = max(self.deep, d)
        if os.environ.get("IDUKKI_THROUGH") and (self.n % 8 == 1 or os.environ["IDUKKI_THROUGH"] == "all"):
            self.say(f"  through: {self.move}, {self.name}, {how} at ({q.x:.3f}, {q.y:.3f}, {q.z:.3f}), {1000 * d:.1f} mm")


def point_under(q, tree, way, hers, beyond, least, verts, home, f0, v0, palm, touched, name, move, tally, below):
    loc, no, f, dist = tree.find_nearest(q, 0.05)
    if loc is None or way is None:
        return  # (nothing near; or a point of its lining, which is not seen)
    if not hers and dist > 0.003 and beyond(loc):
        return
    if way.dot(no) < -0.2:
        return  # the cloth's own inner side, which faces her: what is seen is its outer side
    d = (q - loc).dot(no)
    if not hers and d < 0 and dist > 0.0008 and abs((q - loc).normalized().dot(no)) < 0.5:
        return  # past the edge of an open piece: beside it, not under it
    if hers and d < least and dist >= least:
        d = -dist if inside(tree, q) else dist
    if d >= least or tree.ray_cast(loc + no * 0.0008, no, 0.03)[0] is not None:
        # (under a fold of what is below, the crease of her hip as she sits: nobody can see in there, and no cloth
        # could lie anywhere else)
        return
    if hers and d < 0 and pressed(tree, verts, home, q, f0, v0):
        return
    if hers and palm[f0[f][0]]:
        touched[(name, move)] = max(touched.get((name, move), 0.0), -d)
        return
    tally.add(q, -d, "under " + below)


def point_standing_out(no, hers, palm, at, cloth, q, tree, tally, below):
    if no is None or (hers and palm[at]):
        return
    hit, cn, _, far = cloth.ray_cast(q - no * 0.0002, -no, 0.012)
    if hit is None or abs(cn.dot(no)) < 0.4 or tree.ray_cast(q + no * 0.0008, no, 0.03)[0] is not None:
        return
    if hers and not inside(tree, (q + hit) / 2):
        # (between a point that stands out and the cloth under it there is flesh; if there is none, the point only
        # faces the wrong way, in a fold)
        return
    tally.add(q, far, below + " standing out through it")


def look_through(rig, aims, move, body, layers, found, say, places, gaps, least, f0, v0, palm, touched):
    rest(rig)
    for bone, child, to in aims:
        aim(rig, P + bone, P + child, to)
    sit(rig, float(move == "sitting"))
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()

    def shape(ob, dg=dg):
        ev = ob.evaluated_get(dg)
        W = ob.matrix_world
        R = W.to_3x3().normalized()
        v = [W @ v.co for v in ev.data.vertices]
        f = outer(ob, ev.data)
        shown = {i for g in f for i in g}
        return (
            v,
            BVHTree.FromPolygons(v, f),
            [R @ v.normal if v.index in shown else None for v in ev.data.vertices],
            open_edge(ev.data, v),
        )

    under = [("her body", [shape(body)])]
    for name, obs in layers:
        mine = [shape(o) for o in obs]
        tally = Tally(say, move, name)
        for below, shapes in under:
            for verts, tree, normals, beyond in shapes:
                hers = below == "her body"
                for (pts, cloth, faces, _), place, o in zip(mine, places[name], obs, strict=False):
                    sets = gaps[o.name]
                    ways = [None if any(faces[i] is None for i in k) else sum((faces[i] for i in k), Vector()).normalized() for k in sets]
                    for q, home, way in zip(pts + middle(pts, sets), place, faces + ways, strict=False):
                        point_under(q, tree, way, hers, beyond, least, verts, home, f0, v0, palm, touched, name, move, tally, below)
                    for at, (q, no) in enumerate(zip(verts, normals, strict=False)):
                        point_standing_out(no, hers, palm, at, cloth, q, tree, tally, below)
        found[(name, move)] = (tally.n, tally.deep)
        under.append((name, mine))


def through(rig, body, layers, least=0.0005, say=print):
    """Where does anything come through what is worn over it? `layers`: (name, objects) from her skin outwards; every layer is
    looked at against her body and against every layer under it, in every one of MOVES, both ways: points of the cloth that lie
    under the surface they should cover (or nearer than `least` over it), and points of that surface that stand out through the
    cloth between the cloth's own points. Returns {(layer, move): (points through, deepest)}."""

    made = []
    split = []  # a garment folded over itself is two layers: its own fold must not sink into it
    for name, obs in layers:
        folded = [o for o in obs if "lifted_from" in o]
        if not folded:
            split.append((name, obs))
            continue
        low, up = zip(*[[h[0] for h in halves(o)] for o in folded], strict=False)
        made += low + up
        split += [(name, [o for o in obs if o not in folded] + list(low)), (name + "'s lifted half", list(up))]
    layers = split
    found = {}
    touched = {}
    palm = hands(body)
    rest(rig)
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    ev = body.evaluated_get(dg).data
    v0 = [body.matrix_world @ v.co for v in ev.vertices]
    f0 = [tuple(p.vertices) for p in ev.polygons]
    t0 = BVHTree.FromPolygons(v0, f0)
    gaps = {o.name: between(o.data) for _, obs in layers for o in obs}
    places = {}
    for name, obs in layers:
        places[name] = []
        for o in obs:
            at = [o.matrix_world @ v.co for v in o.evaluated_get(dg).data.vertices]
            places[name].append([own_place(t0, f0, v0, q) for q in at + middle(at, gaps[o.name])])
    for move, aims in MOVES.items():
        look_through(rig, aims, move, body, layers, found, say, places, gaps, least, f0, v0, palm, touched)
    rest(rig)
    sit(rig, 0.0)
    worst = {}
    [bpy.data.objects.remove(o) for o in made]
    for (name, move), (n, deep) in found.items():
        if n:
            worst.setdefault(name, []).append(f"{move} {int(n)} ({1000 * deep:.0f} mm)")
    for name, _ in layers:
        say(
            "GARMENT through: {}: {}".format(
                name, "; ".join(worst[name]) if name in worst else f"nothing comes through it, in any of {len(MOVES)} moves"
            )
        )
    for (name, move), deep in touched.items():
        say(
            f"GARMENT through: her hand goes {1000 * deep:.0f} mm into the {name}, {move} (a matter of how the arm is held, not of the "
            "cloth)"
        )
    return found


def flat_render(scene, size):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 1
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 0
    scene.cycles.filter_width = 0.01
    scene.view_settings.view_transform = "Raw"
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.image_settings.file_format = "PNG"


def flat_colours(folder, layers):
    tints = [
        (0.51, 0.35, 0.24),
        (0.95, 0.95, 0.95),
        (0.05, 0.05, 0.05),
        (0.90, 0.16, 0.16),
        (0.24, 0.43, 0.90),
        (0.98, 0.63, 0.16),
        (0.24, 0.86, 0.30),
        (0.60, 0.20, 0.80),
    ]
    table = {"air": (0.5, 0.5, 0.5)}
    os.makedirs(folder, exist_ok=True)
    was = {}
    for (name, obs), tint in zip(layers, tints, strict=False):
        table[name] = tint
        m = bpy.data.materials.new("Flat " + name)
        m.use_nodes = True
        nodes = m.node_tree
        nodes.nodes.clear()
        glow, end = nodes.nodes.new("ShaderNodeEmission"), nodes.nodes.new("ShaderNodeOutputMaterial")
        glow.inputs[0].default_value = (*tint, 1)
        nodes.links.new(glow.outputs[0], end.inputs[0])
        for o in obs:
            was[o] = [x.material for x in o.material_slots]
            [setattr(x, "material", m) for x in o.material_slots]
    return table, was


def layers_pictures(rig, layers, folder, size=(300, 560), high=0.80, span=1.75):
    """Everything she wears in a flat colour of its own, from eight sides in every one of MOVES: what `Tools/dev/layers_islands.py` reads.
    through() counts points and
    can be led astray by skin that has folded over itself; a picture cannot. `layers`: (name, objects), her body first."""

    table, was = flat_colours(folder, layers)
    Path(os.path.join(folder, "layers.json")).write_text(
        json.dumps({k: [round(255 * c) for c in v] for k, v in table.items()}), encoding="utf-8"
    )
    scene = bpy.context.scene
    hidden = [o for o in scene.objects if o.type == "MESH" and o not in was and not o.hide_render]
    [setattr(o, "hide_render", True) for o in hidden]
    w = bpy.data.worlds.new("flat")
    w.color = (0.5, 0.5, 0.5)
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.5, 0.5, 1)
    old_world, scene.world = scene.world, w
    cam = bpy.data.objects.new("flat", bpy.data.cameras.new("flat"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = span
    flat_render(scene, size)
    for move, aims in MOVES.items():
        rest(rig)
        for bone, child, to in aims:
            aim(rig, P + bone, P + child, to)
        sit(rig, float(move == "sitting"))
        for k in range(8):
            turn = k * math.pi / 4
            tilt = -0.12 if k % 2 else 0.12
            cam.location = (math.sin(turn) * 6 * math.cos(tilt), -math.cos(turn) * 6 * math.cos(tilt), high + 6 * math.sin(tilt))
            cam.rotation_euler = (math.pi / 2 - tilt, 0, turn)
            scene.render.filepath = os.path.join(folder, f"layer_{move.replace(',', '').replace(' ', '_')}_{int(k)}.png")
            bpy.ops.render.render(write_still=True)
    rest(rig)
    sit(rig, 0.0)
    scene.world = old_world
    bpy.data.objects.remove(cam)
    scene.cycles.max_bounces = 12
    scene.cycles.filter_width = 1.5
    scene.view_settings.view_transform = "Standard"
    [setattr(o, "hide_render", False) for o in hidden]
    for o, old in was.items():
        [setattr(x, "material", m) for x, m in zip(o.material_slots, old, strict=False)]


def bare(man, hidden):
    """Removes skin that clothes cover for good: `hidden(point, bone)` says which. Skin left under cloth pokes through it the moment he
    moves."""
    gone = np.array([bool(hidden(p, m)) for p, m in zip(man.co, man.main, strict=False)])
    bm = bmesh.new()
    bm.from_mesh(man.body.data)
    bm.verts.ensure_lookup_table()
    born = bm.verts.layers.int["born"]
    faces = [f for f in bm.faces if all(gone[v[born]] for v in f.verts)]
    n = len(bm.faces)
    bmesh.ops.delete(bm, geom=faces, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(man.body.data)
    bm.free()
    man.body.data.update()
    print(f"GARMENT skin: {len(faces)} of {n} faces are under cloth and removed")


def part(man, name, belongs):
    """Takes the skin for which `belongs(point, bone)` holds out of the body into a part of its own, bound like the body."""
    body = man.body
    take = np.array([bool(belongs(p, m)) for p, m in zip(man.co, man.main, strict=False)])

    def keep(me, wanted):
        bm = bmesh.new()
        bm.from_mesh(me)
        born = bm.verts.layers.int["born"]
        gone = [f for f in bm.faces if all(take[v[born]] for v in f.verts) != wanted]
        bmesh.ops.delete(bm, geom=gone, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me)
        bm.free()
        me.update()

    made = body.copy()
    made.data = body.data.copy()
    made.name = name
    bpy.context.scene.collection.objects.link(made)
    keep(made.data, True)
    keep(body.data, False)
    print(f"GARMENT {name}: {len(made.data.vertices)} points of the skin are a part of their own")
    return made
