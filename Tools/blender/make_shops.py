"""Build the insides of the shops of a Kerala bazaar, one room for each trade, and export them as FBX.

Run:  blender -b -P Tools/blender/make_shops.py -- <folder of fetch_shop_models.py, with fields.json of make_shop_atlas.py> <output folder> [room ...]
Blender axes: +Y is the front (the road), +Z up. The origin is on the floor in the middle of the open front; a room reaches from x = -1.45 to 1.45 and back to y = -3.5, and what stands
outside under the awning reaches to y = 1.2. Files: SM_Shop_<Room>.fbx with the mesh SM_Shop_<Room> (materials Things and Glass) and SM_Shop_<Room>_Solid, the few boxes one bumps into
(left out where there are none: Unity warns of an empty mesh).
Everything uses the one picture sheet T_Shop_Things, so a room is one draw call, two with its glass. Scanned models are thinned to what is needed at two metres.
"""
import bpy, json, math, os, random, sys
import numpy as np
from mathutils import Matrix, Vector
SRC, OUT, *ONLY = sys.argv[sys.argv.index("--") + 1:]; F = json.load(open(SRC + "/fields.json")); PI = math.pi; os.makedirs(OUT, exist_ok=True); BACK = -3.5; HALF = 1.45
bpy.ops.wm.read_factory_settings(use_empty=True); THINGS, GLASS = bpy.data.materials.new("Things"), bpy.data.materials.new("Glass"); R = random.Random(1)


def uv(field, u, v): x, y, s = F[field]; return x + s * min(max(u, .004), .996), y + s * min(max(v, .004), .996)
def cell(field, n, i): c, r = i % n, i // n % n; return lambda u, v: uv(field, (c + .04 + .92 * u) / n, 1 - (r + .96 - .92 * v) / n)
def plain(c, r=7): return lambda u, v: uv("plain", (c + .5) / 16, 1 - (r + .5) / 16)
WHITE, GREY, MID, BLACK, RED, ORANGE, YELLOW, LIME, GREEN, TEAL, BLUE, PURPLE, PINK, BROWN, TAN, CREAM = [plain(i) for i in range(16)]; STEEL, IRON, BRASS, COPPER, DARK = [plain(i, 13) for i in range(5)]; SHINE = plain(10, 13); PAINTS = [RED, ORANGE, YELLOW, LIME, GREEN, TEAL, BLUE, PURPLE, PINK, WHITE]
whole = lambda field: (lambda u, v: uv(field, u, v))


class Room:
    def __init__(self, name): self.name = name; self.v, self.f, self.t, self.m, self.solid = [], [], [], [], []
    def face(self, points, uvs, mat=0): i = len(self.v); self.v += points; self.f.append(tuple(range(i, i + len(points)))); self.t += uvs; self.m.append(mat)
    def hit(self, x0, x1, y0, y1, z0, z1): self.solid.append((x0, x1, y0, y1, z0, z1))

    def box(self, x0, x1, y0, y1, z0, z1, look, mat=0, grain=False, turn=None, solid=False):
        """A box. The picture stands upright on its sides; with grain, its up runs along the longest side, as planks are cut."""
        if solid: self.hit(x0, x1, y0, y1, z0, z1)
        P = lambda x, y, z: Vector((x, y, z)); s = ((P(x1, y1, z0), P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1)), (P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)), (P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)),
             (P(x0, y1, z0), P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1)), (P(x1, y1, z1), P(x0, y1, z1), P(x0, y0, z1), P(x1, y0, z1)), (P(x1, y0, z0), P(x0, y0, z0), P(x0, y1, z0), P(x1, y1, z0)))
        off = R.random() * .4
        for a, b, c, d in s:
            w, h = (b - a).length, (d - a).length; t = [look(0, 0), look(1, 0), look(1, 1), look(0, 1)]
            if grain: k = max(w, h, 1.2); u, l = min(w, h) / 1.2 * .8 + off, max(w, h) / k; t = [look(off, 0), look(u, 0), look(u, l), look(off, l)] if h >= w else [look(off, 0), look(off, l), look(u, l), look(u, 0)]
            q = [a, b, c, d]; self.face([turn @ p for p in q] if turn else q, t, mat)

    def wood(self, *a, look="wood", solid=False, turn=None): self.box(*a, whole(look), grain=True, solid=solid, turn=turn)
    def lathe(self, x, y, z, profile, look, seg=12, tilt=None, mat=0, scale=(1, 1)):
        """Turned things: pots, jars, glasses. profile is (radius, height) from the bottom; look is one colour, or one for each step."""
        M = Matrix.Translation((x, y, z)) @ (tilt or Matrix()); ring = lambda r, h: [M @ Vector((math.cos(k * 2 * PI / seg) * r * scale[0], math.sin(k * 2 * PI / seg) * r * scale[1], h)) for k in range(seg)]
        for j in range(len(profile) - 1):
            (r0, h0), (r1, h1) = profile[j], profile[j + 1]; a, b = ring(r0, h0), ring(r1, h1); c = look[j] if isinstance(look, (list, tuple)) else look
            for k in range(seg):
                n = (k + 1) % seg; u0, u1, v0, v1 = k / seg, (k + 1) / seg, j / (len(profile) - 1), (j + 1) / (len(profile) - 1)
                if r0 < 1e-5: self.face([a[k], b[n], b[k]], [c(u0, v0), c(u1, v1), c(u0, v1)], mat)
                elif r1 < 1e-5: self.face([a[k], a[n], b[k]], [c(u0, v0), c(u1, v0), c(u0, v1)], mat)
                else: self.face([a[k], a[n], b[n], b[k]], [c(u0, v0), c(u1, v0), c(u1, v1), c(u0, v1)], mat)

    def rod(self, a, b, r, look, seg=6): a, b = Vector(a), Vector(b); d = b - a; self.lathe(*a, [(r, 0), (r, d.length)], look, seg, d.to_track_quat("Z", "Y").to_matrix().to_4x4())
    def sheet(self, a, b, c, d, look, mat=0, both=True): q = [Vector(p) for p in (a, b, c, d)]; t = [look(0, 0), look(1, 0), look(1, 1), look(0, 1)]; self.face(q, t, mat); both and self.face([q[1], q[0], q[3], q[2]], [t[1], t[0], t[3], t[2]], mat)
    def pane(self, x0, x1, y0, y1, z0, z1): self.box(x0, x1, y0, y1, z0, z1, lambda u, v: (u, v), 1)

    def put(self, name, x, y, z, turn=0., scale=1., tris=600, tilt=None, solid=False):
        verts, faces, uvs = model(name, tris); M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ (tilt or Matrix()) @ Matrix.Scale(scale, 4); i = len(self.v); w = [M @ p for p in verts]; self.v += w; k = 0
        for f in faces: self.f.append(tuple(i + j for j in f)); self.m.append(0)
        self.t += uvs
        if solid: self.hit(min(p.x for p in w), max(p.x for p in w), min(p.y for p in w), max(p.y for p in w), min(p.z for p in w), max(p.z for p in w))

    def save(self):
        me = bpy.data.meshes.new("SM_Shop_" + self.name); me.from_pydata(self.v, [], self.f); me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.array(self.t, np.float32).ravel()); me.materials.append(THINGS); me.materials.append(GLASS); me.polygons.foreach_set("material_index", self.m); o = bpy.data.objects.new(me.name, me); bpy.context.collection.objects.link(o)
        bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.remove_doubles(threshold=.0004); bpy.ops.object.mode_set(mode="OBJECT"); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(38))
        v, f = [], []
        for x0, x1, y0, y1, z0, z1 in self.solid: i = len(v); v += [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]; f += [tuple(i + k for k in q) for q in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))]
        if v: s = bpy.data.meshes.new(me.name + "_Solid"); s.from_pydata(v, [], f); q = bpy.data.objects.new(s.name, s); bpy.context.collection.objects.link(q); q.select_set(True)
        bpy.ops.export_scene.fbx(filepath=f"{OUT}/{me.name}.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE", use_tspace=False, bake_anim=False, axis_forward="-Z", axis_up="Y", bake_space_transform=True)
        print("ROOM", self.name, sum(len(p.vertices) - 2 for p in me.polygons), "triangles", len(me.vertices), "points", flush=True); bpy.ops.object.select_all(action="DESELECT"); o.hide_render = True; return o


CACHE = {}
def model(name, tris):
    """A scanned model: only its first material, thinned, standing on its middle, with its picture moved into its field of the sheet."""
    key = (name, tris)
    if key in CACHE: return CACHE[key]
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"{SRC}/{name}/model.gltf"); new = [o for o in bpy.data.objects if o not in before]; meshes = [o for o in new if o.type == "MESH"]; first = json.load(open(f"{SRC}/{name}/model.gltf"))["materials"][0]["name"]
    bpy.ops.object.select_all(action="DESELECT")
    if name == "bananas": meshes = [max(meshes, key=lambda o: len(o.data.vertices))]          # the model is a set, from one banana to a whole hand: the hand
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]; bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM"); len(meshes) > 1 and bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); keep = [i for i, m in enumerate(o.data.materials) if m and m.name.split(".")[0] == first]; bmesh.ops.delete(bm, geom=[f for f in bm.faces if keep and f.material_index not in keep], context="FACES"); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.00005); bm.to_mesh(o.data); bm.free()
    n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if n > tris: d = o.modifiers.new("d", "DECIMATE"); d.ratio = tris / n; bpy.ops.object.modifier_apply(modifier="d")
    me = o.data; layer = me.uv_layers[0].data; p = [v.co.copy() for v in me.vertices]; lo = [min(q[i] for q in p) for i in range(3)]; hi = [max(q[i] for q in p) for i in range(3)]; at = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2])); faces, uvs = [], []
    for q in me.polygons:
        t = [layer[i].uv.copy() for i in q.loop_indices]; c = [math.floor(sum(a[k] for a in t) / len(t)) for k in (0, 1)]; faces.append(tuple(q.vertices)); uvs += [uv(name, a[0] - c[0], a[1] - c[1]) for a in t]
    for q in [q for q in bpy.data.objects if q not in before]: bpy.data.objects.remove(q)
    CACHE[key] = ([q - at for q in p], faces, uvs); return CACHE[key]


# ---- what several shops have
def packets(r, x0, x1, y, z, tall=.26, field="packets", n=8, size=(.09, .15), rows=1):
    x = x0
    while x < x1 - size[0]:
        w, h, i = R.uniform(*size), tall * R.uniform(.62, 1), R.randrange(n * n)
        for _ in range(R.randint(1, 4)):
            if x + w > x1: break
            up = z
            for _ in range(rows if h * rows <= tall * 1.1 else 1): r.box(x + .003, x + w - .003, y - .09 + R.uniform(0, .02), y + R.uniform(0, .015), up, up + h - .003, cell(field, n, i)); up += h
            x += w
        x += R.uniform(0, .03)
