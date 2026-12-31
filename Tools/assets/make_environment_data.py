#!/usr/bin/env python3
"""Derive lighting data and procedural environment textures.

  SkyInfo_<Name>.json   sun direction and colour, a 64x32 clamped radiance grid (for the ambient probe) and horizon colour,
                        in Unity axes for the Skybox/Panoramic lat-long mapping with rotation 0
  T_Canopy_Aerial_*     tileable forest-canopy-from-above albedo + normal, for distant hills
  T_Water_Ripples_Normal.png  tileable ripple normal map
Usage: make_environment_data.py <sky .hdr> <sky json out> <texture out dir>
"""

import json
import math
import sys
from pathlib import Path

import cv2
import numpy as np
from PIL import Image
from scipy import ndimage


def sky(hdr_path, out):
    read = cv2.imread(hdr_path, cv2.IMREAD_ANYDEPTH | cv2.IMREAD_COLOR)
    if read is None:
        raise SystemExit(f"not a picture: {hdr_path}")
    img = cv2.cvtColor(read, cv2.COLOR_BGR2RGB).astype(np.float64)
    h, w, _ = img.shape
    lum = img @ np.array([0.2126, 0.7152, 0.0722])
    blur = cv2.GaussianBlur(lum, (0, 0), w / 400)
    r, c = np.unravel_index(np.argmax(blur), blur.shape)

    def direction(row, col, hh, ww):
        u = (col + 0.5) / ww
        v = 1 - (row + 0.5) / hh
        lon = (0.5 - u) * 2 * math.pi
        th = (1 - v) * math.pi
        return [math.sin(th) * math.cos(lon), math.cos(th), math.sin(th) * math.sin(lon)]

    sun_dir = direction(r, c, h, w)
    yy, xx = np.ogrid[:h, :w]
    disc = (yy - r) ** 2 + ((xx - c) * math.sin((r + 0.5) / h * math.pi)) ** 2 < (w / 90) ** 2
    sun_rgb = img[disc].mean(axis=0)
    sun_rgb = sun_rgb / sun_rgb.max()
    clamp = np.percentile(lum, 99.0)
    nosun = img * np.minimum(1, clamp / np.maximum(lum, 1e-6))[..., None]  # sun handled by the directional light
    small = cv2.resize(nosun, (64, 32), interpolation=cv2.INTER_AREA)
    horizon = nosun[int(h * 0.47) : int(h * 0.50)].mean(axis=(0, 1))
    zenith = nosun[: h // 8].mean(axis=(0, 1))
    Path(out).write_text(
        json.dumps(
            {
                "sunDirection": sun_dir,
                "sunColor": sun_rgb.tolist(),
                "gridWidth": 64,
                "gridHeight": 32,
                "radiance": [round(float(v), 4) for v in small.reshape(-1)],
                "horizonColor": horizon.tolist(),
                "zenithColor": zenith.tolist(),
            }
        ),
        encoding="utf-8",
    )
    print(f"sky: sun elevation {math.degrees(math.asin(sun_dir[1])):.1f} deg, horizon {np.round(horizon, 2)}")


def normal_from_height(hgt, strength):
    dx = np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)
    dy = np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)
    n = np.dstack([-dx * strength, dy * strength, np.ones_like(hgt)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8), "RGB")


def canopy(out, n=1024, crowns=260, seed=4):
    rnd = np.random.default_rng(seed)
    hgt = np.zeros((n, n))
    col = np.zeros((n, n, 3))
    yy, xx = np.mgrid[:n, :n]
    base = np.array([[36, 66, 26], [48, 84, 30], [30, 58, 24], [58, 92, 36], [40, 74, 34]], float)
    for _ in range(crowns):
        cx, cy, r = rnd.uniform(0, n), rnd.uniform(0, n), rnd.uniform(n * 0.035, n * 0.075)
        c = base[rnd.integers(len(base))] * rnd.uniform(0.8, 1.15)
        dx = np.minimum(np.abs(xx - cx), n - np.abs(xx - cx))
        dy = np.minimum(np.abs(yy - cy), n - np.abs(yy - cy))  # wrap so it tiles
        d = np.sqrt(dx * dx + dy * dy) / r
        dome = np.sqrt(np.clip(1 - d * d, 0, 1)) * r / (n * 0.075) * rnd.uniform(0.7, 1.0)
        m = dome > hgt
        hgt[m] = dome[m]
        col[m] = c
    hgt += ndimage.gaussian_filter(rnd.normal(0, 1, (n, n)), 2.5, mode="wrap") * 0.12  # leaf clumps
    shade = 0.45 + 0.75 * np.clip(hgt, 0, 1)
    gaps = hgt < 0.08
    col[gaps] = [16, 30, 14]
    Image.fromarray(np.clip(col * shade[..., None], 0, 255).astype(np.uint8), "RGB").resize((512, 512), Image.Resampling.LANCZOS).save(
        out + "/T_Canopy_Aerial_Albedo.png"
    )
    normal_from_height(ndimage.gaussian_filter(hgt, 1.0, mode="wrap"), 22).resize((512, 512), Image.Resampling.LANCZOS).save(
        out + "/T_Canopy_Aerial_Normal.png"
    )


def ripples(out, n=512, seed=8):
    rnd = np.random.default_rng(seed)
    hgt = np.zeros((n, n))
    for s, a in ((14, 1.0), (6, 0.5), (2.5, 0.25)):
        hgt += ndimage.gaussian_filter(rnd.normal(0, 1, (n, n)), (s * 0.55, s * 1.6), mode="wrap") * a * s
    normal_from_height(hgt / np.abs(hgt).max(), 6).save(out + "/T_Water_Ripples_Normal.png")


if __name__ == "__main__":
    sky(sys.argv[1], sys.argv[2])
    canopy(sys.argv[3])
    ripples(sys.argv[3])
    print("environment textures written")
