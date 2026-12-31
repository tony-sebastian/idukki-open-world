#!/usr/bin/env python3
"""Cuts the breeze and cricket loops from freesound.org recordings (docs/ATTRIBUTION.md), given as RAW/<sound id>.wav, 48 kHz mono:
  python3 Tools/audio/make_nature_beds.py RAW
Everything thin and shrill is taken off, slow swells are levelled (the game makes its own), and the end is faded into the start."""

import os
import subprocess
import sys

import numpy as np
import soundfile as sf
from scipy.ndimage import uniform_filter1d
from scipy.signal import butter, sosfiltfilt

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Game/Assets/_Project/Audio/Nature")
for name, source, a, b, low, high in [
    ("Breeze", "167434", 2, 60, 120, 7000),
    ("Insects_A", "244253", 3, 47, 1500, 5500),
    ("Insects_B", "476887", 2, 46, 1500, 5500),
]:
    x, r = sf.read(f"{sys.argv[1]}/{source}.wav")
    x = sosfiltfilt(butter(2, [low, high], "band", fs=r, output="sos"), x[a * r : b * r])
    e = np.sqrt(uniform_filter1d(x**2, 4 * r) + 1e-12)
    x = x / e
    f = 3 * r
    w = np.sqrt(np.linspace(0, 1, f))
    y = x[:-f].copy()
    y[:f] = x[:f] * w + x[-f:] * w[::-1]
    y *= 0.125 / np.sqrt((y**2).mean())
    y = 0.8 * np.tanh(y / 0.8)
    subprocess.run(
        [
            "ffmpeg",
            "-y",
            "-loglevel",
            "error",
            "-f",
            "f32le",
            "-ar",
            str(r),
            "-ac",
            "1",
            "-i",
            "-",
            "-c:a",
            "libvorbis",
            "-q:a",
            "5",
            f"{OUT}/AMB_Hills_{name}.ogg",
        ],
        input=y.astype(np.float32).tobytes(),
        check=True,
    )
    print(name, round(len(y) / r, 1), "s peak", round(abs(y).max(), 2))
