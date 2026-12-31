"""Builds the mugger (marsh crocodile, Crocodylus palustris) of the reservoirs: 3.2 m, to the proportions of a grown animal (head a seventh
of the length, broad snout,
four big neck scutes, rows of keeled scutes along the back, a flattened tail with a double crest that becomes one), skin drawn in code, a
skeleton for swimming, walking and biting.

  blender -b -P Tools/blender/make_crocodile.py -- <output folder> [picture.png]
Faces -Y in Blender (+Z in Unity), belly line at z = 0 when it lies on the ground... the origin is on the ground under the hips."""

import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # Blender does not look beside the script for our own
from crocodile_shape import BODY, HIP, JAW, LIFT, OPEN, PART, UV, F, S, V, add, ball, curve, loft, scute, tooth, tube, width_
from crocodile_skin import H, W, cells, noise, to_srgb, u, v

OUT = sys.argv[sys.argv.index("--") + 1]
PICTURE = sys.argv[sys.argv.index("--") + 2] if len(sys.argv) > sys.argv.index("--") + 2 else None
bpy.ops.wm.read_factory_settings(use_empty=True)
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(5)


loft(BODY, 0, 3.2, 190, 36, 0.0, 0.60)
loft(JAW, 0.012, 0.50, 40, 24, 0.62, 0.74, "Jaw")


def top_(s):
    return curve(BODY, s)[1]


for s in np.arange(0.70, 1.72, 0.062):  # the back: six rows, the middle ones widest
    w = width_(s)
    for k, q in enumerate((0.12, 0.37, 0.62)):
        if q > 0.5 and (s < 0.80 or s > 1.62):
            continue
        for side in (-1, 1):
            scute(s + (0.012 if k % 2 else 0), side * q * w, 0.058, w * 0.235, 0.015 - 0.002 * k)
for s, x, length_one, w in (
    (0.560, 0.036, 0.062, 0.058),
    (0.560, 0.092, 0.052, 0.046),
    (0.615, 0.042, 0.060, 0.056),
):  # the big ones on the neck
    for side in (-1, 1):
        scute(s, side * x, length_one, w, 0.021)
for s in (0.505, 0.515):
    for side in (-1, 1):
        scute(s, side * (0.030 if s == 0.505 else 0.078), 0.030, 0.032, 0.012)
for s in np.arange(1.74, 2.42, 0.060):  # the tail's double crest
    k = (s - 1.74) / 0.68
    x = width_(s) * (0.62 - 0.5 * k)
    for side in (-1, 1):
        scute(s, side * x, 0.066, 0.022, 0.030 + 0.024 * k, 0.9)
for s in np.arange(2.42, 3.13, 0.056):
    scute(s, 0, 0.066, 0.012, 0.062 - 0.030 * (s - 2.42) / 0.7, 0.9)  # one crest to the tip


for side in (-1, 1):
    ball((side * 0.062, 0.332, 0.096), 0.031, (1, 1.6, 0.74), "Head")
    ball((side * 0.0805, 0.322, 0.0985), 0.0180, (1, 1.1, 0.95), "Head", True)  # the eye sits in a low brow
    ball((side * 0.021, 0.034, 0.044), 0.013, (1, 1.4, 0.62), "Head")


for i, s in enumerate(np.linspace(0.022, 0.36, 19)):  # teeth show when the mouth is shut: that is a crocodile
    big = 1 + 0.8 * math.exp(-(((s - 0.085) / 0.02) ** 2)) + 0.5 * math.exp(-(((s - 0.20) / 0.03) ** 2))
    for side in (-1, 1):
        tooth(s, side * (curve(BODY, s)[0] * 0.955), 0.006, 0.017 * big, True, "Head")
        if i < 17:
            tooth(
                s + 0.009,
                side * (curve(JAW, s + 0.012)[0] * 0.93),
                -0.008,
                0.015 * (1 + 0.9 * math.exp(-(((s - 0.07) / 0.015) ** 2))),
                False,
                "Jaw",
            )


