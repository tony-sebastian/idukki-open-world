#!/usr/bin/env python3
"""Cuts the weather sounds from freesound.org recordings (docs/ATTRIBUTION.md), given as RAW/<sound id>.src:
  python3 Tools/audio/make_weather.py RAW [output folder, default the game's Audio folder]
Rain is three seamless loops (light on leaves, heavy, on a tin roof); thunder is single rolls, each cut out from its start to where it has
died away; the mud under
the tyres is the gravel loop with its hiss taken off and a boiling mud pool for the squelch. The siren of the police jeep is three wails,
cut where the third is at the same place in its swing as the first."""

import os
import subprocess
import sys

import numpy as np
from scipy.ndimage import uniform_filter1d
from scipy.signal import butter, find_peaks, sosfiltfilt

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_water_beds import R, load, steadiest

HERE = os.path.dirname(os.path.abspath(__file__))
RAIN = [("Light", "584272", 24, 150, 13000, 0.085), ("Heavy", "870824", 24, 90, 12000, 0.125), ("Roof", "771981", 22, 90, 12000, 0.125)]
THUNDER = [("717890", 3), ("361401", 3), ("238743", 1)]


def band(x, low, high):
    return sosfiltfilt(butter(2, [low, high], "band", fs=R, output="sos"), x)


def loop(x, fade=2 * R):
    w = np.sqrt(np.linspace(0, 1, fade))
    y = x[:-fade].copy()
    y[:fade] = x[:fade] * w + x[-fade:] * w[::-1]
    return y


def write(path, y, args):
    subprocess.run(
        ["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(R), "-ac", "1", "-i", "-", *args, path],
        input=y.astype(np.float32).tobytes(),
        check=True,
    )


def rain(raw, out):
    for name, source, seconds, low, high, level in RAIN:
        x = load(raw, source)
        at, _ = steadiest(x, seconds + 2)
        x = band(x[int(at * R) : int((at + seconds + 2) * R)], low, high)
        x /= np.sqrt(uniform_filter1d(x**2, 2 * R) + 1e-12)
        y = loop(x)
        y *= level / np.sqrt((y**2).mean())
        y = 0.8 * np.tanh(y / 0.8)
        write(f"{out}/Nature/AMB_Rain_{name}.ogg", y, ["-c:a", "libvorbis", "-q:a", "5"])
        print("rain", name, "from", source, "at", at, "peak", round(abs(y).max(), 2))


def thunder(raw, out):
    n = 0
    for source, many in THUNDER:
        x = band(load(raw, source), 28, 7000)
        level = np.sqrt(uniform_filter1d(x**2, R // 2) + 1e-12)
        quiet = np.percentile(level, 30)
        peaks, _ = find_peaks(level, distance=10 * R)
        for p in sorted(peaks, key=lambda i: -level[i])[:many]:
            a = p
            while a > max(0, p - 5 * R) and level[a] > max(quiet * 1.6, level[p] * 0.08):
                a -= 480
            b = p
            while b < min(len(x) - 1, p + 13 * R) and level[b] > max(quiet * 1.3, level[p] * 0.03):
                b += 480
            if b - a < 3 * R:
                continue
            y = x[a:b].copy()
            f, g = R // 8, min(3 * R, len(y) // 2)
            y[:f] *= np.linspace(0, 1, f)
            y[-g:] *= np.linspace(1, 0, g) ** 1.5
            y *= 0.85 / abs(y).max()
            n += 1
            write(f"{out}/Effects/SFX_Thunder_{n:02d}.wav", y, ["-c:a", "pcm_s16le"])
            print(
                "thunder",
                n,
                "from",
                source,
                "at",
                round(a / R, 1),
                round(len(y) / R, 1),
                "s, over the hiss",
                round(20 * np.log10(level[p] / quiet)),
                "dB",
            )


def mud_under_tyres(raw, out):
    gravel = (
        load_wav(HERE + "/../../Game/Assets/_Project/Audio/Vehicles/SFX_Tyres_Gravel.wav")
        if os.path.exists(HERE + "/../../Game")
        else load_wav("/home/claude/idukki-open-world/Game/Assets/_Project/Audio/Vehicles/SFX_Tyres_Gravel.wav")
    )
    mud = band(load(raw, "783118"), 120, 5000)
    m = min(len(gravel), len(mud) - R)
    mud = loop(mud[: m + R // 2], R // 2)[:m]
    soft = band(np.concatenate([gravel, gravel])[: m + R // 2], 60, 900)
    soft = loop(soft, R // 2)[:m]
    y = soft / np.sqrt((soft**2).mean()) * 0.075 + mud / np.sqrt((mud**2).mean()) * 0.10
    y *= 0.125 / np.sqrt((y**2).mean())
    y = 0.8 * np.tanh(y / 0.8)
    write(f"{out}/Vehicles/SFX_Tyres_Mud.wav", y, ["-c:a", "pcm_s16le"])
    print("mud", round(len(y) / R, 1), "s")


def main():
    raw = sys.argv[1]
    out = sys.argv[2] if len(sys.argv) > 2 else HERE + "/../../Game/Assets/_Project/Audio"
    rain(raw, out)
    thunder(raw, out)
    mud_under_tyres(raw, out)


def siren(raw, out):
    x = band(load(raw, "157867"), 300, 9000)
    a, n = 6 * R, R // 2
    piece = x[a : a + n]
    best = max(
        range(a + 13 * R, a + 17 * R, 24),
        key=lambda i: float(np.dot(piece[::4], x[i : i + n : 4]) / np.sqrt((x[i : i + n : 4] ** 2).sum() + 1e-9)),
    )
    y = loop(x[a : best + R // 20], R // 20)
    y *= 0.16 / np.sqrt((y**2).mean())
    y = 0.85 * np.tanh(y / 0.85)
    write(f"{out}/Vehicles/SFX_Siren_Wail.wav", y, ["-c:a", "pcm_s16le"])
    print("siren", round(len(y) / R, 2), "s")


def load_wav(path):
    return np.frombuffer(
        subprocess.run(
            ["ffmpeg", "-loglevel", "error", "-i", path, "-f", "f32le", "-ac", "1", "-ar", str(R), "-"], capture_output=True, check=True
        ).stdout,
        np.float32,
    ).astype(float)


if __name__ == "__main__":
    if "siren" not in sys.argv:
        main()
    siren(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else HERE + "/../../Game/Assets/_Project/Audio")
