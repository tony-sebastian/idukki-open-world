"""One body laid over another, and what was made for the first moved with it (numbers only; fit_clothes.py brings the meshes).

1. Every limb of the old body is brought to the length and girth of the new one's (by_bones).
2. The old skin is settled onto the new, as evenly as it can be (settle). Now it is known where each spot of the old skin has gone.
3. Cloth goes where the skin beneath it has gone (carried), and is then set at the distance from the new skin it had from the old
   (same_distance), so that layers keep their order."""

import numpy as np


def along_and_beside(points, joint, way):
    """Where points lie along a bone, and the way from the bone to them."""
    off = points - joint
    along = off @ way
    return along, off - along[:, None] * way


def round_its_middle(points, joint, way):
    """How thick a limb is: how far its skin lies from its own middle, wherever in it the bone was put."""
    _, beside = along_and_beside(points, joint, way)
    return float(np.median(np.linalg.norm(beside - beside.mean(0), axis=1)))


def girths(old, old_weights, new, new_weights, bones):
    """How much thicker the new body is round every bone. bones: (old joint, old end, new joint, new end) of each."""
    out = np.ones(len(bones))
    for k, (a, b, c, d) in enumerate(bones):
        mine, theirs = old_weights[:, k] > 0.6, new_weights[:, k] > 0.6
        if mine.sum() < 6 or theirs.sum() < 6:
            continue
        _, was = along_and_beside(old[mine], a, (b - a) / np.linalg.norm(b - a))
        _, now = along_and_beside(new[theirs], c, (d - c) / np.linalg.norm(d - c))
        out[k] = np.clip(np.median(np.linalg.norm(now, axis=1)) / np.median(np.linalg.norm(was, axis=1)), 0.6, 1.8)
    return out


def by_bones(points, weights, bones, thicker):
    """Points moved as their bones are longer, thicker and elsewhere."""
    out = np.zeros_like(points)
    for k, (a, b, c, d) in enumerate(bones):
        if not weights[:, k].any():
            continue
        long_was, long_is = np.linalg.norm(b - a), np.linalg.norm(d - c)
        along, beside = along_and_beside(points, a, (b - a) / long_was)
        out += weights[:, k : k + 1] * (c + np.outer(along * long_is / long_was, (d - c) / long_is) + beside * thicker[k])
    return out


def normals_of(points, faces):
    n = np.cross(points[faces[:, 1]] - points[faces[:, 0]], points[faces[:, 2]] - points[faces[:, 0]])
    out = np.zeros_like(points)
    for k in range(3):
        np.add.at(out, faces[:, k], n)
    return out / (np.linalg.norm(out, axis=1, keepdims=True) + 1e-12)


class Neighbours:
    """Who is joined to whom in a mesh; its values can be evened out along the joints."""

    def __init__(self, count, edges):
        self.a = np.r_[edges[:, 0], edges[:, 1]]
        self.b = np.r_[edges[:, 1], edges[:, 0]]
        self.n = np.maximum(1, np.bincount(self.a, minlength=count))[:, None]

    def mean(self, values):
        out = np.zeros_like(values)
        np.add.at(out, self.a, values[self.b])
        return out / self.n


def settle(points, faces, edges, nearest, rounds=24, far=0.10):
    """The points laid on another surface, stiff at first and softer round by round. nearest(points) gives the closest places of that
    surface and which way is out there. A spot whose closest place faces elsewhere (the other thigh, the arm) is led by its neighbours."""
    by = Neighbours(len(points), edges)
    now = points.copy()
    for r in range(rounds):
        hold = 10.0 * (1 - r / rounds) ** 2 + 0.25
        out = normals_of(now, faces)
        place, way = nearest(now)
        sure = ((out * way).sum(1) > 0.35) & (np.linalg.norm(place - now, axis=1) < far)
        c = sure.astype(float)[:, None]
        step = np.zeros_like(now)
        want = (place - now) * c
        for _ in range(60):
            step = (want + hold * by.mean(step)) / (c + hold)
        now = now + step
    return now, sure