LEGS = {}
for name, s, side, size in (
    ("FrontLeft", 0.84, -1, 0.84),
    ("FrontRight", 0.84, 1, 0.84),
    ("HindLeft", 1.56, -1, 1.0),
    ("HindRight", 1.56, 1, 1.0),
):
    front = name.startswith("Front")
    w = curve(BODY, s)[0]
    hip = Vector((side * w * 0.70, s, 0.01))
    knee = Vector((side * (w * 0.70 + 0.150 * size), s + (0.050 if front else -0.070), -0.050))
    ankle = Vector((side * (w * 0.70 + 0.175 * size), s + (-0.040 if front else 0.050), -0.128))
    LEGS[name] = (hip, knee, ankle)

    def mid(a, b, t):
        return tuple(a.lerp(b, t))

    r = size
    tube(
        [mid(hip, knee, t) for t in (0, 0.3, 0.65, 1)] + [mid(knee, ankle, t) for t in (0.3, 0.7, 1)],
        [0.080 * r, 0.078 * r, 0.060 * r, 0.048 * r, 0.044 * r, 0.032 * r, 0.028 * r],
        name,
    )
    toes = 5 if front else 4
    for k in range(toes):
        a = (k - (toes - 1) / 2) * 0.36 + side * 0.25
        d = Vector((math.sin(a), -math.cos(a), 0))
        length_one = 0.095 * size * (1 - 0.12 * abs(k - (toes - 1) / 2)) * (1 if front else 1.35)
        o = ankle + Vector((0, 0, -0.012))
        tube(
            [o + d * length_one * t + Vector((0, 0, -0.006 * t)) for t in (0, 0.4, 0.8, 1.0)],
            [0.018 * size, 0.013 * size, 0.010 * size, 0.003],
            name + "Foot",
            7,
            0.80,
            0.86,
            0.7,
        )
    p = [ankle + Vector((0, 0, -0.012))] + [
        ankle
        + Vector((math.sin((k - (toes - 1) / 2) * 0.36 + side * 0.25), -math.cos((k - (toes - 1) / 2) * 0.36 + side * 0.25), 0))
        * (0.066 * size * (1 if front else 1.4))
        + Vector((0, 0, -0.017))
        for k in range(toes)
    ]  # the web between the toes
    f = [(0, i, i + 1) for i in range(1, toes)] + [(0, i + 1, i) for i in range(1, toes)]
    add([tuple(q) for q in p], f, [[(0.3, 0.80)] * 3] * len(f), [s] * len(p), name + "Foot")

# into Blender: from the snout backwards is +Y, so the animal faces -Y; raised so that its belly lies on the ground
mesh = bpy.data.meshes.new("Mugger")
mesh.from_pydata([(x, s - HIP, z + LIFT) for x, s, z in V], [], F)
uv = mesh.uv_layers.new(name="UV")
i = 0
for corners in UV:
    for c in corners:
        uv.data[i].uv = c
        i += 1
body = bpy.data.objects.new("SM_Animal_Mugger", mesh)
bpy.context.collection.objects.link(body)
bm = bmesh.new()
bm.from_mesh(mesh)
bm.faces.ensure_lookup_table()
bm.faces.index_update()
bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f.index not in OPEN])
bm.to_mesh(mesh)
bm.free()
for p in mesh.polygons:
    p.use_smooth = True

# skeleton
arm = bpy.data.armatures.new("Mugger")
rig = bpy.data.objects.new("Rig", arm)
bpy.context.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
bones = {}


def bone(name, a, b, parent=None):
    e = arm.edit_bones.new(name)
    e.head, e.tail = a, b
    e.roll = 0
    e.parent = arm.edit_bones[parent] if parent else None
    bones[name] = (Vector(a), Vector(b))


def patch_of(s, z=0.03):
    return (0, s - HIP, z + LIFT)


bone("Hips", patch_of(1.56), patch_of(1.70))
chain = [("Spine1", 1.56, 1.30), ("Spine2", 1.30, 1.04), ("Chest", 1.04, 0.78), ("Neck", 0.78, 0.52), ("Head", 0.52, 0.02)]
last = "Hips"
for n, a, b in chain:
    bone(n, patch_of(a), patch_of(b, 0.03 if n != "Head" else 0.02), last)
    last = n
bone("Jaw", patch_of(0.47, -0.03), patch_of(0.03, -0.02), "Head")
last = "Hips"
TAIL = np.linspace(1.70, 3.20, 9)
for k in range(8):
    bone(f"Tail{k + 1}", patch_of(TAIL[k]), patch_of(TAIL[k + 1]), last)
    last = f"Tail{k + 1}"
for n, (h, k, a) in LEGS.items():

    def up(q):
        return (q.x, q.y - HIP, q.z + LIFT)

    bone(n + "Upper", up(h), up(k), "Chest" if n.startswith("Front") else "Hips")
    bone(n + "Lower", up(k), up(a), n + "Upper")
    bone(n + "Foot", up(a), up(a + Vector((0, -0.12, -0.01))), n + "Lower")
