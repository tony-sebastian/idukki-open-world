"""The half-sleeve shirt of the library's own artist, taken off its man and made ours."""

import glob
import json
import os
import subprocess
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from clothes_near_skin import at_waist, outside
from library import ROCKETBOX, WHO, WORK, P, bring_in
from library_skin import picture, skin_material


def pixels(who, kind):
    im = bpy.data.images.load(glob.glob(os.path.join(ROCKETBOX, "Assets", "Avatars", who, "Textures", f"*_{kind}_color.tga"))[0])
    w, h = im.size
    return np.array(im.pixels[:], np.float32).reshape(h, w, 4)[..., :3]


def cloth(px, part, u, v, loose=False):
    a = px[part]
    h, w = a.shape[:2]
    r, g, b = a[min(h - 1, max(0, int(v * h))), min(w - 1, max(0, int(u * w)))]
    skin = r > g > b and r - b > 0.08 and max(r, g, b) > 0.40
    return (
        not skin and not (b > r * 1.08) and (loose or max(r, g, b) < 0.55)
    )  # not skin, not the blue of his jeans, and dark as this shirt is


def is_cloth(hips, layer, px, slot, f, loose=False):
    if f.calc_center_median().z < hips - 0.16:
        return False
    part = slot[f.material_index]
    c = np.mean([loop[layer].uv for loop in f.loops], axis=0)
    return cloth(px, part, c[0], c[1], loose) and (loose or sum(cloth(px, part, *loop[layer].uv) for loop in f.loops) >= len(f.loops) - 1)


def keep_one_piece(bm):
    # loose scraps (a belt loop, a shoe's shadow) go: the shirt is the biggest piece
    seen = set()
    pieces = []
    for f in bm.faces:
        if f in seen:
            continue
        stack = [f]
        seen.add(f)
        piece = [f]
        while stack:
            for e in stack.pop().edges:
                for o in e.link_faces:
                    if o not in seen:
                        seen.add(o)
                        stack.append(o)
                        piece.append(o)
        pieces.append(piece)
    pieces.sort(key=len, reverse=True)
    for piece in pieces[1:]:
        bmesh.ops.delete(bm, geom=piece, context="FACES")


def own_atlas(bm, slot, layer):
    # Yoke and collar are drawn on his head's picture. They move to a corner of the body's picture that the shirt does not use (his
    # jeans were there), so the shirt has one picture; skin_tone.py copies the patch across.
    top = [f for f in bm.faces if slot[f.material_index] == "head"]
    rest_uv = [loop[layer].uv.copy() for f in bm.faces if slot[f.material_index] == "body" for loop in f.loops]
    atlas = None
    if top:
        us = [loop[layer].uv.x for f in top for loop in f.loops]
        vs = [loop[layer].uv.y for f in top for loop in f.loops]
        a = (min(us) - 0.01, min(vs) - 0.01, max(us) + 0.01, max(vs) + 0.01)
        for b in ((0.012, 0.615, 0.235, 0.988), (0.765, 0.615, 0.988, 0.988)):
            if not any(b[0] < q.x < b[2] and b[1] < q.y < b[3] for q in rest_uv):
                break
        else:
            raise RuntimeError("no free corner in the shirt's picture for its yoke and collar")
        k = min((b[2] - b[0]) / (a[2] - a[0]), (b[3] - b[1]) / (a[3] - a[1]))
        b = (b[0], b[1], b[0] + (a[2] - a[0]) * k, b[1] + (a[3] - a[1]) * k)
        for f in top:
            for loop in f.loops:
                loop[layer].uv = ((loop[layer].uv.x - a[0]) * k + b[0], (loop[layer].uv.y - a[1]) * k + b[1])
        atlas = {"from": a, "to": b}
    return atlas


def bind_as_ours(me, donor, rig, donor_rig, shirt_me, shirt):
    # weights and places: copied by position from the donor's skin (the points are the same points)
    index = {tuple(round(c, 5) for c in v.co): v for v in me.vertices}
    names = {g.index: g.name for g in donor.vertex_groups}
    ours = {b.name: b.matrix_local for b in rig.data.bones}
    theirs = {b.name: b.matrix_local for b in donor_rig.data.bones}
    for v in shirt_me.vertices:
        src = index[tuple(round(c, 5) for c in v.co)]
        at = Vector((0, 0, 0))
        total = 0.0
        for g in src.groups:
            n = names[g.group]
            if n not in ours or g.weight <= 0:
                continue
            shirt.vertex_groups[n].add([v.index], g.weight, "REPLACE")
            at += (ours[n] @ theirs[n].inverted() @ src.co) * g.weight
            total += g.weight
        v.co = at / total
    for g in [g for g in shirt.vertex_groups if g.name not in ours]:
        shirt.vertex_groups.remove(g)


