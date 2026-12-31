"""Build the flying bird used for every species seen in the sky, and export it as two FBX files.

Run:  blender -b -P Tools/blender/make_bird.py -- <output folder> [preview.png]
Blender axes: +Y is the way the bird flies, +Z up, origin at the middle of the body between the wing roots.
Two files: Body (body, head, beak, tail) and Wing (the right wing, origin at its root, lying along +X; the left wing is the
same mesh mirrored in Unity). The model is one metre from wing tip to wing tip; each species is this bird scaled and coloured
(BirdFactory): a crow, a kite and a parakeet differ in span, in how long the tail is, and in colour, which is all that can be
told of a bird against the sky. Material slots: Body, Head, Beak, Tail, Wing, WingTip.
"""

import itertools
import math
import sys

import bmesh
import bpy

args = sys.argv[sys.argv.index("--") + 1 :]
OUT = args[0]
PREVIEW = args[1] if len(args) > 1 else None
PI = math.pi
bpy.ops.wm.read_factory_settings(use_empty=True)
M = {n: bpy.data.materials.new(n) for n in ["Body", "Head", "Beak", "Tail", "Wing", "WingTip"]}
parts = []


def skin(rows, mat, thickness, smooth=1):
    mesh = bpy.data.meshes.new("s")
    bm = bmesh.new()
    grid = [[bm.verts.new(p) for p in row] for row in rows]
    for a, b in itertools.pairwise(grid):
        for i in range(len(a) - 1):
            bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new("s", mesh)
    bpy.context.scene.collection.objects.link(o)
    if smooth:
        m = o.modifiers.new("ss", "SUBSURF")
        m.levels = smooth
        m.render_levels = smooth
    m = o.modifiers.new("so", "SOLIDIFY")
    m.thickness = thickness
    m.offset = 0
    o.data.materials.append(M[mat])
    parts.append(o)
    return o


def blob(sx, sy, sz, x, y, z, mat, segments=16, rings=10):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=0.5, location=(x, y, z))
    o = bpy.context.object
    o.scale = (sx, sy, sz)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(M[mat])
    parts.append(o)
    return o


def join(name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(parts) > 1:
        bpy.ops.object.join()
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o = bpy.context.object
    o.name = name
    o.data.name = name
    for p in o.data.polygons:
        p.use_smooth = True
    parts.clear()
    return o


def export(o, name):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(
        filepath=f"{OUT}/{name}.fbx",
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="EDGE",
        add_leaf_bones=False,
    )
    print(f"BIRD {name}: {sum(len(p.vertices) - 2 for p in o.data.polygons)} tris, size {[round(c, 3) for c in o.dimensions]}")


# ---------------------------------------------------------------- body: a spindle, a head, a beak, a tail fan
blob(0.105, 0.30, 0.095, 0, 0.0, 0, "Body")
blob(0.085, 0.16, 0.08, 0, -0.13, 0.004, "Body")
blob(0.07, 0.085, 0.066, 0, 0.165, 0.018, "Head")
bpy.ops.mesh.primitive_cone_add(
    vertices=10, radius1=0.016, radius2=0.002, depth=0.055, location=(0, 0.228, 0.012), rotation=(-PI / 2, 0, 0)
)
bpy.context.object.data.materials.append(M["Beak"])
parts.append(bpy.context.object)
skin(
    [
        [(-0.022, -0.17, 0.0), (0.0, -0.17, 0.004), (0.022, -0.17, 0.0)],
        [(-0.05, -0.27, 0.0), (0.0, -0.275, 0.003), (0.05, -0.27, 0.0)],
        [(-0.062, -0.34, 0.0), (0.0, -0.33, 0.002), (0.062, -0.34, 0.0)],
    ],
    "Tail",
    0.006,
)
body = join("SM_Bird_A_Body")
export(body, "SM_Bird_A_Body")

# ---------------------------------------------------------------- right wing: root at the origin, tip at x = 0.5
# Stations along the span: (x, leading edge y, trailing edge y, lift of the wing at this point). Arm, then the longer hand.
stations = [(0.0, 0.075, -0.085, 0.0), (0.09, 0.095, -0.095, 0.012), (0.20, 0.105, -0.09, 0.018), (0.30, 0.09, -0.085, 0.015)]
hand = [(0.30, 0.09, -0.085, 0.015), (0.38, 0.065, -0.085, 0.008), (0.45, 0.03, -0.075, 0.0), (0.50, -0.02, -0.05, -0.006)]
# One sheet from root to tip, so there is no gap at the wrist; the faces of the hand take the WingTip material.
span = stations + hand[1:]
sheet = skin(
    [[(x, lead, z), (x, lead * 0.35 + trail * 0.65 + 0.05, z + 0.012), (x, trail, z - 0.004)] for x, lead, trail, z in span], "Wing", 0.007
)
sheet.data.materials.append(M["WingTip"])
for face in sheet.data.polygons:
    if sum(sheet.data.vertices[v].co.x for v in face.vertices) / len(face.vertices) > 0.30:
        face.material_index = 1
wing = join("SM_Bird_A_Wing")
export(wing, "SM_Bird_A_Wing")
print("BIRD_OK")

if PREVIEW:
    colours = {
        "Body": (0.05, 0.05, 0.055),
        "Head": (0.3, 0.28, 0.26),
        "Beak": (0.05, 0.05, 0.05),
        "Tail": (0.04, 0.04, 0.045),
        "Wing": (0.05, 0.05, 0.055),
        "WingTip": (0.03, 0.03, 0.03),
    }
    for n, c in colours.items():
        m = M[n]
        m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*c, 1)
    left = wing.copy()
    bpy.context.scene.collection.objects.link(left)
    left.scale = (-1, 1, 1)
    wing.rotation_euler = (0, -0.25, 0)
    left.rotation_euler = (0, 0.25, 0)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.render.resolution_x = 900
    scene.render.resolution_y = 520
    world = bpy.data.worlds.new("w")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.7, 0.8, 0.95, 1)
    bpy.ops.object.light_add(type="SUN", rotation=(0.6, 0, 0.6))
    bpy.context.object.data.energy = 3
    from mathutils import Vector

    bpy.ops.object.camera_add(location=(0.9, 0.9, 0.55))
    cam = bpy.context.object
    cam.rotation_euler = (Vector((0, 0, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 55
    scene.camera = cam
    scene.render.filepath = PREVIEW
    bpy.ops.render.render(write_still=True)
