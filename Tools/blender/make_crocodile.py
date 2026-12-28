"""Builds the mugger (marsh crocodile, Crocodylus palustris) of the reservoirs: 3.2 m, to the proportions of a grown animal (head a seventh of the length, broad snout,
four big neck scutes, rows of keeled scutes along the back, a flattened tail with a double crest that becomes one), skin drawn in code, a skeleton for swimming, walking and biting.

  blender -b -P Tools/blender/make_crocodile.py -- <output folder> [picture.png]
Faces -Y in Blender (+Z in Unity), belly line at z = 0 when it lies on the ground... the origin is on the ground under the hips."""
import math, os, sys
import bpy, numpy as np
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1]; PICTURE = sys.argv[sys.argv.index("--") + 2] if len(sys.argv) > sys.argv.index("--") + 2 else None
bpy.ops.wm.read_factory_settings(use_empty=True); os.makedirs(OUT, exist_ok=True); rng = np.random.default_rng(5); HIP = 1.62; LIFT = 0.15

# from the tip of the snout: distance, half width, top, bottom, squareness of the section (2 round, 4 boxy)
BODY = np.array([(0.000, .012, .024, .010, 2.0), (0.006, .034, .036, .005, 2.1), (0.020, .060, .048, .002, 2.4), (0.055, .080, .058, .000, 2.8), (0.12, .080, .056, .000, 3.0), (0.19, .083, .062, .000, 3.0), (0.26, .096, .074, .000, 3.0), (0.31, .118, .098, .000, 3.0), (0.36, .138, .112, .000, 3.2), (0.43, .158, .114, -.030, 3.2), (0.48, .160, .108, -.075, 2.8),
    (0.56, .150, .112, -.100, 2.5), (0.66, .158, .130, -.112, 2.4), (0.78, .195, .152, -.122, 2.4), (0.95, .238, .170, -.132, 2.4), (1.15, .262, .178, -.138, 2.4), (1.35, .250, .176, -.136, 2.4), (1.52, .210, .168, -.126, 2.4), (1.66, .172, .160, -.112, 2.3), (1.82, .140, .152, -.098, 2.2), (2.05, .108, .142, -.082, 2.1), (2.35, .076, .128, -.066, 2.0), (2.65, .050, .110, -.050, 2.0), (2.92, .028, .088, -.034, 2.0), (3.12, .012, .064, -.016, 2.0), (3.20, .003, .046, .016, 2.0)])
JAW = np.array([(0.012, .034, -.004, -.018, 2.4), (0.045, .066, -.002, -.032, 2.6), (0.12, .070, -.002, -.034, 2.8), (0.21, .076, -.002, -.038, 2.8), (0.30, .102, -.002, -.050, 2.8), (0.38, .132, -.002, -.066, 2.8), (0.46, .146, -.010, -.080, 2.6), (0.50, .140, -.030, -.084, 2.5)])


def at(table, s): return [np.interp(s, table[:, 0], table[:, k]) for k in range(1, 5)]


def curve(table, s):
    """Smooth between the measured sections (Catmull-Rom), so the body has no facets along its length."""
    i = int(np.clip(np.searchsorted(table[:, 0], s) - 1, 0, len(table) - 2)); a, b = table[i], table[i + 1]; before = table[i - 1] if i > 0 else a; after = table[i + 2] if i + 2 < len(table) else b
    h = b[0] - a[0]; t = np.clip((s - a[0]) / h, 0, 1); m0 = (b - before) / max(1e-6, b[0] - before[0]) * h; m1 = (after - a) / max(1e-6, after[0] - a[0]) * h
    return ((2 * t ** 3 - 3 * t ** 2 + 1) * a + (t ** 3 - 2 * t ** 2 + t) * m0 + (-2 * t ** 3 + 3 * t ** 2) * b + (t ** 3 - t ** 2) * m1)[1:]


V, F, UV, S, PART, OPEN = [], [], [], [], [], set()           # points, faces, uv per corner, distance along, which limb


