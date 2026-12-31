"""Says in one line for each part of every model in a folder what it is made of: points, faces, where they lie, how the picture lies on
them, how much it hangs on which bones. Two models with the same lines are the same model (Tools/dev/same-models.sh).

blender -b -P Tools/blender/digest.py -- <folder>"""

import sys
from pathlib import Path

import bpy
import numpy as np


def numbers(things, name, each):
    a = np.empty(len(things) * each, np.float32)
    things.foreach_get(name, a)
    return a


def line(o):
    if o.type != "MESH":
        return o.type
    at = numbers(o.data.vertices, "co", 3)
    said = [len(o.data.vertices), len(o.data.polygons), *np.round(at.reshape(-1, 3).sum(0), 2).tolist(), round(float(np.abs(at).sum()), 1)]
    if o.data.uv_layers:
        said.append(round(float(numbers(o.data.uv_layers[0].data, "uv", 2).sum()), 2))
    weight = {}
    for v in o.data.vertices:
        for g in v.groups:
            weight[g.group] = weight.get(g.group, 0.0) + g.weight
    said += [f"{o.vertex_groups[g].name}={w:.1f}" for g, w in sorted(weight.items())]
    return " ".join(map(str, said))


for f in sorted(Path(sys.argv[-1]).rglob("*.fbx")):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(f))
    for thing in sorted(bpy.data.objects, key=lambda o: o.name):
        print("DIGEST", f.name, thing.name, line(thing))