def jars(r, x0, x1, y, z, h=.24, fill=None):
    x = x0 + .07
    while x < x1 - .06: c = R.choice(fill or [ORANGE, TAN, BROWN, YELLOW, RED, CREAM]); r.lathe(x, y, z, [(.05, 0), (.062, .01), (.062, h * .72), (.045, h * .82), (.052, h * .82), (.052, h), (0, h)], [c, c, WHITE, RED, RED, RED], 10); x += R.uniform(.135, .16)
def bottles(r, x0, x1, y, z, h=.26, colours=None):
    x = x0 + .04
    while x < x1 - .03:
        c = R.choice(colours or [ORANGE, BROWN, LIME, BLACK, YELLOW, RED])
        for _ in range(R.randint(2, 5)):
            if x > x1 - .03: break
            r.lathe(x, y, z, [(.03, 0), (.032, h * .55), (.012, h * .82), (.012, h * .93), (.016, h * .93), (.016, h), (0, h)], [c, c, c, WHITE, RED, RED], 7); x += .072
def folded(r, x0, x1, y, z, tall=.34, deep=.26):
    x = x0
    while x < x1 - .2:
        w, up = R.uniform(.24, .32), z
        while up < z + tall - .05: h = R.uniform(.03, .05); r.box(x + .005, min(x1, x + w) - .005, y - deep, y + R.uniform(-.012, .012), up, up + h - .002, cell("cloth", 8, R.randrange(64))); up += h
        x += w
def spines(r, x0, x1, y, z, tall=.25):
    x = x0
    while x < x1 - .03:
        if R.random() < .3 and x < x1 - .22: up = z; w = .2; [r.box(x, x + w, y - .15, y, z + k * .018, z + k * .018 + .016, cell("books", 8, R.randrange(64))) for k in range(R.randint(5, 12))]; x += w + .02; continue
        i = R.randrange(64); h, w = tall * R.uniform(.75, 1), R.uniform(.014, .034)
        for _ in range(R.randint(3, 9)):
            if x + w > x1: break
            r.box(x, x + w - .001, y - .16, y - .01, z, z + h, cell("books", 8, i)); x += w
def pots(r, x0, x1, y, z, size=.13, look=None):
    x = x0 + size
    while x < x1 - size * .6:
        s, up = size * R.uniform(.7, 1), z; c = look or R.choice([STEEL, STEEL, SHINE, BRASS]); k = R.randrange(3)
        for _ in range(R.randint(1, 3)):
            if k == 0: r.lathe(x, y, up, [(0, 0), (s * .7, 0), (s, s * .35), (s, s * .9), (s * 1.08, s * .92), (s * .94, s * .9), (s * .9, s * .3)], c, 12); up += s * .5
            elif k == 1: r.lathe(x, y, up, [(0, 0), (s * .55, 0), (s * .95, s * .5), (s * .7, s * 1.05), (s * .55, s * 1.15), (s * .75, s * 1.35), (0, s * 1.3)], c, 12); break
            else: r.lathe(x, y, up, [(0, 0), (s * .8, 0), (s * .85, s * .7), (s * .9, s * .7), (s * .9, s * .8), (s * .1, s * .9), (s * .1, s), (0, s)], c, 12); up += s * .85
        x += s * 2.2
def shelves(r, fills, x0=-HALF + .06, x1=HALF - .06, y=BACK + .06, deep=.3, low=.35, high=2.45, look="wood", side=None):
    """Shelves against the back wall (or with side = -1 or 1 against that wall, x0 and x1 being then along the room), each filled by its own function(room, x0, x1, front, height)."""
    part = Room("part") if side else r; n = len(fills); step = (high - low) / n
    for x in np.linspace(x0, x1, 1 + max(1, round((x1 - x0) / 1.0))): part.wood(x - .015, x + .015, y, y + deep, 0, high, look=look)
    part.wood(x0, x1, y, y + deep, high - .015, high + .015, look=look)
    for i, fill in enumerate(fills): z = low + i * step; part.wood(x0, x1, y, y + deep, z - .02, z, look=look); fill and fill(part, x0 + .03, x1 - .03, y + deep - .03, z)
    if side:        # the wall at x = -1.45 or 1.45: the shelf's front turned towards the middle of the room
        M = Matrix.Translation((side * HALF, 0, 0)) @ Matrix.Rotation(PI / 2 * side, 4, "Z") @ Matrix.Translation((0, -y, 0)); i = len(r.v); r.v += [M @ Vector(p) for p in part.v]; r.f += [tuple(i + k for k in f) for f in part.f]; r.t += part.t; r.m += part.m; a, b = sorted((side * x0, side * x1)); r.hit(min(side * HALF, side * (HALF - deep)), max(side * HALF, side * (HALF - deep)), a, b, 0, high)
    else: r.hit(x0, x1, y, y + deep, 0, high)
def counter(r, x0, x1, y0, y1, h=.92, look="wood", top=None):
    r.wood(x0 + .03, x1 - .03, y0 + .03, y1 - .03, 0, h - .035, look=look); [r.wood(x, x + .05, y1 - .035, y1 - .012, .06, h - .06, look=look) for x in np.linspace(x0 + .03, x1 - .08, max(2, round((x1 - x0) / .5) + 1))]
    if top: r.box(x0, x1, y0, y1, h - .035, h, top)
    else: r.wood(x0, x1, y0, y1, h - .035, h, look=look)
    r.hit(x0, x1, y0, y1, 0, h)
def showcase(r, x0, x1, y0, y1, z0, z1, fills, look=STEEL, foot=None):
    """A glass case with shelves, each filled by its own function."""
    if foot: r.box(x0, x1, y0, y1, 0, z0, foot)
    for x in (x0, x1 - .02):
        for y in (y0, y1 - .02): r.box(x, x + .02, y, y + .02, z0, z1, look)
    for z in (z0, z1 - .02): r.box(x0, x1, y1 - .02, y1, z, z + .02, look); r.box(x0, x1, y0, y0 + .02, z, z + .02, look); r.box(x0, x0 + .02, y0, y1, z, z + .02, look); r.box(x1 - .02, x1, y0, y1, z, z + .02, look)
    step = (z1 - z0 - .02) / len(fills)
    for i, fill in enumerate(fills): z = z0 + .015 + i * step; r.box(x0 + .015, x1 - .015, y0 + .02, y1 - .03, z - .008, z, WHITE); fill(r, x0 + .05, x1 - .05, y1 - .1, z)
    r.pane(x0 + .005, x1 - .005, y1 - .012, y1 - .006, z0 + .02, z1 - .02); r.pane(x0 + .006, x0 + .012, y0 + .02, y1 - .02, z0 + .02, z1 - .02); r.pane(x1 - .012, x1 - .006, y0 + .02, y1 - .02, z0 + .02, z1 - .02); r.pane(x0 + .02, x1 - .02, y0 + .02, y1 - .02, z1 - .004, z1); r.hit(x0, x1, y0, y1, 0, z1)
def along(items, step, tris=260, scale=1., rows=1, gap=.2):
    def fill(r, x0, x1, y, z):
        x = x0 + step / 2; i = 0
        while x < x1 - step / 2 + .01:
            for k in range(rows): r.put(items[i % len(items)], x, y - k * gap - .05, z, R.uniform(0, 360), scale * R.uniform(.94, 1.05), tris)
            x += step; i += R.randint(1, 3)
    return fill
def snacks(r, x0, x1, y, z):          # vada, bonda, banana fritters, in heaps on steel plates
    x = x0 + .13; k = 0
    while x < x1 - .08:
        r.lathe(x, y - .1, z, [(0, .004), (.11, .004), (.125, .02), (.12, .02), (.105, .008)], STEEL, 14)
        for i in range(13):
            a, d, h = R.uniform(0, 6.3), .075 * math.sqrt(R.random()) * (1 if i < 7 else .55), .008 if i < 7 else .042; px, py = x + d * math.cos(a), y - .1 + d * math.sin(a)
            if k % 3 == 0: r.lathe(px, py, z + h, [(0, 0), (.026, .006), (.032, .018), (.022, .032), (0, .034)], plain(13, 1 + i % 2), 8)
            elif k % 3 == 1: r.lathe(px, py, z + h, [(0, 0), (.022, .008), (.028, .024), (.018, .044), (0, .05)], plain(5, 2 + i % 3), 8)
            else: r.lathe(px, py, z + h + .012, [(0, -.055), (.014, -.045), (.017, 0), (.014, .045), (0, .055)], plain(6, 2 + i % 3), 6, Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(PI / 2, 4, "X"), scale=(1.5, .8))
        x += .27; k += 1
def bananas(r, x, y, z, n=1):
    """A whole bunch as it is cut from the plant, hanging from its stalk: hands of bananas in rings, smaller towards the tip."""
    tall = .34 + .15 * n; r.rod((x, y, z), (x, y, z - .1), .006, plain(14)); r.lathe(x, y, z - .1 - tall, [(.014, 0), (.024, .1), (.028, tall)], plain(7, 3), 7)
    for i in range(n + 1):
        for k in range(4): a = k * 90 + i * 45 + R.uniform(-12, 12); f = 1 - .1 * i; t = math.radians(a); r.put("bananas", x + .075 * f * math.cos(t), y + .075 * f * math.sin(t), z - .30 - i * .15, a - 90, .82 * f, 130, Matrix.Rotation(math.radians(-38), 4, "X"))
def strips(r, x, y, z, n=9, field="packets"):         # small packets hanging in a chain
    c = R.randrange(64); [r.box(x - .035, x + .035, y - .006 - .008 * (k % 2), y + .006, z - .085 * (k + 1) + .004, z - .085 * k, cell(field, 8, c)) for k in range(n)]
def fan(r): R.uniform(0, 90)          # it turns, so it is a thing of its own in the game (room "Fan"), hung at 2.6 m, 1.8 m in from the front (Bazaar.Fit)
def calendar(r, x, z=1.75, y=BACK + .02): r.box(x - .16, x + .16, y, y + .012, z, z + .24, cell("papers", 4, 8 + R.randrange(8))); r.box(x - .16, x + .16, y, y + .01, z - .24, z, cell("papers", 4, R.randrange(8)))
def sack(r, x, y, top, s=1., h=.62): r.lathe(x, y, 0, [(0, 0), (.2 * s, 0), (.25 * s, .08), (.255 * s, h * .55), (.225 * s, h - .06), (.25 * s, h - .03), (.245 * s, h + .02), (.215 * s, h - .005)], whole("jute"), 16); r.lathe(x, y, h - .03, [(.225 * s, 0), (.17 * s, .05), (.09 * s, .095), (0, .115)], lambda u, v: uv(top, .5 + (1 - v) * .48 * math.cos(u * 2 * PI), .5 + (1 - v) * .48 * math.sin(u * 2 * PI)), 16); r.hit(x - .22 * s, x + .22 * s, y - .22 * s, y + .22 * s, 0, h)
def full_sack(r, x, y, z, turn=0.):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z"); n = 9; P = lambda i, j, up: M @ Vector(((i / (n - 1) - .5) * .8, (j / (n - 1) - .5) * .5, .1 + up * .1 * (max(0, 1 - (2 * i / (n - 1) - 1) ** 4) * max(0, 1 - (2 * j / (n - 1) - 1) ** 4)) ** .5))
    for up in (1, -1):
        for i in range(n - 1):
            for j in range(n - 1): q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; q = q if up > 0 else q[::-1]; r.face([P(a, b, up) for a, b in q], [uv("jute", a / (n - 1), b / (n - 1)) for a, b in q])