bpy.ops.object.mode_set(mode="OBJECT")

# weights: along the spine by distance, limbs by the piece they belong to
groups = {n: body.vertex_groups.new(name=n) for n in bones}
line = [
    ("Head", 0.02, 0.50),
    ("Neck", 0.50, 0.78),
    ("Chest", 0.78, 1.04),
    ("Spine2", 1.04, 1.30),
    ("Spine1", 1.30, 1.56),
    ("Hips", 1.56, 1.70),
] + [(f"Tail{k + 1}", TAIL[k], TAIL[k + 1]) for k in range(8)]


def spine(s):
    out = []
    for n, a, b in line:
        soft = 0.10 if a > 0.6 else 0.05
        w = np.clip((s - a) / soft + 0.5, 0, 1) * np.clip((b - s) / soft + 0.5, 0, 1)
        if n == "Head" and s < 0.3:
            w = 1
        if n == "Tail8" and s > 3.1:
            w = 1
        if w > 0.01:
            out.append((n, float(w)))
    t = sum(w for _, w in out)
    return [(n, w / t) for n, w in out]


for i, (s, part, p) in enumerate(zip(S, PART, V, strict=False)):
    if part in ("Jaw", "Head"):
        groups[part].add([i], 1, "REPLACE")
        continue
    if part.endswith("Foot"):
        groups[part].add([i], 1, "REPLACE")
        continue
    if part in LEGS:
        h, k, a = LEGS[part]
        q = Vector(p)

        def d(u, v, q=q):
            return (q - (u + (v - u) * max(0, min(1, (q - u).dot(v - u) / (v - u).length_squared)))).length

        du, dl, df = d(h, k), d(k, a), (q - a).length
        t = (q - h).length / (k - h).length
        if t < 0.45 and du < dl:
            w = [(part + "Upper", 0.45 + t), ("Chest" if part.startswith("Front") else "Hips", max(0, 0.55 - t))]
        else:
            wu, wl = 1 / (du**2 + 1e-4), 1 / (dl**2 + 1e-4)
            w = [(part + "Upper", wu), (part + "Lower", wl)] + ([(part + "Foot", 1 / (df**2 + 1e-4))] if df < 0.04 else [])
        t = sum(x for _, x in w)
        for n, x in w:
            groups[n].add([i], x / t, "REPLACE")
        continue
    for n, w in spine(s):
        groups[n].add([i], w, "REPLACE")
mod = body.modifiers.new("Rig", "ARMATURE")
mod.object = rig
body.parent = rig

# skin: 2048 x 1024, u along the body, v round it (0 and .5 are the flanks, .25 the back, .75 of the first strip the belly)
ring = np.where(v < 0.6, v / 0.6, 0.25)
back = np.clip(np.sin(ring * 2 * math.pi), 0, 1)
belly = np.clip(-np.sin(ring * 2 * math.pi), 0, 1)
s = u * 3.2
small, t1 = cells(150, 46, 1)
large, t2 = cells(52, 20, 2, 0.10)
fine, t3 = cells(230, 90, 3)
on_back = np.clip((back - 0.35) * 5, 0, 1) * (s > 0.52) * (v < 0.6)
on_belly = np.clip((belly - 0.45) * 5, 0, 1) * (v < 0.6)
head = np.clip((0.50 - s) * 20, 0, 1) * (v < 0.6)
seam = small * (1 - on_back) + large * on_back
seam = seam * (1 - on_belly) + large * on_belly
seam = seam * (1 - head) + (0.75 + 0.25 * fine) * head
tone = t1 * (1 - on_back) + t2 * on_back
bands = (
    np.clip(np.sin((s - 0.7) * 2 * math.pi / 0.235 + 1.1 * noise(6, 6, 7) * 0.35) * 1.6, 0, 1)
    * np.clip((s - 0.75) * 4, 0, 1)
    * (1 - np.clip(belly * 1.6, 0, 1))
)
blot = np.clip(noise(26, 16, 8, 0.8) - 0.25, 0, 1.4)
olive = np.array([0.128, 0.112, 0.066])
dark = np.array([0.034, 0.031, 0.022])
pale = np.array([0.36, 0.315, 0.20])
mud = np.array([0.17, 0.14, 0.092])
c = np.ones((H, W, 3)) * olive
c = c * (1 + 0.10 * tone[..., None])
c += (dark - c) * (np.clip(0.62 * bands + 0.42 * blot, 0, 0.85))[..., None]
under = np.clip((belly - 0.12) * 1.9, 0, 1) * (v < 0.6)
c += (pale - c) * under[..., None]
c += (mud - c) * (np.clip(noise(12, 9, 9) - 0.4, 0, 1) * 0.30)[..., None]
jaw = (v >= 0.62) & (v < 0.745)
q = (v - 0.62) / 0.12
low = np.clip(-np.sin(q * 2 * math.pi) * 2 + 0.4, 0, 1)
c = np.where(jaw[..., None], olive * (1 - low[..., None]) + pale * low[..., None], c)
mouth = jaw & (np.sin(q * 2 * math.pi) > 0.72)
c = np.where(mouth[..., None], np.array([0.62, 0.42, 0.30]), c)
c *= (0.62 + 0.38 * np.clip(seam * 2.2, 0, 1))[..., None]
c *= (1 + 0.05 * noise(500, 300, 10, 0.3))[..., None]
eye = v > 0.97
c = np.where((eye & (u < 0.94))[..., None], np.array([0.30, 0.22, 0.05]), c)
c = np.where((eye & (u >= 0.94))[..., None], np.array([0.70, 0.63, 0.46]), c)
c = np.where((eye & (u >= 0.97))[..., None], 0.004, c)


