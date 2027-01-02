"""What the man of the game wears."""

import os
import sys

import bmesh
import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
import astride
import cut_piece
import folded_mundu
import garments
import mundu_cloth
import poses
import press
import stretch
import tailoring
import try_on
import wearing
from clothes_near_skin import as_his_skin, at_waist, outside, plain_copy, roomy, tree_of
from library import OUT, WORK
from library_shirt import library_shirt


def boxer_of(rig, body, colour=(0.080, 0.110, 0.200)):
    """His boxer, a garment of its own and not paint (the owner, 2026-12-30: "for men the boxer only"): a plain knitted cotton trunk in one
    colour, broad elastic at the waist, a seam down each side, the front panel's two seams, and hems at the thigh sewn with two
    rows. It covers all of the swim trunks painted on the library's man."""

    b = tailoring.Body(body, rig)
    hip = b.at("LeftUpLeg")
    uv = body.data.uv_layers.active.data
    own = [i for i, s in enumerate(body.material_slots) if "head" not in s.material.name.lower()]
    painted = [
        (body.matrix_world @ body.data.vertices[body.data.loops[loop].vertex_index].co).z
        for p in body.data.polygons
        if p.material_index in own
        for loop in p.loop_indices
        if uv[loop].uv.y > 1 - 0.17
    ]
    top, hem, mid = at_waist(rig) - 0.026, min(painted) - 0.012, float(hip.y)  # its waist lies under the mundu's
    print(f"MAN painted trunks from {min(painted):.2f} to {max(painted):.2f} m")

    def level(c, m):
        return -0.02 if not m.startswith(("Hips", "Spine", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg")) else min(top - c.z, c.z - hem)

    def sewn(P, rim):
        x, y, z = np.abs(P[..., 0]), P[..., 1], P[..., 2]
        front = y < mid
        round_ = np.arctan2(P[..., 0], -(y - mid)) * 0.17
        band = z > top - 0.032
        t = np.where(
            band, 0.80 * stretch.stitches(z - (top - 0.004), round_, dark=1.9) * stretch.stitches(z - (top - 0.028), round_, dark=1.9), 1.0
        ) * np.where(band, 1 + 0.12 * np.sin(z * 2 * np.pi / 0.0030), 1.0)
        for up in (0.016, 0.019):
            t = t * np.where(z < hem + 0.03, stretch.stitches(z - (hem + up), round_ * 2, dark=1.8), 1.0)
        t = t * np.where(~band, stretch.line(y - (mid + 0.005), dark=0.35) * stretch.stitches(y - (mid + 0.009), z, dark=1.7), 1.0)
        return t * np.where(
            front & ~band & (z > hip.z - 0.12), stretch.line(x - 0.020 - 0.22 * np.clip(hip.z + 0.02 - z, 0, 0.2), dark=0.35), 1.0
        )

    form, _ = stretch.cloth_form(b, hem - 0.02, top + 0.03, cell=0.010, pulls=18)
    boxer = cut_piece.close_piece(b, form, "Boxer", "Boxer", colour, level, sewn, band=0.004)
    bpy.data.objects.remove(form)
    boxer.name = boxer.data.name = "Boxer"
    skin = tree_of(body)  # its elastic holds: the band lies close on him all round
    for v in boxer.data.vertices:
        k = float(poses.smooth(top - 0.055, top - 0.030, v.co.z))
        loc, no, _, _ = skin.find_nearest(v.co)
        if k > 0 and loc is not None:
            v.co = v.co.lerp(loc + no * 0.0022, k)
    boxer.data.update()
    press.press_under(body, boxer)
    press.press_until_clear(body, boxer, rig, most=0.014)
    stretch.lined(boxer)
    print(f"MAN boxer from {hem:.2f} to {top:.2f} m, {sum(len(p.vertices) - 2 for p in boxer.data.polygons)} triangles")
    try_on.through(rig, body, [("boxer", [boxer])])
    return boxer


def finer_copy(body):
    # The tailor works on a finer copy of him: the library's body has a point every few centimetres, too few to cut cloth by.
    fine = body.copy()
    fine.data = body.data.copy()
    fine.name = "Tailor"
    bpy.context.scene.collection.objects.link(fine)
    fine.shape_key_clear()
    bpy.ops.object.select_all(action="DESELECT")
    fine.select_set(True)
    bpy.context.view_layer.objects.active = fine
    m = fine.modifiers.new("fine", "SUBSURF")
    m.levels = 2
    m.boundary_smooth = "PRESERVE_CORNERS"
    bpy.ops.object.modifier_move_to_index(modifier="fine", index=0)
    bpy.ops.object.modifier_apply(modifier="fine")
    return fine


def leave_out_under_the_shirt(down, shirt):
    # Under the shirt the mundu's top is not seen. The bundle of its pleats, tucked in at the waist on his right, lies in under the
    # shirt and the shirt hangs as if nothing were there (owner: no bulge): the mundu is cut away a little above the shirt's hem and
    # what is left of it there is drawn in under the shirt. The shirt itself is not let out over it.
    # Without a shirt the whole of it is seen, tied at his waist: that is a part of its own, the mundu as the tailor made it.
    bare = down.copy()
    bare.data = down.data.copy()
    bare.name = "MunduBare"
    bare.data.name = "MunduBare"
    bpy.context.scene.collection.objects.link(bare)
    hem = min(v.co.z for v in shirt.data.vertices)
    bm = bmesh.new()
    bm.from_mesh(down.data)
    up = [
        f for f in bm.faces if all(v.co.z > hem + 0.10 for v in f.verts)
    ]  # (3 cm left his hip bare in the gap when the tail lifted as he sat, 8 cm showed the boxer there)
    bmesh.ops.delete(bm, geom=up, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(down.data)
    bm.free()
    down.data.update()
    return bare, hem


def try_way(chosen, way, body, boxer, rig, clothes, shirt):
    if chosen and way not in chosen.split(","):
        return
    skin_, inner = plain_copy(body), plain_copy(boxer)
    garments.press_layers(rig, [skin_, inner, *clothes], deep=(inner,))
    lone = way == "Shirt"  # with nothing over his lap the tail hangs as it is: lifted for a mundu that is not there, it showed his belly
    if lone and shirt.data.shape_keys:
        shirt.data.shape_keys.key_blocks["Sits"].name = "Rises"
    print("== he wears", way)
    try_on.through(rig, skin_, [("boxer", [inner])] + [(c.name, [c]) for c in clothes])
    if lone and shirt.data.shape_keys:
        shirt.data.shape_keys.key_blocks["Rises"].name = "Sits"
    for ob, pressed_ in ((body, skin_), (boxer, inner)):
        if not ob.data.shape_keys:
            ob.shape_key_add(name="Basis", from_mix=False)
        key = ob.shape_key_add(name="Worn_" + way, from_mix=False)
        for v in pressed_.data.vertices:
            key.data[v.index].co = v.co
        key.value = 0.0
        bpy.data.objects.remove(pressed_)


def wear_the_kept(left, mundu, rig, worn, body, boxer, man, cloth, chosen):
    if os.path.exists(left):
        kept = np.load(left)
        worn.remove(mundu)
        bpy.data.objects.remove(mundu, do_unlink=True)
        for name, key_ in (("Mundu", "bare"), ("MunduOverShirt", "shirt")):
            if key_ in kept:
                worn.append(folded_mundu.mundu_tied(man, cloth, kept[key_], name=name))
        # Sitting, too, it is the same cloth, let down on his lap by the same solver (sit_pose.py, sit_cloth.py): the lap made by a formula
        # stood out before him like a board.
        sits = os.path.join(os.path.dirname(left), "sits.npz")
        if os.path.exists(sits):
            for o in [o for o in worn if o.name.startswith("MunduSits")]:
                worn.remove(o)
                bpy.data.objects.remove(o, do_unlink=True)
            worn.append(folded_mundu.mundu_tied(man, cloth, np.load(sits)["sits"], name="MunduSits", borne_as=kept["shirt"]))
        # Astride a motorcycle it has ridden up over his thighs and lies across tank and seat (astride_cloth.py).
        ridden_up = os.path.join(os.path.dirname(left), "astride.npz")
        if os.path.exists(ridden_up):
            worn.append(folded_mundu.mundu_tied(man, cloth, np.load(ridden_up)["astride"], name="MunduAstride", borne_as=kept["shirt"]))
            astride.light_from_the_seat(bpy, rig, worn[-1])
        for way, named in (("MunduUp", ("Mundu",)), ("ShirtAndMunduUp", ("ClothesTucked", "MunduOverShirt"))):
            clothes = [o for o in worn if o.name in named]
            tried = []
            if (chosen and way not in chosen.split(",")) or len(clothes) < (2 if "Shirt" in way else 1):
                continue
            for ob in (body, boxer):
                c = plain_copy(ob)
                tried.append(c)
                for v, k in zip(c.data.vertices, ob.data.shape_keys.key_blocks["Worn_" + way].data, strict=False):
                    v.co = k.co
            moving = [m for m in poses.MOVES if m != "sitting"]  # (sitting, the one made for his lap is worn)
            if (
                way == "MunduUp"
                # (over the shirt he is pressed in enough already: pressed again, his boxer buckled and came through; by the numbers,
                # 2026-12-31)
            ):
                for c in tried[::-1]:
                    press.press_until_clear(c, clothes[-1], rig, moves=moving)
                press.press_until_clear(tried[0], tried[1], rig, moves=moving)
            poses.rest(rig)
            for ob, c in zip((body, boxer), tried, strict=False):
                for v, k in zip(c.data.vertices, ob.data.shape_keys.key_blocks["Worn_" + way].data, strict=False):
                    k.co = v.co
            print("== he wears", way, "as his hands left it")
            try_on.through(rig, tried[0], [("boxer", [tried[1]])] + [(o.name, [o]) for o in clothes])
            for c in tried:
                bpy.data.objects.remove(c)
        poses.rest(rig)
        for tucked in [o for o in worn if o.name == "ClothesTucked"]:
            astride.shorter_tail(bpy, tucked)


def pictures_of_the_clothes(worn):
    # Their pictures, as the game names them: both ways of wearing the mundu are one cloth and one picture; so are the two shirts.
    for o in worn:
        kind_of = "Mundu" if o.name.startswith("Mundu") else "Shirt" if o.name.startswith("Clothes") else o.name.split(".")[0]
        for slot in o.material_slots:
            for node in [n for n in slot.material.node_tree.nodes if n.type == "TEX_IMAGE" and n.image]:
                kind = (
                    "Normal" if any(link.to_node.type in ("NORMAL_MAP", "BUMP") for out in node.outputs for link in out.links) else "Albedo"
                )
                path = os.path.join(OUT, f"T_Human_A_{kind_of}_{kind}.png")
                im = node.image.copy()
                im.scale(min(im.size[0], 2048), min(im.size[1], 2048))
                im.filepath_raw = path
                im.file_format = "PNG"
                im.save()
                node.image = bpy.data.images.load(path)
                if kind == "Normal":
                    node.image.colorspace_settings.name = "Non-Color"


def draw_in_the_tail(fine, tucked, waist):
    # Three layers, always (the owner, 2026-12-31 01:51): the mundu's first part, from the waist down, under the shirt; the shirt outside
    # it, whole, never tucked in; and only what is folded up over the shirt. So folded up, too, the shirt shows between his waist and the
    # fold's edge. (While his skin is pressed in the tail lies closer, at 3 mm: what has to be cleared is the mundu under it.)
    over = {}
    tree = tree_of(fine)
    for v in tucked.data.vertices:
        k = min(1.0, max(0.0, (waist + 0.05 - v.co.z) / 0.06))
        if k > 0:
            loc, normal, _, _ = tree.find_nearest(v.co)
            if loc is None:
                continue
            over[v.index] = v.co.copy()
            v.co = v.co.lerp(loc + normal * 0.003, k * k * (3 - 2 * k))
    tucked.data.update()
    return over


def draw_in_the_mundu(fine, down, hem):
    body_tree = tree_of(fine)
    drawn = 0
    for v in down.data.vertices:
        k = min(1.0, max(0.0, (v.co.z - (hem - 0.07)) / 0.06))
        k = k * k * (3 - 2 * k)  # from a hand's breadth below the hem, fully just under it
        if k <= 0:
            continue
        skin, sn, _, _ = body_tree.find_nearest(v.co)
        if skin is None:
            continue
        off = (v.co - skin).dot(sn)
        if off > 0.006:
            v.co = v.co.lerp(skin + sn * 0.006, k)
            drawn += 1  # wrapped tight on his hips, pleats and all, as a mundu is
    return drawn


def shape_for_sitting(mundu, shirt, worn):
    for ob in (mundu, shirt):
        if not (ob.data.shape_keys and "Sits" in ob.data.shape_keys.key_blocks):
            continue
        at_ = [k.co.copy() for k in ob.data.shape_keys.key_blocks["Sits"].data]
        sat = ob.copy()
        sat.data = ob.data.copy()
        sat.name = sat.data.name = ob.name.split(".")[0] + "Sits"
        bpy.context.scene.collection.objects.link(sat)
        sat.shape_key_clear()
        for v, q in zip(sat.data.vertices, at_, strict=False):
            v.co = q
        sat.data.update()
        ob.shape_key_clear()
        worn.append(sat)


def say_how_it_hangs(own, shirt):
    print(f"MAN shirt's tail follows his own skin at {int(own)} of {len(shirt.data.vertices)} points")


def try_every_way(man, rig, body, shirt, tucked, down, mundu, bare):
    # His body is whole under his clothes ("it should not be something hollow", the owner, 2026-12-30), and always in its boxer, a
    # garment of its own. So that nothing comes through (PROBLEMS P-0031), what lies under cloth is pressed in by it: for each way he can
    # be dressed his body and the boxer have a shape of their own ("Worn_..."), which the game puts on with those clothes.
    top = man.hips + poses.WAIST

    def hang(pts):
        return wearing.mundu_weights(man, pts, top)

    boxer = boxer_of(rig, body)
    for s_ in (shirt, tucked):
        wearing.go_with_skin(s_, body, rig)
    for m_ in (down, mundu, bare):
        poses.weigh(m_, hang, lambda q: 1.0)
    for s_ in (shirt, tucked):
        poses.weigh(
            s_, hang, lambda q: poses.smooth(top + 0.05, top - 0.01, q[2])
        )  # where one garment lies on another both go with him in the same way
    ways = [
        ("MunduAndShirt", (down, shirt)),
        ("ShirtAndMunduUp", (tucked, mundu)),
        ("Mundu", (bare,)),
        ("MunduUp", (mundu,)),
        ("Shirt", (shirt,)),
    ]
    chosen = os.environ.get("IDUKKI_WAYS")
    for way, clothes in ways:
        try_way(chosen, way, body, boxer, rig, clothes, shirt)
    return boxer, chosen


def tail_follows_him(shirt, fine, rig, mundu, down):
    # The shirt's tail hangs over his hips and over the mundu's top, a few millimetres off them. It came with the weights of the body it
    # was made on, which is not his: standing at ease, a hip comes through it (seen in the film of 2026-12-30). From the waist down
    # it follows his own skin, bone for bone, so that what lies under it moves exactly as it does.
    own = as_his_skin(shirt, fine, rig, lambda z: (at_waist(rig) + 0.08 - z) / 0.10)
    say_how_it_hangs(own, shirt)
    for o in (fine, mundu, down):
        for m in [m for m in o.modifiers if m.type == "COLLISION"]:
            o.modifiers.remove(m)


def dress(rig, body):
    """His shirt (the library's, see library_shirt), his mundu both ways and his chappals (garments.py), and the skin they cover taken
    away."""
    fine = finer_copy(body)
    shirt = library_shirt(rig, fine)  # as he rests, arms as the library holds them: the shirt was made in that very pose
    bpy.context.view_layer.objects.active = rig
    poses.stand(rig)
    man = wearing.Man(fine, rig)
    cloth = garments.cotton("T_mundu")
    down = mundu_cloth.mundu(man, cloth, folded=False, name="MunduDown")
    mundu = mundu_cloth.mundu(man, cloth, folded=True)
    slippers = garments.chappals(
        wearing.Man(body, rig)
    )  # on his feet as they are: the finer copy is a little smaller wherever he is small, and toes are
    poses.rest(rig)
    tail_follows_him(shirt, fine, rig, mundu, down)

    waist = at_waist(rig)
    # Let down, the mundu is under the shirt, whose tail hangs outside it. Folded up, its lifted half lies over the shirt: for that the
    # shirt is a second part, drawn in to his body from the waist down, where the mundu holds it.
    tucked = shirt.copy()
    tucked.data = shirt.data.copy()
    tucked.name = "ClothesTucked"
    bpy.context.scene.collection.objects.link(tucked)

    over = draw_in_the_tail(fine, tucked, waist)
    bare, hem = leave_out_under_the_shirt(down, shirt)
    drawn = draw_in_the_mundu(fine, down, hem)
    # That band under the shirt's tail lies on his skin and follows it bone for bone, as the tail over it does: with weights of its
    # own it stood out through the shirt on the hip he rests his weight on (film of 2026-12-30).
    band = as_his_skin(down, fine, rig, lambda z: (z - (hem - 0.10)) / 0.08)
    down.data.update()
    eased = sum(outside(shirt, down, 0.006, below=hem + 0.14, rings=16) for _ in range(2))
    print(
        f"MAN shirt hem at {hem:.2f} m; the mundu's top laid close on him at {int(drawn)} points ({int(band)} follow his skin), the "
        f"shirt's tail eased over it at {int(eased)}"
    )
    boxer, chosen = try_every_way(man, rig, body, shirt, tucked, down, mundu, bare)
    for i, q in over.items():
        tucked.data.vertices[i].co = q
    tucked.data.update()
    for s_ in (shirt, tucked):
        print(
            f"MAN {s_.name} let out over the first part of the mundu at {int(roomy(s_, body, boxer, rig, waist, held=s_ is tucked))} points"
        )
    # What rises over the lap as he sits is a part of its own, worn while he sits (Unity's Cloth starts from one shape).
    worn = [mundu, down, bare, shirt, tucked, slippers, boxer]
    poses.rest(rig)
    shape_for_sitting(mundu, shirt, worn)
    # Standing, the folded mundu is the one his own hands leave (docs/ANIMATION.md), over his skin or over his shirt; the one above served
    # to press him in under it and to lie on his lap. The cloth's last pictures are kept locked with the movement; without them the one
    # above stays.
    left = os.path.join(
        os.path.dirname(os.path.abspath(__file__)), "../../Game/Assets/_Project/Art/Characters/Licensed/Making~/mundu/tied.npz"
    )
    wear_the_kept(left, mundu, rig, worn, body, boxer, man, cloth, chosen)
    bpy.data.objects.remove(fine, do_unlink=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, "dressed.blend"), copy=True)
    pictures_of_the_clothes(worn)
    return [], worn
