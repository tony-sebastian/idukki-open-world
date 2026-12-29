"""The long broom of the hills (eerkil chool): a bamboo stick with a bundle of coconut-leaf ribs bound to its end.

Run:  blender -b -P Tools/blender/make_broom.py -- <output folder>      writes SM_Prop_Broom.fbx, with the materials Stick, Ribs, Binding
In the game the stick hangs from the lower hand along -Y: the hand is at the origin, the tips of the ribs are 0.82 m below it (World: People/Broom).
"""
import bpy, math, random, sys
from mathutils import Vector
OUT = sys.argv[sys.argv.index("--") + 1]; bpy.ops.wm.read_factory_settings(use_empty=True); R = random.Random(4); v, f, m = [], [], []
def tube(points, radii, sides, mat):
    base = len(v)
    for k, (p, r) in enumerate(zip(points, radii)):
        d = (points[min(k + 1, len(points) - 1)] - points[max(k - 1, 0)]).normalized(); a = d.cross(Vector((1, 0, 0)) if abs(d.x) < .9 else Vector((0, 1, 0))).normalized(); b = d.cross(a)
        for s in range(sides): t = 2 * math.pi * s / sides; v.append(p + a * math.cos(t) * r + b * math.sin(t) * r)
    for k in range(len(points) - 1):
        for s in range(sides): f.append((base + k * sides + s, base + k * sides + (s + 1) % sides, base + (k + 1) * sides + (s + 1) % sides, base + (k + 1) * sides + s)); m.append(mat)
Z = lambda z, x=0., y=0.: Vector((x, y, z))
tube([Z(.55), Z(.30, .003), Z(0), Z(-.25, -.003), Z(-.42)], [.012, .0135, .0125, .0135, .013], 9, 0)
for z in (.36, .08, -.18): tube([Z(z + .008), Z(z), Z(z - .008)], [.0135, .0155, .0135], 9, 0)          # the joints of the bamboo
for i in range(150):          # ribs: they leave the binding close together and spread, more to the sides than to front and back
    a = R.uniform(0, 2 * math.pi); q = math.sqrt(R.random()); x0, y0 = .020 * q * math.cos(a), .020 * q * math.sin(a); l = R.uniform(.36, .43); x1, y1 = x0 * 5.2 + R.uniform(-.012, .012), y0 * 2.2 + R.uniform(-.010, .010); bend = R.uniform(.0, .025)
    tube([Z(-.36, x0, y0), Z(-.36 - l * .5, (x0 + x1) * .42, (y0 + y1) * .42), Z(-.39 - l, x1 + bend, y1)], [.0016, .0013, .0005], 3, 1)
for k in range(7): z = -.365 - k * .011; tube([Z(z + .0055), Z(z), Z(z - .0055)], [.021, .0245, .021], 12, 2)
me = bpy.data.meshes.new("SM_Prop_Broom"); me.from_pydata([tuple(p) for p in v], [], f)
for n in ("Stick", "Ribs", "Binding"): me.materials.append(bpy.data.materials.new(n))
me.polygons.foreach_set("material_index", m); me.shade_smooth(); o = bpy.data.objects.new("SM_Prop_Broom", me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.export_scene.fbx(filepath=OUT + "/SM_Prop_Broom.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print("BROOM", len(me.vertices), "points,", len(me.polygons), "faces")
