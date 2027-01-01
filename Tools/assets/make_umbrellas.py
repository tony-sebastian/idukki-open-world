"""The cloths of the umbrellas, each seen from above as one round picture (Runtime/People/UmbrellaShape.cs lays them so).

python3 -I Tools/assets/make_umbrellas.py      writes Game/Assets/_Project/Art/Props/Umbrella/T_Umbrella_*.png;
the same every time. Made here: no licence.
"""

from pathlib import Path

import numpy as np
from numpy.typing import NDArray
from PIL import Image

SIDE = 512
TO = Path(__file__).resolve().parents[2] / "Game/Assets/_Project/Art/Props/Umbrella"
Field = NDArray[np.float64]
Colour = tuple[float, float, float]

Y, X = np.mgrid[0:SIDE, 0:SIDE] / (SIDE - 1) * 2 - 1
AWAY: Field = np.hypot(X, Y)
TURN: Field = (np.arctan2(Y, X) / (2 * np.pi)) % 1


def plain(colour: Colour) -> Field:
    return np.ones((SIDE, SIDE, 3)) * np.array(colour)


def over(cloth: Field, where: Field, colour: Colour) -> Field:
    """Lays a colour over a cloth as much as `where` says, 0 to 1."""
    share = np.clip(where, 0, 1)[..., None]
    return cloth * (1 - share) + np.array(colour) * share


def band(value: Field, low: float, high: float, soft: float = 0.006) -> Field:
    """1 between two values, with a soft edge."""
    return np.clip((value - low) / soft + 0.5, 0, 1) * np.clip((high - value) / soft + 0.5, 0, 1)


def check(ground: Colour, thread: Colour, thin: Colour) -> Field:
    cloth = plain(ground)
    for axis in (X, Y):
        place = (axis * 4.5) % 1
        cloth = over(cloth, band(place, 0.0, 0.34, 0.03) * 0.5, thread)
        cloth = over(cloth, band(place, 0.62, 0.66, 0.02) * 0.8, thin)
    return cloth


def flowers() -> Field:
    random = np.random.default_rng(7)
    cloth = plain((40, 52, 96))
    petals = [(232, 150, 176), (240, 214, 200), (222, 96, 120)]
    for k in range(150):
        x, y = random.uniform(-1, 1, 2)
        size = random.uniform(0.035, 0.075)
        dx, dy = X - x, Y - y
        angle = np.arctan2(dy, dx) + random.uniform(0, 6.28)
        edge = size * (0.72 + 0.28 * np.cos(5 * angle))
        cloth = over(cloth, (edge - np.hypot(dx, dy)) / 0.006 + 0.5, petals[k % 3])
        cloth = over(cloth, (size * 0.24 - np.hypot(dx, dy)) / 0.006 + 0.5, (236, 196, 92))
    return cloth


def rainbow() -> Field:
    colours = [(206, 44, 44), (236, 130, 36), (244, 206, 52), (64, 160, 72), (48, 150, 196), (52, 78, 170), (120, 62, 150), (226, 92, 142)]
    cloth = plain(colours[0])
    for k, colour in enumerate(colours):
        cloth = np.where((np.floor(TURN * 8) == k)[..., None], np.array(colour, float), cloth)
    return cloth


def dots() -> Field:
    near = np.hypot((X * 5) % 1 - 0.5, (Y * 5) % 1 - 0.5)
    return over(plain((242, 196, 48)), (0.2 - near) / 0.03 + 0.5, (250, 246, 236))


CLOTHS = {
    "Black": plain((24, 24, 26)),
    "Navy": over(plain((34, 48, 92)), band(AWAY, 0.80, 0.85), (196, 200, 210)),
    "Maroon": over(plain((104, 26, 38)), band(AWAY, 0.82, 0.85), (196, 150, 70)),
    "Green": plain((34, 78, 56)),
    "Grey_Check": check((92, 92, 96), (44, 44, 48), (150, 60, 54)),
    "Blue_Check": check((92, 120, 164), (34, 54, 104), (226, 226, 220)),
    "Flowers": flowers(),
    "Rainbow": rainbow(),
    "Dots": dots(),
}


def main() -> None:
    TO.mkdir(parents=True, exist_ok=True)
    weave = 1 + 0.03 * np.sin(np.arange(SIDE) * 1.9)
    for name, cloth in CLOTHS.items():
        seen = cloth * weave[:, None, None] * weave[None, :, None]
        seen = over(seen, band(AWAY, 0.965, 0.985) * 0.35, (10, 10, 10))  # the seam of the hem
        Image.fromarray(np.clip(seen, 0, 255).astype(np.uint8)).save(TO / f"T_Umbrella_{name}.png", optimize=True)


if __name__ == "__main__":
    main()
