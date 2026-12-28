"""Builds a realistic clothed, rigged adult from the MakeHuman base (CC0) with the MPFB2 add-on, and exports it for Unity.

Run:  blender -b --python Tools/blender/make_human.py   (Blender 4.2 LTS with the MPFB2 extension installed) -- <mpfb user dir> <output dir> [preview.png]

<mpfb user dir> holds the unpacked MakeHuman system assets (CC0) under data/ (skins, clothes, hair, eyes, teeth ...).
See docs/CHARACTERS.md for where the add-on and the assets come from and how to install them.

What it does: a man of average Kerala build, skin tinted to a South Indian brown, short black hair, shirt, jeans and shoes;
a Mixamo-named skeleton (Unity's Humanoid maps it by itself); one FBX and its textures.
"""
import bpy, addon_utils, os, sys, json, math

args = sys.argv[sys.argv.index("--") + 1:]
USER, OUT = os.path.abspath(args[0]), os.path.abspath(args[1]); PREVIEW = os.path.abspath(args[2]) if len(args) > 2 else None
DATA = os.path.join(USER, "data"); os.makedirs(OUT, exist_ok=True)

# MPFB2 is a Blender 4.2 extension; its services live under bl_ext.<repository>.mpfb.
addon_utils.enable("bl_ext.user_default.mpfb", default_set=True)
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)

# ---------------------------------------------------------------- body
macro = TargetService.get_default_macro_info_dict()
macro.update(gender=1.0, age=0.56, muscle=0.60, weight=0.54, height=0.44, proportions=0.5)        # about 35 years, 1.7 m, a man used to physical work
macro["race"] = {"asian": 0.34, "caucasian": 0.40, "african": 0.26}
body = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=True, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
body.name = "Body"
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import face_keys; face_keys.remember(body)          # while the points still have MakeHuman's numbers
# Build, on top of the averages above. Without these the base mesh has sloping shoulders and a seat that stands out, and clothed it does
# not read as a man from the side or behind. Judge with CharacterPreview.Round in Unity.
BUILD = {"torso/torso-vshape-incr": 0.32, "torso/measure-shoulder-dist-incr": 0.22, "torso/torso-muscle-pectoral-incr": 0.3, "torso/torso-muscle-dorsi-incr": 0.2, "neck/neck-scale-horiz-incr": 0.35,
         "neck/neck-scale-depth-incr": 0.35, "arms/l-upperarm-shoulder-muscle-incr": 0.15, "arms/r-upperarm-shoulder-muscle-incr": 0.15, "arms/l-upperarm-muscle-incr": 0.2, "arms/r-upperarm-muscle-incr": 0.2,
         "buttocks/buttocks-volume-decr": 0.7, "hip/hip-scale-depth-decr": 0.35, "hip/hip-scale-horiz-decr": 0.35, "stomach/stomach-tone-incr": 0.3}
import bl_ext.user_default.mpfb as mpfb_package
TARGETS = os.path.join(os.path.dirname(mpfb_package.__file__), "data", "targets")
for target, weight in BUILD.items(): TargetService.load_target(body, os.path.join(TARGETS, target + ".target.gz"), weight=weight, name=os.path.basename(target))
# feet_on_ground stays off: MPFB grounds the body by moving its vertices, then fits the skeleton to the ungrounded shape, which leaves
# every bone 0.87 m below the flesh it drives. The pair is lifted onto the ground together just before export instead.
rig = HumanService.add_builtin_rig(body, "mixamo_unity", import_weights=True); rig.name = "Human_A"
HumanService.set_character_skin(os.path.join(DATA, "skins/young_asian_male/young_asian_male.mhmat"), body, skin_type="MAKESKIN", material_instances=False)

def wear(kind, relative, name):
    before = set(bpy.data.objects)
    HumanService.add_mhclo_asset(os.path.join(DATA, relative), body, asset_type=kind, subdiv_levels=0, material_type="MAKESKIN",
                                 set_up_rigging=True, interpolate_weights=True, import_subrig=False, import_weights=False)      # weights come from the body under each vertex, nothing else
    new = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    for o in new: o.name = name
    return new[0] if new else None

parts = [body,
         wear("Eyes", "eyes/low-poly/low-poly.mhclo", "Eyes"), wear("Eyebrows", "eyebrows/eyebrow012/eyebrow012.mhclo", "Eyebrows"),        # a man's brows, thick and unplucked; the pack's lashes are a made-up woman's, so he has none
         # no teeth yet: with the mouth always shut they only poke through the cheek; they come back with speech
         wear("Hair", "hair/short04/short04.mhclo", "Hair"), wear("Clothes", "clothes/male_casualsuit03/male_casualsuit03.mhclo", "Clothes"),
         wear("Clothes", "clothes/shoes01/shoes01.mhclo", "Shoes")]
