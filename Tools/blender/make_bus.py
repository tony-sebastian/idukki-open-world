"""Build the private bus of the Kerala hills and export its parts as FBX.

Run:  blender -b -P Tools/blender/make_bus.py -- <output folder> [preview folder]
Blender axes: +Y is the front, +Z up, origin on the ground midway between the axles. Arrives in Unity as make_auto.py's parts do.
A front-engined bus with a body built in a local workshop, as they are here: open window bays with bars and roller shutters instead of glass, two folding doors on the left side, a carrier on the
roof with a ladder at the back, two rows of seats with a gangway. Length 8.6 m, width 2.42 m, height 3.05 m without the carrier, wheelbase 4.40 m, tyres 0.47 m radius. The driver sits on the right.
No maker's badge and no operator's name. Files: Body, Wheel (axis along X, centred, the outer one of the rear pair included), WheelRear, SteeringWheel (origin at its middle, axis along Y).
Material slots: Paint, Trim (the light band), Stripe, Rubber, Rim, Metal, Glass, Seat, Dark, Floor, Lights, Amber, RedLight, Plate, Board (destination board; its own UVs, 0 to 1).
"""
import bpy, bmesh, math, os, sys
args = sys.argv[sys.argv.index("--") + 1:]; OUT = args[0]; PREVIEW = args[1] if len(args) > 1 else None; PI = math.pi
bpy.ops.wm.read_factory_settings(use_empty=True)
M = {n: bpy.data.materials.new(n) for n in "Paint Trim Stripe Rubber Rim Metal Glass Seat Dark Floor Lights Amber RedLight Plate Board".split()}
parts = []; R = 0.47; FRONT, REAR = 2.20, -2.20; NOSE, TAIL, W = 3.95, -4.65, 1.21; FLOOR, SILL, HEAD, TOP = 0.98, 1.62, 2.38, 3.05


def finish(o, mat, bev, seg=2):
    if bev: m = o.modifiers.new("b", "BEVEL"); m.width = bev; m.segments = seg; m.limit_method = "ANGLE"; m.angle_limit = math.radians(40)
    o.data.materials.append(M[mat]); parts.append(o); return o
def box(x0, x1, y0, y1, z0, z1, mat, bev=0.0, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), rotation=rot); o = bpy.context.object; o.scale = (abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return finish(o, mat, bev)
def cyl(r, depth, x, y, z, mat, rot=(0, PI / 2, 0), verts=24, bev=0.0): bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=(x, y, z), rotation=rot); return finish(bpy.context.object, mat, bev)
def tube(points, r, mat, res=1):
    curve = bpy.data.curves.new("t", "CURVE"); curve.dimensions = "3D"; curve.bevel_depth = r; curve.bevel_resolution = res; s = curve.splines.new("POLY"); s.points.add(len(points) - 1)
    for p, q in zip(s.points, points): p.co = (*q, 1)
    o = bpy.data.objects.new("t", curve); bpy.context.scene.collection.objects.link(o); o.data.materials.append(M[mat]); parts.append(o); return o
def sheet(rows, mat, flat=False):
    mesh = bpy.data.meshes.new("s"); bm = bmesh.new(); grid = [[bm.verts.new(p) for p in row] for row in rows]
    for a, b in zip(grid, grid[1:]):
        for i in range(len(a) - 1): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bm.normal_update(); bm.to_mesh(mesh); bm.free(); o = bpy.data.objects.new("s", mesh); bpy.context.scene.collection.objects.link(o); o.data.materials.append(M[mat]); parts.append(o); return o
def solid(rows, mat, thick=0.03): o = sheet(rows, mat); m = o.modifiers.new("so", "SOLIDIFY"); m.thickness = thick; m.offset = 0; return o


