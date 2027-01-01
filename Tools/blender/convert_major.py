"""Turn the Mahindra Major model by Aakash Damare (CGTrader #4332662, see docs/ATTRIBUTION.md) into the game's jeep.

Run:  blender -b -Y "Mahindra Major.blend" -P Tools/blender/convert_major.py -- <output folder>        (Blender 4.2; -Y: no scripts from the
file are run)
The .blend is not in the repository and must not be: its licence allows the model in a game, not handing the file on.

What it does: takes the parts that are seen, at the real size (wheelbase 2.311 m), front towards +Y, driver at +X, on the ground at the
middle of the wheelbase; thins each part to what is needed;
gives the parts the material names VehicleFactory knows; writes body, wheel and steering wheel, and a plainer body for far away. No badges:
the model has none, and the game shows no maker's name.
"""

import math
import re
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

OUT = sys.argv[sys.argv.index("--") + 1]
FRONT, REAR, HUB, RADIUS = -3.045, 2.615, 0.85, 0.85
SCALE = 2.311 / (REAR - FRONT)
LIFT = 0.36 - HUB * SCALE  # the game's axle height is 0.36 m
PLACE = (
    Matrix.Translation((0, 0, LIFT))
    @ Matrix.Rotation(math.pi, 4, "Z")
    @ Matrix.Scale(SCALE, 4)
    @ Matrix.Translation((0, -(FRONT + REAR) / 2, 0))
)
SLOTS = {
    "Car_paint": "Paint",
    "Metal": "Dark",
    "Metal _Bump": "Dark",
    "Metal Grey semi": "Dark",
    "Diffuse Black Body": "Dark",
    "Glossy Plastic": "Dark",
    "Plastic": "Dark",
    "Chrome": "Metal",
    "Mirror": "Metal",
    "Fabric": "Seat",
    "Glass": "Glass",
    "Glass Back Light White": "Reverse",
    "Glass Back Light": "RedLight",
    "Glass Back Light Orange": "Amber",
    "Rubber": "Rubber",
    "Tire Shader": "Rubber",
    "License Plate": "Plate",
    "License Plate Front": "Plate",
}
NEVER = re.compile(
    r"Backdrop|EMPTY|CAR_FUEL BOOLEAN|Light_Back_BOOLEAN|Speedometer$|Gulfbox_BOOLEAN$|^Rim|^Wheel Carrier|^Wheel_|^Tyres|"
    r"Mirror\.001|Rear View mirror$|Rear View mirror\.001|Dial_|Dihal|Meter_Glass|^Steering Wheel|^Steering_steering_horn|"
    r"Nut's|u bolt Nut|^Plane|Small Monitor"
)
WHEEL = {"Wheel_Tyres Low Poly.002": 2600, "Wheel_rim.002": 1700, "Wheel_Lock_Nut.002": 420}
HAND = {"Steering Wheel": 2400, "Steering_steering_horn": 360, "Steering_steering_horn.001": 120}
MOST = {
    "Front-Back Fender": 700,
    "Seat_Front": 700,
    "Seat_Back_Pass": 1000,
    "Dashboard_Gauge's": 700,
    "Dashboard_Gauge-Meter": 500,
    "Car_Mirror": 420,
    "Glass_Windshield": 900,
    "Car_footstep_Side": 900,
    "Front Gill": 3100,
    "Car_Body Panel": 2900,
    "Engine_Exhaust": 420,
    "leaf Spring": 700,
    "Headlight": 1500,
    "Car_Clutch": 220,
    "Gearbox_shifter": 420,
    "Car_Back Hood": 1500,
    "wishbone": 420,
    "U bolt": 200,
    "footStep_Rear": 420,
    "Windshield_Glass": 160,
    "Cooling Fan": 300,
    "steering _box": 420,
    "Brake Light": 420,
    "bonnet-Locker": 420,
    "Stop Button": 312,
}
MATERIALS = {}


def slot(name):
    return MATERIALS.setdefault(name, bpy.data.materials.new("G_" + name))


