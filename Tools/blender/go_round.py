"""The outer garment of a person goes round the inner one, all the way round, wherever the two lie over one another.

Only the points of the outer garment are written anew; skeleton, weights, pictures and everything else of the file stay as they are, so
no movement changes. Used for the schoolboy's shirt over his trousers and the schoolgirl's skirt over her shirt (docs/PROBLEMS.md, P-0088).

Run:  python Tools/blender/go_round.py <SM_Character_X.fbx> <number of the outer garment: 0 or 1> [level]
      level: its lower edge is drawn down to one height
      with the Python that has Blender in it (Tools/dev/blender.sh) and its io_scene_fbx on the path
"""

import array
import math
import os
import sys
from typing import Any

import bpy
import numpy as np
from io_scene_fbx import encode_bin, parse_fbx
from mathutils import Vector
from numpy.typing import NDArray

APART = 0.005  # metres between the two cloths
ROUND = 72  # directions
LAYER = 0.01  # metres
Field = NDArray[np.float64]


class Clothes:
    """The two garments of a person as Blender reads them, in metres, standing."""

    def __init__(self, path: str) -> None:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=path)
        ob = next(o for o in bpy.data.objects if o.name.startswith("Clothes"))
        self.world = ob.matrix_world.copy()
        self.at: Field = np.array([self.world @ v.co for v in ob.data.vertices])
        first: dict[tuple[float, ...], int] = {}
        self.one = [first.setdefault(tuple(np.round(at, 5)), v) for v, at in enumerate(self.at)]
        self.faces: list[list[list[int]]] = [[], []]
        for p in ob.data.polygons:
            self.faces[p.material_index].append(list(p.vertices))

    def points(self, part: int) -> list[int]:
        return sorted({v for face in self.faces[part] for v in face})

    def level_hem(self, part: int) -> set[int]:
        """Draws the lower edge of a garment down to one height, wherever it is cut higher by less than a hand; its points."""
        once: dict[frozenset[int], int] = {}
        for face in self.faces[part]:
            for a, b in zip(face, face[1:] + face[:1], strict=True):
                side = frozenset((self.same(a), self.same(b)))
                once[side] = once.get(side, 0) + 1
        edge = {v for side, times in once.items() if times == 1 for v in side}
        lowest = min(self.at[v][2] for v in edge)
        hem = {v for v in self.points(part) if self.same(v) in edge and self.at[v][2] < lowest + 0.09}
        for v in hem:
            self.at[v][2] = lowest
        return hem

    def same(self, v: int) -> int:
        """The first point at the same place: a seam of the picture is no edge of the cloth."""
        return self.one[v]

    def dense(self, part: int) -> Field:
        """Points all over a garment, close enough together that none of its faces is missed."""
        rows = []
        for face in self.faces[part]:
            corners = self.at[face]
            for k in range(1, len(face) - 1):
                a, b, c = corners[0], corners[k], corners[k + 1]
                rows += [a * u + b * v + c * (1 - u - v) for u in (0, 0.25, 0.5, 0.75, 1) for v in (0, 0.25, 0.5, 0.75, 1) if u + v <= 1]
        return np.array(rows)


def widest(points: Field, low: float, high: float, middle: float) -> Field:
    """How far a garment reaches in every direction at every height; nought where it is not."""
    layers = max(1, math.ceil((high - low) / LAYER))
    reach = np.zeros((layers, ROUND))
    here = points[(points[:, 2] >= low) & (points[:, 2] < high)]
    layer = np.minimum(((here[:, 2] - low) / LAYER).astype(int), layers - 1)
    turn = ((np.arctan2(here[:, 1] - middle, here[:, 0]) / math.tau * ROUND).astype(int)) % ROUND
    np.maximum.at(reach, (layer, turn), np.hypot(here[:, 0], here[:, 1] - middle))
    wide = reach.copy()
    for side in range(-3, 4):  # cloth spans a hollow: it does not follow the body into it
        wide = np.maximum(wide, np.roll(reach, side, 1) * (1 - 0.012 * abs(side)))
    up = np.maximum(wide, np.vstack([wide[1:], wide[-1:]]))
    return np.maximum(up, np.vstack([wide[:1], wide[:-1]]))