parts = [p for p in parts if p]

# ---------------------------------------------------------------- make the meshes final: targets baked, hidden skin removed
bpy.context.view_layer.objects.active = body
TargetService.bake_targets(body)
for o in parts:
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers):
        if m.type in ("MASK", "SUBSURF"):
            if m.type == "SUBSURF": o.modifiers.remove(m); continue
            try: bpy.ops.object.modifier_apply(modifier=m.name)
            except Exception as e: print("HUMAN note: could not apply", m.name, "on", o.name, str(e)[:60])

# ---------------------------------------------------------------- the collar gets an inside
# Cloth is one-sided, so the far side of an open collar would be a hole. Only the collar is doubled, here in the model: a two-sided
# material would fill the driver's own view with the inside of his shirt.
import bmesh
shirt = next(o for o in parts if o.name == "Clothes"); crown = max((body.matrix_world @ v.co).z for v in body.data.vertices)
bm = bmesh.new(); bm.from_mesh(shirt.data)
collar = [f for f in bm.faces if (c := shirt.matrix_world @ f.calc_center_median()).z > crown - 0.31 and abs(c.x) < 0.12]
copy = bmesh.ops.duplicate(bm, geom=collar)["geom"]; bmesh.ops.reverse_faces(bm, faces=[g for g in copy if isinstance(g, bmesh.types.BMFace)])
bm.to_mesh(shirt.data); bm.free(); print(f"HUMAN collar: {len(collar)} faces given an inside")

# ---------------------------------------------------------------- every vertex must follow the skeleton
bones = {b.name for b in rig.data.bones}
for o in parts:
    loose = 0; partial = 0; foreign = sorted({g.name for g in o.vertex_groups} - bones)
    index = {g.index: g.name for g in o.vertex_groups}
    for v in o.data.vertices:
        w = sum(g.weight for g in v.groups if index.get(g.group) in bones)
        if w < 0.01: loose += 1
        elif w < 0.95: partial += 1
    print(f"HUMAN weights {o.name}: {len(o.data.vertices)} vertices, {loose} follow no bone, {partial} only partly; groups that are not bones: {foreign[:6]}")

# The model is exported as MakeHuman poses it, arms lowered. Unity's Humanoid needs a T-pose to measure animations from, and
# works that out itself when it builds the avatar; re-posing the meshes here only damaged the clothes.

# ---------------------------------------------------------------- textures: copy out, skin tinted to a South Indian brown
TINT = (0.70, 0.635, 0.60)
def export_texture(image, name, tint=None):
    cap = 2048 if ("_Body_" in name or "_Clothes_" in name) else 512 if ("_Teeth_" in name or "_Eyes_" in name) else 1024       # texels where the eye goes
    path = os.path.join(OUT, name + ".png"); image = image.copy(); image.scale(min(image.size[0], cap), min(image.size[1], cap))
    if tint:
        px = list(image.pixels[:]); n = len(px) // 4
        import array
        buf = array.array("f", px)
        for c in range(3): buf[c::4] = array.array("f", [v * tint[c] for v in buf[c::4]])
        image.pixels[:] = buf
    image.filepath_raw = path; image.file_format = "PNG"; image.save(); return path

