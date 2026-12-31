"""Faces that move: blinking, speaking, a smile, a frown, as shape keys of the body (Unity: blend shapes "Blink", "Speak", "Smile", "Frown",
driven by People/Face).

The movements are MakeHuman's own expression units (CC0, makehuman/data/targets/expression/units/asian). They count on the numbers of
MakeHuman's points, which are only right on the fresh body,
while shape keys cannot be there when parts of the body are cut away. So they are first written on the points (remember) and made into shape
keys at the end (keys).
"""

import os
from pathlib import Path

import numpy as np

UNITS = os.environ.get("MH_UNITS", "/tmp/human/mh/makehuman/data/targets/expression/units/asian")
FACES = {
    "Blink": [("eye-left-closure", 1.12), ("eye-right-closure", 1.12)],
    "Speak": [("mouth-open", 0.24), ("mouth-part-later", 0.15)],
    "Smile": [("mouth-corner-puller", 0.8), ("eye-left-slit", 0.25), ("eye-right-slit", 0.25)],
    "Frown": [("eyebrows-left-down", 0.8), ("eyebrows-right-down", 0.8), ("mouth-compression", 0.4)],
}


def remember(body):
    me = body.data
    for key, units in FACES.items():
        move = np.zeros((len(me.vertices), 3), np.float32)
        for unit, share in units:
            for line in Path(os.path.join(UNITS, unit + ".target")).read_text(encoding="utf-8").splitlines():
                p = line.split()
                if len(p) == 4 and p[0].isdigit() and int(p[0]) < len(move):
                    x, y, z = (float(v) for v in p[1:])
                    move[int(p[0])] += np.array((x, -z, y)) * 0.1 * share  # decimetres, Y up -> metres, Z up
        at = me.attributes.new("face_" + key, "FLOAT_VECTOR", "POINT")
        at.data.foreach_set("vector", move.ravel())
        print(
            f"FACE {key}: {int((np.abs(move).sum(1) > 0).sum())} points move, the most {np.linalg.norm(move, axis=1).max() * 1000:.1f} mm"
        )


def keys(body):
    me = body.data
    n = len(me.vertices)
    co = np.empty(n * 3, np.float32)
    me.vertices.foreach_get("co", co)
    body.shape_key_add(name="Basis", from_mix=False)
    for key in FACES:
        move = np.empty(n * 3, np.float32)
        me.attributes["face_" + key].data.foreach_get("vector", move)
        block = body.shape_key_add(name=key, from_mix=False)
        block.data.foreach_set("co", co + move)
        print(f"FACE {key}: {int((np.abs(move.reshape(-1, 3)).sum(1) > 1e-6).sum())} points of the finished body")
    for key in FACES:
        me.attributes.remove(me.attributes["face_" + key])
