#!/usr/bin/env python3
"""Download CC0 textures and HDRIs from Poly Haven into the Unity project in the layout docs/standards/ART.md asks for.

For each texture id this writes  T_<Name>_Albedo.jpg, T_<Name>_Normal.jpg (OpenGL convention, as Unity expects) and
T_<Name>_Mask.png (R metallic, G occlusion, B height, A smoothness) into
Game/Assets/_Project/Art/ThirdParty/PolyHaven/<Name>/.  Usage: fetch_polyhaven.py --manifest Tools/assets/polyhaven.json
"""

import argparse
import io
import json
import os
import sys
import urllib.request
from pathlib import Path

import numpy as np
from PIL import Image

API = "https://api.polyhaven.com/files/"
UA = {"User-Agent": "idukki-open-world asset fetcher"}


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
        return r.read()


def pick(files, names, res):
    for n in names:
        if n in files and res in files[n]:
            f = files[n][res]
            return f.get("jpg", f.get("png"))["url"]
    return None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--manifest", required=True)
    ap.add_argument("--out", default="Game/Assets/_Project/Art/ThirdParty/PolyHaven")
    a = ap.parse_args()
    m = json.loads(Path(a.manifest).read_text(encoding="utf-8"))
    for t in m["textures"]:
        res = t.get("res", m["defaultRes"])
        name = t["name"]
        d = os.path.join(a.out, name)
        os.makedirs(d, exist_ok=True)
        if os.path.exists(os.path.join(d, f"T_{name}_Mask.png")):
            continue
        files = json.loads(get(API + t["id"]))
        Path(os.path.join(d, f"T_{name}_Albedo.jpg")).write_bytes(get(pick(files, ["Diffuse", "diff"], res)))
        Path(os.path.join(d, f"T_{name}_Normal.jpg")).write_bytes(get(pick(files, ["nor_gl"], res)))
        arm = np.asarray(Image.open(io.BytesIO(get(pick(files, ["arm"], res)))).convert("RGB"))  # R=AO G=rough B=metal
        disp_url = pick(files, ["Displacement", "disp"], res)
        disp = (
            np.asarray(Image.open(io.BytesIO(get(disp_url))).convert("L").resize(arm.shape[1::-1]))
            if disp_url
            else np.full(arm.shape[:2], 128, np.uint8)
        )
        mask = np.dstack([arm[..., 2], arm[..., 0], disp, 255 - arm[..., 1]]).astype(np.uint8)
        Image.fromarray(mask, "RGBA").save(os.path.join(d, f"T_{name}_Mask.png"))
        print("texture", t["id"], "->", name, res)
    for h in m["hdris"]:
        d = os.path.join(a.out, "Sky")
        os.makedirs(d, exist_ok=True)
        p = os.path.join(d, f"HDR_{h['name']}.hdr")
        if os.path.exists(p):
            continue
        files = json.loads(get(API + h["id"]))
        Path(p).write_bytes(get(files["hdri"][h["res"]]["hdr"]["url"]))
        print("hdri", h["id"], h["res"])


if __name__ == "__main__":
    sys.exit(main())
