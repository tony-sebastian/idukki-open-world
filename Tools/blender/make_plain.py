"""A plainer copy of a model for far away: the same parts and materials in the same order, with a share of its triangles.

Run:  Tools/dev/blender.sh -b -P Tools/blender/make_plain.py -- <model.fbx> <plain.fbx> <share, 0 to 1>
For models that Unity makes no simpler shapes of by itself (the auto's body; `Idukki.Editor.Build.LodList.Print` lists them).
"""

import sys

import bpy

MODEL, PLAIN, SHARE = sys.argv[sys.argv.index("--") + 1 :][:3]


def fewer(ob, share):
    """Joins points that lie on one another (or every edge would tear open) and takes triangles away where it is flattest."""
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.0006)
    bpy.ops.object.mode_set(mode="OBJECT")
    thin = ob.modifiers.new("Fewer", "DECIMATE")
    thin.ratio = share
    bpy.ops.object.modifier_apply(modifier="Fewer")
    bpy.ops.object.shade_smooth_by_angle(angle=0.6)


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=MODEL)
body = next(o for o in bpy.data.objects if o.type == "MESH")
body.data.calc_loop_triangles()
before = len(body.data.loop_triangles)
bpy.ops.object.select_all(action="DESELECT")
fewer(body, float(SHARE))
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
body.data.calc_loop_triangles()
print(f"PLAIN {before} -> {len(body.data.loop_triangles)} triangles, {len(body.data.materials)} materials")
bpy.ops.export_scene.fbx(
    filepath=PLAIN,
    use_selection=True,
    object_types={"MESH"},
    apply_scale_options="FBX_SCALE_UNITS",
    bake_space_transform=True,
    axis_forward="-Z",
    axis_up="Y",
    mesh_smooth_type="OFF",
    use_mesh_modifiers=False,
    add_leaf_bones=False,
)
