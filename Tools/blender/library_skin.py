"""The skin of the library's people: its regions, pictures and face shapes."""

import json
import os
import shutil
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from library import OUT, WORK, P


def area(me, isle):
    return sum(me.polygons[i].area for i in isle)


def main(groups, v):
    w = max(v.groups, key=lambda g: g.weight, default=None)
    return groups[w.group] if w else ""


def palms_of(rig):
    palm = {}
    for side, sx in (("Left", 1.0), ("Right", -1.0)):
        b = rig.data.bones
        h = b[P + side + "Hand"].head_local
        n = (
            (b[P + side + "HandMiddle1"].head_local - h)
            .cross(b[P + side + "HandIndex1"].head_local - b[P + side + "HandPinky1"].head_local)
            .normalized()
        )
        palm[side] = n if n.dot(Vector((-sx, 0, -1))) > 0 else -n
    return palm


def islands_of(bm, slot, layer):
    seen = {}
    islands = []
    for f in bm.faces:
        if f.index in seen or slot[f.material_index] != "head":
            continue
        stack = [f]
        seen[f.index] = len(islands)
        isle = []
        while stack:
            a = stack.pop()
            isle.append(a.index)
            for loop in a.loops:
                for o in loop.edge.link_loops:
                    c = o.face
                    if c.index in seen or slot[c.material_index] != "head":
                        continue
                    # joined in the picture only if both ends of the shared edge have the same place there
                    here = {tuple(round(x, 4) for x in k[layer].uv) for k in a.loops if k.vert in loop.edge.verts}
                    there = {tuple(round(x, 4) for x in k[layer].uv) for k in c.loops if k.vert in loop.edge.verts}
                    if here == there:
                        seen[c.index] = len(islands)
                        stack.append(c)
        islands.append(isle)
    return islands, seen


def regions(rig, body):
    """Which triangles of his skin pictures are palm, sole, eye and the inside of the mouth: skin_tone.py paints by these."""
    me = body.data
    uv = me.uv_layers.active.data
    groups = {g.index: g.name for g in body.vertex_groups}
    slot = {i: ("head" if "head" in s.material.name.lower() else "body") for i, s in enumerate(body.material_slots)}

    bone = [main(groups, v) for v in me.vertices]
    out = {"body": {"all": [], "palm": [], "sole": []}, "head": {"all": [], "eye": [], "inner": []}}
    palm = palms_of(rig)
    # Islands of the head's picture: the big one is face and scalp, the one the eye bones hold is the eye, the rest is inside the mouth.
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    layer = bm.loops.layers.uv.active
    islands, seen = islands_of(bm, slot, layer)
    bm.free()

    biggest = max(range(len(islands)), key=lambda i: area(me, islands[i]))
    kind = {}
    for i, isle in enumerate(islands):
        eyes = sum(1 for f in isle for v in me.polygons[f].vertices if bone[v] in (P + "LeftEye", P + "RightEye"))
        total = sum(len(me.polygons[f].vertices) for f in isle)
        kind[i] = "skin" if i == biggest else "eye" if eyes > 0.5 * total else "inner"
    print("MAN head islands:", {k: sum(1 for v in kind.values() if v == k) for k in ("skin", "eye", "inner")})
    for p in me.polygons:
        part = slot[p.material_index]
        corners = [tuple(uv[loop].uv) for loop in p.loop_indices]
        tris = [[corners[0], corners[i], corners[i + 1]] for i in range(1, len(corners) - 1)]
        out[part]["all"] += tris
        if part == "head":
            k = kind[seen[p.index]]
            if k != "skin":
                out["head"][k] += tris
            continue
        names_ = [bone[v] for v in p.vertices]
        for side in ("Left", "Right"):
            if all(n.startswith(P + side + "Hand") for n in names_) and p.normal.dot(palm[side]) > 0.25:
                out["body"]["palm"] += tris
            if all(n in (P + side + "Foot", P + side + "ToeBase") for n in names_) and p.normal.z < -0.45:
                out["body"]["sole"] += tris
    out["body"]["trunks_below"] = 0.17  # the trunks lie in the top sixth of the body's picture
    Path(os.path.join(WORK, "regions.json")).write_text(json.dumps(out), encoding="utf-8")
    print(
        f"MAN regions: palm {len(out['body']['palm'])}, sole {len(out['body']['sole'])}, eye {len(out['head']['eye'])}, inner mouth "
        f"{len(out['head']['inner'])} triangles"
    )