# ---- the sides: panels below the windows with arches for the wheels, bays, a band above
def arch(y): return max((math.sqrt(max(0, 0.60 ** 2 - (y - c) ** 2)) + R if abs(y - c) < 0.60 else 0) for c in (FRONT, REAR))
DOORS = [(2.98, 3.74), (-4.05, -3.25)]         # on the left side only: one before the front wheel, one behind the back wheel
def side(s):
    x = s * W; doors = DOORS if s < 0 else []; ys = sorted({round(TAIL + 0.12 + k * 0.1, 3) for k in range(int((NOSE - 0.25 - TAIL) / 0.1))} | {y for d in doors for y in d} | {NOSE - 0.2})
    in_door = lambda y: any(a - 1e-6 <= y <= b + 1e-6 for a, b in doors)
    run = []
    for y in ys:
        if in_door(y) and not any(abs(y - e) < 1e-6 for d in doors for e in d):
            if len(run) > 1: skirt(run, x, s)
            run = []; continue
        run.append(y)
        if any(abs(y - d[0]) < 1e-6 for d in doors): skirt(run, x, s); run = []
    if len(run) > 1: skirt(run, x, s)
    for a, b, z, mat, out in ((TAIL + 0.1, NOSE - 0.2, 1.30, "Trim", .012), (TAIL + 0.1, NOSE - 0.2, 1.42, "Stripe", .010)):
        cuts = [a] + [e for d in sorted(doors) for e in d] + [b]
        for k in range(0, len(cuts), 2): box(x, x + s * out, cuts[k], cuts[k + 1], z - (.05 if mat == "Trim" else .028), z + (.05 if mat == "Trim" else .028), mat)
    box(x - s * .03, x, TAIL + 0.1, NOSE - 0.15, HEAD, 2.62, "Paint"); box(x, x + s * .01, TAIL + 0.1, NOSE - 0.15, 2.47, 2.52, "Trim")
    # pillars between the bays, rails across them, rolled-up shutters under the head
    bays = [y for y in [TAIL + 0.12 + k * (NOSE - 0.95 - TAIL - 0.12) / 8 for k in range(9)]] + [NOSE - 0.2]
    for y in bays: box(x - s * .045, x + s * .004, y - .035, y + .035, SILL - .05, HEAD + .02, "Paint")
    for a, b in zip(bays, bays[1:]):
        if any(a < (d[0] + d[1]) / 2 < b for d in doors): continue
        for z in (SILL + .17, SILL + .31): box(x - s * .03, x - s * .012, a, b, z - .008, z + .008, "Metal")
        box(x - s * .04, x - s * .008, a + .03, b - .03, HEAD - .10, HEAD, "Dark")
    for a, b in doors:         # the leaves stand folded open against the edge; two steps
        box(x + .02, x + .30, b - .035, b - .005, .55, 2.36, "Paint"); box(x + .05, x + .27, b - .037, b - .003, 1.35, 2.2, "Glass"); box(x, x + .42, a, b, .52, .56, "Metal"); box(x + .16, x + .42, a, b, .74, .78, "Metal"); tube([(x + .03, a + .03, .75), (x + .03, a + .03, 2.3)], .014, "Metal")
def skirt(ys, x, s): solid([[(x - s * .012, y, max(.50, arch(y))) for y in ys], [(x - s * .012, y, max(1.02, arch(y))) for y in ys], [(x - s * .012, y, SILL) for y in ys]], "Paint", .024)
side(1); side(-1)

# ---- roof: rounded over, a carrier on top, a ladder at the back
def over(y, drop=0.): return [(math.copysign(abs(math.cos(a)) ** .42, math.cos(a)) * W, y, 2.60 + (abs(math.sin(a)) ** .75) * (TOP - 2.60) - drop) for a in [PI * k / 18 for k in range(19)]]
solid([over(TAIL + 0.02, .09), over(TAIL + 0.12, .02), over(TAIL + .5)] + [over(TAIL + .5 + k * (NOSE - .7 - TAIL - .5) / 6) for k in range(1, 7)] + [over(NOSE - .3, .03), over(NOSE - .06, .12)], "Paint", .03)
sheet([[(p[0] * .97, p[1], p[2] - .05) for p in over(y)] for y in (TAIL + .15, NOSE - .3)], "Trim")          # the ceiling
for y, d, z in ((TAIL + .05, .07, 2.60), (NOSE - .10, .10, 2.62)): rim = over(y, d); solid([rim, [(p[0], y, (p[2] + z) / 2) for p in rim], [(p[0], y, z) for p in rim]], "Paint", .02)          # closed front and back
for s in (-1, 1): tube([(s * .86, -3.9, TOP + .02), (s * .86, -3.9, TOP + .26), (s * .86, 1.0, TOP + .26), (s * .86, 1.0, TOP + .02)], .016, "Metal"); tube([(s * .86, -3.9, TOP + .14), (s * .86, 1.0, TOP + .14)], .012, "Metal")
for y in (-3.9, 1.0): tube([(-.86, y, TOP + .26), (.86, y, TOP + .26)], .016, "Metal")
for k in range(9): y = -3.9 + k * 4.9 / 8; box(-.86, .86, y - .03, y + .03, TOP + .03, TOP + .05, "Metal")
for x in (.55, .85): tube([(x, TAIL - .10, 1.1), (x, TAIL - .10, 3.0), (x, TAIL + .1, TOP + .12)], .015, "Metal")
for k in range(7): tube([(.55, TAIL - .10, 1.2 + k * .29), (.85, TAIL - .10, 1.2 + k * .29)], .012, "Metal")

