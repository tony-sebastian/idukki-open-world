"""How far a garment reaches from the middle of a body, in every direction and at every height (go_round.py)."""

import math

import numpy as np
from numpy.typing import NDArray

ROUND = 72  # directions
LAYER = 0.01  # metres
Field = NDArray[np.float64]


def direction(x: Field | float, y: Field | float) -> NDArray[np.int64]:
    """In which of the directions round the middle a point lies."""
    return np.floor(np.arctan2(y, x) / math.tau * ROUND).astype(np.int64) % ROUND


def widest(points: Field, low: float, high: float, middle: float) -> Field:
    """How far a garment reaches in every direction at every height; nought where it is not."""
    layers = max(1, math.ceil((high - low) / LAYER))
    reach = np.zeros((layers, ROUND))
    here = points[(points[:, 2] >= low) & (points[:, 2] < high)]
    layer = np.minimum(((here[:, 2] - low) / LAYER).astype(int), layers - 1)
    turn = direction(here[:, 0], here[:, 1] - middle)
    np.maximum.at(reach, (layer, turn), np.hypot(here[:, 0], here[:, 1] - middle))
    wide = reach.copy()
    for side in range(-3, 4):  # cloth spans a hollow: it does not follow the body into it
        wide = np.maximum(wide, np.roll(reach, side, 1) * (1 - 0.012 * abs(side)))
    up = np.maximum(wide, np.vstack([wide[1:], wide[-1:]]))
    return np.maximum(up, np.vstack([wide[:1], wide[:-1]]))