def picture(path, name, data=False):
    im = bpy.data.images.load(path)
    im.name = name
    if data:
        im.colorspace_settings.name = "Non-Color"
    return im


def skin_material(name, color, normal):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, link = m.node_tree.nodes, m.node_tree.links
    b = n["Principled BSDF"]
    t = n.new("ShaderNodeTexImage")
    t.image = color
    link.new(t.outputs[0], b.inputs["Base Color"])
    t = n.new("ShaderNodeTexImage")
    t.image = normal
    k = n.new("ShaderNodeNormalMap")
    link.new(t.outputs[0], k.inputs["Color"])
    link.new(k.outputs[0], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = 0.55
    return m


def face_shapes(head):
    """The four the game moves by name (People/Face), made from the library's 175."""
    keys = head.data.shape_keys.key_blocks
    n = len(head.data.vertices)

    def co(k):
        a = np.empty(n * 3, np.float32)
        k.data.foreach_get("co", a)
        return a

    base = co(keys[0])
    move = {k.name.split("_", 2)[-1]: co(k) - base for k in keys[1:]}
    mix = {
        "Blink": {"EyeBlinkLeft": 1, "EyeBlinkRight": 1},
        "Speak": {"JawOpen": 0.55, "MouthFunnel": 0.2},
        "Smile": {"MouthSmileLeft": 0.8, "MouthSmileRight": 0.8, "CheekSquintLeft": 0.5, "CheekSquintRight": 0.5},
        "Frown": {"MouthFrownLeft": 0.8, "MouthFrownRight": 0.8, "BrowDownLeft": 0.7, "BrowDownRight": 0.7},
    }
    made = {name: base + sum(move[k] * w for k, w in parts.items()) for name, parts in mix.items()}
    head.shape_key_clear()
    head.shape_key_add(name="Basis", from_mix=False)
    for name, a in made.items():
        head.shape_key_add(name=name, from_mix=False).data.foreach_set("co", a)


def materials_of_the_skin(parts, rig):
    for o in parts:
        kind = "Head" if "head" in o.material_slots[o.data.polygons[0].material_index].material.name.lower() else "Body"
        o.name = kind
        o.data.name = kind
        color = os.path.join(WORK, "skin", kind.lower() + ".png")
        normal = os.path.join(OUT, f"T_Human_A_{kind}_Normal.png")
        shutil.copyfile(color, os.path.join(OUT, f"T_Human_A_{kind}_Albedo.png"))
        shutil.copyfile(os.path.join(WORK, "skin", kind.lower() + "_normal.png"), normal)
        o.data.materials.clear()
        o.data.materials.append(
            skin_material("M_" + kind, picture(os.path.join(OUT, f"T_Human_A_{kind}_Albedo.png"), kind), picture(normal, kind + "N", True))
        )
        pressed_ = {
            k.name: [q.co.copy() for q in k.data]
            for k in (o.data.shape_keys.key_blocks if o.data.shape_keys else [])
            if k.name.startswith("Worn_")
        }
        if kind == "Head":
            face_shapes(o)
        else:
            o.shape_key_clear()
        if pressed_ and not o.data.shape_keys:
            o.shape_key_add(name="Basis", from_mix=False)
        for name, pts in pressed_.items():
            key = o.shape_key_add(name=name, from_mix=False)
            for q, co in zip(key.data, pts, strict=False):
                q.co = co
        for g in [g for g in o.vertex_groups if g.name not in rig.data.bones]:
            o.vertex_groups.remove(g)