# ---- the face: a slightly bowed front with a split windscreen, a visor board, a grille, round lamps in square bezels, a steel bumper
bow = lambda x, z: NOSE - .10 * (abs(x) / W) ** 2.4 - max(0, z - 1.55) * .075
X = [-W + k * W / 8 for k in range(17)]
def face(z0, z1, mat, inset=0., xs=X, thick=.03): return solid([[(x, bow(x, z) - inset, z) for x in xs] for z in [z0 + (z1 - z0) * k / 4 for k in range(5)]], mat, thick)
face(.62, 1.50, "Paint"); face(2.36, 2.66, "Paint"); face(1.50, 2.36, "Glass", .03, [x for x in X if abs(x) < W - .1], .008)
for x in (-W + .06, 0, W - .06): box(x - .035, x + .035, bow(x, 1.9) - .07, bow(x, 1.5) + .012, 1.48, 2.38, "Paint" if x else "Dark")
face(1.44, 1.52, "Trim", -.015); face(.62, .70, "Trim", -.012)
box(-.86, .86, bow(0, 2.5) - .01, bow(0, 2.5) + .05, 2.37, 2.64, "Dark", .01)
for k in range(9): box(-.52, .52, NOSE + .012, NOSE + .03, .86 + k * .052, .885 + k * .052, "Metal")
box(-.56, .56, NOSE - .02, NOSE + .014, .82, 1.33, "Dark", .01)
for s in (-1, 1): box(s * .70, s * 1.02, bow(.86, .95) - .01, bow(.86, .95) + .045, .82, 1.10, "Metal", .012); cyl(.105, .05, s * .86, bow(.86, .95) + .045, .96, "Lights", (PI / 2, 0, 0), 24); box(s * .72, s * 1.0, bow(.86, 1.2) - .01, bow(.86, 1.2) + .035, 1.15, 1.23, "Amber", .008)
box(-1.18, 1.18, NOSE + .02, NOSE + .15, .44, .62, "Metal", .025); box(-.26, .26, NOSE + .15, NOSE + .16, .47, .59, "Plate")
for s in (-1, 1): tube([(s * 1.16, NOSE - .18, 2.30), (s * 1.44, NOSE + .10, 2.24), (s * 1.46, NOSE + .12, 1.98)], .014, "Dark"); box(s * 1.36, s * 1.56, NOSE + .10, NOSE + .14, 1.72, 2.06, "Dark", .015)
for s in (-1, 1): tube([(s * .55 - .32, NOSE + .035, 1.53), (s * .55 + .12, NOSE - .035, 2.02)], .010, "Dark")

# ---- the back
solid([[(x, TAIL + .10 * (abs(x) / W) ** 3, z) for x in X] for z in (.62, 1.0, 1.62)], "Paint"); solid([[(x, TAIL + .10 * (abs(x) / W) ** 3 + (z - 1.6) * .03, z) for x in X] for z in (2.32, 2.5, 2.64)], "Paint")
for x0, x1 in ((-W, -.93), (.93, W), (-.06, .06)): solid([[(x, TAIL + .10 * (abs(x) / W) ** 3 + (z - 1.6) * .03, z) for x in [x0 + (x1 - x0) * k / 5 for k in range(6)]] for z in (1.6, 2.0, 2.34)], "Paint", .03)
for x0, x1 in ((-.95, -.06), (.06, .95)): box(x0, x1, TAIL + .02, TAIL + .03, 1.62, 2.32, "Glass")
box(-1.16, 1.16, TAIL - .14, TAIL + .02, .46, .62, "Metal", .02); box(-.26, .26, TAIL - .02, TAIL - .01, .80, .92, "Plate"); solid([[(x, TAIL - .012, z) for x in (-1.1, 1.1)] for z in (1.25, 1.36)], "Trim", .012)
for s in (-1, 1): box(s * .96, s * 1.10, TAIL - .03, TAIL + .02, .98, 1.20, "RedLight", .01); box(s * .96, s * 1.10, TAIL - .03, TAIL + .02, .86, .96, "Amber", .01)