# ---------------------------------------------------------------- moustache and a day's stubble, painted into the skin
def beard_mask(size):
    """How much hair each texel of the skin carries, 0 to 1: every triangle of the lower face, laid out in the texture."""
    import numpy as np
    me = body.data; uv = me.uv_layers.active.data; co = [body.matrix_world @ v.co for v in me.vertices]; crown = max(c.z for c in co)
    head = [c for c in co if c.z > crown - 0.24 and abs(c.x) < 0.09]; nose = min(head, key=lambda c: c.y)                       # he faces -Y: the tip of the nose is the point furthest forward
    print(f"HUMAN face: crown {crown:.3f}, nose tip at y {nose.y:.3f} z {nose.z:.3f}")
    def smooth(a, b, x): t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
    def hair(c):
        x, down, behind = abs(c.x), nose.z - c.z, c.y - nose.y          # metres from the nose tip
        along = min(1.0, x / 0.034); upper = 0.0115 + 0.0075 * along ** 2; lower = 0.0205 + 0.0065 * along ** 2.2                # arches over the mouth and thins out past its corners
        lip = smooth(upper - 0.0015, upper + 0.003, down) * (1 - smooth(lower - 0.0025, lower + 0.0012, down)) * (1 - smooth(0.026, 0.036, x)) * (0.72 + 0.28 * smooth(0.0, 0.005, x)) * (1 - smooth(0.035, 0.05, behind))
        jaw = smooth(0.028 - 0.12 * max(0, x - 0.03), 0.050 - 0.12 * max(0, x - 0.03), down) * (1 - smooth(0.085, 0.115, down)) * (1 - smooth(0.085, 0.11, behind))
        mouth = (1 - smooth(0.024, 0.030, x)) * smooth(0.020, 0.024, down) * (1 - smooth(0.040, 0.046, down))                                                                   # no hair on the lips
        return max(0.92 * lip, 0.34 * jaw * (1 - mouth))
    mask = np.zeros((size, size), np.float32); me.calc_loop_triangles()
    for t in me.loop_triangles:
        pts = [co[i] for i in t.vertices]
        if min(abs(p.x) for p in pts) > 0.09 or max(p.z for p in pts) < nose.z - 0.14 or min(p.z for p in pts) > nose.z: continue
        w = [(uv[l].uv.x * size, uv[l].uv.y * size) for l in t.loops]; x0, x1 = int(min(p[0] for p in w)), int(max(p[0] for p in w)) + 1; y0, y1 = int(min(p[1] for p in w)), int(max(p[1] for p in w)) + 1
        d = (w[1][1] - w[2][1]) * (w[0][0] - w[2][0]) + (w[2][0] - w[1][0]) * (w[0][1] - w[2][1])
        if abs(d) < 1e-9: continue
        for y in range(max(0, y0), min(size, y1 + 1)):
            for x in range(max(0, x0), min(size, x1 + 1)):
                a = ((w[1][1] - w[2][1]) * (x + 0.5 - w[2][0]) + (w[2][0] - w[1][0]) * (y + 0.5 - w[2][1])) / d; b = ((w[2][1] - w[0][1]) * (x + 0.5 - w[2][0]) + (w[0][0] - w[2][0]) * (y + 0.5 - w[2][1])) / d; c = 1 - a - b
                if min(a, b, c) > -0.02: mask[y, x] = max(mask[y, x], hair(pts[0] * a + pts[1] * b + pts[2] * c))
    return mask

