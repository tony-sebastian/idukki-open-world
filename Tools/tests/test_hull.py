"""The tightest band round a body: clothes are measured from it."""

import hull
import numpy as np
import pytest


def cylinder(radius=0.15, low=0.4, high=1.1, count=6000):
    r = np.random.default_rng(1)
    a = r.uniform(0, 2 * np.pi, count)
    return np.stack([radius * np.cos(a), radius * np.sin(a), r.uniform(low, high, count)], 1)


@pytest.mark.parametrize("outline", [hull.outline, hull.convex])
def test_an_outline_bridges_a_hollow(outline):
    square = np.array([(0, 0), (1, 0), (1, 1), (0, 1), (0.5, 0.1), (0.5, 0.5)], float)
    assert {tuple(p) for p in outline(square)} == {(0, 0), (1, 0), (1, 1), (0, 1)}


def test_points_on_top_of_one_another_change_nothing():
    square = np.array([(0, 0), (1, 0), (1, 1), (0, 1)], float)
    assert len(hull.convex(np.r_[square, square, square + 1e-7])) == 4


def test_rays_reach_the_outline():
    square = np.array([(-1, -2), (1, -2), (1, 2), (-1, 2)], float)
    reach = hull.rays(square, np.zeros(2), np.radians([0, 90, 180, 45]))
    assert reach == pytest.approx([1, 2, 1, np.sqrt(2)])


def test_rays_from_a_point_beside_the_middle():
    square = np.array([(-1, -1), (1, -1), (1, 1), (-1, 1)], float)
    assert hull.rays(square, np.array([0.5, 0.0]), np.radians([0, 180])) == pytest.approx([0.5, 1.5])


def test_a_shirt_on_a_round_man_stands_off_him_evenly():
    band = hull.Bands(cylinder(), 0.45, 1.05)
    shirt = cylinder(radius=0.158, low=0.5, high=1.0, count=500)
    off, way = band.off(shirt)
    assert off == pytest.approx(np.full(500, 0.008), abs=0.0006)
    assert (way * shirt[:, :2]).sum(1) == pytest.approx(np.full(500, 0.158), abs=0.001)  # out is straight away from him


def test_what_lies_inside_the_band_is_below_nothing():
    off, _ = hull.Bands(cylinder(), 0.45, 1.05).off(cylinder(radius=0.14, low=0.5, high=1.0, count=50))
    assert (off < 0).all()


def test_hands_beside_him_are_not_his_hips():
    points = np.array([(0.10, 0, 1.0), (0.22, 0, 1.0), (0.10, 0, 0.8), (0.12, 0, 0.6), (0.30, 0, 0.6)])
    assert hull.trunk(points)[:, 0].tolist() == [0.10, 0.12]
