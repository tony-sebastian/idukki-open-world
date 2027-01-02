"""The search for secrets finds what it is there for. The examples are put together here, or it would rightly find them in this file."""

import pytest
import secrets_search as search

FAKE = [
    "\t".join([".example.com", "TRUE", "/", "TRUE", "1999999999", "sessionid", "abc123"]),
    "\t".join(["#HttpOnly_.example.com", "TRUE", "/", "TRUE", "1999999999", "sid", "x"]),
    "aws = 'AKIA" + "Q3EGRIS7" + "YDLM2XNB'",
    "token: gh" + "p_" + "a1B2c3D4" * 4 + "q7R8",
    "-----BEGIN RSA " + "PRIVATE KEY-----",
    "pass" + 'word = "correct-horse-battery"',
]


@pytest.mark.parametrize("line", FAKE)
def test_a_secret_is_found_and_not_shown(line):
    (said,) = search.in_changes(f"+++ b/Tools/some.py\n@@ -0,0 +12,2 @@\n+x = 1\n+{line}\n")[:1]
    assert said.startswith("Tools/some.py:13:")
    assert line not in said


@pytest.mark.parametrize(
    "line", ["the build unlocks them with the secret `LICENSED_ASSETS_KEY`", "secrets: inherit", "secrets.UNITY_PASSWORD"]
)
def test_its_name_is_not_a_secret(line):
    assert not search.in_changes(f"+++ b/docs/BUILD.md\n@@ -0,0 +1 @@\n+{line}\n")


@pytest.mark.parametrize(
    "path", ["credentials.json", "a/b/cookies.txt", ".env", "x/adobe_cookies.txt", ".signing/a.keystore", "k.pem", "logins.skill"]
)
def test_files_that_hold_logins_are_refused(path):
    assert search.wrong_names([path])


@pytest.mark.parametrize(
    "path", ["Tools/ci/android-debug.keystore.enc", "docs/COOKIES.md", "Game/Assets/a/Keys.cs", "Tools/lint/secrets_search.py"]
)
def test_others_are_not(path):
    assert not search.wrong_names([path])


def test_only_added_lines_are_read_each_with_its_place():
    difference = "+++ b/a.py\n@@ -1,0 +7,2 @@\n+one\n+two\n--- a/b.py\n+++ /dev/null\n@@ -1 +0,0 @@\n-gone\n"
    assert list(search.added_lines(difference)) == [("a.py", 7, "one"), ("a.py", 8, "two")]
