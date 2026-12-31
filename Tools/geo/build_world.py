#!/usr/bin/env python3
"""Build the data of the whole playable world, which Unity imports in tiles, and of the far hills round it. Open data only
(docs/WORLD_DATA.md).

  python3 Tools/geo/build_world.py --osm-dir <folder of .osm extracts> --dem <Copernicus GLO-30 tiles...> --landcover <ESA WorldCover tile>
  \
      --out WorldData/idukki --tiles-x 8 --tiles-z 12 --tile 2048 --south 9.73 --west 77.024

Writes heights_r16.raw (unsigned 16 bit, one height every --spacing metres, row 0 = south), landcover_u8.raw (same grid at 10 m),
world.json (roads, waterways, buildings, places in metres from the south-west corner), and far_r16.raw / far_u8.raw: a coarser sheet
reaching
--around metres beyond on every side. Heights run from minHeight to maxHeight; the world reaches --margin metres past its edge so that tiles
at the rim have
ground under their margins too.
"""

import argparse
import json
import math
import os
import re
from functools import partial
from pathlib import Path
from typing import Any

import dams as damlib
import numpy as np
import tifffile
from osm_world import METRES_LAT, lake_cells, read_map, take_places, take_way, xz
from scipy import ndimage


def dem_sampler(files):
    tiles = {}
    for f in files:
        m = re.search(r"_N(\d+)_00_E(\d+)_00", f)
        if m is None:
            raise SystemExit(f"its name does not say where it lies: {f}")
        tiles[(int(m[1]), int(m[2]))] = tifffile.imread(f).astype(np.float32)
    n = next(iter(tiles.values())).shape[0]
    la = sorted({k[0] for k in tiles})
    lo = sorted({k[1] for k in tiles})
    sheet = np.vstack([np.hstack([tiles[(a, o)] for o in lo]) for a in reversed(la)])  # one sheet, north at the top

    def sample(lat, lon, order):
        return ndimage.map_coordinates(sheet, [(la[-1] + 1 - lat) * n - 0.5, (lon - lo[0]) * n - 0.5], order=order, mode="nearest")

    return sample


def arguments():
    ap = argparse.ArgumentParser()
    for k in ("--osm-dir", "--landcover", "--out"):
        ap.add_argument(k, required=True)
    ap.add_argument("--dem", nargs="+", required=True)
    ap.add_argument("--south", type=float, required=True)
    ap.add_argument("--west", type=float, required=True)
    ap.add_argument("--tiles-x", type=int, required=True)
    ap.add_argument("--tiles-z", type=int, required=True)
    ap.add_argument("--tile", type=float, default=2048)
    ap.add_argument("--margin", type=float, default=160)
    ap.add_argument("--spacing", type=float, default=10)
    ap.add_argument("--around", type=float, default=7000)
    ap.add_argument("--far-res", type=int, default=1025)
    ap.add_argument(
        "--middle",
        type=float,
        help="latitude whose length of a degree is used for the whole world; keeps places where they are when the world grows",
    )
    ap.add_argument("--squares", help="the squares that are built, 'x,z x-x,z-z ...'; default all")
    return ap.parse_args()


def lon(W, mx, x):
    return W + x / mx


def lat(S, z):
    return S + z / METRES_LAT


def heights(S, W, dem, mx, x, z, order, sigma):
    zz, xx = np.meshgrid(z, x, indexing="ij")
    return ndimage.gaussian_filter(dem(lat(S, zz), lon(W, mx, xx), order), sigma)


def cover(S, W, clat, clon, mx, span, lc, x, z):
    r = np.clip(((clat + span - lat(S, z)) / span * lc.shape[0]).astype(int), 0, lc.shape[0] - 1)
    c = np.clip(((lon(W, mx, x) - clon) / span * lc.shape[1]).astype(int), 0, lc.shape[1] - 1)
    return lc[np.ix_(r, c)].astype(np.uint8)


