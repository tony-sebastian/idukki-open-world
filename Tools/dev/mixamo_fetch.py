"""Fetches animations from mixamo.com through an ordinary headless Chrome, signed in with the owner's own Adobe session.

The owner exports his browser's cookies himself and attaches the file; only its Adobe and Mixamo lines are kept, in
/tmp/mixamo/session/adobe_cookies.txt (Netscape format, readable by the owner only, never in the repository, never printed).
Nobody's password is typed anywhere, and no login is taken out of a browser by us.

    python3 Tools/dev/mixamo_fetch.py probe
    python3 Tools/dev/mixamo_fetch.py search "climb" "pool"                                    # names and descriptions, as text
    python3 Tools/dev/mixamo_fetch.py get "Treading Water" "Swimming|Swimming Underwater"      # name, or name|its description

Files go to /tmp/mixamo/dl as "FBX for Unity", with skin (MIXAMO_SKIN="Without Skin" leaves it out: a quarter of the size), 30 frames a
second, no keyframe reduction. From there a file is copied to
Game/Assets/_Project/Art/Characters/Licensed/Animations/ANIM_Human_<Name>.fbx (git never sees that folder) and locked for the
repository with Tools/dev/licensed.sh lock. Mixamo's terms allow the animations in a game and forbid handing out the files:
docs/CHARACTERS.md, "Licensed movements". Needs: pip install playwright; /usr/bin/google-chrome."""

import json
import os
import re
import sys
from pathlib import Path

from playwright.sync_api import sync_playwright

COOKIES = "/tmp/mixamo/session/adobe_cookies.txt"
OUT = "/tmp/mixamo/dl"
PROFILE = "/tmp/mixamo/session/profile"


def cookies():
    got = []
    for line in Path(COOKIES).read_text(encoding="utf-8").splitlines():
        p = line.rstrip("\n").split("\t")
        if len(p) != 7:
            continue
        secure = p[3] == "TRUE"
        c = {"name": p[5], "value": p[6], "domain": p[0], "path": p[2], "secure": secure, "sameSite": "None" if secure else "Lax"}
        if p[4] != "0":
            c["expires"] = int(p[4])
        got.append(c)
    return got


def signed_in(page):
    return page.locator('a:has-text("Log in")').count() == 0 and page.locator("input[type=search], input[placeholder=Search]").count() > 0


def open_site(p):
    ctx = p.chromium.launch_persistent_context(
        PROFILE,
        executable_path="/usr/bin/google-chrome",
        headless=True,
        accept_downloads=True,
        viewport={"width": 1500, "height": 900},
        args=["--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist", "--no-sandbox"],
    )
    ctx.add_cookies(cookies())
    page = ctx.pages[0] if ctx.pages else ctx.new_page()
    page.goto("https://www.mixamo.com/#/?page=1&type=Motion%2CMotionPack", wait_until="domcontentloaded")
    page.wait_for_timeout(8000)
    if not signed_in(page):
        link = page.locator('a:has-text("Log in"), button:has-text("Log In")').first
        if link.count():
            link.click()
            page.wait_for_timeout(15000)
    return ctx, page


def state(page):
    host = re.sub(r"^https?://([^/]+).*", r"\1", page.url)
    return {
        "host": host,
        "title": page.title(),
        "signed_in": signed_in(page),
        "webgl_warning": page.locator("text=requires WebGL").count() > 0,
        "cards": page.locator(".product-name, p.text-capitalize").count(),
    }


def get(page, wanted):
    name, _, about = wanted.partition("|")
    page.goto("https://www.mixamo.com/#/?page=1&query=" + name.replace(" ", "+") + "&type=Motion%2CMotionPack")
    page.wait_for_timeout(6000)
    cards = page.locator("div.product").filter(has_text=name)
    if about:
        cards = cards.filter(has_text=about)
    if cards.count() == 0:
        return name + ": NOT FOUND"
    cards.first.click()
    page.wait_for_timeout(5000)
    page.locator('button:has-text("Download")').first.click()
    page.wait_for_timeout(2500)
    dialog = page.locator(".modal-dialog, [role=dialog]").last
    selects = dialog.locator("select")
    selects.nth(0).select_option(label="FBX for Unity(.fbx)")
    if selects.count() > 1:
        selects.nth(1).select_option(label=os.environ.get("MIXAMO_SKIN", "With Skin"))
    with page.expect_download(timeout=180000) as going:
        dialog.locator('button:has-text("Download")').click()
    d = going.value
    safe = re.sub(r"[^A-Za-z0-9 _-]", "", (name + (" - " + about if about else "")))
    path = os.path.join(OUT, safe + ".fbx")
    d.save_as(path)
    return f"{name}: {os.path.getsize(path)} bytes -> {path} (as Mixamo named it: {d.suggested_filename})"


with sync_playwright() as p:
    ctx, page = open_site(p)
    try:
        print(json.dumps(state(page)))
        page.screenshot(path="/tmp/mixamo/state.png")
        if sys.argv[1] == "search" and signed_in(page):  # names and descriptions for each word, to choose from without a picture
            for word in sys.argv[2:]:
                page.goto("https://www.mixamo.com/#/?page=1&query=" + word.replace(" ", "+") + "&type=Motion%2CMotionPack")
                page.wait_for_timeout(6000)
                found = page.locator("div.product").all_inner_texts()
                print(word + ": " + " ; ".join(" ".join(t.split()).replace("Description: ", "= ") for t in found[:40]))
        if sys.argv[1] == "get" and signed_in(page):
            for wanted in sys.argv[2:]:
                try:
                    print(get(page, wanted))
                except Exception as e:
                    print(wanted, "FAILED:", type(e).__name__, str(e)[:200])
                    page.screenshot(path="/tmp/mixamo/failed.png")
    finally:
        ctx.close()
