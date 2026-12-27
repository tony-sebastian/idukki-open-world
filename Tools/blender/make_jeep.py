"""Build the hill-taxi jeep (open-body 4x4 of the kind used across Idukki) and export body and wheel as FBX.

Run:  blender -b -P Tools/blender/make_jeep.py -- <output folder>
Blender axes: +Y is the front of the vehicle, +Z up, origin on the ground at the centre of the wheelbase.
The FBX arrives in Unity as (x, y, z) -> (-x, z, -y); the prefab turns the body half a turn so the bonnet faces +Z, which puts
Blender +X on Unity +X. India drives on the left with the driver on the right, so the driver sits at Blender +X.
Material slots are named (Paint, Rubber, Rim, Metal, Glass, Canvas, Seat, Dark, Lights, Amber, RedLight, Plate);
Unity assigns the real materials by these names. Real dimensions: wheelbase 2.10 m, track 1.32 m, tyre radius 0.36 m.
"""
import bpy, math, sys
OUT = sys.argv[sys.argv.index("--") + 1]; PI = math.pi
bpy.ops.wm.read_factory_settings(use_empty=True)
M = {n: bpy.data.materials.new(n) for n in "Paint Rubber Rim Metal Glass Canvas Seat Dark Lights Amber RedLight Plate".split()}
parts = []

def finish(o, mat, bev, seg=2):
    if bev: m = o.modifiers.new("b", "BEVEL"); m.width = bev; m.segments = seg; m.limit_method = "ANGLE"; m.angle_limit = math.radians(40)
    o.data.materials.append(M[mat]); parts.append(o); return o
def box(sx, sy, sz, x, y, z, mat, bev=0.012, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z), rotation=rot); o = bpy.context.object; o.scale = (sx, sy, sz)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return finish(o, mat, bev)
def cyl(r, depth, x, y, z, mat, rot=(0, PI / 2, 0), verts=28, bev=0.006, seg=2):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=(x, y, z), rotation=rot); return finish(bpy.context.object, mat, bev, seg)
def mirror(fn, *a, **k):
    for s in (-1, 1): fn(*[(v * s if i == fn.__code__.co_varnames.index("x") else v) for i, v in enumerate(a)], **k)
def bake_and_join(name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.convert(target="MESH")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)      # so the joined mesh is in world space, origin at (0, 0, 0)
    bpy.ops.object.join(); bpy.context.scene.cursor.location = (0, 0, 0); bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o = bpy.context.object; o.name = name; o.data.name = name
    for p in o.data.polygons: p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(38)); parts.clear(); return o
def export(o, name):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS",
                             bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="EDGE", add_leaf_bones=False)
    print(f"JEEP {name}: {sum(len(p.vertices) - 2 for p in o.data.polygons)} tris")

# ---------------------------------------------------------------- chassis and running gear
mirror(box, 0.08, 3.5, 0.12, 0.38, -0.05, 0.50, "Dark", 0.01)
for y in (1.05, -1.05):
    cyl(0.05, 1.30, 0, y, 0.36, "Dark"); mirror(box, 0.06, 0.95, 0.035, 0.42, y, 0.44, "Dark", 0.004)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.14, segments=16, ring_count=10, location=(0.12, y, 0.36)); finish(bpy.context.object, "Dark", 0)
