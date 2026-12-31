"""How a face moves while a line is spoken: a recording in, 52 face weights for every picture out. Works without a graphics card.

Run:  python3 Tools/audio/face_from_voice.py <line.wav> <line.json> [--model /tmp/a2f] [--fps 30]
      <line.wav> mono, 16,000 samples a second (ffmpeg -i in.wav -ac 1 -ar 16000 line.wav)
Needs numpy, scipy, onnxruntime. The model (NVIDIA Audio2Face-3D v2.3 "Mark", NVIDIA Open Model License, 320 MB) is fetched on the first run
and never committed.

NVIDIA's own SDK (external/NVIDIA_Audio2Face-3D-SDK) needs a CUDA card. The model itself is an ONNX file, so this runs it on the processor
and does what the SDK does round it: half a second of sound
round every picture, a neutral mood, the skin's points from 272 shapes, and those explained by the 52 usual face shapes (ARKit names). It
also writes the seven mouth shapes of our own heads.
Measured on two cores: 6.7 s for 7.1 s of speech. State: a trial (2026-12-29). Nothing in the game reads the result yet, because nobody has
a voice yet.
"""

import argparse
import json
import os
import urllib.request
import wave
from pathlib import Path

import numpy as np

SOURCE = "https://huggingface.co/nvidia/Audio2Face-3D-v2.3-Mark/resolve/main/"
FILES = ("network.onnx", "model_data.npz", "bs_skin.npz", "implicit_emo_db.npz")
LOUD, STRENGTH, HALF, LENGTH = 1.3, 1.55, 4160, 8320  # as the model's own model_config.json: input 1.3, skin 1.1 x lower face 1.4


def ours(w):
    """The mouth shapes of Tools/blender (MakeHuman units) from the 52: jaw, lips apart, round, pushed out, wide, pressed, brows."""

    def g(*names):
        return np.mean([w[n] for n in names], 0)

    return {
        "Open": g("jawOpen") - 0.75 * g("mouthClose"),
        "Part": 0.7 * g("mouthLowerDownLeft", "mouthLowerDownRight") + 0.7 * g("mouthUpperUpLeft", "mouthUpperUpRight"),
        "Round": g("mouthPucker"),
        "Push": g("mouthFunnel"),
        "Wide": g("mouthStretchLeft", "mouthStretchRight") + 0.6 * g("mouthDimpleLeft", "mouthDimpleRight"),
        "Press": g("mouthPressLeft", "mouthPressRight") + 0.6 * g("mouthRollLower", "mouthRollUpper"),
        "Brow": 1.3 * g("browOuterUpLeft", "browOuterUpRight", "browInnerUp"),
    }


def main():
    import onnxruntime
    from scipy.optimize import nnls

    p = argparse.ArgumentParser()
    p.add_argument("sound")
    p.add_argument("out")
    p.add_argument("--model", default="/tmp/a2f")
    p.add_argument("--fps", type=int, default=30)
    a = p.parse_args()
    os.makedirs(a.model, exist_ok=True)

    def at(f):
        return os.path.join(a.model, f)

    for f in FILES:
        if not os.path.exists(at(f)):
            urllib.request.urlretrieve(SOURCE + f, at(f) + ".part")
            os.replace(at(f) + ".part", at(f))
    with wave.open(a.sound) as w:
        if (w.getframerate(), w.getnchannels(), w.getsampwidth()) != (16000, 1, 2):
            raise SystemExit("the sound must be mono, 16 bit, 16,000 samples a second")
        sound = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32) / 32768 * LOUD
    count = int(len(sound) / 16000 * a.fps)
    padded = np.pad(sound, (HALF, LENGTH))
    moods = np.load(at("implicit_emo_db.npz"))
    names = [n.decode() for n in moods["emo_spec_names"]]
    mood = np.zeros((1, 1, 26), np.float32)
    mood[0, 0, :16] = moods["emo_db"][moods["emo_spec_start"][names.index("g2a_neutral")] + 33]
    net = onnxruntime.InferenceSession(at("network.onnx"), providers=["CPUExecutionProvider"])
    result = []
    for first in range(0, count, 32):
        starts = [int(f * 16000 / a.fps) for f in range(first, min(count, first + 32))]
        heard = {"input": np.stack([padded[s : s + LENGTH] for s in starts])[:, None], "emotion": np.repeat(mood, len(starts), 0)}
        result.append(np.asarray(net.run(None, heard)[0])[:, 0, :272])
    shapes, data = np.load(at("bs_skin.npz")), np.load(at("model_data.npz"))
    points = shapes["frontalMask"][::6]
    poses = [n.decode() for n in shapes["poseNames"]][1:]
    poses = [n for n in poses if not n.startswith("eyeLook") and n != "tongueOut"]
    basis = np.stack([shapes[n][points].reshape(-1) for n in poses], 1)
    moved = np.concatenate(result) @ data["shapes_matrix_skin"][:, points].reshape(272, -1)
    square = basis.T @ basis
    square += np.eye(len(poses)) * np.trace(square) / len(poses) * 0.0004
    low = np.linalg.cholesky(square)
    weights = np.stack([nnls(low.T, np.linalg.solve(low, basis.T @ m))[0] for m in moved])
    left = float(np.sqrt(((weights @ basis.T - moved) ** 2).mean() / (moved**2).mean()))

    def soft(v):
        return np.convolve(np.pad(v, 1, "edge"), (0.2, 0.6, 0.2), "valid")

    full = {n: soft(v * STRENGTH).clip(0, 1) for n, v in zip(poses, weights.T, strict=False)}

    def rows(d):
        return {n: [round(float(x), 3) for x in v.clip(0, 1)] for n, v in d.items()}

    Path(a.out).write_text(
        json.dumps({"fps": a.fps, "frames": count, "ours": rows(ours(full)), "arkit": rows(full)}, separators=(",", ":")), encoding="utf-8"
    )
    print(f"{count} pictures, {count / a.fps:.1f} s; {left:.0%} of the movement is not explained by the 52 shapes")


if __name__ == "__main__":
    main()
