"""Where the water of the map runs, and the lines drawn on it."""

import numpy as np
import osm_world
import pytest
import small_map
import small_map_water


def test_a_place_and_its_cell_are_the_same_place():
    for i in (0, small_map.N + 3, 12345):
        assert small_map.cell(small_map.place(i)) == i


def test_a_smoothed_road_keeps_its_ends_and_its_step():
    road = small_map.smooth([(0, 0), (100, 0), (100, 100)], step=5.0)
    assert road[0] == pytest.approx((0, 0))
    assert np.linalg.norm(road[-1] - (100, 100)) <= 5.0
    step = np.linalg.norm(np.diff(road, axis=0), axis=1)
    assert step.max() <= 5.01
    turn = np.degrees(np.abs(np.diff(np.unwrap(np.arctan2(*np.diff(road, axis=0).T[::-1])))))
    assert turn.max() < 30  # the right angle has become a bend: never a third of it at one point


def valley(n=24):
    """A valley that falls towards the first row, with a hollow in its floor."""
    z, x = np.mgrid[0:n, 0:n].astype(float)
    h = 2 * np.abs(x - n // 2) + z
    h[10, n // 2] -= 5
    return h


def test_all_water_leaves_the_map_and_none_is_lost():
    h = valley()
    _filled, to, area = small_map_water.drain(h)
    assert area.ravel()[to < 0].sum() == h.size
    assert area[0, 12] == area.max()  # it leaves by the mouth of the valley


def test_water_never_runs_uphill_once_hollows_are_filled():
    filled, to, _area = small_map_water.drain(valley())
    down = to >= 0
    assert (filled.ravel()[down] >= filled.ravel()[to[down]]).all()
    assert (filled >= valley()).all()


def test_the_pieces_of_a_shore_are_joined_into_one_ring_whichever_way_they_run():
    (ring,) = osm_world.rings([["a", "b", "c"], ["e", "d", "c"], ["e", "f", "a"]])
    assert ring[0] == ring[-1]
    assert set(ring) == set("abcdef")
    assert len(ring) == 7


def test_a_shore_that_does_not_close_does_not_hang_the_import():
    osm_world.rings([["a", "b", "c"], ["x", "y", "z", "w"]])