def scales(r, x, y, z): r.box(x - .15, x + .15, y - .14, y + .14, z, z + .09, plain(1)); r.box(x - .08, x + .08, y + .14, y + .143, z + .02, z + .07, BLACK); r.lathe(x, y, z + .09, [(.03, 0), (.03, .03), (.15, .035), (.17, .055), (.15, .045), (0, .04)], STEEL, 16)
def glasses(r, x0, x1, y, z, tea=True):
    x = x0
    while x < x1: r.lathe(x, y + R.uniform(-.01, .01), z, [(.026, 0), (.028, .065 if tea else .01), (.034, .10), (.03, .10), (.028, .07 if tea else .012), (0, .07 if tea else .012)], [plain(13, 8) if tea else GREY, GREY, GREY, GREY, plain(14, 8)], 9); x += .085
def table(r, x, y, turn=0, w=1.1, d=.6, look="wood"):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z"); r.wood(-w / 2, w / 2, -d / 2, d / 2, .72, .75, look=look, turn=M); [r.wood(a - .025, a + .025, b - .025, b + .025, 0, .72, look=look, turn=M) for a in (-w / 2 + .06, w / 2 - .06) for b in (-d / 2 + .06, d / 2 - .06)]; r.wood(-w / 2 + .05, w / 2 - .05, -.02, .02, .6, .7, look=look, turn=M)
    a, b = (w, d) if turn % 180 == 0 else (d, w); r.hit(x - a / 2, x + a / 2, y - b / 2, y + b / 2, 0, .75)
def bench(r, x, y, turn=0, w=1.2, look="wood"):
    M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z"); r.wood(-w / 2, w / 2, -.15, .15, .42, .455, look=look, turn=M); [(r.wood(a - .025, a + .025, -.13, -.08, 0, .42, look=look, turn=M), r.wood(a - .025, a + .025, .08, .13, 0, .42, look=look, turn=M), r.wood(a - .02, a + .02, -.1, .1, .15, .19, look=look, turn=M)) for a in (-w / 2 + .1, w / 2 - .1)]
    a, b = (w, .3) if turn % 180 == 0 else (.3, w); r.hit(x - a / 2, x + a / 2, y - b / 2, y + b / 2, 0, .455)
def fridge(r, x, y, look=RED):
    r.box(x - .33, x + .33, y - .3, y + .27, .05, 1.9, look, solid=True); r.box(x - .33, x + .33, y + .27, y + .3, 1.62, 1.9, WHITE); r.box(x - .29, x + .29, y + .271, y + .276, .2, 1.58, plain(2, 5)); [(bottles(r, x - .27, x + .27, y + .315, .22 + k * .34, .27), r.box(x - .29, x + .29, y + .27, y + .36, .2 + k * .34, .215 + k * .34, WHITE)) for k in range(4)]
    for a in (-.33, .29): r.box(x + a, x + a + .04, y + .27, y + .38, .15, 1.62, look)
    r.box(x - .33, x + .33, y + .27, y + .38, .1, .19, look); r.pane(x - .29, x + .29, y + .372, y + .378, .19, 1.62)
def news(r, x, y, z, turn=0., i=0): M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z"); r.sheet(M @ Vector((-.19, -.27, .004)), M @ Vector((.19, -.27, .006)), M @ Vector((.19, .27, .004)), M @ Vector((-.19, .27, .009)), cell("papers", 4, i % 8))
def tiled(r, h=1.5):
    for k in range(3): x = -HALF + k * HALF * 2 / 3; r.sheet((x + HALF * 2 / 3, BACK + .012, 0), (x, BACK + .012, 0), (x, BACK + .012, h), (x + HALF * 2 / 3, BACK + .012, h), whole("tiles"), both=False)
    for s in (-1, 1):
        for k in range(3): y = BACK + k * 3.4 / 3; a, b = (s * (HALF - .012), y, 0), (s * (HALF - .012), y + 3.4 / 3, 0); a, b = (a, b) if s < 0 else (b, a); a, b = b, a; r.sheet(a, b, (b[0], b[1], h), (a[0], a[1], h), whole("tiles"))
def board(r, x, y, z, w=.6, h=.8, lines=7):           # what there is today, in chalk: strokes, not letters
    r.box(x - w / 2, x + w / 2, y, y + .02, z, z + h, plain(3, 2)); [r.wood(*a) for a in ((x - w / 2 - .03, x - w / 2, y, y + .03, z - .03, z + h + .03), (x + w / 2, x + w / 2 + .03, y, y + .03, z - .03, z + h + .03), (x - w / 2, x + w / 2, y, y + .03, z - .03, z), (x - w / 2, x + w / 2, y, y + .03, z + h, z + h + .03))]
    for k in range(lines):
        up, a = z + h - .1 - k * (h - .14) / lines, x + w / 2 - .06
        while a > x + .02: l = R.uniform(.02, .06); r.box(a - l, a, y + .02, y + .022, up, up + R.uniform(.02, .035), plain(0, 2)); a -= l + .012
        r.box(x - w / 2 + .05, x - w / 2 + .12, y + .02, y + .022, up, up + .03, plain(6, 1))
def crate(r, x, y, z, item, n, turn=0., tilt=0., tris=60, look=None, scale=1., spread=(.21, .15)):
    M = Matrix.Rotation(math.radians(tilt), 4, "X"); c = look or R.choice([BLUE, GREEN, RED, YELLOW]); T = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ M; w, d, h = spread[0] + .05, spread[1] + .05, .17
    r.box(-w, w, -d, d, 0, .015, c, turn=T); [r.box(*a, c, turn=T) for a in ((-w, w, -d, -d + .012, 0, h), (-w, w, d - .012, d, 0, h), (-w, -w + .012, -d, d, 0, h), (w - .012, w, -d, d, 0, h), (-w - .01, w + .01, d, d + .012, h - .03, h), (-w - .01, w + .01, -d - .012, -d, h - .03, h))]
    if item in ("greens", "chilli"):
        g = 7
        for i in range(g - 1):
            for j in range(g - 1): q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; H = lambda a, b: h * .8 + .1 * math.sin(a / (g - 1) * PI) * math.sin(b / (g - 1) * PI) + .018 * math.sin(a * 5 + b * 9); r.face([T @ Vector(((a / (g - 1) * 2 - 1) * (w - .014), (b / (g - 1) * 2 - 1) * (d - .014), H(a, b))) for a, b in q], [uv(item, a / (g - 1), b / (g - 1)) for a, b in q])
        return
    r.box(-w + .013, w - .013, -d + .013, d - .013, .016, h * .7, plain(13, 5), turn=T)
    for k in range(n): f = k / n; p = T @ Vector((R.uniform(-1, 1) * spread[0] * (1 - f * .45), R.uniform(-1, 1) * spread[1] * (1 - f * .45), h * .66 + f * .11)); r.put(item, *p, R.uniform(0, 360), scale * R.uniform(.88, 1.1), tris, Matrix.Rotation(R.uniform(0, 3), 4, "X"))
def chair(r, x, y, turn=0, solid=True): r.put("plastic_monobloc_chair_01", x, y, 0, turn, 1, 900, solid=solid)


# ---- the shops
def Tea(r, other=False):
    s = -1 if other else 1; X = lambda a, b: (min(s * a, s * b), max(s * a, s * b)); look = "blue" if other else "wood"; a, b = X(.05, 1.38); counter(r, a, b, -.85, -.2, .9, look); c, d = X(.68, 1.34); showcase(r, c, d, -.75, -.24, .9, 1.5, [snacks, snacks])
    sx, sy = s * .33, -.52; r.lathe(sx, sy, .9, [(.13, 0), (.15, .02), (.15, .05), (.17, .06), (.17, .46), (.15, .5), (.1, .56), (.06, .58), (.06, .62), (.075, .66), (0, .68)], [IRON, IRON, BRASS, COPPER, BRASS, BRASS, BRASS, BRASS, BRASS, BRASS], 20); r.rod((sx, sy + .16, 1.03), (sx, sy + .25, 1.03), .013, BRASS); r.rod((sx, sy + .24, .985), (sx, sy + .24, 1.07), .012, BRASS); [r.lathe(sx, sy, .9 + z, [(.172, 0), (.176, .01), (.172, .02)], BRASS, 20) for z in (.12, .26, .4)]          # the boiler that hisses all day
    e, f = X(.12, .56); glasses(r, e, f, -.27, .9); r.put("metal_jug", s * .6, -.68, .9, 40, .9, 400); strips(r, s * 1.42 - s * .06, -.12, 2.3, 10); strips(r, s * 1.42 - s * .16, -.12, 2.3, 8)
    r.rod((-1.42, .12, 2.36), (1.42, .12, 2.36), .015, BROWN); [bananas(r, s * x, .12, 2.36, n) for x, n in ((.3, 2), (.62, 2), (.95, 1))]
    shelves(r, [lambda *q: jars(*q), lambda *q: jars(*q, .2), lambda *q: packets(*q, .2)], *X(.1, 1.4), low=1.15, high=2.3, look=look); g, h = X(.12, 1.36); counter(r, g, h, BACK + .05, BACK + .6, .82, "plank"); r.put("small_lpg_tank", s * .2, -2.6, 0, 30, 1, 800, solid=True)
    r.lathe(s * .75, BACK + .36, .82, [(.2, 0), (.2, .03), (.1, .035), (.1, .07), (0, .07)], DARK, 14); r.lathe(s * .75, BACK + .36, .89, [(0, 0), (.13, 0), (.15, .03), (.15, .17), (.165, .175), (.14, .16)], STEEL, 16); r.put("brass_pot_01", s * 1.15, BACK + .34, .82, 0, .9, 500)
    table(r, -s * .85, -2.0, 90, 1.25, .58, look); bench(r, -s * 1.27, -2.0, 90, 1.25, look); bench(r, -s * .4, -2.0, 90, 1.25, look); news(r, -s * .85, -1.85, .75, 12, 1); glasses(r, -.9 * s - .05, -.9 * s + .1, -2.35, .75); bench(r, -s * .75, .62, 0, 1.3, "plank"); news(r, -s * .95, .62, .455, 80, 3)
    board(r, -s * .85, BACK + .01, 1.35); calendar(r, -s * .25, 1.8); fan(r); return dict(keeper=(s * .7, -1.35), stand=(s * .5, .35))