def keep_the_cloth(bm, hips, layer, px, slot):
    kept = {f.index for f in bm.faces if is_cloth(hips, layer, px, slot, f)}
    # buttons, a pocket's shine and the lightest folds fail the colour test: a face with shirt on two or more sides is shirt
    for _ in range(6):
        more = [
            f.index
            for f in bm.faces
            if f.index not in kept
            and sum(1 for e in f.edges for o in e.link_faces if o.index in kept) >= 2
            and is_cloth(hips, layer, px, slot, f, True)
        ]
        if not more:
            break
        kept.update(more)
    # a face shut in by shirt on every side is shirt whatever its colour: left out, it is a hole in the front of the shirt that one
    # sees the sky through (two were, beside the buttons, where a highlight reads as skin)
    for _ in range(3):
        more = [
            f.index
            for f in bm.faces
            if f.index not in kept and all(any(o.index in kept for o in e.link_faces if o is not f) for e in f.edges)
        ]
        if not more:
            break
        kept.update(more)
    gone = [f for f in bm.faces if f.index not in kept]
    bmesh.ops.delete(bm, geom=gone, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")


def tex(w_):
    return os.path.join(ROCKETBOX, "Assets", "Avatars", w_, "Textures")


def paint_the_shirt(who, shirt):
    done = subprocess.run(
        [
            "python3",
            os.path.join(os.path.dirname(os.path.abspath(__file__)), "skin_tone.py"),
            tex(WHO),
            os.path.join(WORK, "regions.json"),
            os.path.join(WORK, "skin"),
            "--bare",
            "--shirt",
            tex(who),
            "--atlas",
            os.path.join(WORK, "shirt_atlas.json"),
        ],
        capture_output=True,
        check=False,
        text=True,
    )
    assert done.returncode == 0, done.stderr[-600:]
    shirt.data.materials.append(
        skin_material(
            "M_Shirt",
            picture(os.path.join(WORK, "skin", "shirt.png"), "T_shirt"),
            picture(os.path.join(WORK, "skin", "shirt_normal.png"), "T_shirt_n", True),
        )
    )


def make_finer(shirt, tight, tailor, rig):
    # The library's shirt has a point every eight centimetres. Between two of them its cloth runs straight where he is round, and at
    # the side of the hip that is more than a centimetre inside the curve: the mundu under the tail stood out through it there
    # (film of 2026-12-30). Every face is divided once, flat as it was, which changes nothing to look at; then the new points of the
    # tail are let out round his hips. Above the waist they stay where they are: let out one by one there, the chest went lumpy and
    # the cuffs ragged.
    bpy.ops.object.select_all(action="DESELECT")
    shirt.select_set(True)
    bpy.context.view_layer.objects.active = shirt
    m = shirt.modifiers.new("finer", "SUBSURF")
    m.subdivision_type = "SIMPLE"
    m.levels = 1
    bpy.ops.object.modifier_apply(modifier="finer")
    shirt_me = shirt.data
    tight += outside(shirt, tailor, 0.007, below=at_waist(rig) + 0.10)
    return shirt_me, tight


def library_shirt(rig, tailor, who="Adults/Male_Adult_11"):
    """The half-sleeve shirt an artist of the library made for another of its men, taken off him and put on ours. Same skeleton, so
    it comes across bone for bone; where our man is broader than the one it was made on it is let out until it clears his skin."""

    donor_rig, donor = bring_in(who)
    me = donor.data
    slot = {i: ("head" if "head" in s.material.name.lower() else "body") for i, s in enumerate(donor.material_slots)}

    px = {"body": pixels(who, "body"), "head": pixels(who, "head")}
    hips = donor_rig.data.bones[P + "Hips"].head_local.z

    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    layer = bm.loops.layers.uv.active

    keep_the_cloth(bm, hips, layer, px, slot)
    keep_one_piece(bm)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    atlas = own_atlas(bm, slot, layer)
    Path(os.path.join(WORK, "shirt_atlas.json")).write_text(json.dumps(atlas), encoding="utf-8")
    for f in bm.faces:
        f.material_index = 0
    shirt_me = bpy.data.meshes.new("Clothes")
    bm.to_mesh(shirt_me)
    bm.free()
    shirt = bpy.data.objects.new("Clothes", shirt_me)
    bpy.context.scene.collection.objects.link(shirt)
    for g in donor.vertex_groups:
        shirt.vertex_groups.new(name=g.name)
    bind_as_ours(me, donor, rig, donor_rig, shirt_me, shirt)
    shirt.parent = rig
    shirt_me.update()
    tight = outside(shirt, tailor, 0.007) + outside(shirt, bpy.data.objects["Body"], 0.006)
    shirt_me, tight = make_finer(shirt, tight, tailor, rig)
    n = len(shirt_me.vertices)
    m = shirt.modifiers.new("Armature", "ARMATURE")
    m.object = rig
    for p in shirt_me.polygons:
        p.use_smooth = True
    zs = [v.co.z for v in shirt_me.vertices]
    print(
        f"MAN shirt from {who}: {sum(len(p.vertices) - 2 for p in shirt_me.polygons)} triangles, from {min(zs):.2f} to {max(zs):.2f} m "
        f"above the floor; let out at {int(tight)} of {int(n)} points"
    )
    bpy.data.objects.remove(donor, do_unlink=True)
    bpy.data.objects.remove(donor_rig, do_unlink=True)

    paint_the_shirt(who, shirt)
    return shirt


def at(rig, n):
    return rig.data.bones[P + n].head_local
