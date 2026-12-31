"""Builds a realistic clothed, rigged adult from the MakeHuman base (CC0) with the MPFB2 add-on, and exports it for Unity.

Run:  blender -b --python Tools/blender/make_human.py   (Blender 4.2 LTS with the MPFB2 extension installed) -- <mpfb user dir> <output dir>
[preview.png]

<mpfb user dir> holds the unpacked MakeHuman system assets (CC0) under data/ (skins, clothes, hair, eyes, teeth ...).
See docs/CHARACTERS.md for where the add-on and the assets come from and how to install them.

What it does: a man of average Kerala build, skin tinted to a South Indian brown, short black hair, a half-sleeve shirt and
a mundu folded up (madakki kuthu), both made as cloth by garments.py;
a Mixamo-named skeleton (Unity's Humanoid maps it by itself); one FBX and its textures.
"""

import json
import math
import os
import sys
from pathlib import Path

import addon_utils
import bpy

args = sys.argv[sys.argv.index("--") + 1 :]
USER, OUT = os.path.abspath(args[0]), os.path.abspath(args[1])
PREVIEW = os.path.abspath(args[2]) if len(args) > 2 else None
DATA = os.path.join(USER, "data")
os.makedirs(OUT, exist_ok=True)

# MPFB2 is a Blender 4.2 extension; its services live under bl_ext.<repository>.mpfb.
addon_utils.enable("bl_ext.user_default.mpfb", default_set=True)
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
# Another face for him, as numbers: IDUKKI_FACE names a file with any of targets, macro, race, skin, tint, hair, brows, moustache, beard,
# grey (Tools/blender/data/faces/). Without it he is as he is in the game.
FACE = json.loads(Path(os.environ["IDUKKI_FACE"]).read_text(encoding="utf-8")) if os.environ.get("IDUKKI_FACE") else {}

# ---------------------------------------------------------------- body
macro = TargetService.get_default_macro_info_dict()
macro.update(
    gender=1.0, age=0.56, muscle=0.66, weight=0.58, height=0.44, proportions=0.5
)  # about 35 years, 1.7 m, a man used to physical work
macro["race"] = {"asian": 0.34, "caucasian": 0.40, "african": 0.26}
macro.update(FACE.get("macro", {}))
macro["race"].update(FACE.get("race", {}))
body = HumanService.create_human(
    mask_helpers=True, detailed_helpers=False, extra_vertex_groups=True, feet_on_ground=False, scale=0.1, macro_detail_dict=macro
)
body.name = "Body"
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import face_keys

face_keys.remember(body)  # while the points still have MakeHuman's numbers
# Build, on top of the averages above. Without these the base mesh has sloping shoulders and a seat that stands out, and clothed it does
# not read as a man from the side or behind. Judge with CharacterPreview.Round in Unity.
BUILD = {
    "torso/torso-vshape-incr": 0.32,
    "torso/measure-shoulder-dist-incr": 0.50,
    "hands/l-hand-scale-decr": 0.30,
    "hands/r-hand-scale-decr": 0.30,
    "neck/measure-neck-height-decr": 0.30,
    "torso/torso-muscle-pectoral-incr": 0.3,
    "torso/torso-muscle-dorsi-incr": 0.2,
    "neck/neck-scale-horiz-incr": 0.35,
    "neck/neck-scale-depth-incr": 0.35,
    "arms/l-upperarm-shoulder-muscle-incr": 0.15,
    "arms/r-upperarm-shoulder-muscle-incr": 0.15,
    "arms/l-upperarm-muscle-incr": 0.2,
    "arms/r-upperarm-muscle-incr": 0.2,
    "buttocks/buttocks-volume-decr": 0.7,
    "hip/hip-scale-depth-decr": 0.35,
    "hip/hip-scale-horiz-decr": 0.35,
    "stomach/stomach-tone-incr": 0.3,
}
import bl_ext.user_default.mpfb as mpfb_package

TARGETS = os.path.join(os.path.dirname(mpfb_package.__file__), "data", "targets")
for target, weight in {**BUILD, **FACE.get("targets", {})}.items():
    TargetService.load_target(body, os.path.join(TARGETS, target + ".target.gz"), weight=weight, name=os.path.basename(target))