def add(points, faces, uvs, s, part="", out=None):
    """out: a point inside the piece; its faces are turned away from it. Closed tubes are turned by Blender instead."""
    if out is not None:
        turned = []
        for f, u in zip(faces, uvs):
            a, b, c = (np.array(points[i]) for i in f[:3]); n = np.cross(b - a, c - a); back = np.dot(n, np.mean([points[i] for i in f], 0) - np.array(out)) < 0; turned.append((f[::-1], u[::-1]) if back else (f, u))
        faces, uvs = [t[0] for t in turned], [t[1] for t in turned]; OPEN.update(range(len(F), len(F) + len(faces)))
    o = len(V); V.extend(points); S.extend(s); PART.extend([part] * len(points))
    for f, u in zip(faces, uvs): F.append([o + i for i in f]); UV.append(u)


def loft(table, start, end, rows, around, v0, v1, part=""):
    pts, ss = [], []; stations = np.concatenate([np.linspace(start, end, rows)])
    for s in stations:
        w, top, low, sq = curve(table, s); w = max(w, .002); c, h = (top + low) / 2, max(.002, (top - low) / 2)
        for k in range(around):
            a = 2 * math.pi * k / around; x = math.copysign(abs(math.cos(a)) ** (2 / sq), math.cos(a)) * w; z = c + math.copysign(abs(math.sin(a)) ** (2 / sq), math.sin(a)) * h; pts.append((x, s, z)); ss.append(s)
    faces, uvs = [], []
    for r in range(rows - 1):
        for k in range(around):
            n = (k + 1) % around; faces.append((r * around + k, r * around + n, (r + 1) * around + n, (r + 1) * around + k))
            u0, u1 = stations[r] / 3.2, stations[r + 1] / 3.2; a0, a1 = k / around, (k + 1) / around; f = lambda q: v0 + (v1 - v0) * q; uvs.append(((u0, f(a0)), (u0, f(a1)), (u1, f(a1)), (u1, f(a0))))
    for r, flip in ((0, True), (rows - 1, False)):
        ring = [r * around + k for k in range(around)]; ring = ring[::-1] if flip else ring; faces.append(ring); uvs.append([(stations[r] / 3.2, v0 + .02)] * around)
    add(pts, faces, uvs, ss, part)


loft(BODY, 0, 3.2, 190, 36, 0.0, 0.60); loft(JAW, .012, .50, 40, 24, 0.62, 0.74, "Jaw")
TOP = lambda s: curve(BODY, s)[1]; WIDTH = lambda s: curve(BODY, s)[0]


def height(s, x):
    """The skin's height over the ground at a place on the back."""
    w, top, low, sq = curve(BODY, s); c, h = (top + low) / 2, (top - low) / 2; q = min(.98, abs(x) / max(w, .001)); return c + h * (1 - q ** sq) ** (1 / sq)


def scute(s, x, length, width, high, lean=0.35):
    """One keeled scale: a low ridge that rises towards its back end."""
    z = lambda ds, dx: height(min(3.19, s + ds), x + dx) - .004; l, w = length / 2, width / 2
    p = [(x - w, s - l, z(-l, -w)), (x + w, s - l, z(-l, w)), (x + w, s + l, z(l, w)), (x - w, s + l, z(l, -w)), (x, s - l * .6, z(-l * .6, 0) + high * .25), (x, s + l * lean, z(l * lean, 0) + high), (x, s + l, z(l, 0) + high * .45)]
    f = [(0, 1, 4), (1, 2, 6, 5, 4), (3, 0, 4, 5, 6), (2, 3, 6)]; u = lambda i: ((p[i][1]) / 3.2, .15 + .1 * (p[i][0] / .26)); add(p, [tuple(g) for g in f], [[u(i) for i in g] for g in f], [q[1] for q in p], "", (x, s, z(0, 0) - .03))


