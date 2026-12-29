"""The drum of Kerala's festivals (chenda), its stick (kol) and a cymbal (ilathalam).

Run:  blender -b -P Tools/blender/make_chenda.py -- <output folder>      writes SM_Prop_Chenda.fbx, SM_Prop_Chenda_Stick.fbx, SM_Prop_Ilathalam.fbx
The chenda stands upright round its own middle: 0.56 m tall, played on the upper hide. The stick runs up from the fist (origin) to its slightly bent tip. The cymbal faces +X.
"""
import bpy, math, sys
from mathutils import Vector
OUT = sys.argv[sys.argv.index("--") + 1]; bpy.ops.wm.read_factory_settings(use_empty=True)
class Shape:
    def __init__(s): s.v, s.f, s.m = [], [], []
    def tube(s, points, radii, sides, mat, close=False, caps=False):
        base = len(s.v); n = len(points)
        for k, (p, r) in enumerate(zip(points, radii)):
            nxt, prv = (points[(k + 1) % n], points[k - 1]) if close else (points[min(k + 1, n - 1)], points[max(k - 1, 0)]); d = (nxt - prv).normalized(); a = d.cross(Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0))).normalized(); b = d.cross(a)
            for i in range(sides): t = 2 * math.pi * i / sides; s.v.append(p + a * math.cos(t) * r + b * math.sin(t) * r)
        for k in range(n if close else n - 1):
            q = (k + 1) % n
            for i in range(sides): j = (i + 1) % sides; s.f.append((base + k * sides + i, base + k * sides + j, base + q * sides + j, base + q * sides + i)); s.m.append(mat)
        if caps: s.f += [tuple(base + i for i in range(sides)), tuple(base + (n - 1) * sides + i for i in range(sides))]; s.m += [mat, mat]
    def turned(s, profile, sides, mat):          # (radius, height) round the upright axis
        base = len(s.v)
        for r, z in profile:
            for i in range(sides): t = 2 * math.pi * i / sides; s.v.append(Vector((r * math.cos(t), r * math.sin(t), z)))
        for k in range(len(profile) - 1):
            for i in range(sides): j = (i + 1) % sides; s.f.append((base + k * sides + i, base + k * sides + j, base + (k + 1) * sides + j, base + (k + 1) * sides + i)); s.m.append(mat)
    def out(s, name, mats, turn=None):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(turn(p) if turn else p) for p in s.v], [], s.f)
        for n in mats: me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
        me.polygons.foreach_set("material_index", s.m); me.shade_smooth(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active = o; o.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.uv.smart_project(); bpy.ops.object.mode_set(mode="OBJECT"); mod = o.modifiers.new("E", "EDGE_SPLIT"); mod.split_angle = math.radians(40)
        bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, add_leaf_bones=False)
        print(name, len(me.vertices), "points,", len(me.polygons), "faces")
C = lambda r, a, z: Vector((r * math.cos(a), r * math.sin(a), z)); H, T = .28, 2 * math.pi
d = Shape(); d.turned([(.112, -H + .01), (.121, -.12), (.123, 0), (.121, .12), (.112, H - .01)], 40, 0)          # the hollow body of jack wood
for up in (1, -1):          # hide on a hoop of bamboo wider than the body
    d.turned([(.0005, up * H), (.05, up * H), (.10, up * (H + .001)), (.138, up * H), (.146, up * (H - .006)), (.147, up * (H - .022)), (.140, up * (H - .030)), (.112, up * (H - .030))], 40, 1); d.tube([C(.146, T * k / 40, up * (H - .019)) for k in range(40)], [.0062] * 40, 6, 2, close=True)
N = 14
for k in range(N):          # the cords that keep it tuned, drawn together in pairs by a ring below the middle
    a, b, c = T * k / N, T * (k + .5) / N, T * (k + 1) / N; d.tube([C(.149, a, H - .02), C(.131, a + (b - a) * .7, .02), C(.129, b, -.07)], [.0032] * 3, 5, 2); d.tube([C(.149, c, H - .02), C(.131, c + (b - c) * .7, .02), C(.129, b, -.07)], [.0032] * 3, 5, 2); d.tube([C(.129, b, -.07), C(.149, b, -H + .02)], [.0036] * 2, 5, 2); d.tube([C(.133, b, -.055), C(.134, b, -.085)], [.0075] * 2, 6, 2, caps=True)
d.out("SM_Prop_Chenda", ("Wood", "Hide", "Cord"))
s = Shape(); s.tube([Vector((0, z, y)) for y, z in ((-.045, 0), (0, 0), (.12, 0), (.22, .002), (.262, .008), (.285, .018))], [.0062, .0070, .0066, .0068, .0076, .0060], 8, 0, caps=True); s.out("SM_Prop_Chenda_Stick", ("Stick",))
i = Shape(); i.turned([(.0005, .030), (.016, .029), (.028, .022), (.036, .008), (.045, .003), (.080, 0), (.092, .001), (.092, -.003), (.080, -.004), (.045, -.001), (.034, .003), (.025, .017), (.0005, .025)], 32, 0); i.tube([Vector((0, 0, .028)), Vector((0, .004, .05)), Vector((0, 0, .075))], [.004, .004, .010], 6, 1, caps=True)
i.out("SM_Prop_Ilathalam", ("Bronze", "Cord"), turn=lambda p: Vector((-p.z, p.y, p.x)))