def named(source, part):
    n = SLOTS.get(re.sub(r"\.\d+$", "", source or "").strip(), "Dark")
    if part.startswith("Car_Back Hood"):
        n = "Canvas"
    if part.startswith(("Light_Front indicator", "Light_Front-indicator", "Light_front indicator")):
        n = "Amber" if n in ("Lights", "Amber") else n
    if part.startswith("Wheel_rim"):
        n = "Rim"
    if part.startswith("Wheel_Lock_Nut"):
        n = "Metal"
    return n


def taken(names, most, keep=None, far=1.0):
    """The named parts as one mesh in the game's place, with every modifier applied and each part thinned to its share."""
    depths = bpy.context.evaluated_depsgraph_get()
    whole = bmesh.new()
    order = []
    total = 0
    for o in names:
        e = o.evaluated_get(depths)
        me = bpy.data.meshes.new_from_object(e, preserve_all_data_layers=False, depsgraph=depths)
        if not me.polygons:
            continue
        me.transform(PLACE @ o.matrix_world)
        me.calc_loop_triangles()
        tris = len(me.loop_triangles)
        limit = most(o.name) * far
        mats = [named(s.material.name if s.material else "", o.name) for s in o.material_slots] or ["Dark"]
        t = bpy.data.objects.new("t", me)
        bpy.context.collection.objects.link(t)
        bpy.context.view_layer.objects.active = t
        bpy.ops.object.select_all(action="DESELECT")
        t.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.remove_doubles(threshold=0.0006)
        bpy.ops.object.mode_set(mode="OBJECT")
        if tris > limit:
            d = t.modifiers.new("d", "DECIMATE")
            d.ratio = max(0.02, limit / tris)
            bpy.ops.object.modifier_apply(modifier="d")
        for p in t.data.polygons:
            n = mats[min(p.material_index, len(mats) - 1)]
            if n not in order:
                order.append(n)
            p.material_index = order.index(n)
        t.data.calc_loop_triangles()
        now = len(t.data.loop_triangles)
        total += now
        whole.from_mesh(t.data)
        bpy.data.objects.remove(t)
        if now > 900:
            print(f"  {o.name}: {tris} -> {now}")
    return whole, order, total


def written(whole, order, name, sharp=36):
    me = bpy.data.meshes.new(name)
    whole.to_mesh(me)
    whole.free()
    for n in order:
        me.materials.append(slot(n))
    for p in me.polygons:
        p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(sharp))
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    for m in list(bpy.data.materials):
        if m.name in order:
            m.name = "old " + m.name
    for n in order:
        slot(n).name = n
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
        use_mesh_modifiers=False,
    )
    lo, hi = np.array([v.co for v in me.vertices]).min(0), np.array([v.co for v in me.vertices]).max(0)
    me.calc_loop_triangles()
    print(f"MAJOR {name}: {len(me.loop_triangles)} triangles, {len(me.vertices)} points, {order}, from {lo.round(3)} to {hi.round(3)}")
    return o


scene = bpy.context.scene
for n, by in (("Car_Accerator", -0.77), ("Car_Clutch", 0.77)):
    scene.objects[n].matrix_world = (
        Matrix.Translation((by, 0, 0)) @ scene.objects[n].matrix_world
    )  # the file has them the wrong way round: clutch left, accelerator right
plate = scene.objects["License PLate Back"]
plate.matrix_world = (
    PLACE.inverted() @ Matrix.Translation((-1.0005, 0.040, 0.285)) @ PLACE @ plate.matrix_world
)  # on the back door beside the spare wheel; in the file it hangs half under the bumper
for o in scene.objects:
    for m in o.modifiers:
        if m.type == "SUBSURF":
            m.levels = m.render_levels = (
                min(m.levels, 1) if o.name not in ("Glass_Windshield", "Car_Back Hood", "Steering Wheel") else m.levels
            )
        if m.type == "NODES":
            m.show_viewport = False
        if m.type == "SCREW" and o.name == "Steering Wheel":
            m.steps = m.render_steps = 44  # round for the eye that sits behind it
        if m.type == "MIRROR" and o.name == "License PLate Back":
            m.show_viewport = False  # one number plate behind, not two


