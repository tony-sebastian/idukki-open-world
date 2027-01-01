"""The shirt of somebody in trousers: its hem holds together, and the seat of the trousers ends under it (docs/PROBLEMS.md, P-0111).

Before, the two halves of the cloth ran over one another at the middle and folded back, and each hung on the leg of its side alone: a dark
slit and a step in the hem. Now the seam lies flat and every share passes softly from point to point.

Run:  python Tools/blender/hem_of_shirt.py <SM_Character_X.fbx>
      with the Python that has Blender in it (Tools/dev/blender.sh) and its io_scene_fbx on the path; once after go_round.py
"""

import array
import math
import os
import sys
from typing import Any

import numpy as np
from go_round import Clothes, copied, new_values, part, turned
from io_scene_fbx import encode_bin, parse_fbx
from mathutils import Vector

HIGH = 0.13  # metres from the hem up that are evened out
ROUNDS = 24
LEAST = 0.02  # a share smaller than this is left out: four bones hold a point, no more
SEAM = 0.02  # so near to the middle the cloth is laid flat as high as that; elsewhere only its edge
EDGE = 0.045
FLATTER = 0.24  # the share by which the seat is taken back
BLADES = 0.33  # metres from the hem up to the shoulder blades
OUT = 0.002
UNDER = 0.012  # the seat ends so far above the shirt's hem


def children(root: Any, kind: bytes) -> list[Any]:
    return [e for e in part(root, b"Objects").elems if e is not None and e.id == kind]


def clusters(root: Any, clothes: int) -> dict[str, Any]:
    """The clusters of weights of the clothes, by the name of the bone."""
    up = {}
    down: dict[int, list[int]] = {}
    for c in part(root, b"Connections").elems:
        if c is not None and c.props[0] == b"OO":
            up.setdefault(c.props[1], []).append(c.props[2])
            down.setdefault(c.props[2], []).append(c.props[1])
    names = {m.props[0]: m.props[1].split(b"\x00")[0].decode().split(":")[-1] for m in children(root, b"Model")}
    held = {d.props[0]: d for d in children(root, b"Deformer")}
    found = {}
    for skin in (d for d in down.get(clothes, []) if d in held):
        for cluster in (d for d in down.get(skin, []) if d in held):
            bone = next(names[b] for b in down.get(cluster, []) if b in names)
            if any(e is not None and e.id == b"Indexes" for e in held[cluster].elems):  # a bone that holds nothing has no list
                found[bone] = held[cluster]
    return found


def islands(worn: Clothes, which: int) -> list[set[int]]:
    """The pieces a garment is made of."""
    parent: dict[int, int] = {}

    def top(a: int) -> int:
        while parent.setdefault(a, a) != a:
            a = parent[a]
        return a

    for face in worn.faces[which]:
        for v in face[1:]:
            parent[top(worn.same(v))] = top(worn.same(face[0]))
    groups: dict[int, set[int]] = {}
    for v in worn.points(which):
        groups.setdefault(top(worn.same(v)), set()).add(v)
    return sorted(groups.values(), key=len)


def neighbours(worn: Clothes) -> dict[int, set[int]]:
    """Of each point of the shirt, those it is joined to by an edge."""
    beside: dict[int, set[int]] = {}
    for face in worn.faces[0]:
        once = [worn.same(v) for v in face]
        for a, b in zip(once, once[1:] + once[:1], strict=True):
            beside.setdefault(a, set()).add(b)
            beside.setdefault(b, set()).add(a)
    return beside


def shared(worn: Clothes, by_bone: dict[str, Any], hem: float) -> tuple[dict[int, Any], int]:
    """The weights of the shirt's lower edge, evened out: the same for points at the same place, and no step from one to the next."""
    held = {}
    for bone, cluster in by_bone.items():
        held[bone] = dict(zip(part(cluster, b"Indexes").props[0], part(cluster, b"Weights").props[0], strict=True))
    bones = list(held)
    all_ = np.array([[held[bone].get(v, 0.0) for bone in bones] for v in range(len(worn.at))])
    beside = neighbours(worn)
    low = [v for v in beside if worn.at[v][2] < hem + HIGH]
    for _ in range(ROUNDS):
        mean = {v: (all_[v] + all_[list(beside[v])].mean(axis=0)) / 2 for v in low}
        for v, row in mean.items():
            part_of_it = min(1.0, (hem + HIGH - worn.at[v][2]) / (HIGH / 2))  # passes softly into the rest of the shirt
            all_[v] += (row - all_[v]) * part_of_it
    changed = [v for v in worn.points(0) if worn.at[v][2] < hem + HIGH]
    for v in changed:
        row = np.where(all_[worn.same(v)] > LEAST, all_[worn.same(v)], 0.0)
        for bone, weight in zip(bones, row / row.sum(), strict=True):
            held[bone].pop(v, None)
            if weight > 0:
                held[bone][v] = float(weight)
    new: dict[int, Any] = {}
    for bone, cluster in by_bone.items():
        new[id(part(cluster, b"Indexes"))] = array.array("i", held[bone].keys())
        new[id(part(cluster, b"Weights"))] = array.array("d", held[bone].values())
    return new, len(changed)