# feet_on_ground stays off: MPFB grounds the body by moving its vertices, then fits the skeleton to the ungrounded shape, which leaves
# every bone 0.87 m below the flesh it drives. The pair is lifted onto the ground together just before export instead.
rig = HumanService.add_builtin_rig(body, "mixamo_unity", import_weights=True)
rig.name = "Human_A"
HumanService.set_character_skin(
    os.path.join(DATA, "skins/{0}/{0}.mhmat".format(FACE.get("skin", "young_asian_male"))),
    body,
    skin_type="MAKESKIN",
    material_instances=False,
)


def wear(kind, relative, name):
    before = set(bpy.data.objects)
    HumanService.add_mhclo_asset(
        os.path.join(DATA, relative),
        body,
        asset_type=kind,
        subdiv_levels=0,
        material_type="MAKESKIN",
        set_up_rigging=True,
        interpolate_weights=True,
        import_subrig=False,
        import_weights=False,
    )  # weights come from the body under each vertex, nothing else
    new = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    for o in new:
        o.name = name
    return new[0] if new else None


parts = [
    body,
    wear("Eyes", "eyes/low-poly/low-poly.mhclo", "Eyes"),
    wear(
        "Eyebrows", "eyebrows/{0}/{0}.mhclo".format(FACE.get("brows", "eyebrow012")), "Eyebrows"
    ),  # a man's brows, thick and unplucked; the pack's lashes are a made-up woman's, so he has none
    # no teeth yet: with the mouth always shut they only poke through the cheek; they come back with speech
    None if isinstance(FACE.get("hair"), dict) else wear("Hair", "hair/{0}/{0}.mhclo".format(FACE.get("hair", "short04")), "Hair"),
]
parts = [p for p in parts if p]

# ---------------------------------------------------------------- make the meshes final: targets baked, hidden skin removed
bpy.context.view_layer.objects.active = body
TargetService.bake_targets(body)
for o in parts:
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers):
        if m.type in ("MASK", "SUBSURF"):
            if m.type == "SUBSURF":
                o.modifiers.remove(m)
                continue
            try:
                bpy.ops.object.modifier_apply(modifier=m.name)
            except Exception as e:
                print("HUMAN note: could not apply", m.name, "on", o.name, str(e)[:60])

if os.environ.get("IDUKKI_STAGE") == "body":  # the bare man, kept for work on his clothes (Tools/blender/garments.py)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "body.blend"))
    print("HUMAN_BODY", os.path.join(OUT, "body.blend"))
    sys.exit(0)

# ---------------------------------------------------------------- hair grown on this very head (hair.py), if the face asks for it
HEAD = None
if isinstance(FACE.get("hair"), dict):
    import hair as growing

    HEAD = growing.Head(body, next(o for o in parts if o.name == "Eyes"))
    grown = growing.grow(HEAD, FACE, "Hair", OUT)
    grown.vertex_groups.new(name="mixamorig:Head").add(range(len(grown.data.vertices)), 1.0, "REPLACE")
    binding = grown.modifiers.new("Armature", "ARMATURE")
    binding.object = rig
    parts.append(grown)

# ---------------------------------------------------------------- his clothes: a half-sleeve shirt and a mundu folded up, made as cloth
# (garments.py)
import garments
from mathutils import Vector

bpy.context.view_layer.objects.active = rig
garments.stand(rig)
man = garments.Man(body, rig)
# Let down, the mundu is under the shirt, whose tail hangs outside it. Folded up, its lifted half lies over the shirt, which then takes
# its "Tucked" shape. The game shows one or the other (Idukki.People.Mundu); folded up is how he goes about.
cloth = garments.cotton("T_mundu")
down = garments.mundu(man, cloth, folded=False, name="MunduDown")
shirt = garments.shirt(man, garments.shirting("T_shirt"), over=[down])
shirt.name = "Clothes"
mundu = garments.mundu(man, cloth, folded=True)
low = man.knee + 0.02
collar = man.neck + 0.012
S, E = man.at("LeftArm"), man.at("LeftForeArm")
arm_length = (E - S).length


def hidden(p, m):
    if m in ("Head", "Neck") or "Hand" in m or "ForeArm" in m or "Foot" in m or "Toe" in m or (m.endswith("Leg") and "Up" not in m):
        return False
    if m.endswith("Arm"):
        side = 1 if p[0] > 0 else -1
        return (Vector(p) - Vector((side * S.x, S.y, S.z))).dot(
            Vector((side * (E.x - S.x), E.y - S.y, E.z - S.z)).normalized()
        ) / arm_length < 0.60 - 0.16
    if "UpLeg" in m:
        return p[2] > low + 0.07
    return p[2] < collar - 0.015 and not (
        abs(p[0]) < 0.065 and p[1] < man.at("Neck").y and p[2] > collar - 0.085 - 0.05
    )  # the open neck shows his chest