def limit(n):
    return next((v for k, v in MOST.items() if k in n), 400)


body = [o for o in scene.objects if o.type in ("MESH", "CURVE") and not NEVER.search(o.name)]
hidden = re.compile(
    r"engine|Cooling|Clutch|Accer|Brake$|leaf|wishbone|bolt|Joint|Exhaust|Gulfbox|Dashboard_Gauge|Dashb|shifter|Support_bar|"
    r"Storage|Monitor|Stop Button|Wiper|bonnet-Locker|Hinge|hinge|Lock Handle|indicator_bar|fitting|Plane|Roller"
)
objects = {}
objects["body"] = written(*taken(body, limit)[:2], "SM_Vehicle_Jeep_A_Body")
objects["far"] = written(*taken([o for o in body if not hidden.search(o.name)], limit, far=0.28)[:2], "SM_Vehicle_Jeep_A_Body_Plain", 50)
# The wheel: the rear right one of the file (its hub looks outwards, to -X there and to +X here), centred on the origin and brought to the
# game's 0.36 m.
whole, order, _ = taken([scene.objects[n] for n in WHEEL], lambda n: WHEEL[n])
tyre = np.array([v.co for v in whole.verts])
mid = (tyre.min(0) + tyre.max(0)) / 2
grow = 0.36 / ((tyre[:, 2].max() - tyre[:, 2].min()) / 2)
bmesh.ops.transform(whole, matrix=Matrix.Scale(grow, 4) @ Matrix.Translation(-Vector(mid)), verts=whole.verts)
print("WHEEL at", mid.round(3), "grown", round(grow, 3))
objects["wheel"] = written(whole, order, "SM_Vehicle_Jeep_A_Wheel", 40)
# The steering wheel, laid flat about its own middle: the game turns it. Its rim lies in a plane; the shortest direction of its points is
# the column.
whole, order, _ = taken([scene.objects["Steering Wheel"]], lambda n: 900)
rim = np.array([v.co for v in whole.verts])
whole.free()
middle = (rim.min(0) + rim.max(0)) / 2
axis = np.linalg.svd(rim - rim.mean(0), full_matrices=False)[2][2]
axis *= np.sign(-axis[1])  # towards the driver
whole, order, _ = taken([scene.objects[n] for n in HAND], lambda n: HAND[n])
lay = Vector(axis).rotation_difference(Vector((0, 1, 0))).to_matrix().to_4x4()
bmesh.ops.transform(whole, matrix=lay @ Matrix.Translation(-Vector(middle)), verts=whole.verts)
print("STEERING middle", middle.round(3), "axis", axis.round(3), "radius", round(float(np.linalg.norm(rim - middle, axis=1).max()), 3))
objects["hand"] = written(whole, order, "SM_Vehicle_Jeep_A_SteeringWheel", 40)
spare = scene.objects["Tyres Final.001"].matrix_world.translation
print("SPARE", tuple(round(c, 3) for c in PLACE @ spare))
for n in (
    "Car_Mirror",
    "Seat_Front_Driver",
    "Car_Accerator",
    "Car_Brake",
    "Car_Clutch",
    "Car_Base",
    "Dashboard_Gauge-Meter.000",
    "Glass_Windshield",
    "Car_Rear View mirror",
    "Light_Main-front-Headlight",
    "Gearbox_shifter",
):
    e = scene.objects[n].evaluated_get(bpy.context.evaluated_depsgraph_get())
    q = np.array([PLACE @ (scene.objects[n].matrix_world @ v.co) for v in e.data.vertices])
    print("PART", n, q.min(0).round(3), q.max(0).round(3))
bpy.ops.wm.save_as_mainfile(filepath="/tmp/major/game.blend")