def turned(worn: Clothes, points: dict[int, Vector]) -> dict[int, Vector]:
    """Which way the cloth faces now at every point of the faces that moved."""
    for v, place in points.items():
        worn.at[v] = worn.world @ place
    there = {worn.same(v) for v in points}
    facing: dict[int, Field] = {}
    touched: set[int] = set()
    for face in worn.faces[0] + worn.faces[1]:
        a, b, c = worn.at[face[0]], worn.at[face[1]], worn.at[face[-1]]
        out = np.cross(b - a, c - a)
        for v in face:
            facing[worn.same(v)] = facing.get(worn.same(v), np.zeros(3)) + out
        if any(worn.same(v) in there for v in face):
            touched.update(face)
    back = worn.world.to_3x3().inverted()
    return {v: (back @ Vector(facing[worn.same(v)])).normalized() for v in touched}


def moved(path: str, outer: int, level: bool = False) -> tuple[dict[int, Vector], dict[int, Vector], int]:
    """The points of the outer garment that must lie further out, in the numbers of the file; which way
    the cloth faces there then; and how many of its points the inner one hid."""
    worn = Clothes(path)
    hem = worn.level_hem(outer) if level else set()
    inner, mine = worn.dense(1 - outer), worn.points(outer)
    low = max(inner[:, 2].min(), worn.at[mine][:, 2].min()) - LAYER
    high = min(inner[:, 2].max(), worn.at[mine][:, 2].max()) + LAYER
    middle = float(np.median(worn.at[mine][:, 1]))
    reach = widest(inner, low, high, middle)
    found = {v: worn.world.inverted() @ Vector(worn.at[v]) for v in hem}
    hidden = 0
    for v in mine:
        x, y, z = worn.at[v]
        if not low <= z < high:
            continue
        far = math.hypot(x, y - middle)
        turn = int(math.atan2(y - middle, x) / math.tau * ROUND) % ROUND
        needs = reach[min(int((z - low) / LAYER), len(reach) - 1), turn] + APART
        hidden += far < needs - APART
        if far < needs - 1e-4:
            out = needs / max(far, 1e-3)
            found[v] = worn.world.inverted() @ Vector((x * out, middle + (y - middle) * out, z))
    return found, turned(worn, found), hidden


ADD = {
    b"Y": "add_int16", b"C": "add_char", b"I": "add_int32", b"F": "add_float32", b"D": "add_float64", b"L": "add_int64", b"R": "add_bytes",
    b"S": "add_string", b"f": "add_float32_array", b"i": "add_int32_array", b"d": "add_float64_array", b"l": "add_int64_array",
    b"b": "add_bool_array", b"c": "add_byte_array", b"B": "add_bool", b"Z": "add_int8",
}  # fmt: skip


def part(elem: Any, *names: bytes) -> Any:
    """The element inside another, name by name."""
    for name in names:
        elem = next(child for child in elem.elems if child is not None and child.id == name)
    return elem


def new_values(root: Any, points: dict[int, Vector], facing: dict[int, Vector]) -> dict[int, Any]:
    """The changed numbers of the file, by the element they stand in. The directions of the cloth are written out one for each point."""
    clothes = next(g for g in part(root, b"Objects").elems if g is not None and g.id == b"Geometry" and g.props[1].startswith(b"Clothes"))
    places = part(clothes, b"Vertices").props[0]
    for v, place in points.items():
        places[3 * v : 3 * v + 3] = array.array("d", place)
    layer = part(clothes, b"LayerElementNormal")
    if part(layer, b"MappingInformationType").props[0] != b"ByVertice":
        raise SystemExit("This file has a direction for each corner, not for each point; that is not written yet.")
    directions, index = part(layer, b"Normals").props[0], part(layer, b"NormalsIndex").props[0]
    each = np.array(directions).reshape(-1, 3)[np.array(index)]
    for v, out in facing.items():
        each[v] = out
    return {
        id(part(clothes, b"Vertices")): places,
        id(part(layer, b"Normals")): array.array("d", each.ravel()),
        id(part(layer, b"NormalsIndex")): array.array("i", range(len(each))),
    }


def copied(elem: Any, new: dict[int, Any]) -> Any:
    """The same element for writing, with its new numbers if it has any."""
    to = encode_bin.FBXElem(elem.id)
    for kind, value in zip(elem.props_type, elem.props, strict=True):
        getattr(to, ADD[bytes([kind])])(new.get(id(elem), value))
    to.elems = [copied(child, new) for child in elem.elems if child is not None]
    return to


def main() -> None:
    path, outer = os.path.abspath(sys.argv[1]), int(sys.argv[2])
    points, facing, hidden = moved(path, outer, "level" in sys.argv[3:])
    root, version = parse_fbx.parse(path)
    encode_bin.write(path, copied(root, new_values(root, points, facing)), version)
    print(f"ROUND {os.path.basename(path)}: {len(points)} points moved; under the inner cloth before {hidden}, now {moved(path, outer)[2]}")


if __name__ == "__main__":
    main()