slippers = garments.chappals(man)
garments.bare(man, hidden)
# His legs, from the shin up, are a part of their own: under a mundu let down to the ankle they are not drawn, or a knee comes through
# the cloth at every step.
legs = garments.part(man, "Legs", lambda p, m: ("UpLeg" in m or m.endswith("Leg")) and p[2] > man.floor + 0.17)
garments.rest(rig)
for o in (body, mundu, down, shirt):  # (the tucked shirt is copied from the shirt after this)
    for m in [m for m in o.modifiers if m.type == "COLLISION"]:
        o.modifiers.remove(m)
# The shirt as two parts, one for each way of wearing the mundu: cloth that moves in the game (Unity's Cloth) starts from one shape, so
# the tucked shirt is a part of its own and not a shape key. Its tail, which nobody can see under the mundu, is left out.
import bmesh
import numpy as np

tucked = shirt.copy()
tucked.data = shirt.data.copy()
tucked.name = "ClothesTucked"
bpy.context.scene.collection.objects.link(tucked)
lie = np.array([tuple(k.co) for k in tucked.data.shape_keys.key_blocks["Tucked"].data])
tucked.shape_key_clear()
shirt.shape_key_clear()
for v, q in zip(tucked.data.vertices, lie, strict=False):
    v.co = q
bm = bmesh.new()
bm.from_mesh(tucked.data)
waist = man.hips + 0.110 - 0.030
under = [f for f in bm.faces if all((tucked.matrix_world @ v.co).z < waist for v in f.verts)]
bmesh.ops.delete(bm, geom=under, context="FACES")
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
bm.to_mesh(tucked.data)
bm.free()
tucked.data.update()
parts += [legs, mundu, down, shirt, tucked, slippers]

# ---------------------------------------------------------------- every vertex must follow the skeleton
bones = {b.name for b in rig.data.bones}
for o in parts:
    loose = 0
    partial = 0
    foreign = sorted({g.name for g in o.vertex_groups} - bones)
    index = {g.index: g.name for g in o.vertex_groups}
    for v in o.data.vertices:
        w = sum(g.weight for g in v.groups if index.get(g.group) in bones)
        if w < 0.01:
            loose += 1
        elif w < 0.95:
            partial += 1
    print(
        f"HUMAN weights {o.name}: {len(o.data.vertices)} vertices, {loose} follow no bone, {partial} only partly; groups that are not "
        f"bones: {foreign[:6]}"
    )

# The model is exported as MakeHuman poses it, arms lowered. Unity's Humanoid needs a T-pose to measure animations from, and
# works that out itself when it builds the avatar; re-posing the meshes here only damaged the clothes.

# ---------------------------------------------------------------- textures: copy out, skin tinted to a South Indian brown
TINT = tuple(FACE.get("tint", (0.70, 0.635, 0.60)))


def export_texture(image, name, tint=None):
    cap = (
        2048 if ("_Body_" in name or "_Clothes_" in name) else 512 if ("_Teeth_" in name or "_Eyes_" in name) else 1024
    )  # texels where the eye goes
    path = os.path.join(OUT, name + ".png")
    image = image.copy()
    image.scale(min(image.size[0], cap), min(image.size[1], cap))
    if tint:
        px = list(image.pixels[:])
        len(px) // 4
        import array

        buf = array.array("f", px)
        for c in range(3):
            buf[c::4] = array.array("f", [v * tint[c] for v in buf[c::4]])
        image.pixels[:] = buf
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    return path


