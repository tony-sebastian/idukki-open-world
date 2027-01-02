"""Newer versions: told apart by number, not by letters, and a server that does not answer is said, never taken for "nothing new"."""

import urllib.error

import versions


def test_ten_is_more_than_nine():
    assert versions.parts("2.10.0") > versions.parts("2.9.9")
    assert versions.parts("6000.7.1f1") < versions.parts("6000.7.2f1")


def test_a_server_that_does_not_answer_is_told():
    def silent():
        raise urllib.error.URLError("no way there")

    assert "COULD NOT BE CHECKED" in versions.ask(silent)[0].says


def test_a_package_that_is_newer_and_one_that_is_not(monkeypatch):
    monkeypatch.setattr(
        versions, "text", lambda _: '{"dependencies": {"com.unity.a": "1.9.0", "com.unity.b": "3.0.0", "com.unity.modules.c": "1.0.0"}}'
    )
    there = {"com.unity.a": ["1.9.0", "1.10.0", "2.0.0-pre.1"], "com.unity.b": ["2.9.0", "3.0.0"]}
    monkeypatch.setattr(versions, "fetch", lambda url: {"versions": dict.fromkeys(there[url.rsplit("/", 1)[-1]])})
    a, b = versions.unity_packages()
    assert (a.newest, b.says) == ("1.10.0", "current"), "a trial version is not a newer one"
