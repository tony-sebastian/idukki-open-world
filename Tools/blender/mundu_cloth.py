"""The mundu, let down and folded up."""

import math

import bpy
import numpy as np
from cloth_solver import settle
from folded_mundu import cotton_material, face_out, mundu_folded, outward
from mathutils import Vector
from poses import WAIST, smooth
from wearing import follow, new_object


# ------------------------------------------------------------------------------------------------ the mundu
# How it is worn (the owner, 2026-12-29): one big rectangle of cloth. One end is brought round the body to the front on his left and
# held at the hip; the part that comes round to his right is gathered into pleats (njurukku) and tucked in at the waist on the right.
# It then hangs like a full skirt to the ankle, the pleats showing, the kara along the bottom and down the outer end. Madakki kuthu:
# the lower half is lifted and tucked at the waist OVER the shirt, so the tail of the shirt is under it. Let down, it falls back.
def curve(r, c, angles, start):
    """The closed curve r(angle) about c as a line of points, going clockwise seen from above (front, his right, back, his left) from
    the direction `start`; and the distance along it to each point."""
    k0 = int(np.argmin(np.abs(((angles - start + math.pi) % (2 * math.pi)) - math.pi)))
    order = np.roll(np.arange(len(angles))[::-1], -(len(angles) - 1 - k0))
    pts = np.stack([c[0] + r[order] * np.cos(angles[order]), c[1] + r[order] * np.sin(angles[order])], 1)
    closed = np.vstack([pts, pts[:1]])
    return closed, np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(closed, axis=0), axis=1))])


def at(closed, s, c, want):
    """Points at the distances `want` along such a curve (on past a full turn), and the outward direction at each."""
    w = np.asarray(want) % s[-1]
    xy = np.stack([np.interp(w, s, closed[:, 0]), np.interp(w, s, closed[:, 1])], 1)
    out = xy - c
    out /= np.linalg.norm(out, axis=1)[:, None]
    return xy, out


def hanging_lines(keep, angles, zs, man, folded, rows):
    raw = [man.outline(z, keep, angles, half=0.02) for z in zs]
    hang, centres = [], []
    for k in range(len(raw)):  # a height with too few points of the body in it (the shin) takes the outline above
        if raw[k][0] is None:
            raw[k] = raw[k - 1]
    for k, z in enumerate(zs):  # cloth hangs from what is above it, drawn in a little as it goes down: it is wrapped, not a bell
        best = np.zeros(len(angles))
        c = raw[k][1]
        for j in range(k + 1):
            rj, cj = raw[j]
            best = np.maximum(best, (rj + (cj[1] - c[1]) * np.sin(angles)) * (1 - 0.18 * (zs[j] - z)))
        hang.append(np.maximum(best, raw[k][0]) + (0.011 if folded else 0.006))
        centres.append(c)  # folded up, it lies over the shirt tucked under it
    start = (
        -math.pi / 2 + 0.75
    )  # the cloth begins on his left at the front, goes round by his right and his back, and ends past a full turn on his right
    lines = [curve(hang[k], centres[k], angles, start) for k in range(rows + 1)]
    return centres, lines


def cut_open(n, rng, zs, lines, step, centres, col, top):
    wave = np.cumsum(rng.normal(0, 1, n))
    wave = np.convolve(wave - wave.mean(), np.ones(9) / 9, "same")
    wave *= 0.004 / (np.abs(wave).max() + 1e-9)
    verts, turns = [], []
    for k, z in enumerate(zs):
        closed, s = lines[k]
        xy, out = at(closed, s, centres[k], col * step)
        turn = s[-1] / step
        turns.append(turn)
        lift = (
            0.0075 * smooth(turn - 12, turn + 2, col) - 0.002 * (1 - smooth(6, 20, col)) + wave * smooth(0.03, 0.15, top - z)
        )  # the outer end lies on top of the start; cloth is never dead flat
        verts.extend((xy[i, 0] + out[i, 0] * lift[i], xy[i, 1] + out[i, 1] * lift[i], z) for i in range(n))
    return turns, verts


