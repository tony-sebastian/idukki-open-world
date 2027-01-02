"""Quick tests of the calculations behind the map, the clothes and the checks: no Blender, no Unity, a few seconds in all.

Our tools are scripts that find each other by lying side by side, so their folders are put on the path here."""

import os
import sys
from pathlib import Path

os.environ.setdefault("NUMBA_DISABLE_JIT", "1")  # the grids here are small: making machine code of them would take longer than they do
TOOLS = Path(__file__).resolve().parents[1]
for folder in ("assets", "blender", "geo", "dev", "lint", "ci", "audio"):
    sys.path.insert(0, str(TOOLS / folder))