def Tea2(r): return Tea(r, True)
def cakes(r, x0, x1, y, z): along(["strawberry_chocolate_cake", "carrot_cake"], .3, 420)(r, x0, x1, y - .07, z)
def buns(r, x0, x1, y, z): along(["croissant", "hamburger_buns", "croissant"], .21, 150, 1, 2, .14)(r, x0, x1, y, z)
def Bakery(r):
    showcase(r, -.55, 1.4, -.95, -.35, .32, 1.28, [buns, cakes, snacks], foot=RED); r.box(-.56, 1.41, -.96, -.33, 0, .06, STEEL); r.put("CashRegister_01", -.3, -.68, 1.28, 180, .55, 900); jars(r, .15, 1.35, -.72, 1.28, .26); shelves(r, [lambda *q: packets(*q, .3), lambda *q: jars(*q, .26), lambda *q: packets(*q, .3), lambda *q: packets(*q, .28, size=(.12, .2)), lambda *q: jars(*q, .24)], -.7, 1.4, look="wood")
    fridge(r, -1.08, BACK + .36); [strips(r, x, -.1, 2.42, R.randint(7, 11)) for x in np.arange(-1.35, 1.4, .13) if abs(x + .3) > .35]; r.rod((-1.42, -.1, 2.42), (1.42, -.1, 2.42), .008, IRON); shelves(r, [lambda *q: packets(*q, .24)] * 4, -2.6, -1.1, low=.5, high=2.0, deep=.24, side=1); r.put("metal_stool_02", -1.1, -1.1, 0, 0, 1, 500, solid=True); r.box(-1.2, -.75, .15, .5, .0, .32, plain(10)); crate(r, -.98, .32, .32, "food_apple_01", 16, tris=90); fan(r); return dict(keeper=(.4, -1.45), stand=(.4, .3))
def Barber(r):
    for y in (-1.15, -2.45):
        r.put("BarberShopChair_01", .3, y, 0, -90, .92, 2600, solid=True); r.wood(1.4, 1.44, y - .5, y + .5, .98, 2.02); r.sheet((1.395, y - .46, 1.02), (1.395, y + .46, 1.02), (1.395, y + .46, 1.98), (1.395, y - .46, 1.98), SHINE); r.box(1.1, 1.44, y - .55, y + .55, .84, .875, WHITE); r.wood(1.14, 1.44, y - .53, y + .53, .55, .84); bottles(r, 0, 0, 0, 0)
        for k in range(7): z = R.uniform(.12, .22); c = R.choice(PAINTS); r.lathe(1.36, y - .48 + k * .07, .875, [(.022, 0), (.024, z * .7), (.01, z * .8), (.01, z), (0, z)], [c, c, WHITE, WHITE], 8)
        r.box(1.18, 1.3, y + .22, y + .4, .875, .905, cell("cloth", 8, 4 + int(-y * 3))); r.lathe(1.25, y + .08, .875, [(0, 0), (.05, 0), (.06, .05), (.055, .05), (.04, .012)], STEEL, 12); r.box(1.385, 1.44, y - .4, y + .4, 2.08, 2.12, plain(0, 6))
    r.hit(1.1, 1.45, -3.0, -.6, 0, .9); r.put("painted_wooden_bench", -1.18, -1.4, 0, 90, .72, 600, solid=True); r.put("painted_wooden_bench", -1.18, -2.65, 0, 90, .72, 600, solid=True); news(r, -1.12, -1.6, .475, 70, 2); [news(r, -1.1, -2.6 - .02 * k, .475 + .004 * k, 80 + 9 * k, 5 + k) for k in range(3)]
    r.rod((-1.3, BACK + .12, 1.9), (-.1, BACK + .12, 1.9), .01, STEEL); [r.sheet((x + .17, BACK + .125, 1.35), (x - .17, BACK + .13, 1.35), (x - .16, BACK + .12, 1.905), (x + .16, BACK + .12, 1.905), c) for x, c in ((-1.1, WHITE), (-.7, plain(10, 1)), (-.3, WHITE))]; r.put("wall_clock", .5, BACK + .05, 1.95, 180, 1, 500); calendar(r, .5, 1.45)
    [r.box(-1.44, -1.425, -.95 - k * .6, -.55 - k * .6, 1.5, 2.05, cell("papers", 4, 8 + k)) for k in range(4)]; r.wood(-1.45, -.35, -.06, -.03, .75, 1.7, look="blue"); fan(r); return dict(keeper=(-.6, -1.8), stand=(-.1, .35))
def Stationery(r):
    pens = along(["stationery_supplies"], .34, 700); showcase(r, -1.38, .75, -.9, -.4, .42, 1.0, [lambda *q: spines(*q, .16), pens], foot=whole("blue")); [r.box(-1.25 + k * .24, -1.05 + k * .24, -.8, -.52, 1.0, 1.0 + .02 * (3 + k % 4), cell("books", 8, 9 * k + 3)) for k in range(5)]; r.put("stationery_supplies", .25, -.62, 1.0, 180, 1, 900); r.put("stationery_supplies", .55, -.6, 1.0, 170, .9, 900)
    shelves(r, [lambda *q: spines(*q), lambda *q: packets(*q, .24, "books", 8, (.12, .2)), lambda *q: spines(*q), lambda *q: packets(*q, .2, "cartons"), lambda *q: spines(*q), lambda *q: packets(*q, .26)], low=.25, high=2.5); shelves(r, [lambda *q: spines(*q)] * 5, 1.0, 2.9, low=.4, high=2.2, deep=.24, side=-1)
    r.rod((-1.42, .02, 2.36), (1.42, .02, 2.36), .006, IRON); [r.sheet((x + .1, .03, 2.08), (x - .1, .03, 2.08), (x - .1, .02, 2.36), (x + .1, .02, 2.36), cell("papers", 4, 8 + k % 8)) for k, x in enumerate(np.arange(-1.3, .6, .22))]
    for k, x in enumerate((.72, .98, 1.24)): c = PAINTS[k * 3 % 9]; r.lathe(x, -.02, 1.72, [(0, 0), (.13, .02), (.15, .1), (.14, .32), (.08, .4), (0, .41)], [c, c, plain(3), c, c], 10, scale=(1, .6)); r.lathe(x, .06, 1.75, [(.0, 0), (.1, .02), (.1, .16), (0, .18)], plain(3), 8, scale=(1, .5)); r.rod((x, 0, 2.12), (x, .02, 2.36), .008, BLACK)
    r.put("football", 1.05, -.6, 2.0, 0, 1, 500); [r.lathe(1.2 + .06 * k, -.35, .0, [(.02, 0), (.025, .1), (.028, .75), (.008, .85), (.012, .92)], PAINTS[k * 2], 8) for k in range(3)]; fan(r); return dict(keeper=(-.3, -1.5), stand=(-.3, .3))
def Provision(r):
    counter(r, -.95, .75, -1.05, -.5, .92, "wood"); scales(r, -.65, -.78, .92); jars(r, -.35, .7, -.62, .92, .2, [CREAM, BROWN, TAN, YELLOW]); shelves(r, [lambda *q: packets(*q, .3, size=(.12, .18)), lambda *q: packets(*q, .26, rows=2), lambda *q: packets(*q, .3), lambda *q: packets(*q, .26), lambda *q: jars(*q, .24), lambda *q: packets(*q, .28)], low=.2, high=2.55)
    shelves(r, [lambda *q: packets(*q, .28)] * 5, -3.0, -1.3, low=.3, high=2.3, deep=.26, side=1); shelves(r, [lambda *q: packets(*q, .24), lambda *q: bottles(*q)] * 2, 1.3, 3.0, low=.3, high=2.1, deep=.26, side=-1); [sack(r, x, y, t, s, h) for x, y, t, s, h in ((-1.15, .12, "rice", 1, .55), (-.62, .16, "chilli", .95, .5), (-1.12, -.42, "coffee", .9, .5), (1.15, -.05, "rice", 1, .6), (.68, .2, "pepper", .85, .42))]
    [strips(r, x, -.15, 2.42, R.randint(6, 12)) for x in np.arange(-.9, 1.0, .12)]; r.rod((-1.42, -.15, 2.42), (1.42, -.15, 2.42), .008, IRON); bananas(r, 1.2, .2, 2.4, 2); bananas(r, -1.2, .2, 2.4, 1); [r.put("oil_tin", 1.1 - .14 * k, -.75, .0, 90, 1.5, 300) for k in range(2)]; fan(r); return dict(keeper=(-.1, -1.6), stand=(-.1, .75))
def Vegetables(r):
    r.wood(-1.4, 1.4, -.3, .1, .55, .58, look="plank"); r.wood(-1.4, 1.4, .1, .5, .33, .36, look="plank"); r.wood(-1.4, 1.4, .5, .9, .1, .13, look="plank"); [r.wood(x - .03, x + .03, -.3, .9, 0, z, look="plank") for x, z in ((-1.35, .1), (0, .1), (1.35, .1))]; [r.wood(x - .03, x + .03, -.3, y, 0, z, look="plank") for x in (-1.35, 0, 1.35) for y, z in ((.1, .55), (.5, .33))]; r.hit(-1.4, 1.4, -.3, .1, 0, .7); r.hit(-1.4, 1.4, .1, .9, 0, .45)
    goods = [("yellow_onion", 24, 1), ("sweet_potato", 22, 1), ("lemon", 26, .8), ("greens", 0, 1), ("chilli", 0, 1), ("food_ginger_01", 5, .45), ("food_pomegranate_01", 14, .95), ("food_apple_01", 16, .9), ("food_lime_01", 26, .9), ("greens", 0, 1), ("yellow_onion", 24, .9), ("sweet_potato", 22, 1), ("lemon", 24, .8), ("food_pomegranate_01", 14, 1), ("greens", 0, 1)]
    for k, (item, n, s) in enumerate(goods): row, c = divmod(k, 5); crate(r, -1.1 + c * .55, (-.1, .3, .7)[row], (.58, .36, .13)[row], item, n, 0, 0, 56, scale=s, spread=(.2, .13))
    counter(r, .3, 1.38, -1.35, -.8, .9, "plank"); scales(r, .75, -1.05, .9); r.rod((-1.42, .25, 2.36), (1.42, .25, 2.36), .016, BROWN); [bananas(r, x, .25, 2.36, n) for x, n in ((-1.2, 3), (-.85, 2), (-.45, 3), (.5, 1), (.9, 2), (1.25, 2))]
    for k in range(9): a, d = R.uniform(0, 6.3), .28 * math.sqrt(R.random()); r.lathe(-.9 + d * math.cos(a), -1.1 + d * math.sin(a), .0 if k < 6 else .17, [(0, 0), (.07, .02), (.105, .1), (.09, .19), (.03, .23), (0, .23)], plain(7 if k % 3 else 5, 3), 10)
    for x, y in ((-1.1, -1.9), (-.7, -2.1), (-1.15, -2.4)): r.lathe(x, y, 0, [(0, .03), (.1, 0), (.19, .06), (.2, .13), (.13, .22), (.03, .2), (.02, .26), (0, .26)], plain(5, 2), 14)
    [crate(r, .2 + c * .6, BACK + .3, z, i, n, tris=50) for c, z, i, n in ((0, 0, "yellow_onion", 18), (1, 0, "sweet_potato", 18), (0, .2, "yellow_onion", 20), (1, .2, "greens", 0), (1.7, 0, "food_lime_01", 20))]; [full_sack(r, -.75, BACK + .4, .2 * k, 4 * k) for k in range(4)]; return dict(keeper=(-.1, -.95), stand=(0, 1.35))
