"""Brings a model built in Three.js (Tools/threejs/make_model.py) to the game: one FBX for each part, and a .blend.

Run:  Tools/dev/blender.sh -b -P Tools/blender/bring_glb.py -- <model.glb> <output folder> [--share N] [--moves] [--blend file.blend]
  --share 0.3   keeps about that share of the triangles (a bus of the traffic)
  --moves       also <model>_Moves.fbx: all parts under one root, with the movements baked in Three.js
Blender axes: +Y is the front, +Z up, every part with its own origin at the world's. Material slots keep their names.
Parts called WheelFR and WheelRR are left out: the game turns the left ones round.
"""

import argparse
import math
import sys
from pathlib import Path

import bpy

TWINS = ("WheelFR", "WheelRR")
SHARPER_THAN = math.radians(35)


def words() -> argparse.Namespace:
    p = argparse.ArgumentParser(prog="bring_glb.py")
    p.add_argument("glb", type=Path)
    p.add_argument("out", type=Path)
    p.add_argument("--share", type=float, default=1.0)
    p.add_argument("--moves", action="store_true")
    p.add_argument("--blend", type=Path)
    return p.parse_args(sys.argv[sys.argv.index("--") + 1 :])


def select(*objects: bpy.types.Object) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def joined(node: bpy.types.Object) -> bpy.types.Object:
    """The pieces of a part, one for each slot, as one mesh in the place of its node."""
    pieces = [c for c in node.children if c.type == "MESH"]
    select(*pieces)
    if len(pieces) > 1:
        bpy.ops.object.join()
    o = pieces[0]  # the active one, which takes the others in
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.name = node.name
    return o


def mend(o: bpy.types.Object, share: float) -> None:
    """Three.js knows only loose triangles: corners are put together (Unity makes simpler shapes of them), sharp edges stay sharp."""
    select(o)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.0001, use_sharp_edge_from_normals=True)
    bpy.ops.object.mode_set(mode="OBJECT")
    if share < 1:
        m = o.modifiers.new("share", "DECIMATE")
        m.ratio = share
        bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.shade_smooth_by_angle(angle=SHARPER_THAN)


def export(path: Path, *objects: bpy.types.Object, moves: bool = False) -> None:
    select(*objects)
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        object_types={"MESH", "EMPTY"} if moves else {"MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=not moves,  # Blender itself warns that this breaks movements
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="EDGE",
        add_leaf_bones=False,
        bake_anim=moves,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=moves,
        bake_anim_simplify_factor=0,
    )


def alone(part: bpy.types.Object, name: str) -> bpy.types.Object:
    """A copy of a part at the world's origin, turned so that its front looks along +Y."""
    o = bpy.data.objects.new(name, part.data.copy())
    bpy.context.collection.objects.link(o)
    o.data.name = name
    o.rotation_euler = (0, 0, math.pi)
    select(o)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    return o


def main() -> None:
    said = words()
    said.out.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(said.glb), merge_vertices=False)
    root = next(o for o in bpy.data.objects if o.parent is None)
    name = said.glb.stem
    nodes = [o for o in root.children if o.type == "EMPTY"]
    parts = {node.name: joined(node) for node in nodes}
    for part in parts.values():
        mend(part, said.share)
    if said.blend:
        bpy.ops.file.pack_all()
        bpy.ops.wm.save_as_mainfile(filepath=str(said.blend.resolve()))
    if said.moves:
        export(said.out / f"{name}_Moves.fbx", root, *nodes, *parts.values(), moves=True)
    for part_name, part in parts.items():
        if part_name in TWINS:
            continue
        o = alone(part, f"{name}_{part_name}")
        export(said.out / f"{name}_{part_name}.fbx", o)
        triangles = sum(len(p.vertices) - 2 for p in o.data.polygons)
        low = [round(min(v.co[i] for v in o.data.vertices), 2) for i in range(3)]
        slots = [m.name for m in o.data.materials]
        print(f"GLB {o.name}: {triangles} triangles, {[round(d, 2) for d in o.dimensions]} from {low}, slots {slots}")


if __name__ == "__main__":
    main()
