"""The one picture of dirt for all walls and roofs (shader OpenWorld/Weathered).

Clouds (red), streaks of rain that ran down (green), fine specks (blue).

python3 -I Tools/assets/make_grime.py      writes Game/Assets/_Project/Art/Environment/Grime/T_Grime_Mask.png; the same every time
"""

from pathlib import Path

import numpy as np
from numpy.typing import NDArray
from PIL import Image

SIDE = 512
TO = Path(__file__).resolve().parents[2] / "Game/Assets/_Project/Art/Environment/Grime/T_Grime_Mask.png"


def noise(random: np.random.Generator, across: float, down: float, steepness: float) -> NDArray[np.float64]:
    """Noise that repeats at the edges, from its spectrum: `across` and `down` are waves a side, above which it fades."""
    fx, fy = np.meshgrid(np.fft.fftfreq(SIDE) * SIDE, np.fft.fftfreq(SIDE) * SIDE)
    strength = (1 + (fx / across) ** 2 + (fy / down) ** 2) ** (-steepness / 2)
    strength[0, 0] = 0
    wild = np.fft.ifft2(np.fft.fft2(random.normal(size=(SIDE, SIDE))) * strength).real
    rank = wild.ravel().argsort().argsort().reshape(SIDE, SIDE)
    return rank / (SIDE * SIDE - 1.0)  # every value as often as any other: the shader's thresholds are shares of the wall


def main() -> None:
    random = np.random.default_rng(27)
    clouds = noise(random, 3, 3, 2.3)
    streaks = 0.75 * noise(random, 40, 1.2, 2.2) + 0.25 * noise(random, 9, 1, 2.4)
    specks = noise(random, 90, 90, 1.4)
    picture = np.stack([clouds, streaks, specks], axis=2)
    TO.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray((picture * 255).astype(np.uint8)).save(TO)


if __name__ == "__main__":
    main()