for s in np.arange(.70, 1.72, .062):                                       # the back: six rows, the middle ones widest
    w = WIDTH(s)
    for k, q in enumerate((.12, .37, .62)):
        if q > .5 and (s < .80 or s > 1.62): continue
        for side in (-1, 1): scute(s + (.012 if k % 2 else 0), side * q * w, .058, w * .235, .015 - .002 * k)
for s, x, l, w in ((.560, .036, .062, .058), (.560, .092, .052, .046), (.615, .042, .060, .056)):   # the big ones on the neck
    for side in (-1, 1): scute(s, side * x, l, w, .021)
for s in (.505, .515):
    for side in (-1, 1): scute(s, side * (.030 if s == .505 else .078), .030, .032, .012)
for s in np.arange(1.74, 2.42, .060):                                      # the tail's double crest
    k = (s - 1.74) / .68; x = WIDTH(s) * (.62 - .5 * k)
    for side in (-1, 1): scute(s, side * x, .066, .022, .030 + .024 * k, .9)
for s in np.arange(2.42, 3.13, .056): scute(s, 0, .066, .012, .062 - .030 * (s - 2.42) / .7, .9)      # one crest to the tip


def ball(centre, r, squash, part, eye=False, seg=18, ring=12):
    pts = [(centre[0] + r * math.sin(math.pi * j / ring) * math.cos(2 * math.pi * i / seg), centre[1] + r * math.sin(math.pi * j / ring) * math.sin(2 * math.pi * i / seg) * squash[1], centre[2] + r * math.cos(math.pi * j / ring) * squash[2]) for j in range(ring + 1) for i in range(seg)]
    f = [(j * seg + i, (j + 1) * seg + i, (j + 1) * seg + (i + 1) % seg, j * seg + (i + 1) % seg) for j in range(ring) for i in range(seg)]
    def paint(g):
        m = np.mean([pts[k] for k in g], 0) - np.array(centre)
        if not eye: return [(pts[k][1] / 3.2, .16 + pts[k][0] * .3) for k in g]
        return [(.985, .985)] * 4 if m[0] * centre[0] > 0 and abs(m[1]) < r * .20 and abs(m[2]) < r * .75 else [(.91, .985)] * 4                              # an upright slit of a pupil
    add(pts, f, [paint(g) for g in f], [centre[1]] * len(pts), part, centre)


for side in (-1, 1):
    ball((side * .062, .332, .096), .031, (1, 1.6, .74), "Head"); ball((side * .0805, .322, .0985), .0180, (1, 1.1, .95), "Head", True)      # the eye sits in a low brow
    ball((side * .021, .034, .044), .013, (1, 1.4, .62), "Head")


def tooth(s, x, z, l, down, part):
    r = l * .30; pts = [(x + r * math.cos(a), s + r * math.sin(a), z) for a in np.arange(5) * 2 * math.pi / 5] + [(x * .985, s + l * .15, z - l if down else z + l)]; f = [((i + 1) % 5, i, 5) if down else (i, (i + 1) % 5, 5) for i in range(5)]; add(pts, f, [[(.955, .985)] * 3] * 5, [s] * 6, part, (x, s, z))


for i, s in enumerate(np.linspace(.022, .36, 19)):                          # teeth show when the mouth is shut: that is a crocodile
    big = 1 + .8 * math.exp(-((s - .085) / .02) ** 2) + .5 * math.exp(-((s - .20) / .03) ** 2)
    for side in (-1, 1):
        tooth(s, side * (curve(BODY, s)[0] * .955), .006, .017 * big, True, "Head")
        if i < 17: tooth(s + .009, side * (curve(JAW, s + .012)[0] * .93), -.008, .015 * (1 + .9 * math.exp(-((s - .07) / .015) ** 2)), False, "Jaw")