def all_heights(a, sx, sz, S, W, dem, mx):
    xs = np.arange(-a.margin, sx + a.margin + 0.1, a.spacing)
    zs = np.arange(-a.margin, sz + a.margin + 0.1, a.spacing)
    h = heights(S, W, dem, mx, xs, zs, 3, 1.6)
    fx = np.linspace(-a.around, sx + a.around, a.far_res)
    fz = np.linspace(-a.around, sz + a.around, a.far_res)
    f = heights(S, W, dem, mx, fx, fz, 1, 0.7)
    lo, hi = float(math.floor(min(h.min(), f.min()) - 6)), float(math.ceil(max(h.max(), f.max()) + 6))
    return f, fx, fz, h, hi, lo, xs, zs


def all_cover(a, sx, sz, S, W, mx, fx, fz):
    lc = tifffile.imread(a.landcover)
    span = 3.0
    m = re.search(r"N(\d+)E(\d+)", a.landcover)
    clat, clon = (int(m[1]), int(m[2])) if m else (9, 75)

    cx = np.arange(-a.margin + 5, sx + a.margin, 10)
    cz = np.arange(-a.margin + 5, sz + a.margin, 10)
    land = cover(S, W, clat, clon, mx, span, lc, cx, cz)
    far_land = cover(S, W, clat, clon, mx, span, lc, fx, fz)
    del lc  # over a gigabyte in memory
    return cx, cz, far_land, land


def describe(S, W, M, lo, hi, roads, waters, buildings, places, dam_list, a, xs, zs, cx, cz, squares):
    return {
        "region": os.path.basename(a.out),
        "south": S,
        "west": W,
        "tile": a.tile,
        "tilesX": a.tiles_x,
        "tilesZ": a.tiles_z,
        "margin": M,
        "spacing": a.spacing,
        "nx": len(xs),
        "nz": len(zs),
        "coverNx": len(cx),
        "coverNz": len(cz),
        "farRes": a.far_res,
        "around": a.around,
        "minHeight": lo,
        "maxHeight": hi,
        "sources": [
            "Copernicus DEM GLO-30 (c) DLR e.V. 2010-2014 and (c) Airbus Defence and Space GmbH 2014-2018, provided under COPERNICUS by "
            "the European Union and ESA",
            "(c) OpenStreetMap contributors, ODbL 1.0",
            "(c) ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium, "
            "CC BY 4.0",
        ],
        "roads": roads,
        "waterways": waters,
        "buildings": buildings,
        "places": places,
        "dams": dam_list,
        "squares": sorted(z * a.tiles_x + x for x, z in squares),
    }


def measured(S, W, dem, mx, x, z):
    return dem(lat(S, np.asarray(z)), lon(W, mx, np.asarray(x)), 1)


