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
import glob
import json
import math
import os
import re
import xml.etree.ElementTree as ET
from pathlib import Path
from typing import Any

import dams as damlib
import numpy as np
import tifffile
from PIL import Image, ImageDraw
from scipy import ndimage

ROAD_WIDTH = {
    "trunk": 7.0,
    "primary": 7.0,
    "secondary": 6.5,
    "tertiary": 5.5,
    "unclassified": 4.5,
    "residential": 4.0,
    "living_street": 4.0,
    "road": 4.0,
    "service": 3.5,
    "track": 3.0,
    "path": 1.5,
    "steps": 1.5,
}
WATER_WIDTH = {"river": 14.0, "stream": 2.5, "canal": 4.0, "drain": 1.5}
METRES_LAT = 110574.0

# Settlements that OpenStreetMap has only as a point with a name, or spells unusually.
KNOWN_AS = {
    "pullukandam": {"name": "Pullukandam", "ml": "പുല്ലുകണ്ടം", "place": "hamlet"},
    "Pachady Junction": {"name": "Pachady", "ml": "പച്ചടി", "place": "hamlet"},
    "Kallarmuck": {"name": "Kallarmukku", "place": "hamlet"},
    "Eattithoppu": {"name": "Eettithoppu", "place": "hamlet"},
    "Karithode": {"name": "Karithodu", "place": "village"},
}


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


# Reservoirs drawn from OpenStreetMap where a dam holds them: Kallarkutty, Ponmudi, Idukki, Kallar, Erattayar.
RESERVOIRS = ("3788551", "45735681", "7907734", "617137995", "308306281")


def rings(parts):
    """Joins the pieces of a shoreline end to end into closed rings."""
    parts = [list(p) for p in parts]
    done = []
    while parts:
        r = parts.pop()
        while r[0] != r[-1]:
            for k, q in enumerate(parts):
                taken = k
                if q[0] == r[-1]:
                    r += q[1:]
                    break
                if q[-1] == r[-1]:
                    r += q[::-1][1:]
                    break
                if q[-1] == r[0]:
                    r = q + r[1:]
                    break
                if q[0] == r[0]:
                    r = q[::-1] + r[1:]
                    break
            else:
                break
            parts.pop(taken)
        if len(r) > 3:
            done.append(r)
    return done