# ---- inside: floor, engine cover beside the driver, seats, rails, dashboard
box(-W + .43, W - .03, TAIL + .1, NOSE - .15, FLOOR - .05, FLOOR, "Floor"); [box(-W + .02, -W + .43, a, b, FLOOR - .05, FLOOR, "Floor") for a, b in ((-3.25, 2.98), (TAIL + .1, -4.05))]
box(-.42, .30, 2.45, NOSE - .2, FLOOR, 1.42, "Dark", .05); box(.34, W - .05, NOSE - .50, NOSE - .13, 1.18, 1.46, "Dark", .03); box(-W + .5, .34, NOSE - .34, NOSE - .13, 1.30, 1.46, "Dark", .02)
def seat(x0, x1, y, dark=False): box(x0, x1, y - .20, y + .20, FLOOR + .36, FLOOR + .46, "Seat", .03); box(x0, x1, y - .27, y - .19, FLOOR + .42, FLOOR + .92, "Seat", .03); [box(x - .015, x + .015, y - .18, y + .16, FLOOR, FLOOR + .36, "Metal") for x in (x0 + .06, x1 - .06)]; tube([(x0 + .03, y - .24, FLOOR + .9), (x0 + .03, y - .24, FLOOR + 1.0), (x1 - .03, y - .24, FLOOR + 1.0), (x1 - .03, y - .24, FLOOR + .9)], .013, "Metal")
rows = [-3.0 + k * .74 for k in range(7)]
for y in rows: seat(.12, W - .06, y); seat(-W + .06, -.36, y)
seat(-.80, W - .06, TAIL + .45); seat(.46, .94, 2.62)
for x in (-.32, .10): tube([(x, TAIL + .5, 2.62), (x, 2.4, 2.62)], .014, "Metal")
for x, y in ((-.32, 2.3), (-.32, -.7), (.10, -1.5), (-.55, 2.9), (-.55, -3.2)): tube([(x, y, FLOOR), (x, y, 2.66)], .015, "Metal")
tube([(.70, NOSE - .42, 1.30), (.70, 3.20, 1.60)], .022, "Dark")                                  # steering column
tube([(.22, 3.05, 1.40), (.20, 3.0, 1.72)], .012, "Metal"); cyl(.026, .05, .20, 3.0, 1.74, "Dark", (0, 0, 0), 12)
# under it: chassis, tank, the arches' insides, mudflaps
for s in (-1, 1): box(s * .38, s * .46, TAIL + .1, NOSE - .1, .58, .78, "Dark")
box(.60, 1.12, -.6, .4, .46, .82, "Dark", .05); box(-1.10, -.62, -.2, .5, .5, .82, "Dark", .02)
for c, wide in ((FRONT, .34), (REAR, .58)):
    for s in (-1, 1): solid([[(s * x, c + math.cos(a) * .61, R + math.sin(a) * .61) for a in [PI * k / 12 for k in range(13)]] for x in (W - .02, W - .03 - wide)], "Dark", .012); box(s * (W - .02 - wide), s * (W - .06), c - .70, c - .69, .22, .58, "Rubber")
for c in (FRONT, REAR): cyl(.07, 1.7, 0, c, R, "Dark")
cyl(.19, .34, 0, REAR, R, "Dark", verts=20, bev=.05)


def join(name):
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in parts]; bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.convert(target="MESH"); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); bpy.ops.object.join()
    bpy.context.scene.cursor.location = (0, 0, 0); bpy.ops.object.origin_set(type="ORIGIN_CURSOR"); o = bpy.context.object; o.name = o.data.name = name; [setattr(p, "use_smooth", True) for p in o.data.polygons]; o.data.set_sharp_from_angle(angle=math.radians(38)); parts.clear(); return o