def Meals(r):
    tiled(r, 1.35)
    for x, y in ((-.95, -1.55), (-.95, -2.85), (.85, -2.85)): table(r, x, y, 0, .95, .6, "blue"); chair(r, x - .2, y + .62, 180); r.put("metal_jug", x + .3, y, .75, R.uniform(0, 360), .8, 300); glasses(r, x - .1, x + .05, y + .1, .75, False); r.lathe(x - .28, y + .05, .75, [(0, 0), (.13, 0), (.15, .015), (.13, .008)], STEEL, 16)
    counter(r, .35, 1.4, -1.05, -.5, .95, "wood"); r.put("CashRegister_01", 1.1, -.78, .95, 180, .55, 800); jars(r, .4, .85, -.62, .95, .2); r.lathe(-.85, -.05, .0, [(.3, 0), (.32, .7), (.34, .72)], DARK, 18); r.lathe(-.85, -.05, .72, [(.34, 0), (.36, .02), (.36, .05), (0, .05)], plain(3, 1), 20); r.hit(-1.2, -.5, -.4, .3, 0, .78)
    for k in range(4): a = k * 1.6; r.lathe(-.85 + .19 * math.cos(a), -.05 + .19 * math.sin(a), .77, [(0, 0), (.085, 0), (.09, .008), (0, .014)], plain(15, 1 + k % 2), 14)
    counter(r, -1.42, -.3, -1.0, -.45, .8, "plank"); [r.lathe(x, -.72, .8, [(0, 0), (.13, 0), (.16, .04), (.16, .2), (.175, .205), (.15, .19), (0, .17)], [STEEL] * 5 + [plain(c, 2)], 16) for x, c in ((-1.18, 4), (-.8, 6), (-.48, 0))]; r.box(1.0, 1.4, -1.9, -1.45, .75, .82, WHITE); r.rod((1.4, -1.68, 1.05), (1.24, -1.68, 1.05), .012, STEEL); r.put("plastic_jerrycan", 1.2, -1.65, 0, 20, 1, 400); board(r, .3, BACK + .02, 1.45, .7, .85, 8); calendar(r, -.6, 1.85); bananas(r, 1.2, -.1, 2.35, 1); bananas(r, .85, -.1, 2.35, 2); fan(r); return dict(keeper=(.85, -1.45), stand=(.5, .3))
def Medicals(r):
    c = lambda *q: packets(*q, .17, "cartons", 8, (.06, .13), 2); showcase(r, -1.4, 1.0, -.85, -.4, .4, 1.02, [lambda *q: packets(*q, .18, "cartons"), lambda *q: bottles(*q, .16, [WHITE, BROWN, GREEN])], foot=WHITE); shelves(r, [c] * 8, low=.2, high=2.6, look="plank"); shelves(r, [c] * 7, -3.1, -1.0, low=.3, high=2.4, deep=.22, side=1); shelves(r, [c] * 7, 1.0, 3.1, low=.3, high=2.4, deep=.22, side=-1)
    r.put("CashRegister_01", -1.0, -.62, 1.02, 180, .5, 800); r.box(.1, .42, -.72, -.5, 1.02, 1.06, cell("papers", 4, 2)); r.box(1.1, 1.38, .08, .11, 1.95, 2.05, GREEN); r.box(1.19, 1.29, .08, .11, 1.86, 2.14, GREEN); r.put("metal_stool_02", 0, -1.6, 0, 0, 1.1, 400); fan(r); return dict(keeper=(-.2, -1.35), stand=(-.2, .3))
def Textiles(r):
    shelves(r, [lambda *q: folded(*q)] * 5, low=.25, high=2.5); shelves(r, [lambda *q: folded(*q)] * 5, -3.0, -1.0, low=.3, high=2.4, side=1); counter(r, -1.0, .75, -1.5, -.7, .78, "wood")
    for k in range(5): y = -1.35 + k * .14; r.box(-.8 + .05 * k, .4 + .05 * k, y - .06, y + .06, .78, .80 + .008 * k, cell("cloth", 8, 7 * k + 2))
    r.rod((-1.42, -.05, 2.42), (1.42, -.05, 2.42), .014, STEEL)
    for k, x in enumerate(np.arange(-1.25, 1.4, .3)):
        if -.55 < x < .5: continue
        c = cell("cloth", 8, 5 * k + 1); n = 6; y = lambda j: -.05 + .03 * math.sin(j * 1.9 + k); [r.sheet((x + .13 - j * .26 / n, y(j), .85), (x + .13 - (j + 1) * .26 / n, y(j + 1), .85), (x + .13 - (j + 1) * .26 / n, y(j + 1) * .6 - .02, 2.42), (x + .13 - j * .26 / n, y(j) * .6 - .02, 2.42), lambda u, v, j=j: c((j + u) / n, v)) for j in range(n)]
    for k in range(5):          # shirts on hangers along the other wall
        y = -1.0 - k * .4; c = cell("cloth", 8, 11 * k + 6); r.sheet((-1.4, y + .2, 1.25), (-1.4, y - .2, 1.25), (-1.4, y - .22, 1.9), (-1.4, y + .22, 1.9), c); r.sheet((-1.4, y + .2, 1.6), (-1.39, y + .34, 1.62), (-1.39, y + .24, 1.9), (-1.4, y + .18, 1.9), c); r.sheet((-1.39, y - .34, 1.62), (-1.4, y - .2, 1.6), (-1.4, y - .18, 1.9), (-1.39, y - .24, 1.9), c)
    r.put("metal_stool_02", .2, -.35, 0, 0, 1, 400); fan(r); return dict(keeper=(-.1, -1.95), stand=(0, .3))
def Sacks(r):
    [sack(r, x, y, t, 1.05, h) for x, y, t, h in ((-1.15, -.05, "cardamom", .62), (-.58, -.02, "pepper", .6), (0, -.05, "coffee", .62), (-1.15, -.62, "cardamom", .66), (-.58, -.6, "cardamom", .62), (1.15, .05, "pepper", .55))]
    for x, n in ((-.98, 7), (-.05, 6), (.95, 4)): [full_sack(r, x + R.uniform(-.03, .03), BACK + .4, .19 * k, R.uniform(-5, 5)) for k in range(n)]; r.hit(x - .42, x + .42, BACK, BACK + .7, 0, .19 * n)
    [full_sack(r, -.98, BACK + 1.0, .19 * k, R.uniform(-4, 4)) for k in range(4)]; r.hit(-1.4, -.55, BACK + .7, BACK + 1.3, 0, .8); table(r, .85, -1.25, 0, 1.0, .6); chair(r, .85, -1.85, 0); r.box(.6, .85, -1.35, -1.1, .75, .775, cell("books", 8, 5)); r.put("CashRegister_01", 1.12, -1.25, .75, 180, .5, 700)
    r.box(.35, .85, -.75, -.25, .04, .12, plain(8, 2)); r.box(.3, .36, -.55, -.45, 0, 1.0, plain(8, 2)); r.box(.24, .42, -.62, -.38, 1.0, 1.2, plain(1)); r.box(.42, .423, -.58, -.42, 1.06, 1.14, BLACK); r.hit(.3, .85, -.75, -.25, 0, .3); r.put("wicker_basket_01", .1, -1.3, 0, 20, 1.2, 500); calendar(r, .95, 1.7); fan(r); return dict(keeper=(.05, -1.5), stand=(.35, .55))
def tins(r, x0, x1, y, z, s=.075):
    x = x0 + s
    while x < x1 - s * .6: c = R.choice(PAINTS); [r.lathe(x, y - s, z + k * s * 2.1, [(s * .94, 0), (s * .94, s * .5), (s * .94, s * 1.5), (s * .94, s * 2), (s, s * 2), (s * .85, s * 2.02), (0, s * 1.96)], [STEEL, c, STEEL, STEEL, STEEL, STEEL], 10) for k in range(R.randint(1, 2))]; x += s * 2.05
