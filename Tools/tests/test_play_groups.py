"""The play tests are split over machines without losing one and with about the same work for each."""

from __future__ import annotations

import play_groups

SOURCE = """namespace A.B
{
    public sealed partial class Drives
    {
        [UnityTest]
        public IEnumerator One()
        [UnityTest, Explicit, Timeout(5)]
        public IEnumerator OnlyWhenAsked()
        [UnityTest, Timeout(5)]
        [Category("x")]
        public IEnumerator Two()
        IEnumerator NotATest()
"""


def test_it_finds_the_tests_that_run_without_being_asked_for():
    assert play_groups.tests_in(SOURCE) == ["A.B.Drives.One", "A.B.Drives.Two"]


def test_no_test_is_lost_and_none_runs_twice():
    tests = play_groups.every_test()
    marks = [line for f in play_groups.TESTS.glob("*.cs") for line in f.read_text(encoding="utf-8").splitlines() if "[UnityTest" in line]
    assert len(tests) == sum("Explicit" not in line for line in marks) > 90
    groups = play_groups.split(tests, {}, 3)
    assert sorted(t for g in groups for t in g) == sorted(tests)


def test_the_machines_are_done_at_about_the_same_time():
    times = {"a": 250.0, "b": 180.0, "c": 170.0, "d": 90.0, "e": 60.0, "f": 40.0}
    groups = play_groups.split(list(times), times, 3)
    sums = [sum(times[t] for t in g) for g in groups]
    assert max(sums) - min(sums) <= min(times.values())


def test_the_times_of_a_round_are_read():
    assert play_groups.times_of('<run><test-case name="A" duration="1.26"/></run>') == {"A": 1.3}
