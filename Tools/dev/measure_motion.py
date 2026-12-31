#!/usr/bin/env python3
"""Numbers for a movement film made by the play test FilmOfHowHeMoves (Tests/Play/MovementFilmTests.cs).
Usage: measure_motion.py <folder of a film, e.g. Game/Builds/Previews/move/baseline> [another to compare with]
For every scene: how far a planted foot slides, how deep it sinks, steps a minute against speed, how much the clip was stretched in time,
the largest sudden change of any joint, and how much fingers, thumbs, head and chest move on their own.
What the numbers should be: docs/CHARACTERS.md, "What to aim for"."""

import os
import sys
from pathlib import Path

import numpy as np


def load(scene):
    names = Path(scene + "/bones.txt").read_text(encoding="utf-8").split()
    a = np.fromfile(scene + "/bones.f32", np.float32)
    bones = names[15:]
    a = a.reshape(-1, 15 + 7 * len(bones))
    head = {n: a[:, i] for i, n in enumerate(names[:15])}
    at = {b: a[:, 15 + 7 * i : 18 + 7 * i] for i, b in enumerate(bones)}
    turn = {b: a[:, 18 + 7 * i : 22 + 7 * i] for i, b in enumerate(bones)}
    there = [b for b in bones if np.abs(turn[b]).sum() > 0]
    return head, at, turn, there


def angle(p, q):
    return np.degrees(2 * np.arccos(np.clip(np.abs((p * q).sum(1)), 0, 1)))


def runs(mask):
    edge = np.flatnonzero(np.diff(np.r_[0, mask.astype(int), 0]))
    return [(s, e) for s, e in zip(edge[::2], edge[1::2], strict=False)]


def contacts(foot, toe, floor, dt, rest):
    """A foot is planted while its heel or toe is within 2.5 cm of where it rests and moves over the ground slower than 0.7 m/s (a foot
    swinging through close to the floor goes at three; one that should stand but slides goes slower)."""
    out = []
    for p, r in ((foot, rest[0]), (toe, rest[1])):
        fast = np.hypot(np.gradient(p[:, 0]), np.gradient(p[:, 2])) / dt
        out.append((p[:, 1] - floor - r < 0.025) & (fast < 0.7))
    return out


def measure(folder, rest):
    head, at, turn, there = load(folder)
    dt = float(np.median(head["dt"]))
    floor = float(np.median(head["floor"]))
    n = len(head["dt"])
    speed = np.hypot(np.gradient(head["bx"]), np.gradient(head["bz"])) / dt
    speed = np.convolve(speed, np.ones(9) / 9, "same")
    r = {}
    slides, strikes, sinks = [], [], []
    for side in ("Left", "Right"):
        foot, toe = at[side + "Foot"], at[side + "Toes"]
        low_heel, low_toe = contacts(foot, toe, floor, dt, rest[side])
        planted = low_heel & low_toe  # flat on the ground: then neither end may move at all
        for s, e in runs(planted):
            if e - s < 4:
                continue
            path = foot[s:e, [0, 2]]
            slides.append(np.linalg.norm(path - path[0], axis=1).max() * 100)
        for s, e in runs(low_heel | low_toe):
            if e - s >= 4:
                strikes.append(s * dt)
        sinks.append(min((foot[:, 1] - floor - rest[side][0]).min(), (toe[:, 1] - floor - rest[side][1]).min()) * 100)
    moving = speed > 0.6
    if slides:
        r["slide cm mean"], r["slide cm worst"] = np.mean(slides), np.max(slides)
    r["sinks cm"] = -min(0, *sinks)
    steps = np.sort([t for t in strikes if moving[min(n - 1, int(t / dt))]])
    if len(steps) > 4:
        gaps = np.diff(steps)
        gaps = gaps[(gaps > 0.15) & (gaps < 1.2)]
        r["steps a minute"] = 60 / np.median(gaps)
        r["speed m/s"] = np.median(speed[moving])
        r["step length m"] = r["speed m/s"] * np.median(gaps)
    play = head["play"][moving] if moving.any() else head["play"]
    r["time stretch %"] = np.abs(play - 1).max() * 100
    # Sudden changes: how much the turning speed of a joint changes from one frame to the next, in degrees a frame; a cross-fade or a snap
    # shows, a smooth fast movement does not.
    body = [b for b in there if not any(f in b for f in ("Thumb", "Index", "Middle", "Ring", "Little", "Eye", "Jaw", "Hips"))]
    worst = (0, "", 0)
    for b in body:
        q = turn[b]
        first = angle(q[1:], q[:-1])
        jump = np.abs(np.diff(first))
        i = int(jump.argmax())
        if jump[i] > worst[0]:
            worst = (float(jump[i]), b, (i + 1) * dt)
    r["largest jump deg"] = worst[0]
    r["_jump"] = f"{worst[1]} at {worst[2]:.2f} s"

    def life(group):
        v = [angle(turn[b], np.repeat(turn[b][:1], n, 0)).std() for b in there if any(g in b for g in group)]
        return float(np.mean(v)) if v else 0.0

    r["fingers deg"] = life(("Index", "Middle", "Ring", "Little"))
    r["thumbs deg"] = life(("Thumb",))
    r["head deg"] = life(("Head", "Neck"))
    r["chest deg"] = life(("Spine", "Chest"))
    r["eyes deg"] = life(("Eye",))
    return r


def main():
    sets = [f.rstrip("/") for f in sys.argv[1:]]
    order = [
        "stand",
        "walk",
        "walk_front",
        "run",
        "start_stop",
        "turns",
        "run_turns",
        "jump",
        "fall",
        "climb",
        "slope",
        "stairs",
        "hands",
        "vehicle",
        "village",
    ]
    for folder in sets:
        _, at, _, _ = load(folder + "/stand") if os.path.exists(folder + "/stand/bones.f32") else load(sets[0] + "/stand")
        head = load((folder if os.path.exists(folder + "/stand/bones.f32") else sets[0]) + "/stand")[0]
        floor = np.median(head["floor"])
        rest = {
            s: (float(np.median(at[s + "Foot"][:, 1]) - floor), float(np.median(at[s + "Toes"][:, 1]) - floor)) for s in ("Left", "Right")
        }
        keys = [
            "speed m/s",
            "steps a minute",
            "step length m",
            "time stretch %",
            "slide cm mean",
            "slide cm worst",
            "sinks cm",
            "largest jump deg",
            "fingers deg",
            "thumbs deg",
            "head deg",
            "chest deg",
            "eyes deg",
        ]
        print(f"\n{os.path.basename(folder)}: ankle rests at {rest['Left'][0] * 100:.1f} cm, toes at {rest['Left'][1] * 100:.1f} cm")
        print("| scene | " + " | ".join(keys) + " | where the jump is |")
        print("|---" * (len(keys) + 2) + "|")
        for scene in order:
            if not os.path.exists(f"{folder}/{scene}/bones.f32"):
                continue
            m = measure(f"{folder}/{scene}", rest)
            print(f"| {scene} | " + " | ".join(f"{m[k]:.2f}" if k in m else "" for k in keys) + f" | {m['_jump']} |")


if __name__ == "__main__":
    main()