def grow_beard(path):
    import numpy as np
    image = bpy.data.images.load(path); size = image.size[0]; assert image.size[1] == size; px = np.empty(size * size * 4, np.float32); image.pixels.foreach_get(px); px = px.reshape(size, size, 4)
    mask = beard_mask(size); grain = np.random.default_rng(7).random((size, size)); fine = np.random.default_rng(8).random((size // 6 + 1, size)).repeat(6, 0)[:size]; strands = 0.45 + 0.35 * grain + 0.45 * fine; m = np.clip(mask * strands, 0, 0.95)[..., None]
    px[..., :3] = px[..., :3] * (1 - m) + np.array([0.055, 0.045, 0.042]) * m; image.pixels.foreach_set(px.ravel()); image.filepath_raw = path; image.file_format = "PNG"; image.save(); bpy.data.images.remove(image)

def darken_irises(path):
    """The pack's brown eyes are nearly red; ours are dark brown. The whites, which have no colour, stay as they are."""
    import numpy as np
    image = bpy.data.images.load(path); px = np.empty(image.size[0] * image.size[1] * 4, np.float32); image.pixels.foreach_get(px); px = px.reshape(-1, 4)
    colour = np.clip((px[:, 0] - px[:, 2] - 0.10) * 6, 0, 1)[:, None]; grey = px[:, :3].mean(1, keepdims=True); px[:, :3] = px[:, :3] * (1 - colour) + grey * np.array([0.62, 0.40, 0.27]) * colour
    image.pixels.foreach_set(px.ravel()); image.filepath_raw = path; image.file_format = "PNG"; image.save(); bpy.data.images.remove(image)

materials = {}
for o in parts:
    for slot in o.material_slots:
        mat = slot.material
        if not mat or not mat.use_nodes: continue
        mat.name = "Human_" + o.name; images = {}
        for node in mat.node_tree.nodes:
            if node.type == "TEX_IMAGE" and node.image:
                kind = "Normal" if any(l.to_node.type in ("NORMAL_MAP", "BUMP") for out in node.outputs for l in out.links) else "Albedo"
                if kind == "Albedo" or "Normal" not in images: images.setdefault(kind, node)
        for kind, node in images.items():
            name = f"T_Human_A_{o.name}_{kind}"; path = export_texture(node.image, name, TINT if (o.name == "Body" and kind == "Albedo") else None)
            if o.name == "Body" and kind == "Albedo": grow_beard(path)
            if o.name == "Eyes" and kind == "Albedo": darken_irises(path)
            node.image = bpy.data.images.load(path)
            if kind == "Normal": node.image.colorspace_settings.name = "Non-Color"
        materials[mat.name] = {k: f"T_Human_A_{o.name}_{k}.png" for k in images}
json.dump(materials, open(os.path.join(OUT, "materials.json"), "w"), indent=1)

# ---------------------------------------------------------------- report and export
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in parts)
height = max((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices)
print(f"HUMAN parts {[o.name for o in parts]} tris {tris} height {height:.3f} m bones {len(rig.data.bones)}")
bpy.ops.object.select_all(action="DESELECT")
for o in parts + [rig]: o.select_set(True)
bpy.context.view_layer.objects.active = rig
# Everything must leave here in one plain frame: the skeleton at the origin with no offset, turn or scale of its own, and every
# mesh the same, parented to it. MPFB builds the skeleton with its origin at the hips and the meshes offset to match; exported
# like that, Unity binds the skin a hip's height away from its bones and animation tears it apart.
bpy.context.view_layer.update()
rig.location.z -= min((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices); bpy.context.view_layer.update()      # soles on the ground, skeleton and all
face_keys.keys(body)
for o in parts:
    world = o.matrix_world.copy(); o.parent = None; o.matrix_world = world
bpy.ops.object.select_all(action="DESELECT")
for o in parts + [rig]: o.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in parts:
    o.parent = rig; o.matrix_parent_inverse.identity()
    for m in o.modifiers:
        if m.type == "ARMATURE": m.object = rig
bpy.context.view_layer.update()
# The skeleton must sit inside the body it drives. Checked here because a mismatch is invisible in the rest pose and only shows,
# grotesquely, once the figure moves.
at = lambda name: (rig.matrix_world @ rig.data.bones[name].head_local)
top = max((o.matrix_world @ v.co).z for o in parts for v in o.data.vertices)
print(f"HUMAN skeleton: hips {at('mixamorig:Hips').z:.2f} m, head {at('mixamorig:Head').z:.2f} m, foot {at('mixamorig:LeftFoot').z:.2f} m, top of head {top:.2f} m")
assert 0.50 * top < at("mixamorig:Hips").z < 0.62 * top, "the hips bone is not at the body's hips"
assert 0.84 * top < at("mixamorig:Head").z < 0.95 * top, "the head bone is not in the body's head"
assert 0.02 < at("mixamorig:LeftFoot").z < 0.16, "the foot bone is not at the ankle"
# The skeleton on its own, as numbers, so that make_human_anims.py can rebuild exactly this skeleton and put the captured movement
# on it without needing MPFB. Kept in the repository (Tools/blender/data/human_a_rig.json).
bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
skeleton = [{"name": b.name, "parent": b.parent.name if b.parent else None, "head": [round(c, 6) for c in b.head], "tail": [round(c, 6) for c in b.tail], "roll": round(b.roll, 6),
             "connect": b.use_connect, "deform": b.use_deform} for b in rig.data.edit_bones]
bpy.ops.object.mode_set(mode="OBJECT")
json.dump({"name": rig.name, "bones": skeleton}, open(os.path.join(OUT, "human_a_rig.json"), "w"), indent=0)
bpy.ops.object.select_all(action="DESELECT")
for o in parts + [rig]: o.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "SM_Character_Human_A.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
                         bake_space_transform=False, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", add_leaf_bones=False, use_armature_deform_only=True, bake_anim=False,
                         use_mesh_modifiers=True, path_mode="STRIP")
print("HUMAN_OK", os.path.join(OUT, "SM_Character_Human_A.fbx"))

# ---------------------------------------------------------------- a look at the result
if PREVIEW:
    scene = bpy.context.scene; scene.render.engine = "CYCLES"; scene.cycles.samples = 40; scene.cycles.use_denoising = False; scene.render.resolution_x = 1100; scene.render.resolution_y = 900
    world = bpy.data.worlds.new("w"); scene.world = world; world.use_nodes = True; world.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.8, 0.9, 1); world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3.5; sun.rotation_euler = (math.radians(50), 0, math.radians(35)); scene.collection.objects.link(sun)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); scene.collection.objects.link(cam); scene.camera = cam; cam.data.lens = 60
    cam.location = (1.6, -4.3, 1.05); cam.rotation_euler = (math.radians(88), 0, math.radians(20))
    scene.render.filepath = PREVIEW; bpy.ops.render.render(write_still=True); print("HUMAN_PREVIEW", PREVIEW)