def tube(path, radii, part, around=12, v0=.76, v1=.93, flat=1.0):
    pts, ss = [], []; path = [Vector(p) for p in path]
    for i, (p, r) in enumerate(zip(path, radii)):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); a = d.cross(Vector((0, 0, 1))); a = a.normalized() if a.length > .1 else Vector((0, 1, 0)); b = a.cross(d).normalized()
        for k in range(around): t = 2 * math.pi * k / around; q = p + a * (r * math.cos(t)) + b * (r * math.sin(t) * flat); pts.append(tuple(q)); ss.append(path[0].y)
    n = len(path); f = [(r * around + k, r * around + (k + 1) % around, (r + 1) * around + (k + 1) % around, (r + 1) * around + k) for r in range(n - 1) for k in range(around)]; long = np.concatenate([[0], np.cumsum([(b - a).length for a, b in zip(path, path[1:])])]) / 3.2 + .12; at_ = lambda r_, k_: (long[r_], v0 + (v1 - v0) * k_ / around); u = [(at_(i // around, i % around), at_(i // around, i % around + 1), at_(i // around + 1, i % around + 1), at_(i // around + 1, i % around)) for i in range(len(f))]
    f.append([(n - 1) * around + k for k in range(around)]); u.append([(.6, v0)] * around); f.append([k for k in range(around)][::-1]); u.append([(.1, v0)] * around); add(pts, f, u, ss, part)


LEGS = {}
for name, s, side, size in (("FrontLeft", .84, -1, .84), ("FrontRight", .84, 1, .84), ("HindLeft", 1.56, -1, 1.0), ("HindRight", 1.56, 1, 1.0)):
    front = name.startswith("Front"); w = curve(BODY, s)[0]; hip = Vector((side * w * .70, s, .01)); knee = Vector((side * (w * .70 + .150 * size), s + (.050 if front else -.070), -.050)); ankle = Vector((side * (w * .70 + .175 * size), s + (-.040 if front else .050), -.128)); LEGS[name] = (hip, knee, ankle)
    mid = lambda a, b, t: tuple(a.lerp(b, t)); r = size
    tube([mid(hip, knee, t) for t in (0, .3, .65, 1)] + [mid(knee, ankle, t) for t in (.3, .7, 1)], [.080 * r, .078 * r, .060 * r, .048 * r, .044 * r, .032 * r, .028 * r], name)
    toes = 5 if front else 4
    for k in range(toes):
        a = (k - (toes - 1) / 2) * .36 + side * .25; d = Vector((math.sin(a), -math.cos(a), 0)); l = .095 * size * (1 - .12 * abs(k - (toes - 1) / 2)) * (1 if front else 1.35); o = ankle + Vector((0, 0, -.012)); tube([o + d * l * t + Vector((0, 0, -.006 * t)) for t in (0, .4, .8, 1.0)], [.018 * size, .013 * size, .010 * size, .003], name + "Foot", 7, .80, .86, .7)
    p = [ankle + Vector((0, 0, -.012))] + [ankle + Vector((math.sin((k - (toes - 1) / 2) * .36 + side * .25), -math.cos((k - (toes - 1) / 2) * .36 + side * .25), 0)) * (.066 * size * (1 if front else 1.4)) + Vector((0, 0, -.017)) for k in range(toes)]       # the web between the toes
    f = [(0, i, i + 1) for i in range(1, toes)] + [(0, i + 1, i) for i in range(1, toes)]; add([tuple(q) for q in p], f, [[(.3, .80)] * 3] * len(f), [s] * len(p), name + "Foot")

# into Blender: from the snout backwards is +Y, so the animal faces -Y; raised so that its belly lies on the ground
mesh = bpy.data.meshes.new("Mugger"); mesh.from_pydata([(x, s - HIP, z + LIFT) for x, s, z in V], [], F); uv = mesh.uv_layers.new(name="UV"); i = 0
for u in UV:
    for c in u: uv.data[i].uv = c; i += 1
body = bpy.data.objects.new("SM_Animal_Mugger", mesh); bpy.context.collection.objects.link(body)
import bmesh
bm = bmesh.new(); bm.from_mesh(mesh); bm.faces.ensure_lookup_table(); bm.faces.index_update(); bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f.index not in OPEN]); bm.to_mesh(mesh); bm.free()
for p in mesh.polygons: p.use_smooth = True

# skeleton
arm = bpy.data.armatures.new("Mugger"); rig = bpy.data.objects.new("Rig", arm); bpy.context.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode="EDIT"); bones = {}
def bone(name, a, b, parent=None):
    e = arm.edit_bones.new(name); e.head, e.tail = a, b; e.roll = 0; e.parent = arm.edit_bones[parent] if parent else None; bones[name] = (Vector(a), Vector(b))