def Hardware(r):
    counter(r, -.5, .85, -1.0, -.5, .92, "plank"); shelves(r, [lambda *q: tins(*q, .1), lambda *q: tins(*q), lambda *q: packets(*q, .2, "cartons", 8, (.12, .2)), lambda *q: tins(*q), lambda *q: packets(*q, .2, "cartons", 8, (.1, .2), 2)], low=.25, high=2.5, look="plank"); [r.put("cement_bag", 1.1, -.0 + R.uniform(-.02, .02), .16 * k, R.uniform(-4, 4), 1, 220) for k in range(5)]; r.hit(.85, 1.35, -.35, .35, 0, .85)
    for k, c in enumerate((RED, BLUE, GREEN, YELLOW)): [r.lathe(-1.18 + (k % 2) * .42, .15 - (k // 2) * .45, .1 * j, [(0, 0), (.11, 0), (.15, .26), (.165, .27), (.15, .26), (.115, .02)], c, 14) for j in range(4)]
    [r.lathe(-1.36 + .035 * k, -1.0 - .05 * k, 0, [(.022, 0), (.022, 2.5)], WHITE if k % 3 else BLUE, 8, Matrix.Rotation(.04, 4, "X")) for k in range(9)]; [r.put("rusted_spade_01", -1.38, -1.7 - k * .25, 1.2, 90, 1, 300) for k in range(4)]; [r.put("hatchet", x, -.75, 2.0, 0, 1, 250) for x in (-.4, -.25)]
    for k in range(4):          # rolls of pipe and wire hung on the wall
        y, c = -1.5 - k * .45, (YELLOW, GREEN, BLACK, BLUE)[k]; pts = [(1.38, y + .2 * math.cos(a), 1.85 + .2 * math.sin(a)) for a in np.linspace(0, 2 * PI, 15)]; [[r.rod((p[0] - j * .035, p[1], p[2]), (q[0] - j * .035, q[1], q[2]), .017, c, 5) for p, q in zip(pts, pts[1:])] for j in range(2)]
    r.put("plastic_jerrycan", .3, -.72, .92, 30, 1, 400); r.rod((-.6, -.1, 2.4), (.8, -.1, 2.4), .01, IRON); [r.rod((x, -.1, 2.4), (x, -.1, 2.1), .004, IRON) for x in (0, .3, .6)]; [r.lathe(x, -.1, 1.93, [(0, 0), (.09, .02), (.12, .16), (.125, .165), (.1, .03)], STEEL, 12) for x in (0, .3, .6)]; r.put("Barrel_01", 1.12, -2.6, 0, 0, .9, 600, solid=True); fan(r); return dict(keeper=(.2, -1.5), stand=(.1, .4))
def Fish(r):
    tiled(r, 1.7); r.box(-1.4, 1.2, -.55, .15, 0, .8, whole("tiles"), solid=True); r.box(-1.42, 1.22, -.58, .18, .8, .85, plain(1)); up = Matrix.Rotation(PI / 2, 4, "X")
    for k in range(34):
        c, row = k % 9, k // 9; s = (1.0, 1.35, .8, 1.1)[row % 4]; x, y = -1.22 + c * (.15 if row != 1 else .17), .02 - row * .155; M = Matrix.Rotation(math.radians(R.uniform(60, 82)), 4, "Z") @ Matrix.Rotation(PI / 2, 4, "Y"); body = plain((1, 0, 5, 6)[row], 13)
        r.lathe(x, y, .872, [(0, -.11 * s), (.012 * s, -.1 * s), (.026 * s, -.05 * s), (.028 * s, 0), (.014 * s, .07 * s), (.006 * s, .1 * s), (.022 * s, .135 * s), (0, .13 * s)], [body] * 7, 8, M, scale=(.8, 1.5))
    r.wood(.65, 1.1, -.42, .02, .85, .92, look="plank"); r.box(.72, .95, -.2, -.14, .92, .925, STEEL); r.box(.95, 1.06, -.185, -.155, .92, .94, BLACK); scales(r, .4, -.38, .85); [r.box(-1.3 + k * .62, -.75 + k * .62, -1.9, -1.4, 0, .36, (WHITE, plain(10), WHITE)[k], solid=True) for k in range(3)]; [r.box(-1.32 + k * .62, -.73 + k * .62, -1.92, -1.38, .36, .4, (BLUE, WHITE, BLUE)[k]) for k in range(3)]
    r.put("Barrel_01", 1.1, -2.9, 0, 0, .95, 600, solid=True); r.put("plastic_container", -.6, -2.9, 0, 0, 1, 500, solid=True); r.lathe(.3, -2.9, 0, [(0, 0), (.16, 0), (.2, .34), (.215, .35), (.2, .33), (.17, .28), (0, .27)], [BLUE] * 5 + [plain(9, 9)], 14); return dict(keeper=(-.2, -1.0), stand=(-.2, .7))
def sandal(r, M, c, s=1.):
    n = 7; out = [(.0, -.125), (.032, -.105), (.03, -.02), (.044, .06), (.03, .12), (-.012, .13), (-.04, .07), (-.03, -.02), (-.032, -.105)]; top = [M @ Vector((x * s, y * s, .018)) for x, y in out]; low = [M @ Vector((x * s, y * s, 0)) for x, y in out]; k = plain(13, 3)(0, 0); d = c(0, 0); r.face(top, [k] * len(top)); [r.face([low[i], low[(i + 1) % 9], top[(i + 1) % 9], top[i]], [d] * 4) for i in range(9)]
    a = [Vector((.042 * math.cos(t) * s, .05 * s, .018 + .045 * math.sin(t) * s)) for t in np.linspace(0, PI, 6)]; [r.sheet(M @ (p + Vector((0, -.022, 0))), M @ (p + Vector((0, .022, 0))), M @ (q + Vector((0, .022, 0))), M @ (q + Vector((0, -.022, 0))), c) for p, q in zip(a, a[1:])]
def pairs(r, x0, x1, y, z):
    x = x0 + .1; T = Matrix.Rotation(math.radians(24), 4, "X")
    while x < x1 - .08: c = plain(R.choice([3, 13, 14, 4, 10, 12, 11]), R.choice([2, 8])); s = R.uniform(.8, 1.05); [sandal(r, Matrix.Translation((x + d, y - .13, z + .06)) @ Matrix.Rotation(PI, 4, "Z") @ Matrix.Rotation(math.radians(-22), 4, "X"), c, s) for d in (-.045, .045)]; x += .22
def Footwear(r):
    shelves(r, [pairs] * 7, low=.25, high=2.4, look="plank"); shelves(r, [pairs] * 6, -3.0, -.6, low=.3, high=2.1, deep=.26, side=1); shelves(r, [pairs] * 6, .6, 3.0, low=.3, high=2.1, deep=.26, side=-1); bench(r, 0, -2.25, 90, 1.1); counter(r, -.45, .45, -.6, -.2, .9, "blue"); packets(r, -.4, .4, -.25, .9, .16, "cartons", 8, (.26, .34), 2)
    r.rod((-1.42, .0, 2.4), (1.42, .0, 2.4), .008, IRON); [sandal(r, Matrix.Translation((x, .0, 2.08)) @ Matrix.Rotation(-PI / 2, 4, "X"), plain(R.choice([3, 4, 10, 12, 13]), 8)) for x in np.arange(-1.35, 1.4, .1)]; r.put("rubber_boots", 1.0, .1, 0, 180, .9, 500); fan(r); return dict(keeper=(.0, -.95), stand=(0, .35))
def Reading(r):
    table(r, 0, -1.7, 90, 2.0, .85, "wood"); [bench(r, x, -1.7, 90, 1.9) for x in (-.75, .75)]; [news(r, R.uniform(-.2, .2), -2.5 + k * .36, .752 + .002 * k, R.choice([90, 80, 100, 270]), k) for k in range(6)]; shelves(r, [lambda *q: spines(*q)] * 6, low=.2, high=2.5); shelves(r, [lambda *q: spines(*q)] * 6, -3.0, -1.0, low=.2, high=2.4, deep=.24, side=1)
    r.put("wall_clock", -.0, BACK + .05, 2.62, 180, 1, 400); [r.box(-1.44, -1.425, -1.0 - k * .5, -.62 - k * .5, 1.45, 1.98, cell("papers", 4, k + 8)) for k in range(5)]; table(r, -1.05, -.45, 0, .7, .5); chair(r, -1.05, -.95, 0); r.box(-1.2, -.95, -.55, -.35, .75, .78, cell("books", 8, 8)); bench(r, .7, .6, 0, 1.3, "plank"); fan(r); return dict(keeper=(-.1, -.33), stand=(-.35, .75))
def Workshop(r):
    flat = Matrix(); [r.put("old_tyre", -1.05, -.1, .08 + .16 * k, 40 * k, 1, 500, Matrix.Rotation(PI / 2, 4, "X") @ Matrix.Translation((0, 0, -.3))) for k in range(5)]; r.hit(-1.35, -.75, -.4, .2, 0, .8); [r.put("old_tyre", -1.33, -1.1 - k * .55, 1.6, 90, .9, 450) for k in range(3)]; r.put("tool_cart", .95, -1.6, 0, 200, 1, 900, solid=True); r.put("Barrel_01", 1.12, -.5, 0, 0, .95, 600, solid=True); counter(r, -.9, 1.0, BACK + .05, BACK + .6, .88, "plank")
    r.box(-.9, 1.0, BACK + .01, BACK + .03, 1.1, 2.2, plain(9, 3)); [r.box(x, x + .03, BACK + .03, BACK + .045, 1.95 - l, 1.95, STEEL) or r.lathe(x + .015, BACK + .05, 1.95, [(.03, -.01), (.035, .0), (.03, .01)], STEEL, 8, Matrix.Rotation(PI / 2, 4, "X")) for x, l in ((-.7 + k * .13, .16 + .03 * (k % 6)) for k in range(12))]; [r.put("oil_tin", -.7 + k * .17, BACK + .3, .88, 0, 1.2, 250) for k in range(4)]; r.put("hatchet", .35, BACK + .06, 1.2, 0, 1, 250); r.lathe(.65, BACK + .35, .88, [(0, 0), (.16, 0), (.19, .06), (.16, .05), (0, .03)], IRON, 12)
    r.put("plastic_jerrycan", .55, -2.4, 0, 60, 1, 400); r.put("old_tyre", .1, -1.7, .08, 0, 1, 500, Matrix.Rotation(PI / 2, 4, "X") @ Matrix.Translation((0, 0, -.3))); r.put("wooden_stool_01", -.3, -1.2, 0, 0, .8, 400); r.box(-.7, .8, -2.2, -.7, .001, .004, plain(3, 4)); tins(r, -.8, .2, BACK + .5, 2.25); r.wood(-.9, 1.0, BACK + .02, BACK + .3, 2.22, 2.25, look="plank"); return dict(keeper=(-.3, -.75), stand=(.1, .4))
def CoolBar(r):
    fruit = lambda i, n, s: (lambda q, x0, x1, y, z: [q.put(i, R.uniform(x0, x1), y - R.uniform(0, .28), z + (.0 if k < n * .6 else .07), R.uniform(0, 360), s, 80) for k in range(n)]); counter(r, -1.38, .7, -.95, -.35, .95, "blue", plain(0)); showcase(r, -1.32, -.2, -.88, -.42, .95, 1.45, [fruit("food_pomegranate_01", 30, 1), fruit("food_apple_01", 32, 1)]); r.lathe(.1, -.62, .95, [(.1, 0), (.1, .13), (.06, .14), (.055, .16), (.08, .38), (.08, .4), (0, .41)], [RED, RED, BLACK, GREY, GREY, BLACK], 12); glasses(r, .3, .66, -.5, .95, False); shelves(r, [lambda *q: packets(*q, .26), lambda *q: bottles(*q), lambda *q: jars(*q), lambda *q: bottles(*q)], -.65, 1.4, low=.9, high=2.4); fridge(r, -1.08, BACK + .36, plain(10)); counter(r, -.6, 1.38, BACK + .05, BACK + .5, .85, "blue")
    r.rod((-1.42, .0, 2.36), (1.42, .0, 2.36), .014, BROWN); [bananas(r, x, .0, 2.36, n) for x, n in ((-1.2, 2), (-.9, 2), (.9, 2), (1.25, 1))]; [r.put("metal_stool_02", x, .25, 0, 40 * x, 1.15, 500, solid=True) for x in (-1.0, -.5)]; chair(r, 1.0, -1.5, 90); table(r, 1.0, -2.2, 0, .7, .6, "blue"); board(r, 1.44, -1.4, 5); r.v = [Vector(p) for p in r.v]; fan(r); return dict(keeper=(-.2, -1.5), stand=(.35, .35))
def Vessels(r):
    shelves(r, [lambda *q: pots(q[0], q[1], q[2], q[3] - .13, q[4], s) for s in (.15, .13, .11, .13, .1)], low=.3, high=2.55, look="plank"); shelves(r, [lambda *q: pots(q[0], q[1], q[2], q[3] - .12, q[4], .11)] * 5, -3.0, -1.0, low=.3, high=2.3, deep=.28, side=1); counter(r, -1.0, .6, -1.1, -.6, .88, "wood"); pots(r, -.95, .5, -.85, .88, .12); r.put("brass_pot_02", -1.05, .0, 0, 30, 1.3, 600); r.put("brass_pot_01", -.65, .1, 0, 10, 1.2, 600)
    for k in range(6): x, y = 1.12 - (k % 2) * .4, .15 - (k // 2) * .42; [r.lathe(x, y, .1 * j, [(0, 0), (.12, 0), (.16, .26), (.175, .27), (.16, .26), (.125, .02)], PAINTS[(k * 2 + j) % 9] if k % 2 else STEEL, 14) for j in range(3)]
    r.rod((-1.42, -.05, 2.42), (1.42, -.05, 2.42), .01, IRON); [(r.rod((x, -.05, 2.42), (x, -.05, 2.12), .006, STEEL), r.lathe(x, -.05, 2.02, [(0, 0), (.05, .01), (.075, .06), (.06, .03)], STEEL, 10, Matrix.Rotation(1.2, 4, "X"))) for x in np.arange(-1.3, 1.4, .17)]; [r.put("brass_pan_01", -1.4, -1.2 - k * .4, 1.5, 90, 1, 300, Matrix.Rotation(PI / 2, 4, "X")) for k in range(4)]; fan(r); return dict(keeper=(-.2, -1.6), stand=(-.2, .4))
def Counter(r):
    small = lambda *q: packets(*q, .1, "cartons", 8, (.05, .11)); showcase(r, -1.4, .7, -.85, -.42, .35, 1.0, [small, small, small], foot=BLACK); showcase(r, .72, 1.12, -2.2, -.42, .35, 1.0, [lambda q, x0, x1, y, z: [q.box(x0 + .02, x1 - .02, y - .1 - k * .2, y - k * .2, z, z + .1, cell("cartons", 8, R.randrange(64))) for k in range(8)]] * 3, foot=BLACK)
    shelves(r, [lambda *q: packets(*q, .2, "cartons", 8, (.1, .18)), small, lambda *q: packets(*q, .2, "cartons", 8, (.1, .16)), small, lambda *q: packets(*q, .2, "packets"), small], low=.8, high=2.5, look="plank"); r.put("Television_01", -1.0, -.62, 1.0, 180, .8, 700); r.put("wall_clock", 1.42, -2.7, 1.9, 90, 1, 400); [strips(r, x, -.1, 2.4, 6, "cartons") for x in np.arange(-1.35, .7, .16)]; r.rod((-1.42, -.1, 2.4), (.8, -.1, 2.4), .006, IRON); r.put("metal_stool_02", -.3, -.1, 0, 0, 1.2, 500, solid=True); fan(r); return dict(keeper=(-.3, -1.4), stand=(.45, .3))
def Furniture(r):
    r.wood(-1.35, -.2, BACK + .05, BACK + .6, .08, 1.95, solid=True); [r.wood(-1.32 + k * .56, -.79 + k * .56, BACK + .6, BACK + .625, .14, 1.9) for k in range(2)]; [r.lathe(-.82 + k * .09, BACK + .64, 1.0, [(0, 0), (.012, .005), (.012, .09), (0, .095)], BRASS, 6) for k in range(2)]; r.sheet((-.3, BACK + .628, .5), (-.68, BACK + .628, .5), (-.68, BACK + .628, 1.75), (-.3, BACK + .628, 1.75), SHINE); r.put("wooden_display_shelves_01", .75, BACK + .25, 0, 180, 1.1, 900, solid=True); table(r, -.75, -1.7, 0, 1.15, .75); [r.put("plastic_monobloc_chair_01", 1.05, -.25, .075 * k, 180 + k, 1, 700) for k in range(7)]; r.hit(.7, 1.4, -.6, .1, 0, 1.3); r.put("painted_wooden_bench", -.8, .3, 0, 0, 1.05, 600, solid=True); [chair(r, -1.0 + k * .5, -1.15, 180) for k in range(2)]; r.wood(.35, 1.35, -2.75, -.95, .28, .33, solid=True); r.wood(.35, 1.35, -2.8, -2.74, 0, .95); r.wood(.35, 1.35, -.95, -.9, 0, .6); r.box(.38, 1.32, -2.72, -.98, .33, .45, cell("cloth", 8, 12)); [r.put("wooden_stool_01", -1.15 + .45 * k, -.35, 0, 30 * k, 1, 500) for k in range(2)]
    r.put("wall_clock", -.1, BACK + .05, 2.1, 180, 1, 400); table(r, -.75, -2.35, 0, 1.0, .5); r.put("Television_01", -.75, -2.35, .75, 180, .9, 800); fan(r); return dict(keeper=(.3, -.5), stand=(.1, .45))


# ---- what gives a junction its face. These stand free: the origin is on the ground in the middle, the front is +Y, and they reach 0.9 m into the ground, which is never quite level.
def Shed(r):            # where one waits for the bus
    c, trim = plain(9, 1), plain(6, 2); r.box(-2.3, 2.3, -1.1, 1.2, -.9, .16, plain(1, 5), solid=True); r.box(-2.2, 2.2, -1.02, -.88, .16, 2.5, c, solid=True); [r.box(x - .07, x + .07, -1.0, .55, .16, 1.25, c, solid=True) for x in (-2.13, 2.13)]
    for x in (-2.1, -.7, .7, 2.1): r.box(x - .09, x + .09, .82, 1.0, .16, 2.55, trim, solid=True)
    r.box(-2.55, 2.55, -1.3, 1.55, 2.5, 2.64, plain(1, 4)); r.box(-2.56, 2.56, 1.55, 1.6, 2.42, 2.82, trim); r.box(-2.2, 2.2, -.88, -.45, .54, .62, plain(4, 3)); [r.box(x - .12, x + .12, -.88, -.5, .16, .54, c) for x in (-1.9, -.65, .65, 1.9)]; r.hit(-2.2, 2.2, -.88, -.45, .16, .62)
    [r.box(-1.9 + k * .44, -1.9 + k * .44 + R.uniform(.26, .36), -.879, -.872, 1.15 + R.uniform(0, .3), 1.75 + R.uniform(0, .2), cell("papers", 4, R.randrange(16))) for k in range(9)]; r.box(-2.2, 2.2, -.88, -.87, .62, .95, plain(4, 1)); news(r, .9, -.66, .62, 12, 2); r.box(-1.0, 1.0, 1.6, 1.62, 2.48, 2.76, plain(10, 2)); return {}
def Well(r):
    for a, b, h0, h1, look in ((1.05, 1.05, -.9, .95, plain(1, 4)), (1.05, .82, .95, .97, plain(1, 3))): r.lathe(0, 0, 0, [(a, h0), (b, h1)], look, 28)
    r.lathe(0, 0, 0, [(.82, .95), (.82, -.6)], plain(2, 3), 28); r.lathe(0, 0, -.6, [(.82, 0), (0, .001)], plain(3, 8), 28); r.lathe(0, 0, 0, [(1.9, -.9), (1.9, .06), (1.05, .1)], plain(1, 5), 28); r.lathe(0, 0, 0, [(1.075, .1), (1.075, .22), (1.05, .23)], plain(4, 2), 28); [r.hit(math.cos(t) * .92 - .22, math.cos(t) * .92 + .22, math.sin(t) * .92 - .22, math.sin(t) * .92 + .22, -.5, .97) for t in np.arange(0, 2 * PI, PI / 5)]; r.hit(-1.6, 1.6, -1.6, 1.6, -.9, .08)
    [r.box(x - .09, x + .09, -.09, .09, .9, 2.5, plain(1, 4)) for x in (-.95, .95)]; r.wood(-1.15, 1.15, -.07, .07, 2.42, 2.56); r.lathe(0, 0, 2.26, [(.02, -.03), (.12, -.03), (.1, 0), (.12, .03), (.02, .03)], IRON, 14, Matrix.Rotation(PI / 2, 4, "X")); r.rod((-.11, 0, 2.26), (-.11, 0, 1.12), .012, plain(14)); r.rod((.11, 0, 2.26), (.5, .75, 1.0), .012, plain(14)); r.lathe(-.11, 0, .84, [(0, 0), (.11, 0), (.14, .24), (.13, .23), (.1, .02)], STEEL, 14); r.rod((-.25, 0, 1.08), (-.11, 0, 1.2), .006, IRON); r.rod((.03, 0, 1.08), (-.11, 0, 1.2), .006, IRON)
    [r.lathe(x, y, .08, [(0, 0), (.12, 0), (.16, .26), (.175, .27), (.15, .26), (.12, .03)], c, 14) for x, y, c in ((1.35, .7, PINK), (1.1, 1.15, GREEN))]; r.put("brass_pot_01", -1.3, .75, .08, 0, 1.1, 500); return {}
def Lamp(r):
    r.lathe(0, 0, 0, [(1.1, -.9), (1.1, .42), (1.0, .46), (0, .47)], plain(1, 5), 24); [r.lathe(0, 0, 0, [(1.125, .06 + .14 * k), (1.125, .06 + .14 * k + .07)], c, 24) for k, c in ((0, plain(3)), (1, plain(6)), (2, plain(3)))]; r.hit(-.8, .8, -.8, .8, -.9, .47); r.lathe(0, 0, .46, [(.24, 0), (.24, .05), (.13, .06), (.11, 3.5), (.075, 8.6), (0, 8.62)], plain(1, 13), 14); r.hit(-.14, .14, -.14, .14, .4, 6)
    for k in range(6): a = k * PI / 3; x, y = math.cos(a), math.sin(a); r.rod((0, 0, 8.7), (x * .62, y * .62, 8.85), .025, STEEL); T = Matrix.Translation((x * .72, y * .72, 8.8)) @ Matrix.Rotation(a - PI / 2, 4, "Z") @ Matrix.Rotation(math.radians(-58), 4, "X"); r.box(-.17, .17, -.06, .06, -.14, .14, plain(2, 8), turn=T); r.box(-.15, .15, .06, .066, -.12, .12, plain(0, 6), turn=T)
    r.box(-.16, .16, .1, .3, .95, 1.5, plain(2, 8)); [r.box(math.cos(a) * .7 - .16, math.cos(a) * .7 + .16, math.sin(a) * .7 - .004, math.sin(a) * .7 + .004, 1.3, 1.75, cell("papers", 4, k + 4), turn=None) for k, a in ()]; return {}
def TreeSeat(r):        # a round seat of stone round the foot of a great tree; the tree is one of the game's own
    r.lathe(0, 0, 0, [(1.95, -.9), (1.95, .44), (2.0, .45), (2.0, .52), (1.25, .54), (1.2, .4), (0, .42)], [plain(1, 5), plain(1, 4), plain(1, 4), plain(1, 4), plain(1, 5), plain(13, 5)], 30); r.lathe(0, 0, 0, [(1.975, .1), (1.975, .3)], plain(4, 3), 30); [r.hit(math.cos(t) * 1.6 - .35, math.cos(t) * 1.6 + .35, math.sin(t) * 1.6 - .35, math.sin(t) * 1.6 + .35, -.9, .53) for t in np.arange(0, 2 * PI, PI / 6)]; r.hit(-1.3, 1.3, -1.3, 1.3, -.9, .42); news(r, .2, 1.6, .535, 100, 1); glasses(r, -.35, -.2, 1.6, .53); return {}
def PettyShop(r):       # the wooden box on legs that sells everything small
    T = Matrix.Translation((0, 0, .45)); [r.wood(x - .05, x + .05, y - .05, y + .05, -.9, .45) for x in (-.95, .95) for y in (-.6, .55)]; look = "blue"; r.wood(-1.05, 1.05, -.7, .6, .42, .48, look=look); r.wood(-1.05, 1.05, -.7, -.66, .48, 2.2, look=look); [r.wood(x - .02, x + .02, -.68, .6, .48, 2.2, look=look) for x in (-1.03, 1.03)]; r.wood(-1.05, 1.05, .56, .6, .48, 1.0, look=look); r.wood(-1.12, 1.12, .3, .85, 1.0, 1.04); r.hit(-1.08, 1.08, -.7, .85, -.9, 2.2)
    M = Matrix.Translation((0, 0, 2.28)) @ Matrix.Rotation(math.radians(-7), 4, "X"); r.box(-1.35, 1.35, -1.0, 1.35, 0, .025, plain(2, 13), turn=M); r.wood(-1.2, 1.2, .6, .64, 2.1, 2.2); [r.rod((x, .58, 1.0), (x, .58, 2.2), .025, BROWN) for x in (-1.0, 1.0)]
    for k in range(3): z = 1.12 + k * .32; r.wood(-1.0, 1.0, -.64, -.4, z - .02, z, look=look); (packets, jars, packets)[k](r, -.98, .98, -.45, z, .24)
    jars(r, -1.05, .1, .62, 1.04, .22); [strips(r, x, .72, 2.17, R.randint(6, 9)) for x in np.arange(-1.0, .2, .12)]; r.rod((-1.1, .72, 2.17), (1.1, .72, 2.17), .008, IRON); bananas(r, .55, .72, 2.17, 1); bananas(r, .9, .72, 2.17, 2); [r.sheet((-1.06, .4 - k * .36, .75), (-1.06, .1 - k * .36, .75), (-1.06, .1 - k * .36, 1.15), (-1.06, .4 - k * .36, 1.15), cell("papers", 4, 8 + k)) for k in range(3)]; bottles(r, .2, .9, .6, 1.04, .22); bench(r, -1.75, .2, 90, 1.2, "plank"); return {}


def Camp(r):            # a shelter in the forest: a tarpaulin on poles, and what somebody lives with who does not want to be found
    tops = {}
    for i, x in enumerate((-1.9, 0, 1.9)):
        for j, y in enumerate((-1.5, 0, 1.5)): tops[i, j] = (x, y, 2.05 - .30 * abs(i - 1) - .42 * abs(j - 1) + (.0 if (i + j) % 2 else -.05))
    for i in range(2):
        for j in range(2): r.sheet(tops[i, j], tops[i + 1, j], tops[i + 1, j + 1], tops[i, j + 1], TEAL)
    for (i, j), p in tops.items():
        if (i, j) in ((0, 0), (2, 0), (0, 2), (2, 2), (0, 1), (2, 1)): r.rod((p[0], p[1], -.4), (p[0], p[1], p[2] + .08), .032, whole("wood")); r.hit(p[0] - .05, p[0] + .05, p[1] - .05, p[1] + .05, -.4, p[2])
    r.rod((-1.95, 0, 1.74), (0, 0, 2.02), .028, whole("wood")); r.rod((0, 0, 2.02), (1.95, 0, 1.74), .028, whole("wood"))
    for k in range(9): y = -1.05 + k * .09; r.rod((-1.6, y, .42), (.1, y, .42), .03, whole("wood"))          # a bed of poles
    for x in (-1.5, 0): r.wood(x - .04, x + .04, -1.12, -.28, .30, .39)
    for x, y in ((-1.5, -1.08), (-1.5, -.32), (0, -1.08), (0, -.32)): r.rod((x, y, -.3), (x, y, .34), .035, whole("wood"))
    r.box(-1.58, .08, -1.08, -.30, .45, .48, BROWN); r.hit(-1.6, .1, -1.1, -.28, -.3, .48); folded(r, -1.5, -1.1, -.9, .48, .14)
    r.put("plastic_jerrycan", .75, -1.0, 0, 20, 1, 500, solid=True); r.put("plastic_jerrycan", 1.12, -.92, 0, 75, 1, 500); r.put("compost_bag_02", 1.45, -.45, 0, 95, 1, 500, solid=True); r.put("compost_bag_02", 1.4, -.05, 0, 80, 1, 500)
    full_sack(r, .7, -.35, 0, 30); r.put("wooden_stool_01", -.5, .55, 0, 15, 1, 400, solid=True); r.put("wicker_basket_01", 1.2, .6, 0, 40, 1, 500); r.put("rusted_spade_01", 1.78, .4, .55, 10, 1, 300, Matrix.Rotation(math.radians(78), 4, "X")); r.put("rubber_boots", .25, -.55, 0, 160, 1, 400)
    for k in range(9): a = k * 2 * PI / 9; r.lathe(-.6 + math.cos(a) * .3, 1.75 + math.sin(a) * .3, -.05, [(0, 0), (.11, .03), (.12, .1), (.07, .17), (0, .19)], plain(1 + k % 2), 7)          # stones round a dead fire
    for k in range(5): a = k * 1.3; r.rod((-.6 - math.cos(a) * .22, 1.75 - math.sin(a) * .22, .02), (-.6 + math.cos(a) * .18, 1.75 + math.sin(a) * .18, .07), .025, plain(3))
    r.put("pot_enamel_01", -.6, 1.75, .13, 0, 1, 500); return {}


def Fan(r): r.put("ceiling_fan", 0, 0, 0, 0, .82, 900); return {}
def Load(r): [full_sack(r, x + R.uniform(-.02, .02), R.uniform(-.03, .03), .19 * k, 90 + R.uniform(-5, 5)) for k in range(3) for x in (-.27, .27)]; full_sack(r, 0, .03, .57, 86); return {}          # what a trader gives to carry


ROOMS = dict(Tea=Tea, Tea2=Tea2, Bakery=Bakery, Barber=Barber, Stationery=Stationery, Provision=Provision, Vegetables=Vegetables, Meals=Meals, Medicals=Medicals, Textiles=Textiles, Sacks=Sacks, Hardware=Hardware, Fish=Fish, Footwear=Footwear, Reading=Reading, Workshop=Workshop, CoolBar=CoolBar, Vessels=Vessels, Counter=Counter, Furniture=Furniture,
             Shed=Shed, Well=Well, Lamp=Lamp, TreeSeat=TreeSeat, PettyShop=PettyShop, Camp=Camp, Fan=Fan, Load=Load)
if __name__ == "__main__":
    spots = {}; made = {}
    for k, (name, build) in enumerate(ROOMS.items()):
        if ONLY and name not in ONLY and "pictures" not in ONLY: continue
        R.seed(100 + k); room = Room(name); spots[name] = build(room); made[name] = room.save()
        for who, (x, y) in spots[name].items():          # nobody stands in the furniture
            for x0, x1, y0, y1, z0, z1 in room.solid:
                if z1 > .35 and z0 < 1.6 and x0 - .27 < x < x1 + .27 and y0 - .27 < y < y1 + .27: print(f"SPOT {name}: the {who} at {x}, {y} stands in the thing at x {x0:.2f}..{x1:.2f}, y {y0:.2f}..{y1:.2f}, up to {z1:.2f}")
    print("SPOTS", json.dumps({k: v for k, v in spots.items() if v}))
    if os.environ.get("PICTURES"):          # look at them: one picture of each, from where a customer stands
        sc = bpy.context.scene; sc.render.engine = "BLENDER_WORKBENCH"; sc.render.resolution_x, sc.render.resolution_y = 640, 560; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "TEXTURE"; sc.display.shading.show_shadows = True; sc.display.shading.show_cavity = True
        img = bpy.data.images.load(os.path.abspath(OUT + "/T_Shop_Things_Albedo.png")); THINGS.use_nodes = True; n = THINGS.node_tree.nodes.new("ShaderNodeTexImage"); n.image = img; THINGS.node_tree.nodes.active = n; GLASS.diffuse_color = (.8, .9, .95, .15); GLASS.use_nodes = False
        wall = bpy.data.materials.new("Wall"); wall.diffuse_color = (.75, .8, .7, 1); w = Room("Walls"); w.m = []; w.box(-1.47, 1.47, BACK - .02, BACK, 0, 3.0, lambda u, v: (0, 0)); w.box(-1.47, -1.455, BACK, 0, 0, 3, lambda u, v: (0, 0)); w.box(1.455, 1.47, BACK, 0, 0, 3, lambda u, v: (0, 0)); w.box(-2, 2, BACK, 2, -.05, 0, lambda u, v: (0, 0)); me = bpy.data.meshes.new("w"); me.from_pydata(w.v, [], w.f); me.materials.append(wall); o = bpy.data.objects.new("w", me); bpy.context.collection.objects.link(o)
        if not spots[name]: o.hide_render = True          # what stands free is looked at without the walls
        c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); c.data.lens_unit = "FOV"; c.data.angle = math.radians(62); c.location = (.35, 3.3, 1.65); c.rotation_euler = (Vector((0, -1, 1.15)) - c.location).to_track_quat("-Z", "Y").to_euler(); bpy.context.collection.objects.link(c); sc.camera = c
        for name, o in made.items(): [setattr(q, "hide_render", q is not o) for q in made.values()]; [setattr(q, "hide_render", True) for q in bpy.data.objects if q.name.endswith("_Solid")]; sc.render.filepath = f"{os.environ['PICTURES']}/{name}.png"; bpy.ops.render.render(write_still=True)
