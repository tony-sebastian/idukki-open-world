"""What is read from the open map: roads, water, buildings and places."""

import glob
import re
import xml.etree.ElementTree as ET

import numpy as np
from PIL import Image, ImageDraw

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


def xz(S, W, mx, nodes, n):
    la_, lo_ = nodes[n]
    return [round((lo_ - W) * mx, 2), round((la_ - S) * METRES_LAT, 2)]


def inside(M, a, squares, p):
    return any((int((p[0] + ox) // a.tile), int((p[1] + oz) // a.tile)) in squares for ox in (-M, 0, M) for oz in (-M, 0, M))


def english(t):
    return t.get("name:en") or t.get("name", "")


def lake_cells(cx, cz, S, W, mx, nodes, a, ways, multi):
    lakes = Image.new("L", (len(cx), len(cz)))
    draw = ImageDraw.Draw(lakes)

    def cell(refs):
        return [((x + a.margin) / 10 - 0.5, (z + a.margin) / 10 - 0.5) for x, z in (xz(S, W, mx, nodes, r) for r in refs if r in nodes)]

    for wanted in RESERVOIRS:
        if wanted in ways:
            draw.polygon(cell(ways[wanted][1]), fill=1)
        for role, fill in (("outer", 1), ("inner", 0)):
            for ring in rings([ways[r][1] for ro, r in multi.get(wanted, []) if ro == role and r in ways]):
                draw.polygon(cell(ring), fill=fill)
    return np.asarray(lakes, bool)


def take_way(ways, i, S, W, mx, nodes, M, a, squares, buildings, roads, waters):
    t, refs = ways[i]
    pts = [xz(S, W, mx, nodes, r) for r in refs if r in nodes]
    if len(pts) < 2 or not any(inside(M, a, squares, p) for p in pts):
        return
    if t.get("highway") in ROAD_WIDTH or t.get("waterway") in WATER_WIDTH:
        road = "highway" in t
        part = []
        parts = []  # only the stretches in the world, with one point beyond
        for k, p in enumerate(pts):
            near = (
                inside(M, a, squares, p)
                or (k > 0 and inside(M, a, squares, pts[k - 1]))
                or (k + 1 < len(pts) and inside(M, a, squares, pts[k + 1]))
            )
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
                        "cls": {"trunk": "primary", "living_street": "residential", "road": "unclassified"}.get(t["highway"], t["highway"]),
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


def read_map(a):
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
    return multi, named, nodes, ways


def take_places(named, S, W, mx, nodes, M, a, squares, places, dam_list):
    for i in sorted(named, key=int):
        t = named[i]
        p = xz(S, W, mx, nodes, i)
        if "highway" not in t:
            t = {**t, **KNOWN_AS.get(t.get("name", "").strip(), {})}
        if inside(M, a, squares, p):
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
    return places