def carried(cloth, cloth_weights, skin, skin_weights, moved, near=28, least=0.022):
    """Cloth moved as the skin nearest to it has moved, and only skin that goes with the same bones: a sleeve does not follow his ribs."""
    out = np.empty_like(cloth)
    for i in range(0, len(cloth), 512):
        p = cloth[i : i + 512]
        d = np.linalg.norm(p[:, None] - skin[None], axis=2)
        k = np.argpartition(d, near, axis=1)[:, :near]
        dk = np.take_along_axis(d, k, 1)
        same = np.minimum(cloth_weights[i : i + 512][:, None], skin_weights[k]).sum(2) + 0.02
        wide = np.maximum(least, 0.6 * dk.min(1, keepdims=True))
        w = np.exp(-0.5 * (dk / wide) ** 2) * same
        w /= w.sum(1, keepdims=True) + 1e-30
        out[i : i + 512] = p + (w[..., None] * moved[k]).sum(1)
    return out


def same_place(points, size=1e-5):
    """Points that share a place are one for the cloth: the index of the first of each, and which one every point is."""
    _, first, which = np.unique(np.round(points / size).astype(np.int64), axis=0, return_index=True, return_inverse=True)
    return first, which.ravel()


def distance(points, nearest):
    place, way = nearest(points)
    return ((points - place) * way).sum(1), way


def same_distance(cloth, edges, was, nearest, close=0.03, rounds=5, smooth=6):
    """Cloth set as far from the new skin as it was (`was`) from the old. What stood off farther than `close` is left as it fell."""
    first, which = same_place(cloth)
    joined = np.unique(np.sort(which[edges], axis=1), axis=0)
    by = Neighbours(len(first), joined[joined[:, 0] != joined[:, 1]])
    now, want = cloth[first].copy(), was[first]
    counts = np.clip((close * 1.6 - want) / (close * 0.6), 0, 1)
    for _ in range(rounds):
        d, way = distance(now, nearest)
        step = (np.clip(want - d, -0.02, 0.02) * counts)[:, None]
        for _ in range(smooth):
            step = 0.5 * step + 0.5 * by.mean(step)
        too_near = np.clip(np.minimum(want, 0.0015) - (d + step[:, 0]), 0, 0.02)[:, None]  # but nothing may be left inside him
        now += way * (step + too_near)
    return now[which]


def footprint(points):
    """Where a foot stands: its middle seen from above, the way it points (heel to toe), half its length and breadth, and the height of the
    ground it would stand on: under the middle, and how much that rises towards the toes."""
    flat = points[:, :2]
    middle = flat.mean(0)
    _, way = np.linalg.eigh(np.cov((flat - middle).T))
    along = way[:, 1] * (-1 if way[1, 1] > 0 else 1)  # he faces -Y
    beside = np.array([-along[1], along[0]])
    a, b = (flat - middle) @ along, (flat - middle) @ beside
    middle = middle + along * (a.max() + a.min()) / 2 + beside * (b.max() + b.min()) / 2
    a = (flat - middle) @ along / (np.ptp(a) / 2)
    stands = []  # the lowest point of each slice across heel and ball; the arch between them stands on nothing
    for x in (*np.arange(-0.9, -0.35, 0.1), *np.arange(0.1, 0.75, 0.1)):
        slice_ = points[np.abs(a - x) < 0.05, 2]
        if len(slice_):
            stands.append((x, slice_.min()))
    rise, under = np.polyfit(*np.array(stands).T, 1)
    return middle, along, beside, half_width(points, middle, along), half_width(points, middle, beside), under, rise


def half_width(points, middle, way):
    return np.ptp((points[:, :2] - middle) @ way) / 2


def on_footprint(points, was, now):
    """A shoe moved from one footprint to another: it stays as thick as it is and lies under the foot."""
    off = points[:, :2] - was[0]
    a, b = off @ was[1] / was[3], off @ was[2] / was[4]
    flat = now[0] + np.outer(a * now[3], now[1]) + np.outer(b * now[4], now[2])
    return np.c_[flat, points[:, 2] - (was[5] + a * was[6]) + (now[5] + a * now[6])]


def top_of_a_sole(shoe, foot):
    """Where he stands on it: its height under the middle of the foot, and how much it rises to the toes. Upper and lower rim slope alike;
    straps stand above them and are left out."""
    a = (shoe[:, :2] - foot[0]) @ foot[1] / foot[3]
    low = np.ones(len(shoe), bool)
    for _ in range(4):
        rise, middle = np.polyfit(a[low], shoe[low, 2], 1)
        over = shoe[:, 2] - (middle + rise * a)
        low = over < 0.014
    return middle + np.percentile(over[low], 90), rise
