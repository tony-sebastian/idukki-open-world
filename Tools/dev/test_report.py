#!/usr/bin/env python3
"""Prints the outcome of a Unity test run (NUnit 3 XML): the totals, then every test that did not pass with its message.
Exit code 0 when everything passed, 1 when a test failed, 2 when there are no results (Unity did not get as far as testing).
Usage: test_report.py <results.xml> [label]"""

import os
import sys
import xml.etree.ElementTree as ET

path = sys.argv[1]
label = sys.argv[2] if len(sys.argv) > 2 else os.path.basename(path)
if not os.path.exists(path):
    print(f"{label}: no results at {path} (a compile error, or Unity was stopped: read the log)")
    sys.exit(2)
root = ET.parse(path).getroot()
cases = list(root.iter("test-case"))
skipped = [c for c in cases if c.get("result") == "Skipped"]
failed = [c for c in cases if c.get("result") not in ("Passed", "Skipped")]
print(
    f"{label}: {len(cases) - len(skipped)} run, {len(failed)} not passed"
    + (f", {len(skipped)} skipped (squares that were not imported)" if skipped else "")
)
for case in failed:
    message = (case.findtext("failure/message") or case.findtext("reason/message") or "").strip().replace("\n", " ")
    print(f"  {case.get('result')}  {case.get('name')}: {message[:1500]}")
sys.exit(1 if failed else 0)
