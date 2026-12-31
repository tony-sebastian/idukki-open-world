"""Runs Blender's Python module the way the program is run: [-b] [file.blend] [-P script.py | --python script.py] -- the script's own words.
Used by Tools/dev/blender.sh."""

import runpy
import sys

import bpy


def main() -> None:
    words = sys.argv[1:]
    ours = words[: words.index("--")] if "--" in words else words
    script = ""
    for word, after in zip(ours, [*ours[1:], ""], strict=True):
        if word in ("-P", "--python"):
            script = after
        elif word.endswith(".blend"):
            bpy.ops.wm.open_mainfile(filepath=word)

    sys.argv = ["blender", *words]
    if script:
        runpy.run_path(script, run_name="__main__")


if __name__ == "__main__":
    main()