# ---------------------------------------------------------------- moustache and a day's stubble, painted into the skin
def beard_mask(size):
    """How much hair each texel of the skin carries, 0 to 1: every triangle of the lower face, laid out in the texture."""
    import numpy as np

    me = body.data
    uv = me.uv_layers.active.data
    co = [body.matrix_world @ v.co for v in me.vertices]
    crown = max(c.z for c in co)
    head = [c for c in co if c.z > crown - 0.24 and abs(c.x) < 0.09]
    nose = min(head, key=lambda c: c.y)  # he faces -Y: the tip of the nose is the point furthest forward
    print(f"HUMAN face: crown {crown:.3f}, nose tip at y {nose.y:.3f} z {nose.z:.3f}")

    def smooth(a, b, x):
        t = min(1.0, max(0.0, (x - a) / (b - a)))
        return t * t * (3 - 2 * t)

    def hair(c):
        x, down, behind = abs(c.x), nose.z - c.z, c.y - nose.y  # metres from the nose tip
        along = min(1.0, x / 0.034)
        upper = 0.0115 + 0.0075 * along**2
        lower = 0.0205 + 0.0065 * along**2.2  # arches over the mouth and thins out past its corners
        lip = (
            smooth(upper - 0.0015, upper + 0.003, down)
            * (1 - smooth(lower - 0.0025, lower + 0.0012, down))
            * (1 - smooth(0.026, 0.036, x))
            * (0.72 + 0.28 * smooth(0.0, 0.005, x))
            * (1 - smooth(0.035, 0.05, behind))
        )
        jaw = (
            smooth(0.028 - 0.12 * max(0, x - 0.03), 0.050 - 0.12 * max(0, x - 0.03), down)
            * (1 - smooth(0.085, 0.115, down))
            * (1 - smooth(0.085, 0.11, behind))
        )
        mouth = (1 - smooth(0.024, 0.030, x)) * smooth(0.020, 0.024, down) * (1 - smooth(0.040, 0.046, down))  # no hair on the lips
        return max(FACE.get("moustache", 0.92) * lip, FACE.get("beard", 0.34) * jaw * (1 - mouth))

    mask = np.zeros((size, size), np.float32)
    me.calc_loop_triangles()
    for t in me.loop_triangles:
        pts = [co[i] for i in t.vertices]
        if min(abs(p.x) for p in pts) > 0.09 or max(p.z for p in pts) < nose.z - 0.14 or min(p.z for p in pts) > nose.z:
            continue
        w = [(uv[loop].uv.x * size, uv[loop].uv.y * size) for loop in t.loops]
        x0, x1 = int(min(p[0] for p in w)), int(max(p[0] for p in w)) + 1
        y0, y1 = int(min(p[1] for p in w)), int(max(p[1] for p in w)) + 1
        d = (w[1][1] - w[2][1]) * (w[0][0] - w[2][0]) + (w[2][0] - w[1][0]) * (w[0][1] - w[2][1])
        if abs(d) < 1e-9:
            continue
        for y in range(max(0, y0), min(size, y1 + 1)):
            for x in range(max(0, x0), min(size, x1 + 1)):
                a = ((w[1][1] - w[2][1]) * (x + 0.5 - w[2][0]) + (w[2][0] - w[1][0]) * (y + 0.5 - w[2][1])) / d
                b = ((w[2][1] - w[0][1]) * (x + 0.5 - w[2][0]) + (w[0][0] - w[2][0]) * (y + 0.5 - w[2][1])) / d
                c = 1 - a - b
                if min(a, b, c) > -0.02:
                    mask[y, x] = max(mask[y, x], hair(pts[0] * a + pts[1] * b + pts[2] * c))
    return mask


