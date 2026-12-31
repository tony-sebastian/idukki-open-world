"""Ranks the walks and runs in a folder of CMU BVH files: straight, even strides that loop, by speed. No Blender needed.

  python3 Tools/blender/find_gaits.py <cmu-mocap>/data

Prints strides, speed (of the actor, in metres a second), how far apart the first and last pose are, forward lean, file and frames."""

import glob
import os
import sys
from pathlib import Path

import numpy as np


def load(p):
    L = Path(p).read_text(encoding="utf-8").split("\n")
    names = []
    par = []
    off = []
    ch = []
    st = []
    i = 0
    end = False
    while not L[i].startswith("MOTION"):
        t = L[i].split()
        if t and t[0] in ("ROOT", "JOINT"):
            names.append(t[1])
            par.append(st[-1] if st else -1)
            st.append(len(names) - 1)
            off.append(None)
            ch.append(None)
        elif t and t[0] == "End":
            end = True
            st.append(-9)
        elif t and t[0] == "OFFSET" and not end:
            off[st[-1]] = np.array(list(map(float, t[1:])))
        elif t and t[0] == "CHANNELS":
            ch[st[-1]] = t[2:]
        elif t and t[0] == "}":
            if st[-1] == -9:
                end = False
            st.pop()
        i += 1
    ft = float(L[i + 2].split()[-1])
    D = np.array([list(map(float, line.split())) for line in L[i + 3 :] if line.strip()])
    return names, par, off, ch, round(1 / ft), D


def rolling(ax, d):
    a = np.radians(d)
    c, s = np.cos(a), np.sin(a)
    o = np.ones_like(a)
    z = np.zeros_like(a)
    m = {"X": [[o, z, z], [z, c, -s], [z, s, c]], "Y": [[c, z, s], [z, o, z], [-s, z, c]], "Z": [[c, -s, z], [s, c, z], [z, z, o]]}[ax]
    return np.moveaxis(np.array(m), 2, 0)


def fk(p, sc=0.056444):
    n, par, off, ch, fps, D = load(p)
    D = D[1:]
    P = []
    Q = []
    k = 0
    for j in range(len(n)):
        t = np.tile(off[j], (len(D), 1)).astype(float)
        r = np.tile(np.eye(3), (len(D), 1, 1))
        for c in ch[j]:
            v = D[:, k]
            k += 1
            if c.endswith("position"):
                t[:, "XYZ".index(c[0])] = v if par[j] < 0 else t[:, "XYZ".index(c[0])]
            else:
                r = r @ rolling(c[0], v)
        if par[j] < 0:
            P.append(t)
            Q.append(r)
        else:
            P.append(P[par[j]] + np.einsum("nij,nj->ni", Q[par[j]], t))
            Q.append(Q[par[j]] @ r)
    return n, np.stack(P, 1) * sc, fps


out = []
for p in sorted(glob.glob(sys.argv[1] + "/*/*.bvh")):
    try:
        n, P, fps = fk(p)
    except Exception:
        continue

    def g(a, P=P, n=n):
        return P[:, n.index(a)]

    v = g("LeftUpLeg") - g("RightUpLeg")
    h = np.unwrap(np.arctan2(v[:, 0], v[:, 2]))
    hip = g("Hips")
    f = np.stack([v[:, 2], -v[:, 0]], 1)
    f /= np.linalg.norm(f, axis=1, keepdims=True)
    vel = np.gradient(hip[:, [0, 2]], axis=0) * fps
    if (vel * f).sum() < 0:
        f = -f
    lead = ((g("LeftFoot") - g("RightFoot"))[:, [0, 2]] * f).sum(1)
    w = int(0.12 * fps)
    pk = [
        i
        for i in range(w, len(lead) - w)
        if lead[i] == lead[i - w : i + w + 1].max() and lead[i] > 0.6 * np.percentile(lead, 95) and lead[i] > 0.2
    ]
    rel = P - hip[:, None]
    c2, s2 = np.cos(h), np.sin(h)
    A = np.stack(
        [rel[..., 0] * c2[:, None] - rel[..., 2] * s2[:, None], rel[..., 1], rel[..., 0] * s2[:, None] + rel[..., 2] * c2[:, None]], -1
    ).reshape(len(P), -1)
    for cnt in (1, 2, 3):
        for a, b in zip(pk, pk[cnt:], strict=False):
            T = (b - a) / fps
            d = np.linalg.norm(hip[b, [0, 2]] - hip[a, [0, 2]])
            sp = d / T
            turn = np.degrees(abs(h[b] - h[a]))
            gap = abs(A[a] - A[b]).mean() * 100
            r = np.diff([q for q in pk if a <= q <= b])
            if len(r) != cnt or r.max() > 1.15 * r.min() or turn > 6 or T / cnt > 1.4 or T / cnt < 0.4:
                continue
            lean = np.degrees(np.arctan2(((g("Neck") - hip)[a:b, :][:, [0, 2]] * f[a:b]).sum(1).mean(), (g("Neck") - hip)[a:b, 1].mean()))
            out.append((cnt, round(sp, 2), round(gap, 2), round(T / cnt, 2), round(lean), os.path.basename(p), a + 1, b + 1))
for lab, lo, hi, mn in (("WALK", 1.2, 1.65, 2), ("JOG", 2.2, 3.4, 1), ("RUN", 3.4, 5.2, 1), ("SPRINT", 5.2, 9, 1)):
    c = [o for o in out if lo <= o[1] <= hi and o[0] >= mn]
    c.sort(key=lambda o: o[2] - 0.5 * o[0])
    print(lab, len(c))
    seen = set()
    for o in c:
        if o[5] in seen:
            continue
        seen.add(o[5])
        strides, speed, gap, seconds, lean, what, first, last = o[:8]
        print(
            f"  strides {int(strides)}  {speed:.2f} m/s  gap {gap:.2f} cm  {seconds:.2f} s/stride  lean {int(lean)}  "
            f"{what} {int(first) + 1}-{int(last) + 1}"
        )
        if len(seen) > 7:
            break
