"""Cloth: the picture of its creases, and the measure of what lies under it."""

import make_cloth
import numpy as np
from PIL import Image
from reach import LAYER, widest


def tube(radius, low, high):
    turns, heights = np.meshgrid(np.linspace(0, 2 * np.pi, 400), np.arange(low, high, 0.002))
    return np.stack([radius * np.cos(turns), radius * np.sin(turns), heights], axis=-1).reshape(-1, 3)


def test_a_tube_reaches_as_far_as_it_is_wide_all_the_way_round():
    reach = widest(tube(0.2, 0.0, 0.3), 0.0, 0.3, 0.0)
    assert np.allclose(reach, 0.2, atol=1e-6)


def test_cloth_spans_a_hollow_and_does_not_follow_the_body_into_it():
    points = tube(0.2, 0.0, 0.3)
    hollow = np.abs(np.arctan2(points[:, 1], points[:, 0])) < np.radians(8)
    points[hollow, :2] *= 0.5
    assert widest(points, 0.0, 0.3, 0.0).min() > 0.18


def test_where_nothing_lies_under_it_nothing_is_asked():
    reach = widest(tube(0.2, 0.0, 0.1), 0.0, 0.3, 0.0)
    assert reach[round(0.1 / LAYER) + 1 :].max() == 0


def test_the_picture_of_creases_has_no_edge_and_leans_nowhere():
    bumps = np.asarray(Image.open(make_cloth.TO)).astype(float) / 127.5 - 1
    steps = np.abs(np.diff(bumps, axis=1)).mean()
    assert np.abs(bumps[:, 0] - bumps[:, -1]).mean() < 1.5 * steps, "left and right meet"
    assert np.abs(bumps[0] - bumps[-1]).mean() < 1.5 * np.abs(np.diff(bumps, axis=0)).mean(), "top and bottom meet"
    assert np.abs(bumps[..., :2].mean(axis=(0, 1))).max() < 0.02, "a flat cloth stays flat on the whole"
    assert bumps[..., 2].min() > 0.3, "no crease so steep that the light turns round on it"