P = lambda s, z=.03: (0, s - HIP, z + LIFT)
bone("Hips", P(1.56), P(1.70)); chain = [("Spine1", 1.56, 1.30), ("Spine2", 1.30, 1.04), ("Chest", 1.04, .78), ("Neck", .78, .52), ("Head", .52, .02)]; last = "Hips"
for n, a, b in chain: bone(n, P(a), P(b, .03 if n != "Head" else .02), last); last = n
bone("Jaw", P(.47, -.03), P(.03, -.02), "Head"); last = "Hips"; TAIL = np.linspace(1.70, 3.20, 9)
for k in range(8): bone(f"Tail{k + 1}", P(TAIL[k]), P(TAIL[k + 1]), last); last = f"Tail{k + 1}"
for n, (h, k, a) in LEGS.items():
    up = lambda q: (q.x, q.y - HIP, q.z + LIFT); bone(n + "Upper", up(h), up(k), "Chest" if n.startswith("Front") else "Hips"); bone(n + "Lower", up(k), up(a), n + "Upper"); bone(n + "Foot", up(a), up(a + Vector((0, -.12, -.01))), n + "Lower")
bpy.ops.object.mode_set(mode="OBJECT")

# weights: along the spine by distance, limbs by the piece they belong to
groups = {n: body.vertex_groups.new(name=n) for n in bones}; line = [("Head", .02, .50), ("Neck", .50, .78), ("Chest", .78, 1.04), ("Spine2", 1.04, 1.30), ("Spine1", 1.30, 1.56), ("Hips", 1.56, 1.70)] + [(f"Tail{k + 1}", TAIL[k], TAIL[k + 1]) for k in range(8)]
def spine(s):
    out = []
    for n, a, b in line:
        soft = .10 if a > .6 else .05; w = np.clip((s - a) / soft + .5, 0, 1) * np.clip((b - s) / soft + .5, 0, 1)
        if n == "Head" and s < .3: w = 1
        if n == "Tail8" and s > 3.1: w = 1
        if w > .01: out.append((n, float(w)))
    t = sum(w for _, w in out); return [(n, w / t) for n, w in out]
for i, (s, part, p) in enumerate(zip(S, PART, V)):
    if part in ("Jaw", "Head"): groups[part].add([i], 1, "REPLACE"); continue
    if part.endswith("Foot"): groups[part].add([i], 1, "REPLACE"); continue
    if part in LEGS:
        h, k, a = LEGS[part]; q = Vector(p); d = lambda u, v: (q - (u + (v - u) * max(0, min(1, (q - u).dot(v - u) / (v - u).length_squared)))).length; du, dl, df = d(h, k), d(k, a), (q - a).length; t = (q - h).length / (k - h).length
        if t < .45 and du < dl: w = [(part + "Upper", .45 + t), ("Chest" if part.startswith("Front") else "Hips", max(0, .55 - t))]
        else: wu, wl = 1 / (du ** 2 + 1e-4), 1 / (dl ** 2 + 1e-4); w = [(part + "Upper", wu), (part + "Lower", wl)] + ([(part + "Foot", 1 / (df ** 2 + 1e-4))] if df < .04 else [])
        t = sum(x for _, x in w)
        for n, x in w: groups[n].add([i], x / t, "REPLACE")
        continue
    for n, w in spine(s): groups[n].add([i], w, "REPLACE")