cyl(0.035, 2.1, 0.12, 0.0, 0.40, "Dark", rot=(PI / 2, 0, 0)); cyl(0.03, 1.7, -0.30, -1.0, 0.40, "Metal", rot=(PI / 2, 0, 0))
box(1.0, 1.0, 0.28, 0, 1.08, 0.66, "Dark", 0)
# ---------------------------------------------------------------- body tub
box(1.50, 2.30, 0.05, 0, -0.65, 0.60, "Paint")
mirror(box, 0.04, 1.35, 0.50, 0.75, -1.125, 0.86, "Paint"); mirror(box, 0.04, 0.95, 0.28, 0.75, 0.025, 0.75, "Paint")
box(1.50, 0.04, 0.50, 0, -1.80, 0.86, "Paint"); mirror(box, 0.24, 0.92, 0.30, 0.61, -1.05, 0.77, "Paint", 0.03)
mirror(box, 0.11, 0.98, 0.04, 0.80, -1.05, 0.79, "Dark", 0.015); mirror(box, 0.13, 0.55, 0.03, 0.84, 0.02, 0.50, "Dark", 0.008)
box(1.50, 0.10, 0.55, 0, 0.52, 0.86, "Paint"); box(1.50, 0.32, 0.05, 0, 0.60, 1.125, "Paint", 0.02)
# ---------------------------------------------------------------- bonnet, wings, grille, lights
box(1.00, 1.05, 0.30, 0, 1.085, 0.975, "Paint", 0.035, rot=(-0.035, 0, 0))
mirror(box, 0.31, 1.12, 0.05, 0.655, 1.08, 0.80, "Paint", 0.02); mirror(box, 0.31, 0.05, 0.24, 0.655, 1.63, 0.69, "Paint", 0.02)
mirror(box, 0.03, 1.05, 0.20, 0.50, 1.085, 0.72, "Paint", 0.006)
box(1.00, 0.04, 0.52, 0, 1.625, 0.87, "Paint", 0.015)
for i in range(7): box(0.046, 0.02, 0.31, (i - 3) * 0.085, 1.648, 0.89, "Dark", 0)
mirror(cyl, 0.10, 0.03, 0.38, 1.640, 0.92, "Metal", rot=(PI / 2, 0, 0)); mirror(cyl, 0.085, 0.045, 0.38, 1.655, 0.92, "Lights", rot=(PI / 2, 0, 0), bev=0.012, seg=3)
mirror(box, 0.075, 0.03, 0.045, 0.66, 1.662, 0.74, "Amber", 0.008); mirror(box, 0.07, 0.03, 0.12, 0.66, -1.832, 0.80, "RedLight", 0.01)
box(1.62, 0.07, 0.11, 0, 1.745, 0.55, "Dark", 0.02); mirror(box, 0.06, 0.14, 0.06, 0.38, 1.67, 0.55, "Dark", 0); box(1.55, 0.07, 0.10, 0, -1.87, 0.52, "Dark", 0.02)
box(0.34, 0.012, 0.11, 0, 1.786, 0.55, "Plate", 0); box(0.34, 0.012, 0.11, 0.42, -1.826, 0.72, "Plate", 0)
# ---------------------------------------------------------------- windscreen and top
T = 0.12
mirror(box, 0.05, 0.05, 0.64, 0.72, 0.50, 1.44, "Dark", 0.008, rot=(T, 0, 0)); box(1.49, 0.05, 0.05, 0, 0.462, 1.752, "Dark", 0.008); box(1.49, 0.05, 0.05, 0, 0.538, 1.128, "Dark", 0.008)
box(1.40, 0.012, 0.58, 0, 0.50, 1.44, "Glass", 0, rot=(T, 0, 0))
box(1.54, 2.34, 0.05, 0, -0.68, 1.795, "Canvas", 0.025); box(1.52, 0.04, 0.66, 0, -1.82, 1.445, "Canvas", 0.015); box(0.80, 0.012, 0.30, 0, -1.845, 1.50, "Glass", 0)
mirror(box, 0.04, 1.35, 0.66, 0.755, -1.125, 1.445, "Canvas", 0.015); mirror(box, 0.012, 0.80, 0.30, 0.78, -1.10, 1.50, "Glass", 0); mirror(box, 0.05, 0.05, 0.68, 0.75, -0.45, 1.445, "Dark", 0.008)
# ---------------------------------------------------------------- cabin
mirror(box, 0.48, 0.50, 0.14, 0.36, -0.10, 0.80, "Seat", 0.045); mirror(box, 0.48, 0.12, 0.56, 0.36, -0.39, 1.10, "Seat", 0.045, rot=(-0.12, 0, 0))
mirror(box, 0.30, 1.20, 0.10, 0.34, -1.15, 0.97, "Seat", 0.035); box(1.42, 0.16, 0.20, 0, 0.42, 1.02, "Dark", 0.03)
# No steering wheel here: it turns, so it is a part of its own, made in Unity (VehicleFactory). Pedals for the right-hand driver: clutch, brake, accelerator.
for x, high in ((0.22, 0.10), (0.36, 0.10), (0.50, 0.07)):
    box(0.065, 0.012, high, x, 0.405, 0.735, "Rubber", 0.004, rot=(-0.55, 0, 0)); cyl(0.009, 0.24, x, 0.445, 0.845, "Dark", rot=(-0.25, 0, 0), verts=8, bev=0)
cyl(0.015, 0.36, 0.0, 0.05, 0.80, "Dark", rot=(0.35, 0, 0), verts=10, bev=0); bpy.ops.mesh.primitive_uv_sphere_add(radius=0.035, segments=12, ring_count=8, location=(0, -0.01, 0.975)); finish(bpy.context.object, "Dark", 0)
mirror(box, 0.20, 0.02, 0.02, 0.85, 0.52, 1.26, "Dark", 0); mirror(box, 0.13, 0.025, 0.18, 0.96, 0.50, 1.29, "Dark", 0.012)
export(bake_and_join("SM_Vehicle_Jeep_A_Body"), "SM_Vehicle_Jeep_A_Body")
# ---------------------------------------------------------------- wheel (axis along X, centred on the origin)
cyl(0.36, 0.22, 0, 0, 0, "Rubber", verts=40, bev=0.035, seg=4)
for i in range(30):
    a = 2 * PI * i / 30
    box(0.085, 0.045, 0.02, -0.055 if i % 2 else 0.055, math.cos(a) * 0.362, math.sin(a) * 0.362, "Rubber", 0.004, rot=(a + PI / 2, 0, 0))
cyl(0.205, 0.225, 0, 0, 0, "Rim", verts=32, bev=0.01); cyl(0.165, 0.235, 0, 0, 0, "Dark", verts=32, bev=0); cyl(0.15, 0.20, -0.03, 0, 0, "Rim", verts=32, bev=0.02, seg=3)
cyl(0.062, 0.245, 0, 0, 0, "Metal", verts=20, bev=0.01)
for i in range(5): a = 2 * PI * i / 5; cyl(0.014, 0.235, 0, math.cos(a) * 0.105, math.sin(a) * 0.105, "Metal", verts=8, bev=0)
export(bake_and_join("SM_Vehicle_Jeep_A_Wheel"), "SM_Vehicle_Jeep_A_Wheel")
