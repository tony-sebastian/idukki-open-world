#!/usr/bin/env python3
"""Build engine-neutral world data for one map region from open sources.

Inputs  (open data only - never Google Maps/Earth, see docs/WORLD_DATA.md):
  * Copernicus DEM GLO-30 tile (GeoTIFF, 1 arc-second)       -> elevation
  * OpenStreetMap extract (.osm XML) for the same bounding box -> roads, water, buildings, places
  * ESA WorldCover 10 m land cover tile (GeoTIFF, optional)    -> where forest, crops, settlements are
Outputs (in --out):
  * heightmap_r16.raw  unsigned 16-bit little-endian, RES x RES, row 0 = south edge
  * landcover_u8.raw   one byte per cell, LCRES x LCRES, row 0 = south edge, ESA WorldCover class codes
                       (10 tree cover, 20 shrub, 30 grass, 40 crop, 50 built-up, 60 bare, 80 water)
  * world.json         metadata + roads / waterways / buildings / places in local metres
Local coordinates: origin = south-west corner, +X = east, +Z = north, metres.
"""
import argparse, json, math, sys, xml.etree.ElementTree as ET
import numpy as np, tifffile
from scipy import ndimage

ROAD_WIDTH = {"primary": 7.0, "secondary": 6.5, "tertiary": 5.5, "unclassified": 4.5,
              "residential": 4.0, "service": 3.5, "track": 3.0, "path": 1.5, "steps": 1.5}