def export(o, name): bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="EDGE", add_leaf_bones=False); print(f"BUS {name}: {sum(len(p.vertices) - 2 for p in o.data.polygons)} triangles, {[round(d, 2) for d in o.dimensions]}")
body = join("Body")
board = sheet([[(-.80, bow(0, 2.5) + .056, z), (.80, bow(0, 2.5) + .056, z)] for z in (2.40, 2.61)], "Board"); uv = board.data.uv_layers.new(name="UVMap"); [setattr(uv.data[l], "uv", ((board.data.vertices[board.data.loops[l].vertex_index].co.x + .8) / 1.6, (board.data.vertices[board.data.loops[l].vertex_index].co.z - 2.40) / .21)) for l in range(len(board.data.loops))]; made_board = join("Board")
def wheel(xs):
    for x in xs:
        cyl(R, .23, x, 0, 0, "Rubber", verts=36, bev=.035); cyl(.27, .235, x, 0, 0, "Rim", verts=28, bev=.02)
        for k in range(36): a = k * PI / 18; bpy.ops.mesh.primitive_cube_add(size=1, location=(x, math.cos(a) * (R + .002), math.sin(a) * (R + .002)), rotation=(a, 0, 0)); o = bpy.context.object; o.scale = (.20, .012, .035); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); finish(o, "Rubber", 0)
    cyl(.10, .30, xs[0], 0, 0, "Rim", verts=16, bev=.02); [cyl(.016, .26, xs[0] + .01, math.cos(k * PI / 4) * .17, math.sin(k * PI / 4) * .17, "Metal", verts=6) for k in range(8)]
wheel([0]); front = join("Wheel"); wheel([.02, -.27]); rear = join("WheelRear")
bpy.ops.mesh.primitive_torus_add(major_radius=.24, minor_radius=.016, major_segments=40, minor_segments=8, rotation=(PI / 2, 0, 0)); finish(bpy.context.object, "Dark", 0); [tube([(math.cos(a) * .235, 0, math.sin(a) * .235), (math.cos(a) * .05, .04, math.sin(a) * .05)], .010, "Metal") for a in (PI * .5, PI * 1.17, PI * 1.83)]; cyl(.055, .03, 0, .04, 0, "Dark", (PI / 2, 0, 0), 20); steer = join("SteeringWheel")
for o, n in ((body, "SM_Vehicle_Bus_A_Body"), (made_board, "SM_Vehicle_Bus_A_Board"), (front, "SM_Vehicle_Bus_A_Wheel"), (rear, "SM_Vehicle_Bus_A_WheelRear"), (steer, "SM_Vehicle_Bus_A_SteeringWheel")): export(o, n)
if PREVIEW:
    look = dict(Paint=(.45, .03, .05), Trim=(.92, .86, .68), Stripe=(.95, .62, .08), Rubber=(.03, .03, .03), Rim=(.6, .6, .58), Metal=(.55, .56, .58), Glass=(.10, .14, .16), Seat=(.10, .22, .42), Dark=(.04, .04, .045), Floor=(.16, .14, .12), Lights=(.9, .9, .85), Amber=(.9, .4, .05), RedLight=(.6, .02, .02), Plate=(.95, .85, .1), Board=(.98, .9, .2))
    for n, c in look.items(): M[n].use_nodes = True; b = M[n].node_tree.nodes["Principled BSDF"]; b.inputs[0].default_value = (*c, 1); b.inputs["Roughness"].default_value = .35 if n in ("Paint", "Trim", "Glass", "Stripe") else .6; b.inputs["Metallic"].default_value = 1 if n in ("Metal",) else 0
    M["Glass"].node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = .35
    for c, src in ((FRONT, front), (REAR, rear)):
        for s in (-1, 1): o = src.copy(); bpy.context.collection.objects.link(o); o.location = (s * 1.05, c, R); o.rotation_euler = (0, 0, 0 if s > 0 else PI)
    front.location = rear.location = (0, 0, -50); steer.location = (.70, 3.20, 1.60); steer.rotation_euler = (math.radians(-55), 0, 0)
    bpy.ops.mesh.primitive_plane_add(size=80); g = bpy.data.materials.new("g"); g.use_nodes = True; g.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (.35, .33, .3, 1); bpy.context.object.data.materials.append(g)
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 20; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.7, .8, .95, 1); sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3; sun.rotation_euler = (math.radians(48), 0, math.radians(-140)); sc.collection.objects.link(sun)
    c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera = c; from mathutils import Vector; sc.render.resolution_x, sc.render.resolution_y = 800, 520
    for name, at, to, lens in (("front", (-6.5, 9.0, 2.2), (0, .6, 1.5), 40), ("back", (7.0, -9.5, 2.6), (0, -.8, 1.5), 40), ("side", (-13, -.3, 1.9), (0, -.3, 1.55), 45), ("inside", (.1, -3.6, 2.35), (0, 3.0, 1.6), 20)): c.location = at; c.data.lens = lens; c.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = f"{PREVIEW}/bus_{name}.png"; bpy.ops.render.render(write_still=True)
