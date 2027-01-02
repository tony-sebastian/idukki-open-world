"""The mundu of a man astride a two-wheeler: what is done to it, and to what lies under it, once the cloth has been
worked out (docs/TWO_WHEELERS.md, step 6)."""

import bmesh
import numpy as np
import poses

# How he sits on the motorcycle, read from the game (the directions of his bones, Blender's axes). Another machine has
# its own: measure it, do not guess it.
SEAT = (
    ("Hips", "Spine", (0.0060, 0.0318, 0.1093)),
    ("Spine", "Spine1", (0.0015, -0.0432, 0.1386)),
    ("LeftUpLeg", "LeftLeg", (0.1141, -0.3503, -0.0856)),
    ("LeftLeg", "LeftFoot", (0.0092, 0.0459, -0.3730)),
    ("RightUpLeg", "RightLeg", (-0.1143, -0.3475, -0.0962)),
    ("RightLeg", "RightFoot", (-0.0054, 0.0475, -0.3729)),
)


def seat(rig):
    for bone, child, way in SEAT:
        poses.aim(rig, poses.P + bone, poses.P + child, way)


def light_from_the_seat(bpy, rig, cloth):
    """Carried back to the standing bones the seated cloth is no smooth thing, and normals worked out there come wrong to
    the seat, as grey patches. So they are taken from the seated cloth and carried back themselves."""
    seat(rig)
    seen = cloth.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    world = rig.matrix_world
    turn = {
        b.name: np.array((world @ rig.pose.bones[b.name].matrix @ b.matrix_local.inverted() @ world.inverted()).to_3x3())
        for b in rig.data.bones
    }
    names = {g.index: g.name for g in cloth.vertex_groups}
    up = np.array([v.normal[:] for v in seen.vertices])
    ends = np.array([e.vertices[:] for e in seen.edges])
    for _ in range(3):
        more = up * 2
        np.add.at(more, ends[:, 0], up[ends[:, 1]])
        np.add.at(more, ends[:, 1], up[ends[:, 0]])
        up = more / (np.linalg.norm(more, axis=1)[:, None] + 1e-9)
    back = []
    for v in cloth.data.vertices:
        whole = sum(g.weight for g in v.groups) or 1.0
        turned = sum(turn[names[g.group]] * (g.weight / whole) for g in v.groups)
        k = np.linalg.solve(turned + 1e-4 * np.eye(3), up[v.index])
        back.append(tuple(map(float, k / (np.linalg.norm(k) + 1e-9))))
    poses.rest(rig)
    cloth.data.normals_split_custom_set_from_vertices(back)


def shorter_tail(bpy, tucked, keep=0.07):
    """The tail of a shirt held by a folded mundu: what hangs deeper than this under the waist nobody
    sees as he stands, and in his lap it looked out."""
    waist = max((tucked.matrix_world @ v.co).z for v in bpy.data.objects["Boxer"].data.vertices) + 0.04
    it = bmesh.new()
    it.from_mesh(tucked.data)
    gone = [v for v in it.verts if v.co.z < waist - keep]
    bmesh.ops.delete(it, geom=gone, context="VERTS")
    it.to_mesh(tucked.data)
    it.free()
    print("SHORTER TAIL: ends at", round(waist - keep, 3), "without", len(gone), "points")