def eased(t: float) -> float:
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def straight(worn: Clothes, hem: float) -> None:
    """A boy's back: the seat is flat, and the shirt falls in one line from the shoulder blades to its hem and does not follow the waist."""
    middle = float(np.median(worn.at[worn.points(0)][:, 1]))
    for v in range(len(worn.at)):  # shirt and trousers alike, so that the one stays outside the other
        y, z = worn.at[v][1] - middle, worn.at[v][2]
        if y > 0:
            much = eased((z - hem + 0.13) / 0.13) * eased((hem + 0.19 - z) / 0.10)
            worn.at[v][1] = middle + y * (1 - FLATTER * much)
    shirt = worn.at[worn.points(0)]
    turn = np.arctan2(shirt[:, 1] - middle, shirt[:, 0])
    far = np.hypot(shirt[:, 0], shirt[:, 1] - middle)

    def reach(angle: float, low: float, high: float) -> float:
        near = (shirt[:, 2] >= low) & (shirt[:, 2] <= high) & (np.abs(turn - angle) < 0.16)
        return float(far[near].max()) if near.any() else 0.0

    for v in worn.points(0):
        x, y, z = worn.at[v][0], worn.at[v][1] - middle, worn.at[v][2]
        if y <= 0 or z > hem + BLADES:
            continue
        angle = math.atan2(y, x)
        above, below = reach(angle, hem + BLADES - 0.03, hem + BLADES + 0.03), reach(angle, hem - 0.01, hem + 0.02)
        line = below + (above - below) * (z - hem) / BLADES
        now = math.hypot(x, y)
        out = now + max(0.0, line - now) * eased((math.sin(angle) - 0.35) / 0.4)  # not under the arms
        worn.at[v][:2] = x * out / now, middle + y * out / now


def unfolded(worn: Clothes, hem: float) -> dict[int, Vector]:
    """The seams laid flat: there the halves of the cloth ran over one another and folded back. Each point goes between its neighbours."""
    beside = neighbours(worn)
    near = [v for v in beside if worn.at[v][2] < hem + (HIGH if abs(worn.at[v][0]) < SEAM else EDGE)]
    middle = float(np.median(worn.at[worn.points(0)][:, 1]))
    far = {v: math.hypot(worn.at[v][0], worn.at[v][1] - middle) for v in beside}
    turn = {v: math.atan2(worn.at[v][1] - middle, worn.at[v][0]) for v in beside}
    for _ in range(300):
        for v in near:
            turn[v] += sum(math.remainder(turn[w] - turn[v], math.tau) for w in beside[v]) / len(beside[v])
    for v in near:  # never nearer to the body than the cloth beside it: the seat of the trousers lies close under it
        out = max(far[w] for w in [v, *beside[v]]) + OUT
        worn.at[v][:2] = out * math.cos(turn[v]), middle + out * math.sin(turn[v])
    back, moved = worn.world.inverted(), set(near)
    for v in worn.points(0):
        worn.at[v] = worn.at[worn.same(v)]
    return {v: back @ Vector(worn.at[v]) for v in worn.points(0) if worn.same(v) in moved}


def main() -> None:
    path = os.path.abspath(sys.argv[1])
    worn = Clothes(path)
    root, version = parse_fbx.parse(path)
    clothes = next(g for g in children(root, b"Geometry") if g.props[1].startswith(b"Clothes"))
    by_bone = clusters(root, clothes.props[0])
    hem = min(worn.at[v][2] for v in worn.points(0))
    was = worn.at.copy()
    straight(worn, hem)
    flat = unfolded(worn, hem)
    back = worn.world.inverted()
    flat |= {v: back @ Vector(worn.at[v]) for v in range(len(worn.at)) if v not in flat and np.abs(worn.at[v] - was[v]).max() > 1e-6}
    new, changed = shared(worn, by_bone, hem)
    new.update(new_values(root, flat, turned(worn, flat)))
    seat = islands(worn, 1)[0]
    places = new[id(part(clothes, b"Vertices"))]
    lifted = [v for v in seat if worn.at[v][2] < hem + UNDER]
    for v in lifted:
        x, y, _ = worn.at[v]
        places[3 * v : 3 * v + 3] = array.array("d", back @ Vector((x, y, hem + UNDER)))
    new[id(part(clothes, b"Vertices"))] = places
    encode_bin.write(path, copied(root, new), version)
    name = os.path.basename(path)
    print(f"HEM {name}: {len(flat)} points moved, {changed} evened out, {len(lifted)} of the seat's {len(seat)} lifted")


if __name__ == "__main__":
    main()
