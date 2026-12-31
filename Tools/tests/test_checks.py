"""The checks themselves: one that never finds anything looks just like one with nothing to find."""

import subprocess
import sys
from pathlib import Path

import measure_motion
import numpy as np
import size
from PIL import Image

LINT = Path(__file__).resolve().parents[1] / "lint"
LAYERS = Path(__file__).resolve().parents[1] / "dev" / "layers_check.py"
SHIRT, SHIRT_IN, FIRST, FOLD, BOXER, AIR = (60, 110, 230), (60, 220, 230), (230, 40, 40), (250, 160, 40), (0, 0, 0), (200, 205, 210)


def test_a_method_one_line_too_long_is_found(tmp_path, monkeypatch):
    monkeypatch.setattr(size, "ROOT", tmp_path)
    (tmp_path / "a.py").write_text("def good():\n" + "    x = 1\n" * 59 + "\n\ndef long():\n" + "    x = 1\n" * 60)
    assert size.python_functions(["a.py"]) == {"a.py::long": 61}


def test_a_file_one_line_too_long_is_found(tmp_path, monkeypatch):
    monkeypatch.setattr(size, "ROOT", tmp_path)
    (tmp_path / "good.cs").write_text("//\n" * 400)
    (tmp_path / "long.cs").write_text("//\n" * 401)
    assert size.files(["good.cs", "long.cs"]) == {"long.cs": 401}


def test_a_long_method_may_be_carried_to_another_file_but_not_grow():
    known = {"a.cs::Long": 90, "a.cs::Other": 70}
    assert size.moved(known, {"b.cs::Long": 88, "a.cs::Other": 70}) == {"b.cs::Long": 88, "a.cs::Other": 70}
    assert "b.cs::Long" not in size.moved(known, {"b.cs::Long": 91, "a.cs::Other": 70})
    assert "b.cs::New" not in size.moved(known, {"a.cs::Long": 90, "a.cs::Other": 70, "b.cs::New": 61})


def types_check(tmp_path, *said):
    """The part of lint.sh that reads what the C# compiler says, with a compiler that says this."""
    compiler = tmp_path / "dotnet"
    compiler.write_text("#!/bin/bash\n" + "".join(f"echo '{line}'\n" for line in said))
    compiler.chmod(0o755)
    script = (LINT / "lint.sh").read_text(encoding="utf-8")
    function = script[script.index("types() {") : script.index("\n}\n", script.index("types() {")) + 3]
    asked = f"set -uo pipefail; DOTNET={compiler}; UNITY_DATA=/nowhere; {function}types A.csproj"
    return subprocess.run(["bash", "-c", asked], capture_output=True, text=True, check=False)


def test_an_error_of_the_compiler_is_never_read_as_clean(tmp_path):
    errors = [f"/a/B{i}.cs({i},1): error CS0246: The type could not be found [/a/A.csproj]" for i in range(300)]
    for some in (errors[:1], errors[:4], errors):
        ran = types_check(tmp_path, "  Determining projects to restore...", *some)
        assert ran.returncode == 1, len(some)
        assert ran.stdout.count("error CS0246") == len(some)
    assert types_check(tmp_path, "  A -> /a/A.dll", "Build succeeded.").returncode == 0


def layers(folder, faults=()):
    """One picture of a man with a shirt above and a folded mundu below, eight sides, one moment; faults: (colour, y, x, size)."""
    seen = np.full((8 * 200, 120, 3), AIR, np.uint8)
    for v in range(8):
        seen[v * 200 + 20 : v * 200 + 90, 30:90] = SHIRT
        seen[v * 200 + 90 : v * 200 + 180, 30:90] = FOLD
    under = seen.copy()
    for colour, y, x, n in faults:
        seen[y : y + n, x : x + n] = colour
    Image.fromarray(seen).save(folder / "layers_up.png")
    Image.fromarray(under).save(folder / "layers_up_shirt.png")
    ran = subprocess.run(
        [sys.executable, str(LAYERS), str(folder), str(folder / "out"), "1"],
        env={"LAYERS_OF": "up"},
        capture_output=True,
        text=True,
        check=False,
    )
    return ran.returncode, ran.stdout


def test_a_man_dressed_right_has_no_fault(tmp_path):
    code, said = layers(tmp_path)
    assert (code, said.startswith("LAYERS 0 faults")) == (0, True), said


def test_every_kind_of_fault_is_found(tmp_path):
    for colour, y, what in (
        (BOXER, 120, "boxer seen: 1"),
        (FIRST, 50, "first part over the shirt: 1"),
        (FIRST, 130, "first part through the fold: 1"),
        (SHIRT, 130, "shirt through the fold: 1"),
        (SHIRT_IN, 50, "shirt's inside seen: 1"),
    ):
        code, said = layers(tmp_path, [(colour, y, 50, 8)])
        assert code == 1, what
        assert what in said, said


def test_a_foot_is_planted_while_it_is_low_and_still():
    t = np.linspace(0, 1, 61)
    foot = np.zeros((61, 3))
    foot[30:, 1] = 0.2  # half a second on the ground, then lifted
    foot[:, 0] = np.where(t < 0.5, 0, 3 * (t - 0.5))
    heel, _toe = measure_motion.contacts(foot, foot, 0.0, 1 / 60, (0.0, 0.0))
    assert measure_motion.runs(heel) == [(0, 30)]


def test_turning_is_measured_in_degrees():
    still, half = np.array([[0, 0, 0, 1.0]]), np.array([[0, np.sin(np.pi / 4), 0, np.cos(np.pi / 4)]])
    assert round(float(measure_motion.angle(still, half)[0]), 3) == 90.0
