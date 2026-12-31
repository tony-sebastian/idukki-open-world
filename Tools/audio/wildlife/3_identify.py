"""Step 3: names what is heard in every five seconds of every recording."""

import onnxruntime as o, numpy as np, json, soundfile as sf
from scipy.signal import resample_poly

L = [l.strip() for l in open("/tmp/perch/labels.txt")]
print(L[:2])
off = len(L) - 14795
L = L[off:]
src = open(__import__("os").path.join(__import__("os").path.dirname(__file__), "1_find.py")).read()
B = eval(src[src.index("B={") + 2 : src.index("}\nout") + 1])
S = o.InferenceSession("/tmp/perch/m.onnx")
m = json.load(open("meta.json"))
ix = {n: i for i, n in enumerate(L)}
hum = [
    i
    for i, n in enumerate(L)
    if any(
        w in n
        for w in (
            "speech",
            "Human_voice",
            "Laughter",
            "Cough",
            "Vehicle",
            "Motor_vehicle",
            "Engine",
            "Car",
            "Speech",
            "Music",
            "Singing",
            "Dog",
            "Bark",
            "Knock",
            "Walk",
        )
    )
    and ("_" in n or " " not in n)
]
print("nuisance", [L[i] for i in hum])
for k, n in B.items():
    if n.count(" ") and n not in ix:
        print("no label for", n)
R = []
for f, r in m.items():
    k = f.rsplit("_", 1)[0]
    x, _ = sf.read(f"raw/{f}.wav", dtype="float32")
    x = resample_poly(x, 2, 3)[: 32000 * 90].astype(np.float32)
    if len(x) < 160000:
        x = np.pad(x, (0, 160000 - len(x)))
    st = list(range(0, len(x) - 160000 + 1, 80000))
    for a in st:
        w = x[a : a + 160000]
        pk = abs(w).max() + 1e-6
        y = S.run(["label"], {"inputs": (w / pk * 0.25)[None]})[0][0]
        n = B[k]
        gen = n.split()[0]
        t = ix.get(n)
        top = int(np.argmax(y))
        z = float(y[t]) if t is not None else None
        h = max(hum, key=lambda i: y[i])
        R.append(dict(f=f, k=k, t=a / 32000, score=z, top=L[top], topv=float(y[top]), hum=L[h], humv=float(y[h]), peak=float(pk)))
json.dump(R, open("scores.json", "w"))
print(len(R), "windows")
for k in B:
    rr = [r for r in R if r["k"] == k]
    g = [r for r in rr if r["score"] is not None and r["top"] == B[k]]
    print(
        f"{k:22} {len(rr):4} windows, {len(g):3} sure, from {len(set(r['f'] for r in g))} recordings; clean {sum(r['humv'] < r['score'] - 5 for r in g)}; best {max([r['score'] or 0 for r in rr]):.1f}"
    )
