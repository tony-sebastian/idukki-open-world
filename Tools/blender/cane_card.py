"""A shoot of cardamom as a mesh by itself, without the sheet of the trees that tree_parts.py asks for."""

import bpy
from cardamom import cane


class Cards:
    """Gathers corners, faces and picture places like tree_parts.Builder."""

    def __init__(self):
        self.v, self.f, self.uv, self.mat, self.nrm = [], [], [], [], []


def card_mesh(fill, line, material):
    """One object with what `fill` puts into it and the cane along `line`."""
    B = Cards()
    cane(B, line, 0.016, 8)
    fill(B)
    me = bpy.data.meshes.new("shoot")
    me.from_pydata([tuple(p) for p in B.v], [], B.f)
    layer = me.uv_layers.new(name="UVMap")
    for poly, uvs in zip(me.polygons, B.uv, strict=True):
        for loop, uv in zip(poly.loop_indices, uvs, strict=True):
            layer.data[loop].uv = uv
    me.materials.append(material)
    ob = bpy.data.objects.new("shoot", me)
    bpy.context.collection.objects.link(ob)
    return ob
