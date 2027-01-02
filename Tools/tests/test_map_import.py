"""What the importer of the map works out: which height lies where, which stretch of a road counts, and where a dam stands."""

from types import SimpleNamespace

import build_world
import dams
import numpy as np
import osm_world
import pytest
import tifffile

SOUTH, WEST, METRES_LON = 10.0, 77.0, 109000.0


@pytest.fixture
def heights(tmp_path):
    """Two sheets, one north of the other, in which the height says where one is: 100 m to every degree north, 10 m to every degree east."""
    files = []
    for lat in (9, 10):
        n = 200
        rows = lat + 1 - (np.arange(n) + 0.5) / n  # from the north down
        cols = 77 + (np.arange(n) + 0.5) / n
        name = tmp_path / f"Copernicus_DSM_COG_10_N{lat:02}_00_E077_00_DEM.tif"
        tifffile.imwrite(name, (rows[:, None] * 100 + cols[None, :] * 10).astype(np.float32))
        files.append(str(name))
    return build_world.dem_sampler(files)


@pytest.mark.parametrize(("lat", "lon"), [(9.25, 77.5), (9.999, 77.2), (10.001, 77.2), (10.75, 77.9)])
def test_the_height_of_a_place_is_the_one_measured_there(heights, lat, lon):
    assert heights(np.array([[lat]]), np.array([[lon]]), 1)[0, 0] == pytest.approx(lat * 100 + lon * 10, abs=0.3)


def test_a_sheet_that_does_not_say_where_it_lies_is_refused():
    with pytest.raises(SystemExit):
        build_world.dem_sampler(["somewhere.tif"])


def way(**tags):
    """A road straight east through the first square, a point every 500 m, and what the importer takes of it."""
    nodes = {str(k): (SOUTH + 0.005, WEST + k * 500 / METRES_LON) for k in range(20)}
    kept = [], [], []
    osm_world.take_way(
        {"7": (tags, list(nodes))},
        "7",
        SOUTH,
        WEST,
        METRES_LON,
        nodes,
        160,
        SimpleNamespace(tile=2048),
        {(0, 0)},
        kept[2],
        kept[0],
        kept[1],
    )
    return kept


def test_only_the_stretch_of_a_road_in_the_world_is_taken_with_one_point_beyond():
    roads, waters, _ = way(highway="tertiary", name="MC Road")
    assert not waters
    assert len(roads) == 1
    assert roads[0]["pts"][0::2] == [0, 500, 1000, 1500, 2000, 2500]
    assert (roads[0]["width"], roads[0]["name"]) == (5.5, "MC Road")


def test_what_is_neither_road_water_nor_house_is_left_out():
    assert way(power="line") == ([], [], [])


def test_the_english_name_goes_first():
    assert osm_world.english({"name": "അടിമാലി", "name:en": "Adimali"}) == "Adimali"
    assert osm_world.english({"name": "Adimali"}) == "Adimali"
    assert osm_world.english({}) == ""


def wall(**more):
    """A wall 200 m long, straight north, with a bend in it; downstream is east, on its right."""
    return dams.Dam(
        {"name": "Wall", "ml": "", "kind": "gravity", "gates": 0, "gateWidth": 0, "gateHeight": 0, **more},
        [(500, 300), (500, 400), (500, 500)],
    )


def test_a_place_by_the_dam_and_its_measures_are_the_same_place():
    dam = wall()
    s, d = dam.place(np.array([530.0, 480.0]), np.array([350.0, 460.0]))
    assert s == pytest.approx([50, 160])
    assert d == pytest.approx([30, -20]), "east of it is downstream, the lake behind it"
    x, z = dam.point(s, d)
    assert x == pytest.approx([530, 480])
    assert z == pytest.approx([350, 460])


def test_the_valley_below_a_dam_is_cut_to_its_floor_and_the_lake_stays():
    xs = zs = np.arange(0.0, 1000, 10)
    # The satellite saw a soft bank: from the lake at 100 m down to the valley at 40 m, a hundred metres on.
    bank = np.interp(xs, [500, 600], [100.0, 40.0])
    h = np.repeat(bank[None, :], len(zs), 0)
    dam = wall(full=102.0, crest=104.0, toe=100)
    dam.turn()  # drawn the wrong way round on the map: it finds out by the water
    out = dams.carve([dam], xs, zs, h, lambda x, z: np.interp(x, [500, 600], [100.0, 40.0]), lambda x, z: x < 500)
    row = h[40]
    assert row[xs < 500] == pytest.approx(100), "the lake's side is as it was"
    assert row[(xs >= 500) & (xs <= 590)].max() < 45, "the wall stands over its valley"
    assert out[0]["lake"] == pytest.approx(100)
    assert out[0]["pts"][1] < out[0]["pts"][-1], "turned so that downstream is on its right"