WATER_WIDTH = {"river": 14.0, "stream": 2.5, "canal": 4.0, "drain": 1.5}

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--dem", required=True); ap.add_argument("--osm", required=True, nargs="+", help="one or more .osm extracts covering the bbox"); ap.add_argument("--out", required=True)
    ap.add_argument("--bbox", required=True, help="south,west,north,east in degrees")
    ap.add_argument("--dem-origin", required=True, help="lat,lon of the DEM tile south-west corner, e.g. 9,77")
    ap.add_argument("--res", type=int, default=2049); ap.add_argument("--region", required=True)
    ap.add_argument("--landcover", help="ESA WorldCover GeoTIFF tile covering the bbox")
    ap.add_argument("--lc-origin", default="9,75", help="lat,lon of the land-cover tile south-west corner")
    ap.add_argument("--lc-span", type=float, default=3.0, help="land-cover tile size in degrees")
    ap.add_argument("--lc-res", type=int, default=1024)
    a = ap.parse_args()
    S, W, N, E = [float(v) for v in a.bbox.split(",")]
    tlat, tlon = [float(v) for v in a.dem_origin.split(",")]
    lat0 = (S + N) / 2
    mx = 111320.0 * math.cos(math.radians(lat0)); mz = 110574.0
    size_x, size_z = (E - W) * mx, (N - S) * mz

    dem = tifffile.imread(a.dem).astype(np.float64)          # row 0 = north edge of tile
    n_r, n_c = dem.shape
    zs = np.linspace(S, N, a.res); xs = np.linspace(W, E, a.res)
    rows = (tlat + 1 - zs) * n_r - 0.5; cols = (xs - tlon) * n_c - 0.5
    rr, cc = np.meshgrid(rows, cols, indexing="ij")
    h = ndimage.map_coordinates(dem, [rr, cc], order=3, mode="nearest")   # bicubic resample
    h = ndimage.gaussian_filter(h, sigma=1.2)                              # remove 30 m stair-steps
    h_min, h_max = float(math.floor(h.min() - 5)), float(math.ceil(h.max() + 5))
    q = np.clip((h - h_min) / (h_max - h_min), 0, 1)
    (q * 65535 + 0.5).astype("<u2").tofile(f"{a.out}/heightmap_r16.raw")

    lc_res = 0
    if a.landcover:
        lc = tifffile.imread(a.landcover); llat, llon = [float(v) for v in a.lc_origin.split(",")]; lc_res = a.lc_res
        lr = ((llat + a.lc_span - np.linspace(S, N, lc_res)) / a.lc_span * lc.shape[0]).astype(int).clip(0, lc.shape[0] - 1)
        lcn = ((np.linspace(W, E, lc_res) - llon) / a.lc_span * lc.shape[1]).astype(int).clip(0, lc.shape[1] - 1)
        lc[np.ix_(lr, lcn)].astype(np.uint8).tofile(f"{a.out}/landcover_u8.raw"); del lc

    roots = [ET.parse(f).getroot() for f in a.osm]
    nodes, all_ways, all_nodes, seen = {}, [], [], set()
    for root in roots:                                   # merge extracts, dropping duplicates by OSM id
        for n in root.findall("node"):
            if n.get("id") not in nodes: nodes[n.get("id")] = (float(n.get("lat")), float(n.get("lon"))); all_nodes.append(n)
        for w in root.findall("way"):
            if w.get("id") not in seen: seen.add(w.get("id")); all_ways.append(w)
    def xz(lat, lon): return [round((lon - W) * mx, 2), round((lat - S) * mz, 2)]
    def inside(p): return -50 <= p[0] <= size_x + 50 and -50 <= p[1] <= size_z + 50
    roads, waters, buildings, places = [], [], [], []
    for w in all_ways:
        t = {x.get("k"): x.get("v") for x in w.findall("tag")}
        pts = [xz(*nodes[nd.get("ref")]) for nd in w.findall("nd") if nd.get("ref") in nodes]
        if len(pts) < 2 or not any(inside(p) for p in pts): continue
        flat = [v for p in pts for v in p]
        if "highway" in t and t["highway"] in ROAD_WIDTH:
            roads.append({"id": int(w.get("id")), "name": t.get("name", ""), "cls": t["highway"], "width": ROAD_WIDTH[t["highway"]],
                          "bridge": t.get("bridge", "no") != "no", "surface": t.get("surface", ""), "pts": flat})
        elif t.get("waterway") in WATER_WIDTH:
            waters.append({"id": int(w.get("id")), "name": t.get("name", ""), "cls": t["waterway"], "width": WATER_WIDTH[t["waterway"]], "pts": flat})
        elif "building" in t and len(pts) >= 4:
            kind = t["building"] if t["building"] != "yes" else t.get("amenity", "house")
            buildings.append({"id": int(w.get("id")), "name": t.get("name", ""), "kind": kind, "levels": int(float(t.get("building:levels", "1"))), "pts": flat})
    for n in all_nodes:
        t = {x.get("k"): x.get("v") for x in n.findall("tag")}
        if "name" not in t: continue
        kind = t.get("place") or t.get("amenity") or t.get("shop") or t.get("highway") or t.get("tourism") or "poi"
        p = xz(float(n.get("lat")), float(n.get("lon")))
        if inside(p): places.append({"id": int(n.get("id")), "name": t["name"], "kind": kind, "x": p[0], "z": p[1]})
    meta = {"region": a.region, "bbox": {"south": S, "west": W, "north": N, "east": E}, "res": a.res,
            "sizeX": round(size_x, 2), "sizeZ": round(size_z, 2), "minHeight": h_min, "maxHeight": h_max, "landcoverRes": lc_res,
            "sources": ["Copernicus DEM GLO-30 (c) DLR e.V. 2010-2014 and (c) Airbus Defence and Space GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA",
                        "(c) OpenStreetMap contributors, ODbL 1.0", "(c) ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium, CC BY 4.0"],
            "roads": roads, "waterways": waters, "buildings": buildings, "places": places}
    json.dump(meta, open(f"{a.out}/world.json", "w"), ensure_ascii=False, separators=(",", ":"))
    km = sum(sum(math.dist(r["pts"][i:i+2], r["pts"][i+2:i+4]) for i in range(0, len(r["pts"]) - 2, 2)) for r in roads) / 1000
    print(f"{a.region}: {size_x:.0f} x {size_z:.0f} m, {h_min:.0f}-{h_max:.0f} m, {len(roads)} roads ({km:.1f} km), {len(waters)} waterways, {len(buildings)} buildings, {len(places)} places")

if __name__ == "__main__":
    sys.exit(main())
