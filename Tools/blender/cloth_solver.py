"""Blender's cloth solver, set for cotton falling on a body."""

import bpy
import numpy as np
from mathutils import Vector


def cloth_solver(ob, quality, weight, stiff, squeeze, bend, flat, table, selfc, apart, frames):
    m = ob.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality = quality
    s.mass = weight
    s.tension_stiffness = stiff
    s.compression_stiffness = stiff if squeeze is None else squeeze
    s.shear_stiffness = stiff * 0.4
    s.bending_stiffness = bend
    s.tension_damping = 8
    s.compression_damping = 8
    s.shear_damping = 8
    s.bending_damping = 0.8
    s.air_damping = 2.0
    s.vertex_group_mass = "pin"
    s.pin_stiffness = 1.0
    if flat is not None:
        s.rest_shape_key = table
    c = m.collision_settings
    c.use_collision = True
    c.collision_quality = 4
    c.distance_min = 0.005
    c.use_self_collision = selfc
    c.self_distance_min = apart
    m.point_cache.frame_start = 1
    m.point_cache.frame_end = frames
    return m


def hold_the_pins(moves, carried, flat, ob, frames, body):
    table = None
    if flat is not None or moves or carried:
        ob.shape_key_add(name="Basis")
    if flat is not None:
        table = ob.shape_key_add(name="table", from_mix=False)
        table.value = 0.0
        for d, q in zip(table.data, flat, strict=False):
            d.co = Vector([float(x) for x in q])
    for f0, f1, idx, offs in carried or []:  # what is held is carried somewhere between two frames, as a hand carries the end of a cloth
        k_ = ob.shape_key_add(name="carry", from_mix=False)
        k_.value = 0.0  # (from the cloth as it lies, not from what the keys before it add up to: that carried it twice as far)
        for i, o in zip(idx, offs, strict=False):
            k_.data[int(i)].co = k_.data[int(i)].co + Vector([float(x) for x in o])
        k_.keyframe_insert("value", frame=f0)
        k_.value = 1.0
        k_.keyframe_insert("value", frame=f1)
        k_.value = 0.0
    if moves:
        key = ob.shape_key_add(name="pull")
        for idx, off in moves:
            for i, o in zip(idx, off if np.ndim(off) == 2 else [off] * len(idx), strict=False):
                key.data[int(i)].co = key.data[int(i)].co + Vector([float(x) for x in o])
        key.value = 0.0
        key.keyframe_insert("value", frame=1)
        key.value = 1.0
        key.keyframe_insert("value", frame=max(2, frames // 2))
    if not any(m.type == "COLLISION" for m in body.modifiers):
        body.modifiers.new("Collision", "COLLISION")
    return table


def settle(
    ob,
    man,
    pinned,
    frames=45,
    moves=None,
    weight=0.22,
    bend=0.6,
    stiff=18.0,
    selfc=False,
    quality=10,
    flat=None,
    squeeze=None,
    apart=0.004,
    held=None,
    carried=None,
):
    """Lets the cloth fall against the body. `pinned` are vertex numbers that stay where they are (or follow `moves`, a list of
    (vertex numbers, offset) reached by the middle of the run: how cloth is pulled tight or tucked).
    `flat`: where every vertex lies when the cloth is spread on a table. The cloth then keeps the lengths it has there, not the
    lengths it was laid with: what was laid gathered opens into folds, and its picture is never stretched (the cloth skill's
    first rule). `squeeze`: how hard it resists being pushed together (cloth buckles far more easily than it stretches).
    `held`: {vertex number: 0..1} for places held only partly (the transition between what is tucked and what hangs free)."""
    scene = bpy.context.scene
    body = man.body
    g = ob.vertex_groups.new(name="pin")
    g.add([int(i) for i in pinned], 1.0, "REPLACE")
    for i, w in (held or {}).items():
        g.add([int(i)], float(w), "REPLACE")
    table = hold_the_pins(moves, carried, flat, ob, frames, body)
    body.collision.thickness_outer = 0.006
    body.collision.thickness_inner = 0.02
    body.collision.cloth_friction = 12.0
    body.collision.damping = 0.3
    m = cloth_solver(ob, quality, weight, stiff, squeeze, bend, flat, table, selfc, apart, frames)
    scene.frame_start = 1
    scene.frame_end = frames
    for f in range(1, frames + 1):
        scene.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    out = np.array([ob.matrix_world @ v.co for v in ev.data.vertices])
    ob.modifiers.remove(m)
    scene.frame_set(1)
    if ob.data.shape_keys:
        ob.animation_data_clear()
        if ob.data.shape_keys.animation_data:
            ob.data.shape_keys.animation_data_clear()
        ob.shape_key_clear()
    ob.vertex_groups.remove(g)
    for v, p in zip(ob.data.vertices, out, strict=False):
        v.co = ob.matrix_world.inverted() @ Vector(p)
    ob.data.update()
    return out
