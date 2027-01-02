"""The sums behind the sounds: a loop must not be heard to begin again, and every step in a recording is found once."""

import footfalls
import loops
import make_weather
import numpy as np
import pytest

SECOND = loops.SR
CHANCE = np.random.default_rng(7)


def engine(seconds, note=90.0):
    """An engine that runs steadily, with a little of everything else."""
    t = np.arange(int(seconds * SECOND)) / SECOND
    return np.sin(2 * np.pi * note * t) + 0.3 * np.sin(4 * np.pi * note * t) + 0.05 * CHANCE.standard_normal(len(t))


def seam(y):
    """The jump from the last point back to the first, beside the largest jump within."""
    return abs(y[0] - y[-1]) / np.abs(np.diff(y)).max()


def test_a_loop_of_an_engine_has_no_seam_and_the_agreed_loudness():
    y, _ = loops.loop(engine(8), 3)
    assert seam(y) < 1.5
    assert loops.rms(y) == pytest.approx(0.125, abs=0.002)
    assert abs(y).max() < 1


def test_the_steadiest_stretch_is_taken():
    x = engine(12)
    x[: 5 * SECOND] *= np.linspace(0.2, 3, 5 * SECOND)  # somebody plays with the throttle first
    _, begins = loops.loop(x, 3)
    assert begins >= 4.5


@pytest.mark.parametrize("hertz", [45, 90, 180])
def test_the_note_of_an_engine_is_found(hertz):
    assert loops.note(engine(4, hertz)) == pytest.approx(hertz, abs=1)


def test_a_sound_by_itself_begins_and_ends_in_silence():
    y = loops.ends(np.ones(SECOND))
    assert y[0] == y[-1] == 0
    assert y[SECOND // 2] == 1


def test_rain_goes_round_without_a_seam():
    x = CHANCE.standard_normal(10 * make_weather.R)
    y = make_weather.loop(x)
    assert len(y) == 8 * make_weather.R
    assert seam(y) < 1
    halves = [loops.rms(y[: make_weather.R]), loops.rms(y[4 * make_weather.R : 5 * make_weather.R])]
    assert halves[0] == pytest.approx(halves[1], rel=0.05), "as loud where it is joined as elsewhere"


def test_every_step_is_found_once_and_where_it_is():
    x = 0.002 * CHANCE.standard_normal(4 * footfalls.R)
    steps = [0.5, 1.2, 1.9, 2.7]
    for at in steps:
        i = int(at * footfalls.R)
        x[i : i + 4800] += CHANCE.standard_normal(4800) * np.exp(-np.arange(4800) / 900)
    found = footfalls.events(x, 0.3, 0.4)
    assert [round(a / footfalls.R, 1) for _, a, _ in found] == pytest.approx(steps, abs=0.1)
    assert all(b > a for _, a, b in found)
