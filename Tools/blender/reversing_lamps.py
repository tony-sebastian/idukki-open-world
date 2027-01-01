"""The jeep's reversing lamps become a slot of their own.

They were one with the head lamps, shone with them, and put the middle of the lamps into the middle of the jeep (P-0116).
convert_major.py names them rightly since then; this mends the two files that were made before.

Run:  Tools/dev/blender.sh -b -P Tools/blender/reversing_lamps.py -- <folder of the jeep's FBX files>
"""

import sys
from pathlib import Path

import bpy

FOLDER = Path(sys.argv[sys.argv.index("--") + 1])
# The plain body of far away gets them as plain white, which it has already: one draw less.
FILES = {"SM_Vehicle_Jeep_A_Body": "Reverse", "SM_Vehicle_Jeep_A_Body_Plain": "Plate"}


def mend(name: str, slot: str) -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(FOLDER / f"{name}.fbx"))
    jeep = next(o for o in bpy.data.objects if o.type == "MESH")
    mesh = jeep.data
    slots = [m.name for m in mesh.materials]
    if slot not in slots:
        mesh.materials.append(bpy.data.materials.new(slot))
        slots.append(slot)
    moved = 0
    for face in mesh.polygons:
        behind = (jeep.matrix_world @ face.center).y < 0
        if slots[face.material_index] == "Lights" and behind:
            face.material_index = slots.index(slot)
            moved += 1
    bpy.ops.object.select_all(action="DESELECT")
    jeep.select_set(True)
    bpy.context.view_layer.objects.active = jeep
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.export_scene.fbx(
        filepath=str(FOLDER / f"{name}.fbx"),
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="EDGE",
        add_leaf_bones=False,
        use_mesh_modifiers=False,
    )
    print(f"LAMPS {name}: {moved} faces to {slot}, size {[round(d, 3) for d in jeep.dimensions]}")


for file, into in FILES.items():
    mend(file, into)