def save(a, name, colour=True):
    im = bpy.data.images.new(name, W, H, alpha=a.shape[-1] == 4)
    im.colorspace_settings.name = "sRGB" if colour else "Non-Color"
    px = np.ones((H, W, 4), np.float32)
    px[..., : a.shape[-1]] = np.clip(a[::-1], 0, 1)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw = os.path.join(OUT, name)
    im.file_format = "PNG"
    im.save()
    return im


albedo = save(to_srgb(c), "T_Mugger_Albedo.png")
hgt = np.clip(seam * 2.4, 0, 1) * (1 + 1.2 * on_back) + 0.06 * noise(400, 260, 11, 0.3)
gx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) * 0.9
gy = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) * 0.9
n = np.stack([-gx, gy, np.ones_like(gx)], -1)
n /= np.linalg.norm(n, axis=-1, keepdims=True)
n[eye] = (0, 0, 1)
normal = save(n * 0.5 + 0.5, "T_Mugger_Normal.png", False)
mask = np.zeros((H, W, 4))
mask[..., 1] = 0.55 + 0.45 * np.clip(seam * 2, 0, 1)
mask[..., 3] = np.where(eye & ((u < 0.94) | (u > 0.97)), 0.92, 0.30 + 0.10 * under)
im = save(mask, "T_Mugger_Mask.png", False)

mat = bpy.data.materials.new("M_Mugger")
mat.use_nodes = True
nt = mat.node_tree
b = nt.nodes["Principled BSDF"]
t = nt.nodes.new("ShaderNodeTexImage")
t.image = albedo
nt.links.new(t.outputs[0], b.inputs["Base Color"])
tn = nt.nodes.new("ShaderNodeTexImage")
tn.image = normal
nm = nt.nodes.new("ShaderNodeNormalMap")
nt.links.new(tn.outputs[0], nm.inputs[1])
nt.links.new(nm.outputs[0], b.inputs["Normal"])
b.inputs["Roughness"].default_value = 0.62
mesh.materials.append(mat)
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
rig.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=os.path.join(OUT, "SM_Animal_Mugger.fbx"),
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
    path_mode="STRIP",
)
print("MUGGER", len(V), "points", sum(len(f) - 2 for f in F), "triangles")
if PICTURE:
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 24
    sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = 1400, 700
    w = bpy.data.worlds.new("W")
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.7, 0.85, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.7
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 4
    sun.rotation_euler = (0.7, 0.3, 0.6)
    sc.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=30)
    g = bpy.data.materials.new("G")
    g.use_nodes = True
    g.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.22, 0.15, 0.10, 1)
    bpy.context.object.data.materials.append(g)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    for k, (eye_, look, lens) in enumerate((((2.6, -2.6, 1.3), (0, 0.05, 0.1), 42), ((0.75, -2.25, 0.42), (0, -1.25, 0.14), 50))):
        cam.location = eye_
        cam.rotation_euler = (Vector(look) - Vector(eye_)).to_track_quat("-Z", "Y").to_euler()
        cam.data.lens = lens
        sc.render.filepath = PICTURE.replace(".png", f"_{k}.png")
        bpy.ops.render.render(write_still=True)