def grow_beard(path):
    import numpy as np

    if HEAD:
        image = bpy.data.images.load(path)
        size = image.size[0]
        px = np.empty(size * size * 4, np.float32)
        image.pixels.foreach_get(px)
        px = growing.paint(px.reshape(size, size, 4), HEAD, FACE)
        image.pixels.foreach_set(px.ravel())
        image.filepath_raw = path
        image.file_format = "PNG"
        image.save()
        bpy.data.images.remove(image)
        return
    image = bpy.data.images.load(path)
    size = image.size[0]
    assert image.size[1] == size
    px = np.empty(size * size * 4, np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(size, size, 4)
    mask = beard_mask(size)
    grain = np.random.default_rng(7).random((size, size))
    fine = np.random.default_rng(8).random((size // 6 + 1, size)).repeat(6, 0)[:size]
    strands = 0.45 + 0.35 * grain + 0.45 * fine
    m = np.clip(mask * strands, 0, 0.95)[..., None]
    px[..., :3] = px[..., :3] * (1 - m) + np.array([0.055, 0.045, 0.042]) * m
    image.pixels.foreach_set(px.ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def darken_irises(path):
    """The pack's brown eyes are nearly red; ours are dark brown. The whites, which have no colour, stay as they are."""
    import numpy as np

    image = bpy.data.images.load(path)
    px = np.empty(image.size[0] * image.size[1] * 4, np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(-1, 4)
    colour = np.clip((px[:, 0] - px[:, 2] - 0.10) * 6, 0, 1)[:, None]
    grey = px[:, :3].mean(1, keepdims=True)
    px[:, :3] = px[:, :3] * (1 - colour) + grey * np.array([0.62, 0.40, 0.27]) * colour
    image.pixels.foreach_set(px.ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def blacken(path):
    """Brows as black as the hair, whatever colour the pack gave them."""
    import numpy as np

    image = bpy.data.images.load(path)
    px = np.empty(image.size[0] * image.size[1] * 4, np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(-1, 4)
    g = px[:, :3].mean(1, keepdims=True)
    px[:, :3] = np.array([0.055, 0.046, 0.043]) * (0.6 + 1.2 * g)
    image.pixels.foreach_set(px.ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def kerala_skin(path):
    """The pale skin tinted brown is flat paint. Mixed with the pack's dark skin (same layout) it keeps what a brown skin really has:
    lighter palms and soles, darker knuckles, a scalp dark under the hair. Then a relief map from the picture and fine grain, so
    light breaks on it as on skin and not on plastic."""
    import numpy as np

    image = bpy.data.images.load(path)
    size = image.size[0]
    px = np.empty(size * size * 4, np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(size, size, 4)
    dark = bpy.data.images.load(os.path.join(DATA, "skins/middleage_african_male/middleage_darkskinned_male_diffuse.png"))
    dark.scale(size, size)
    dk = np.empty(size * size * 4, np.float32)
    dark.pixels.foreach_get(dk)
    dk = dk.reshape(size, size, 4)
    bpy.data.images.remove(dark)
    k = FACE.get("dark", 0.26)
    px[..., :3] = px[..., :3] * (1 - k) * 1.06 + dk[..., :3] * np.array([1.25, 1.15, 1.05]) * k
    image.pixels.foreach_set(px.ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)
    grey = px[..., :3].mean(2)
    rng = np.random.default_rng(21)
    grain = rng.random((size, size)).astype(np.float32)
    grain = (grain + np.roll(grain, 1, 0) + np.roll(grain, 1, 1) + np.roll(grain, (1, 1), (0, 1))) / 4
    height = grey * 1.6 + grain * 0.05
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 2.2
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 2.2
    n = np.stack([-dx, -dy, np.ones_like(dx)], 2)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    out = np.ones((size, size, 4), np.float32)
    out[..., :3] = n * 0.5 + 0.5
    relief = bpy.data.images.new("relief", size, size, alpha=False)
    relief.pixels.foreach_set(out.ravel())
    relief.filepath_raw = path.replace("_Albedo", "_Normal")
    relief.file_format = "PNG"
    relief.save()
    bpy.data.images.remove(relief)


materials = {}
for o in parts:
    if o.name == "Legs":
        continue  # the skin's own pictures, made with the body
    for slot in o.material_slots:
        mat = slot.material
        if not mat or not mat.use_nodes:
            continue
        mat.name = "Human_" + o.name
        images = {}
        for node in mat.node_tree.nodes:
            if node.type == "TEX_IMAGE" and node.image:
                kind = (
                    "Normal" if any(link.to_node.type in ("NORMAL_MAP", "BUMP") for out in node.outputs for link in out.links) else "Albedo"
                )
                if kind == "Albedo" or "Normal" not in images:
                    images.setdefault(kind, node)
        for kind, node in images.items():
            part = (
                "Mundu" if o.name.startswith("Mundu") else "Clothes" if o.name.startswith("Clothes") else o.name
            )  # both ways of wearing the mundu are one cloth, one picture; so are the two shirts
            name = f"T_Human_A_{part}_{kind}"
            path = export_texture(node.image, name, TINT if (o.name == "Body" and kind == "Albedo") else None)
            if o.name == "Body" and kind == "Albedo":
                kerala_skin(path)
                grow_beard(path)
            if o.name == "Eyes" and kind == "Albedo":
                darken_irises(path)
            if o.name == "Eyebrows" and kind == "Albedo" and HEAD:
                blacken(path)
            node.image = bpy.data.images.load(path)
            if kind == "Normal":
                node.image.colorspace_settings.name = "Non-Color"
        materials[mat.name] = {k: f"T_Human_A_{part}_{k}.png" for k in images}
        if o.name == "Body":
            materials[mat.name]["Normal"] = "T_Human_A_Body_Normal.png"
Path(os.path.join(OUT, "materials.json")).write_text(json.dumps(materials, indent=1), encoding="utf-8")

# ---------------------------------------------------------------- report and export
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in parts)
height = max((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices)
print(f"HUMAN parts {[o.name for o in parts]} tris {tris} height {height:.3f} m bones {len(rig.data.bones)}")
bpy.ops.object.select_all(action="DESELECT")
for o in [*parts, rig]:
    o.select_set(True)
bpy.context.view_layer.objects.active = rig
# Everything must leave here in one plain frame: the skeleton at the origin with no offset, turn or scale of its own, and every
# mesh the same, parented to it. MPFB builds the skeleton with its origin at the hips and the meshes offset to match; exported
# like that, Unity binds the skin a hip's height away from its bones and animation tears it apart.
bpy.context.view_layer.update()
rig.location.z -= min((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices)
bpy.context.view_layer.update()  # soles on the ground, skeleton and all
face_keys.keys(body)
for o in parts:
    world = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = world
bpy.ops.object.select_all(action="DESELECT")
for o in [*parts, rig]:
    o.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in parts:
    o.parent = rig
    o.matrix_parent_inverse.identity()
    for m in o.modifiers:
        if m.type == "ARMATURE":
            m.object = rig
bpy.context.view_layer.update()


# The skeleton must sit inside the body it drives. Checked here because a mismatch is invisible in the rest pose and only shows,
# grotesquely, once the figure moves.
def at(name):
    return rig.matrix_world @ rig.data.bones[name].head_local


top = max((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices)
print(
    f"HUMAN skeleton: hips {at('mixamorig:Hips').z:.2f} m, head {at('mixamorig:Head').z:.2f} m, foot {at('mixamorig:LeftFoot').z:.2f} m, "
    f"top of head {top:.2f} m"
)
assert 0.50 * top < at("mixamorig:Hips").z < 0.62 * top, "the hips bone is not at the body's hips"
assert 0.84 * top < at("mixamorig:Head").z < 0.95 * top, "the head bone is not in the body's head"
assert 0.02 < at("mixamorig:LeftFoot").z < 0.16, "the foot bone is not at the ankle"
# The skeleton on its own, as numbers, so that make_human_anims.py can rebuild exactly this skeleton and put the captured movement
# on it without needing MPFB. Kept in the repository (Tools/blender/data/human_a_rig.json).
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
skeleton = [
    {
        "name": b.name,
        "parent": b.parent.name if b.parent else None,
        "head": [round(c, 6) for c in b.head],
        "tail": [round(c, 6) for c in b.tail],
        "roll": round(b.roll, 6),
        "connect": b.use_connect,
        "deform": b.use_deform,
    }
    for b in rig.data.edit_bones
]
bpy.ops.object.mode_set(mode="OBJECT")
Path(os.path.join(OUT, "human_a_rig.json")).write_text(json.dumps({"name": rig.name, "bones": skeleton}, indent=0), encoding="utf-8")
bpy.ops.object.select_all(action="DESELECT")
for o in [*parts, rig]:
    o.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(
    filepath=os.path.join(OUT, "SM_Character_Human_A.fbx"),
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=False,
    axis_forward="-Z",
    axis_up="Y",
    mesh_smooth_type="FACE",
    add_leaf_bones=False,
    use_armature_deform_only=True,
    bake_anim=False,
    use_mesh_modifiers=True,
    path_mode="STRIP",
)
print("HUMAN_OK", os.path.join(OUT, "SM_Character_Human_A.fbx"))

# ---------------------------------------------------------------- a look at the result
if PREVIEW:
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 40
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 1100
    scene.render.resolution_y = 900
    world = bpy.data.worlds.new("w")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.8, 0.9, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(50), 0, math.radians(35))
    scene.collection.objects.link(sun)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.lens = 60
    cam.location = (1.6, -4.3, 1.05)
    cam.rotation_euler = (math.radians(88), 0, math.radians(20))
    scene.render.filepath = PREVIEW
    bpy.ops.render.render(write_still=True)
    print("HUMAN_PREVIEW", PREVIEW)