mod = body.modifiers.new("Rig", "ARMATURE"); mod.object = rig; body.parent = rig

# skin: 2048 x 1024, u along the body, v round it (0 and .5 are the flanks, .25 the back, .75 of the first strip the belly)
W, H = 2048, 1024; v, u = np.mgrid[0:H, 0:W]; u = u / W; v = 1 - v / H
def noise(fx, fy, seed, power=1.0):
    r = np.random.default_rng(seed); fu, fv = np.meshgrid(np.fft.fftfreq(W) * W, np.fft.fftfreq(H) * H); k = np.hypot(fu / fx, fv / fy); s = np.where(k < 1, (np.hypot(fu, fv) + 1) ** -power, 0); a = np.fft.ifft2(np.fft.fft2(r.standard_normal((H, W))) * s).real; return (a - a.mean()) / a.std()
def cells(nx, ny, seed, jitter=.32):
    """Scales: a grid of points a little out of line; returns distance to the edge between the two nearest, 0 at the seam."""
    r = np.random.default_rng(seed); gx, gy = u * nx, v * ny; ix, iy = np.floor(gx).astype(int), np.floor(gy).astype(int); jx, jy = r.uniform(-jitter, jitter, (ny + 3, nx + 3)), r.uniform(-jitter, jitter, (ny + 3, nx + 3)); tone = r.normal(0, 1, (ny + 3, nx + 3)); one = np.full(u.shape, 9.); two = one.copy(); shade = np.zeros(u.shape)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx, cy = np.clip(ix + dx, 0, nx + 2), np.clip(iy + dy, 0, ny + 2); d = np.hypot(gx - (cx + .5 + jx[cy, cx] + (cy % 2) * .5), gy - (cy + .5 + jy[cy, cx])); near = d < one; two = np.where(near, one, np.minimum(two, d)); shade = np.where(near, tone[cy, cx], shade); one = np.where(near, d, one)
    return np.clip((two - one) * 1.6, 0, 1), shade
ring = np.where(v < .6, v / .6, .25); back = np.clip(np.sin(ring * 2 * math.pi), 0, 1); belly = np.clip(-np.sin(ring * 2 * math.pi), 0, 1); s = u * 3.2
small, t1 = cells(150, 46, 1); large, t2 = cells(52, 20, 2, .10); fine, t3 = cells(230, 90, 3)
on_back = np.clip((back - .35) * 5, 0, 1) * (s > .52) * (v < .6); on_belly = np.clip((belly - .45) * 5, 0, 1) * (v < .6); head = np.clip((.50 - s) * 20, 0, 1) * (v < .6)
seam = small * (1 - on_back) + large * on_back; seam = seam * (1 - on_belly) + large * on_belly; seam = seam * (1 - head) + (.75 + .25 * fine) * head; tone = t1 * (1 - on_back) + t2 * on_back
bands = np.clip(np.sin((s - .7) * 2 * math.pi / .235 + 1.1 * noise(6, 6, 7) * .35) * 1.6, 0, 1) * np.clip((s - .75) * 4, 0, 1) * (1 - np.clip(belly * 1.6, 0, 1)); blot = np.clip(noise(26, 16, 8, .8) - .25, 0, 1.4)
olive = np.array([.128, .112, .066]); dark = np.array([.034, .031, .022]); pale = np.array([.36, .315, .20]); mud = np.array([.17, .14, .092])
c = np.ones((H, W, 3)) * olive; c = c * (1 + .10 * tone[..., None]); c += (dark - c) * (np.clip(.62 * bands + .42 * blot, 0, .85))[..., None]; under = np.clip((belly - .12) * 1.9, 0, 1) * (v < .6); c += (pale - c) * under[..., None]; c += (mud - c) * (np.clip(noise(12, 9, 9) - .4, 0, 1) * .30)[..., None]
jaw = (v >= .62) & (v < .745); q = (v - .62) / .12; low = np.clip(-np.sin(q * 2 * math.pi) * 2 + .4, 0, 1); c = np.where(jaw[..., None], olive * (1 - low[..., None]) + pale * low[..., None], c); mouth = jaw & (np.sin(q * 2 * math.pi) > .72); c = np.where(mouth[..., None], np.array([.62, .42, .30]), c)
c *= (.62 + .38 * np.clip(seam * 2.2, 0, 1))[..., None]; c *= (1 + .05 * noise(500, 300, 10, .3))[..., None]
eye = v > .97; c = np.where((eye & (u < .94))[..., None], np.array([.30, .22, .05]), c); c = np.where((eye & (u >= .94))[..., None], np.array([.70, .63, .46]), c); c = np.where((eye & (u >= .97))[..., None], .004, c)
def save(a, name, colour=True):
    im = bpy.data.images.new(name, W, H, alpha=a.shape[-1] == 4); im.colorspace_settings.name = "sRGB" if colour else "Non-Color"; px = np.ones((H, W, 4), np.float32); px[..., :a.shape[-1]] = np.clip(a[::-1], 0, 1) if not colour else np.clip(a[::-1], 0, 1); im.pixels.foreach_set(px.ravel()); im.filepath_raw = os.path.join(OUT, name); im.file_format = "PNG"; im.save(); return im