def mundu(man, image, folded=True, name="Mundu", step=0.0085, lap=0.10, gather=0.16):
    """The mundu, let down (to the ankle) or folded up (to the knee, the lifted half lying over it with the kara at its top)."""
    if folded:
        return mundu_folded(man, image, name)
    top = man.hips + WAIST
    low = man.knee + 0.020 if folded else man.floor + 0.065
    rows = round((top - low) / 0.0105)
    angles = np.linspace(-math.pi, math.pi, 240, endpoint=False)
    keep = ~man.arm
    zs = np.linspace(top, low, rows + 1)
    centres, lines = hanging_lines(keep, angles, zs, man, folded, rows)
    girths = [length[1][-1] for length in lines]
    girth = max(g for g, z in zip(girths, zs, strict=False) if z > man.hips - 0.13)
    # A mundu is a rectangle: every row is the same length (the girth of the seat, the lap, and what is gathered into the pleats).
    # Where the body is narrower the cloth laps further over itself.
    n = round((girth + lap + gather) / step)
    G = round((gather + 0.06) / step)
    rng = np.random.default_rng(5)
    col = np.arange(n)
    turns, verts = cut_open(n, rng, zs, lines, step, centres, col, top)
    faces = [(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(rows) for i in range(n - 1)]
    ob = new_object(name, verts, faces, None)
    V = np.array(verts)
    pinned = list(range(3 * n))
    tight = []
    for i in pinned:
        # Tied at the waist: a hand's width is held to the body. The last stretch of the cloth is the njurukku: gathered into a third of
        # its length, in and out, and tucked at the waist on his right, so pleats fan down from there.
        k, c_ = i // n, i % n
        closed, s = lines[k]
        distance = c_ * step
        if c_ >= n - G:
            t = (c_ - (n - G)) / (G - 1)
            distance = (n - G) * step + t * (G * step) * 0.34
        xy, out = at(closed, s, centres[k], [distance])
        loc, no, _, _ = man.tree.find_nearest(Vector((xy[0][0], xy[0][1], zs[k])))
        layer = (
            (0.008 if folded else 0.004)
            + 0.006 * float(smooth(turns[k] - 12, turns[k] + 2, c_))
            + (0.004 * (1 if (c_ // 2) % 2 else -0.2) if c_ >= n - G else 0.0)
        )
        tight.append(np.array(loc) + np.array(no) * layer - V[i])
    out = settle(
        ob, man, pinned, frames=80, moves=[(pinned, np.array(tight))], weight=0.30, bend=0.45 if folded else 0.25, stiff=15.0, selfc=False
    )
    out = calm(ob, n, rows + 1, V, turns, passes=3 if folded else 1)
    print(
        f"GARMENT mundu ({'folded up' if folded else 'let down'}): {len(verts)} points ({n} x {rows + 1}), girth {min(girths):.3f} to "
        f"{girth:.3f}, top {top - man.floor:.3f} low {low - man.floor:.3f} above the floor; moved {np.abs(out - V).max():.3f} at most"
    )
    return finish_mundu(ob, man, n, rows, image, folded)


def calm(ob, n, rows, before, turns, passes=3):
    """After the fall: the small crumples a solver leaves are taken out (cloth this stiff has none), and the outer end is kept
    clear of the cloth it lies on."""
    me = ob.data
    P_ = np.array([ob.matrix_world @ v.co for v in me.vertices]).reshape(rows, n, 3)
    for _ in range(passes):
        Q = P_.copy()
        Q[:, 1:-1] = 0.5 * P_[:, 1:-1] + 0.25 * (P_[:, :-2] + P_[:, 2:])
        R = Q.copy()
        R[3:-1] = 0.5 * Q[3:-1] + 0.25 * (Q[2:-2] + Q[4:])
        P_ = R  # the held rows at the waist stay
    for k in range(rows):
        turn = int(turns[k])
        for i in range(turn, n):  # this point of the outer end lies over point i - turn of the start
            j = i - turn
            if j >= n:
                continue
            c = P_[k].mean(0)
            under = P_[k, j]
            out = P_[k, i] - c
            out[2] = 0
            d = np.linalg.norm(out)
            out /= d + 1e-9
            need = np.linalg.norm((under - c)[:2]) + 0.006
            if np.linalg.norm((P_[k, i] - c)[:2]) < need:
                P_[k, i, :2] = c[:2] + out[:2] * need
    flat = P_.reshape(-1, 3)
    inv = ob.matrix_world.inverted()
    for v, q in zip(me.vertices, flat, strict=False):
        v.co = inv @ Vector(q)
    me.update()
    return flat


def grid(faces, n, uvs, verts, points, uv, r, close_to=None):
    base = len(verts)
    verts.extend(points)
    uvs.extend(uv)
    faces.extend(
        [
            (base + k * n + i, base + (k + 1) * n + i, base + (k + 1) * n + i + 1, base + k * n + i + 1)
            for k in range(r)
            for i in range(n - 1)
        ]
    )
    return base


def fold_or_hem(folded, faces, n, uvs, verts, low, rows, top, P_, centre):
    if folded:
        # the lifted half: from the fold at the knee up to its hem, which is tucked at the waist in front and sags to the seat behind
        R = 26
        shell, suv = [], []
        for j in range(R + 1):
            t = j / R
            for i in range(n):
                front = math.atan2(P_[0, i, 0] - centre[0][0], -(P_[0, i, 1] - centre[0][1]))
                hem = top - 0.012 - 0.105 * float(smooth(0.35, 2.3, abs(front)))
                z = low + t * (hem - low)
                k = (top - z) / (top - low) * rows
                k0 = int(np.clip(math.floor(k), 0, rows - 1))
                f = k - k0
                p = P_[k0, i] * (1 - f) + P_[k0 + 1, i] * f
                shell.append(tuple(p + outward(P_, centre, k0, i) * (0.0015 + 0.0035 * float(smooth(0.0, 0.25, t)))))
                suv.append((i / (n - 1), 0.45 * (1 - t)))
        base = grid(faces, n, uvs, verts, shell, suv, R)
        fold = [tuple(P_[rows, i] + outward(P_, centre, rows, i) * 0.0008 - np.array([0, 0, 0.004])) for i in range(n)]
        fb = len(verts)
        verts.extend(fold)
        uvs.extend([(i / (n - 1), 0.45) for i in range(n)])  # the round of the fold
        for i in range(n - 1):
            faces.append((rows * n + i, fb + i, fb + i + 1, rows * n + i + 1))
            faces.append((fb + i, base + i, base + i + 1, fb + i + 1))
        edge = [tuple(np.array(verts[base + R * n + i]) - outward(P_, centre, 0, i) * 0.003 - np.array([0, 0, 0.004])) for i in range(n)]
        eb = len(verts)
        verts.extend(edge)
        uvs.extend([(i / (n - 1), 0.0) for i in range(n)])  # the hem has a thickness
        faces.extend((base + R * n + i, eb + i, eb + i + 1, base + R * n + i + 1) for i in range(n - 1))
    else:
        hem = [tuple(P_[rows, i] - outward(P_, centre, rows, i) * 0.003 + np.array([0, 0, 0.012])) for i in range(n)]
        hb = len(verts)
        verts.extend(hem)
        uvs.extend([(i / (n - 1), 0.0) for i in range(n)])
        faces.extend((rows * n + i + 1, hb + i + 1, hb + i, rows * n + i) for i in range(n - 1))


def finish_mundu(ob, man, n, rows, image, folded):
    me = ob.data
    W = ob.matrix_world
    P_ = np.array([W @ v.co for v in me.vertices]).reshape(rows + 1, n, 3)
    ks = sorted({*list(range(0, rows + 1, 2)), rows})
    cs = sorted({*list(range(0, n, 2)), n - 1})
    P_ = P_[ks][:, cs]
    rows, n = len(ks) - 1, len(cs)  # the solver needed twice as many points as the eye does
    top, low = P_[0, :, 2].mean(), P_[rows, :, 2].mean()
    verts = [tuple(p) for p in P_.reshape(-1, 3)]
    faces = [(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(rows) for i in range(n - 1)]
    # Pictures: the cloth's picture has the kara along its bottom and down its outer end. Let down, the whole cloth shows. Folded up,
    # what hangs from the waist is the upper half, and the lower half is turned up over it with the kara now at its top.
    uvs = [((i / (n - 1)), (1 - k / rows) if not folded else 0.95 - 0.50 * k / rows) for k in range(rows + 1) for i in range(n)]

    centre = P_.mean(1)  # the middle of every row

    fold_or_hem(folded, faces, n, uvs, verts, low, rows, top, P_, centre)
    made = new_object(ob.name + "_", verts, faces, uvs)
    name = ob.name
    bpy.data.objects.remove(ob, do_unlink=True)
    made.name = name
    ob = made
    me = ob.data
    face_out(me, float(centre[:, 0].mean()), float(centre[:, 1].mean()))
    cotton_material(name, image, me)
    V = np.array(verts)
    weights = []
    knee = man.knee
    # the waist follows the hips; below the seat the cloth goes with the thighs, below the knee with the shins; each leg by the side it
    # hangs on
    for p in V:
        left = float(smooth(-0.075, 0.075, p[0]))
        hips = 1.0 - 0.96 * float(smooth(0.095, 0.215, top - p[2]))
        shin = float(smooth(knee + 0.04, knee - 0.12, p[2]))
        leg = 1 - hips
        weights.append(
            {
                "Hips": hips,
                "LeftUpLeg": leg * left * (1 - shin),
                "RightUpLeg": leg * (1 - left) * (1 - shin),
                "LeftLeg": leg * left * shin,
                "RightLeg": leg * (1 - left) * shin,
            }
        )
    follow(ob, man, weights)
    return ob
