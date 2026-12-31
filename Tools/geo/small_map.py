"""The small map's measures, its open height data and the places chosen in it."""

import os

import numpy as np
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))

HERE = os.path.dirname(os.path.abspath(__file__))
TILE, TILES, MARGIN, STEP, AROUND, FAR = 2048, 4, 160, 10, 7000, 1025
SIZE = TILE * TILES
N = (SIZE + 2 * MARGIN) // STEP + 1
X = np.arange(N) * STEP - MARGIN
XX, ZZ = np.meshgrid(X, X)  # [z, x]


def source():
    """The hills (hills.npz): the ground and its cover on our grid, and a coarse sheet of what lies round about. A piece of eight by eight
    kilometres of Copernicus GLO-30 and ESA WorldCover as
    build_world.py brings them, cut out at the south-west corner (10240, 14336) of that data and turned round as in a mirror."""
    z = np.load(os.path.join(HERE, "hills.npz"))
    return z["h"] / 32.0, z["c"], z["fh"] / 16.0, z["fc"]


def place(i):
    return (float((i % N) * STEP - MARGIN), float((i // N) * STEP - MARGIN))


def cell(p):
    return round((p[1] + MARGIN) / STEP) * N + round((p[0] + MARGIN) / STEP)


def smooth(line, step=6.0, rounds=8):
    c = np.array(line, float)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]
    t = np.arange(0, d[-1], step)
    c = np.stack([np.interp(t, d, c[:, 0]), np.interp(t, d, c[:, 1])], 1)
    for _ in range(rounds):
        c[1:-1] = 0.25 * c[:-2] + 0.5 * c[1:-1] + 0.25 * c[2:]
    return c


def inside(line):
    """Metres to the edge, positive inside."""
    from PIL import Image, ImageDraw

    im = Image.new("1", (N, N))
    ImageDraw.Draw(im).polygon([((x + MARGIN) / STEP, (z + MARGIN) / STEP) for x, z in line], fill=1)
    m = np.array(im)
    return STEP * (nd.distance_transform_edt(m) - nd.distance_transform_edt(~m))


# ---- what is put on the land. Metres from the south-west corner.
TOWN, FALL, TOP = (
    (3990, 2890),
    (5520, 4830),
    (5260, 4680),
)  # the town; the stream that drops off the grass hill; the hill itself, where only the off-road track goes
# Names of our own: Malayalam words that mean something, but no place on the map carries them (looked for on 2026-12-31).
NAMES = [
    ("Kunnimanikkavu", "കുന്നിമണിക്കാവ്", "town", TOWN),
    ("Elathottam", "ഏലത്തോട്ടം", "hamlet", (5500, 1990)),
    ("Vadakkumala", "വടക്കുമല", "hamlet", (3080, 6850)),
    ("Kattumadam", "കാറ്റുമാടം", "attraction", TOP),
]
