#!/usr/bin/env python3
"""Mixes Builds/Previews/nature_plan.json (Idukki.Editor.Audio.NatureAssets.RenderNaturePlan) into a stereo file to listen to:
python3 Tools/audio/render_nature.py PLAN OUT.mp3 [minutes]        needs numpy, scipy and ffmpeg"""

import json
import os
import subprocess
import sys
from pathlib import Path

import numpy as np
from scipy.signal import butter, sosfilt

SR = 44100
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Game/Assets/_Project/Audio/Nature")
plan = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
seconds = float(sys.argv[3]) * 60 if len(sys.argv) > 3 else 720
n = int(seconds * SR)


def read(f):
    return np.frombuffer(
        subprocess.run(
            ["ffmpeg", "-loglevel", "error", "-i", os.path.join(ROOT, f), "-f", "f32le", "-ac", "1", "-ar", str(SR), "-"],
            capture_output=True,
            check=True,
        ).stdout,
        np.float32,
    )


out = np.zeros((n, 2), np.float32)
beds = np.array(plan["beds"], np.float32)
t = np.arange(n) / SR
at = np.arange(len(beds)) / 2
for i, name in enumerate(["AMB_Hills_Breeze.ogg", "AMB_Hills_Insects_A.ogg"]):
    out += (np.resize(read(name), n) * np.interp(t, at, beds[:, i]).astype(np.float32))[:, None]
for c in plan["calls"]:
    a = int(c["t"] * SR)
    if a >= n:
        break
    x = sosfilt(butter(2, min(c["cut"], 20000), fs=SR, output="sos"), read(f"Birds/{c['file']}.ogg")) * c["gain"]
    x = x[: n - a]
    p = (c["pan"] * 0.75 + 1) * np.pi / 4
    out[a : a + len(x), 0] += x * np.cos(p) * 1.2
    out[a : a + len(x), 1] += x * np.sin(p) * 1.2
    print(f"{int(c['t'] // 60)}:{c['t'] % 60:04.1f}  {c['name']}, {c['metres']:.0f} m")
print("peak", round(float(abs(out).max()), 2))
subprocess.run(
    ["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", "-b:a", "160k", sys.argv[2]],
    input=np.clip(out, -1, 1).tobytes(),
    check=True,
)