to_srgb = lambda x: np.where(x < .0031308, x * 12.92, 1.055 * np.clip(x, 0, 1) ** (1 / 2.4) - .055)
albedo = save(to_srgb(c), "T_Mugger_Albedo.png"); hgt = np.clip(seam * 2.4, 0, 1) * (1 + 1.2 * on_back) + .06 * noise(400, 260, 11, .3); gx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) * .9; gy = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) * .9; n = np.stack([-gx, gy, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); n[eye] = (0, 0, 1); normal = save(n * .5 + .5, "T_Mugger_Normal.png", False)
mask = np.zeros((H, W, 4)); mask[..., 1] = .55 + .45 * np.clip(seam * 2, 0, 1); mask[..., 3] = np.where(eye & ((u < .94) | (u > .97)), .92, .30 + .10 * under); im = save(mask, "T_Mugger_Mask.png", False)

mat = bpy.data.materials.new("M_Mugger"); mat.use_nodes = True; nt = mat.node_tree; b = nt.nodes["Principled BSDF"]; t = nt.nodes.new("ShaderNodeTexImage"); t.image = albedo; nt.links.new(t.outputs[0], b.inputs["Base Color"]); tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = normal; nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], b.inputs["Normal"]); b.inputs["Roughness"].default_value = .62; mesh.materials.append(mat)
bpy.ops.object.select_all(action="DESELECT"); body.select_set(True); rig.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "SM_Animal_Mugger.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=False, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", add_leaf_bones=False, use_armature_deform_only=True, bake_anim=False, path_mode="STRIP")
print("MUGGER", len(V), "points", sum(len(f) - 2 for f in F), "triangles")
if PICTURE:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.use_denoising = False; sc.render.resolution_x, sc.render.resolution_y = 1400, 700; w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.6, .7, .85, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 4; sun.rotation_euler = (.7, .3, .6); sc.collection.objects.link(sun); bpy.ops.mesh.primitive_plane_add(size=30); g = bpy.data.materials.new("G"); g.use_nodes = True; g.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.22, .15, .10, 1); bpy.context.object.data.materials.append(g)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    for k, (eye_, look, lens) in enumerate((((2.6, -2.6, 1.3), (0, 0.05, .1), 42), ((.75, -2.25, .42), (0, -1.25, .14), 50))):
        cam.location = eye_; cam.rotation_euler = (Vector(look) - Vector(eye_)).to_track_quat("-Z", "Y").to_euler(); cam.data.lens = lens; sc.render.filepath = PICTURE.replace(".png", f"_{k}.png"); bpy.ops.render.render(write_still=True)
