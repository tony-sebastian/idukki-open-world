"""Builds a model written in Three.js (Tools/threejs/models/<name>.js): GLB, the sheet of its pictures, and pictures of the finished file.

python3 Tools/threejs/make_model.py state_bus <out folder> [--set kind=minnal] [--set realNames=true] [--no-pictures]
  --look cab=-0.1,2.3,3.2,-0.7,1.5,4.6   one picture more: from the first three numbers (metres in the model's space) to the other three
Then the parts for the game:  Tools/dev/blender.sh -b -P Tools/blender/bring_glb.py -- <out folder>/<model>.glb <art folder>
Needs Chrome, Python's playwright, and once: npm install --prefix Tools/threejs
"""

import argparse
import base64
import functools
import http.server
import json
import math
import shutil
import sys
import threading
from pathlib import Path
from typing import Any

HERE = Path(__file__).resolve().parent
FLAGS = ["--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--no-sandbox", "--ignore-gpu-blocklist"]
SIDES = {
    "front": (28, 12),
    "door_side": (78, 6),
    "back": (205, 14),
    "driver_side": (-50, 22),
    "above": (60, 62),
}  # degrees round, degrees up


class Quiet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, format: str, *args: Any) -> None:
        pass


def serve() -> int:
    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), functools.partial(Quiet, directory=str(HERE)))
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server.server_address[1]


def chrome() -> str | None:
    found = (shutil.which(name) for name in ("google-chrome", "google-chrome-stable", "chromium", "chromium-browser"))
    return next((path for path in found if path), None)  # None: the one playwright brought itself


def options_from(pairs: list[str]) -> dict[str, Any]:
    options: dict[str, Any] = {}
    for pair in pairs:
        name, _, value = pair.partition("=")
        try:
            options[name] = json.loads(value)
        except json.JSONDecodeError:
            options[name] = value
    return options


def views(size: list[float], middle: list[float]) -> dict[str, dict[str, Any]]:
    wide, high, long = size
    far = max(wide, high, long) * 1.35
    made: dict[str, dict[str, Any]] = {}
    for name, (around, up) in SIDES.items():
        a, b = math.radians(around), math.radians(up)
        at = middle
        made[name] = {
            "from": [at[0] + far * math.sin(a) * math.cos(b), at[1] + far * math.sin(b), at[2] + far * math.cos(a) * math.cos(b)],
            "at": at,
        }
    return made


def looks_from(pairs: list[str]) -> dict[str, dict[str, Any]]:
    made: dict[str, dict[str, Any]] = {}
    for pair in pairs:
        name, _, value = pair.partition("=")
        n = [float(v) for v in value.split(",")]
        made[name] = {"from": n[:3], "at": n[3:6]}
    return made


def build(model: str, out: Path, options: dict[str, Any], pictures: bool, looks: dict[str, dict[str, Any]]) -> dict[str, Any]:
    from playwright.sync_api import sync_playwright

    faults: list[str] = []
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=chrome(), args=FLAGS)
        page = browser.new_page(viewport={"width": 1000, "height": 700})
        page.set_default_timeout(300_000)
        page.on("pageerror", lambda e: faults.append(str(e)))
        page.on("requestfailed", lambda r: faults.append(f"not found: {r.url}"))
        page.goto(f"http://127.0.0.1:{serve()}/page.html?model={model}")
        try:
            page.wait_for_function("window.ready === true", timeout=60_000)
            made = page.evaluate("(o) => window.make(o)", options)
        except Exception as e:
            sys.exit(f"THREEJS {model} was not built: {e}\n" + "\n".join(faults))
        glb, livery = made.pop("glb"), made.pop("livery")
        (out / f"{made['name']}.glb").write_bytes(base64.b64decode(glb))
        if livery:
            (out / f"{made['name'].replace('SM_', 'T_', 1)}_Livery_Albedo.png").write_bytes(base64.b64decode(livery.split(",")[1]))
        wanted = (views(made["size"], made["middle"]) if pictures else {}) | looks
        for name, view in wanted.items():
            shot = page.evaluate("([g, v]) => window.picture(g, v)", [glb, view])
            (out / f"preview_{name}.jpg").write_bytes(base64.b64decode(shot.split(",")[1]))
        browser.close()
    if faults:
        sys.exit("THREEJS the page complained:\n" + "\n".join(faults))
    return made


def main() -> None:
    words = argparse.ArgumentParser(description=(__doc__ or "").split("\n", maxsplit=1)[0])
    words.add_argument("model")
    words.add_argument("out", type=Path)
    words.add_argument("--set", action="append", default=[], metavar="name=value", help="an option of the model's build()")
    words.add_argument("--no-pictures", action="store_true")
    words.add_argument("--look", action="append", default=[], metavar="name=x,y,z,x,y,z", help="a picture more, from a place to a place")
    said = words.parse_args()
    if not (HERE / "node_modules" / "three").is_dir():
        sys.exit("Three.js is missing: npm install --prefix Tools/threejs")
    said.out.mkdir(parents=True, exist_ok=True)
    made = build(said.model, said.out, options_from(said.set), not said.no_pictures, looks_from(said.look))
    (said.out / f"{made['name']}.json").write_text(json.dumps(made, indent=2) + "\n", encoding="utf-8")
    total = sum(part["triangles"] for part in made["parts"].values())
    print(f"THREEJS {made['name']}: {total:.0f} triangles, {made['size']} m (x, y, z), slots {', '.join(made['slots'])}")


if __name__ == "__main__":
    main()