def dams_of_the_map(all_dams, squares, ways, S, W, mx, nodes, dams, a):
    for d in all_dams:
        if "way" in d and str(d["way"]) not in ways:
            continue
        pts = (
            [xz(S, W, mx, nodes, r) for r in ways[str(d["way"])][1]]
            if "way" in d
            else [((damlib.LOCAL_WEST - W) * mx + x, (damlib.LOCAL_SOUTH - S) * METRES_LAT + z) for x, z in d["local"]]
        )
        if (int(pts[0][0] // a.tile), int(pts[0][1] // a.tile)) in squares:
            dams.append(damlib.Dam(d, pts))


def clear_land_at_dams(dams, dam_list, xx, zz, land, hx, hz, h, lakes, S, W, dem, mx):
    for dam, made in zip(dams, dam_list, strict=False):
        L, reach = dam.at[-1], 1800 if made["name"].split()[0] in ("Kallarkutty", "Kallar", "Erattayar") else 170
        mid = dam.point(np.array([L / 2]), np.array([-45.0]))
        level = made["lake"]
        cs, cd = dam.place(xx, zz)
        near = (
            lakes
            & (np.hypot(xx - mid[0], zz - mid[1]) < L / 2 + reach)
            & (measured(S, W, dem, mx, xx, zz) < level + 7)
            & ~((cd > -4) & (cd < made["toe"] + 40) & (cs > -30) & (cs < L + 30))
        )
        land[near] = 80
        hs, hd = dam.place(hx, hz)
        corner = ndimage.binary_dilation(near, np.ones((2, 2), bool), origin=0)
        ground_ = np.zeros_like(h, bool)
        ground_[: corner.shape[0], : corner.shape[1]] = corner[: h.shape[0], : h.shape[1]]
        h[ground_ & ~((hd > 0) & (hd < made["toe"] + 40) & (hs > 0) & (hs < L))] = level
        below = (cd >= -4) & (cd < made["toe"] + 40) & (cs > -30) & (cs < L + 30)
        land[below & (land == 80)] = 60


def main():
    a = arguments()
    os.makedirs(a.out, exist_ok=True)
    S, W = a.south, a.west
    sx, sz = a.tiles_x * a.tile, a.tiles_z * a.tile
    mx = 111320.0 * math.cos(math.radians(a.middle or S + sz / 2 / METRES_LAT))

    dem = dem_sampler(a.dem)

    f, fx, fz, h, hi, lo, xs, zs = all_heights(a, sx, sz, S, W, dem, mx)
    squares = set()
    for part in (a.squares or f"0-{a.tiles_x - 1},0-{a.tiles_z - 1}").split():
        (x0, x1), (z0, z1) = [(int(r.split("-")[0]), int(r.split("-")[-1])) for r in part.split(",")]
        squares |= {(x, z) for x in range(x0, x1 + 1) for z in range(z0, z1 + 1)}
    cx, cz, far_land, land = all_cover(a, sx, sz, S, W, mx, fx, fz)
    multi, named, nodes, ways = read_map(a)

    # The reservoirs behind the dams, as the map draws them: narrow ones are lost in the land cover's ten metres, and all of them must reach
    # their walls.
    dams = []
    all_dams: list[dict[str, Any]] = damlib.DAMS
    dams_of_the_map(all_dams, squares, ways, S, W, mx, nodes, dams, a)

    lakes = lake_cells(cx, cz, S, W, mx, nodes, a, ways, multi)

    def at_cell(x, z):
        return lakes[
            np.clip(((np.asarray(z) + a.margin) / 10).astype(int), 0, len(cz) - 1),
            np.clip(((np.asarray(x) + a.margin) / 10).astype(int), 0, len(cx) - 1),
        ]

    dam_list = damlib.carve(dams, xs, zs, h, partial(measured, S, W, dem, mx), at_cell)
    zz, xx = np.meshgrid(cz, cx, indexing="ij")
    hz, hx = np.meshgrid(zs, xs, indexing="ij")
    clear_land_at_dams(dams, dam_list, xx, zz, land, hx, hz, h, lakes, S, W, dem, mx)

    def save(v, name):
        (np.clip((v - lo) / (hi - lo), 0, 1) * 65535 + 0.5).astype("<u2").tofile(f"{a.out}/{name}")

    save(h, "heights_r16.raw")
    save(f, "far_r16.raw")
    land.tofile(f"{a.out}/landcover_u8.raw")
    far_land.tofile(f"{a.out}/far_u8.raw")
    M = a.margin

    roads, waters, buildings, places = [], [], [], []
    for i in sorted(ways, key=int):
        take_way(ways, i, S, W, mx, nodes, M, a, squares, buildings, roads, waters)
    places = take_places(named, S, W, mx, nodes, M, a, squares, places, dam_list)
    meta = describe(S, W, M, lo, hi, roads, waters, buildings, places, dam_list, a, xs, zs, cx, cz, squares)
    Path(f"{a.out}/world.json").write_text(json.dumps(meta, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    km = sum(math.dist(r["pts"][k : k + 2], r["pts"][k + 2 : k + 4]) for r in roads for k in range(0, len(r["pts"]) - 2, 2)) / 1000
    print(
        f"{sx / 1000:.1f} x {sz / 1000:.1f} km, {lo:.0f}-{hi:.0f} m, grid {len(xs)} x {len(zs)}, {len(roads)} roads ({km:.0f} km), "
        f"{len(waters)} waterways, {len(buildings)} buildings, {len(places)} places"
    )


if __name__ == "__main__":
    main()