def main():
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
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    S, W = a.south, a.west
    sx, sz = a.tiles_x * a.tile, a.tiles_z * a.tile
    mx = 111320.0 * math.cos(math.radians(a.middle or S + sz / 2 / METRES_LAT))

    def lon(x):
        return W + x / mx

    def lat(z):
        return S + z / METRES_LAT

    dem = dem_sampler(a.dem)

    def heights(x, z, order, sigma):
        zz, xx = np.meshgrid(z, x, indexing="ij")
        return ndimage.gaussian_filter(dem(lat(zz), lon(xx), order), sigma)

    xs = np.arange(-a.margin, sx + a.margin + 0.1, a.spacing)
    zs = np.arange(-a.margin, sz + a.margin + 0.1, a.spacing)
    h = heights(xs, zs, 3, 1.6)
    fx = np.linspace(-a.around, sx + a.around, a.far_res)
    fz = np.linspace(-a.around, sz + a.around, a.far_res)
    f = heights(fx, fz, 1, 0.7)
    lo, hi = float(math.floor(min(h.min(), f.min()) - 6)), float(math.ceil(max(h.max(), f.max()) + 6))
    squares = set()
    for part in (a.squares or f"0-{a.tiles_x - 1},0-{a.tiles_z - 1}").split():
        (x0, x1), (z0, z1) = [(int(r.split("-")[0]), int(r.split("-")[-1])) for r in part.split(",")]
        squares |= {(x, z) for x in range(x0, x1 + 1) for z in range(z0, z1 + 1)}
    lc = tifffile.imread(a.landcover)
    span = 3.0
    m = re.search(r"N(\d+)E(\d+)", a.landcover)
    clat, clon = (int(m[1]), int(m[2])) if m else (9, 75)

    def cover(lc, x, z):
        r = np.clip(((clat + span - lat(z)) / span * lc.shape[0]).astype(int), 0, lc.shape[0] - 1)
        c = np.clip(((lon(x) - clon) / span * lc.shape[1]).astype(int), 0, lc.shape[1] - 1)
        return lc[np.ix_(r, c)].astype(np.uint8)

    cx = np.arange(-a.margin + 5, sx + a.margin, 10)
    cz = np.arange(-a.margin + 5, sz + a.margin, 10)
    land = cover(lc, cx, cz)
    far_land = cover(lc, fx, fz)
    del lc  # over a gigabyte in memory
    nodes, ways, named, multi = {}, {}, {}, {}
    for file in sorted(glob.glob(a.osm_dir + "/*.osm")):  # overlapping extracts: by OSM id, each once
        for e in ET.parse(file).getroot():
            if e.tag == "node":
                nodes[e.get("id")] = (float(e.attrib["lat"]), float(e.attrib["lon"]))
                t = {k.get("k"): k.get("v") for k in e}
                if "name" in t:
                    named[e.get("id")] = t
            elif e.tag == "relation" and any(k.get("k") == "natural" and k.get("v") == "water" for k in e.findall("tag")):
                multi[e.get("id")] = [(m_.get("role"), m_.get("ref")) for m_ in e.findall("member") if m_.get("type") == "way"]
            elif e.tag == "way":
                ways[e.get("id")] = ({k.get("k"): k.get("v") for k in e.findall("tag")}, [k.get("ref") for k in e.findall("nd")])

    def xz(n):
        la_, lo_ = nodes[n]
        return [round((lo_ - W) * mx, 2), round((la_ - S) * METRES_LAT, 2)]

    # The reservoirs behind the dams, as the map draws them: narrow ones are lost in the land cover's ten metres, and all of them must reach
    # their walls.
    dams = []
    all_dams: list[dict[str, Any]] = damlib.DAMS
    for d in all_dams:
        if "way" in d and str(d["way"]) not in ways:
            continue
        pts = (
            [xz(r) for r in ways[str(d["way"])][1]]
            if "way" in d
            else [((damlib.LOCAL_WEST - W) * mx + x, (damlib.LOCAL_SOUTH - S) * METRES_LAT + z) for x, z in d["local"]]
        )
        if (int(pts[0][0] // a.tile), int(pts[0][1] // a.tile)) in squares:
            dams.append(damlib.Dam(d, pts))

    def measured(x, z):
        return dem(lat(np.asarray(z)), lon(np.asarray(x)), 1)

    lakes = Image.new("L", (len(cx), len(cz)))
    draw = ImageDraw.Draw(lakes)

    def cell(refs):
        return [((x + a.margin) / 10 - 0.5, (z + a.margin) / 10 - 0.5) for x, z in (xz(r) for r in refs if r in nodes)]

    for wanted in RESERVOIRS:
        if wanted in ways:
            draw.polygon(cell(ways[wanted][1]), fill=1)
        for role, fill in (("outer", 1), ("inner", 0)):
            for ring in rings([ways[r][1] for ro, r in multi.get(wanted, []) if ro == role and r in ways]):
                draw.polygon(cell(ring), fill=fill)
    lakes = np.asarray(lakes, bool)

    def at_cell(x, z):
        return lakes[
            np.clip(((np.asarray(z) + a.margin) / 10).astype(int), 0, len(cz) - 1),
            np.clip(((np.asarray(x) + a.margin) / 10).astype(int), 0, len(cx) - 1),
        ]

    dam_list = damlib.carve(dams, xs, zs, h, measured, at_cell)
    zz, xx = np.meshgrid(cz, cx, indexing="ij")
    hz, hx = np.meshgrid(zs, xs, indexing="ij")
    for dam, made in zip(dams, dam_list, strict=False):
        L, reach = dam.at[-1], 1800 if made["name"].split()[0] in ("Kallarkutty", "Kallar", "Erattayar") else 170
        mid = dam.point(np.array([L / 2]), np.array([-45.0]))
        level = made["lake"]
        cs, cd = dam.place(xx, zz)
        near = (
            lakes
            & (np.hypot(xx - mid[0], zz - mid[1]) < L / 2 + reach)
            & (measured(xx, zz) < level + 7)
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

    def save(v, name):
        (np.clip((v - lo) / (hi - lo), 0, 1) * 65535 + 0.5).astype("<u2").tofile(f"{a.out}/{name}")

    save(h, "heights_r16.raw")
    save(f, "far_r16.raw")
    land.tofile(f"{a.out}/landcover_u8.raw")
    far_land.tofile(f"{a.out}/far_u8.raw")
    M = a.margin

    def inside(p):
        return any((int((p[0] + ox) // a.tile), int((p[1] + oz) // a.tile)) in squares for ox in (-M, 0, M) for oz in (-M, 0, M))

    def english(t):
        return t.get("name:en") or t.get("name", "")

    roads, waters, buildings, places = [], [], [], []
    for i in sorted(ways, key=int):
        t, refs = ways[i]
        pts = [xz(r) for r in refs if r in nodes]
        if len(pts) < 2 or not any(inside(p) for p in pts):
            continue
        if t.get("highway") in ROAD_WIDTH or t.get("waterway") in WATER_WIDTH:
            road = "highway" in t
            part = []
            parts = []  # only the stretches in the world, with one point beyond
            for k, p in enumerate(pts):
                near = inside(p) or (k > 0 and inside(pts[k - 1])) or (k + 1 < len(pts) and inside(pts[k + 1]))
                if near:
                    part.append(p)
                elif part:
                    parts.append(part)
                    part = []
            if part:
                parts.append(part)
            for q in parts:
                if len(q) < 2:
                    continue
                flat = [v for p in q for v in p]
                name = english(t)
                if road:
                    roads.append(
                        {
                            "id": int(i),
                            "name": name,
                            "ref": t.get("ref", ""),
                            "cls": {"trunk": "primary", "living_street": "residential", "road": "unclassified"}.get(
                                t["highway"], t["highway"]
                            ),
                            "width": ROAD_WIDTH[t["highway"]],
                            "bridge": t.get("bridge", "no") != "no",
                            "surface": t.get("surface", ""),
                            "pts": flat,
                        }
                    )
                else:
                    waters.append({"id": int(i), "name": name, "cls": t["waterway"], "width": WATER_WIDTH[t["waterway"]], "pts": flat})
        elif "building" in t and len(pts) >= 4:
            kind = t["building"] if t["building"] != "yes" else t.get("amenity") or ("shop" if "shop" in t else "house")
            lv = re.match(r"\d+", t.get("building:levels", "1"))
            buildings.append(
                {"id": int(i), "name": english(t), "kind": kind, "levels": int(lv[0]) if lv else 1, "pts": [v for p in pts for v in p]}
            )
    for i in sorted(named, key=int):
        t = named[i]
        p = xz(i)
        if "highway" not in t:
            t = {**t, **KNOWN_AS.get(t.get("name", "").strip(), {})}
        if inside(p):
            places.append(
                {
                    "id": int(i),
                    "name": english(t),
                    "ml": (t.get("ml") or t.get("name:ml", "")).strip("\u200c \u200d") if t.get("place") else "",
                    "kind": t.get("place") or t.get("amenity") or t.get("shop") or t.get("highway") or t.get("tourism") or "poi",
                    "x": p[0],
                    "z": p[1],
                }
            )
    for d in dam_list:  # a place on the map and on signs, once
        places = [p for p in places if p["name"].lower() != d["name"].lower()]
        mid = d["pts"][len(d["pts"]) // 4 * 2 :][:2]
        places.append({"id": 0, "name": d["name"], "ml": d["ml"], "kind": "attraction", "x": mid[0], "z": mid[1]})
    meta = {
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
    Path(f"{a.out}/world.json").write_text(json.dumps(meta, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    km = sum(math.dist(r["pts"][k : k + 2], r["pts"][k + 2 : k + 4]) for r in roads for k in range(0, len(r["pts"]) - 2, 2)) / 1000
    print(
        f"{sx / 1000:.1f} x {sz / 1000:.1f} km, {lo:.0f}-{hi:.0f} m, grid {len(xs)} x {len(zs)}, {len(roads)} roads ({km:.0f} km), "
        f"{len(waters)} waterways, {len(buildings)} buildings, {len(places)} places"
    )


if __name__ == "__main__":
    main()
