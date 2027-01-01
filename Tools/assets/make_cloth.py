"""The one picture of worn cloth: soft creases with the threads inside them, as a picture of bumps (Editor/Art/WornCloth.cs).

python3 -I Tools/assets/make_cloth.py      writes Game/Assets/_Project/Art/Environment/Cloth/T_Cloth_Normal.png; the same every time
"""

from pathlib import Path

import numpy as np
from numpy.typing import NDArray
from PIL import Image

SIDE = 1024
METRES = 0.6  # of cloth in one picture: WornCloth.Metres says the same
CREASE = 0.20  # the usual slope of a crease
THREAD = 0.07  # and of the threads
TO = Path(__file__).resolve().parents[2] / "Game/Assets/_Project/Art/Environment/Cloth/T_Cloth_Normal.png"

Field = NDArray[np.float64]


def noise(random: np.random.Generator, least: float, most: float, along: float = 1.0) -> Field:
    """Noise that repeats at the edges, with between `least` and `most` waves a side; `along` above 1 draws it out downwards."""
    fx, fy = np.meshgrid(np.fft.fftfreq(SIDE) * SIDE, np.fft.fftfreq(SIDE) * SIDE)
    waves = np.hypot(fx, fy * along)
    strength = np.exp(-((waves / most) ** 2)) * (1 - np.exp(-((waves / least) ** 2)))
    wild = np.fft.ifft2(np.fft.fft2(random.normal(size=(SIDE, SIDE))) * strength).real
    return wild / wild.std()


def slopes(height: Field, usual: float) -> tuple[Field, Field]:
    """How steep the cloth is across and down, made as steep as is usual."""
    across = np.roll(height, -1, 1) - np.roll(height, 1, 1)
    down = np.roll(height, -1, 0) - np.roll(height, 1, 0)
    scale = usual / np.hypot(across, down).std()
    return across * scale, down * scale


def main() -> None:
    random = np.random.default_rng(61)
    # A crease is a narrow ridge between two soft hollows: where a slow noise goes through nought.
    creases = np.exp(-np.abs(noise(random, 1.5, 4)) * 2.2) + 0.45 * np.exp(-np.abs(noise(random, 3, 9)) * 2.0)
    smooth = np.fft.fft2(creases * (0.6 + 0.4 * np.tanh(noise(random, 1, 3))))
    fx, fy = np.meshgrid(np.fft.fftfreq(SIDE) * SIDE, np.fft.fftfreq(SIDE) * SIDE)
    creases = np.fft.ifft2(smooth * np.exp(-((np.hypot(fx, fy) / 26) ** 2))).real  # no edge sharper than a finger's breadth
    threads = noise(random, 60, 260, 9) + noise(random, 60, 260, 9).T
    cx, cy = slopes(creases, CREASE)
    tx, ty = slopes(threads, THREAD)
    bumps = np.stack([-(cx + tx), cy + ty, np.ones((SIDE, SIDE))], axis=2)  # green points up the picture, as Unity reads it
    bumps /= np.linalg.norm(bumps, axis=2, keepdims=True)
    TO.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(((bumps * 0.5 + 0.5) * 255).round().astype(np.uint8)).save(TO)


if __name__ == "__main__":
    main()
