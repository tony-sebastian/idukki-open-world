#!/usr/bin/env python3
"""Download the CC0 models that stand in the shops from Poly Haven (glTF, 1k pictures) into a working folder; nothing here is committed.

python3 Tools/assets/fetch_shop_models.py /tmp/shop-models      # then: blender -b -P Tools/blender/make_shops.py -- /tmp/shop-models
Game/Assets/_Project/Art/Buildings/Shops
"""

import json
import os
import sys
import urllib.request
from pathlib import Path

IDS = [
    "BarberShopChair_01",
    "CashRegister_01",
    "bananas",
    "ceiling_fan",
    "plastic_monobloc_chair_01",
    "painted_wooden_bench",
    "wooden_table_02",
    "painted_wooden_table",
    "steel_frame_shelves_01",
    "strawberry_chocolate_cake",
    "carrot_cake",
    "croissant",
    "hamburger_buns",
    "stationery_supplies",
    "office_notepads",
    "plastic_crate_01",
    "plastic_crate_02",
    "yellow_onion",
    "sweet_potato",
    "lemon",
    "food_apple_01",
    "food_ginger_01",
    "food_pomegranate_01",
    "food_lime_01",
    "wicker_basket_01",
    "metal_stool_02",
    "wooden_stool_01",
    "modified_thermos",
    "metal_jug",
    "pot_enamel_01",
    "brass_pot_01",
    "brass_pot_02",
    "brass_pan_01",
    "small_lpg_tank",
    "Barrel_01",
    "football",
    "cement_bag",
    "plastic_jerrycan",
    "all_purpose_cleaner",
    "wall_clock",
    "cardboard_box_01",
    "hatchet",
    "rusted_spade_01",
    "rubber_boots",
    "plastic_container",
    "compost_bag_02",
    "old_tyre",
    "oil_tin",
    "bleach_bottle",
    "vintage_electric_kettle",
    "Television_01",
    "tool_cart",
    "jug_01",
    "wooden_display_shelves_01",
]
TEXTURES = ["blue_painted_planks", "wood_cabinet_worn_long", "old_planks_02", "rusty_metal_02"]  # CC0 too
UA = {"User-Agent": "idukki-open-world asset fetcher"}


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
        return r.read()


if __name__ == "__main__":
    out = sys.argv[1]
    for i in IDS:
        d = os.path.join(out, i)
        done = os.path.join(d, "model.gltf")
        if os.path.exists(done):
            continue
        f = json.loads(get("https://api.polyhaven.com/files/" + i))["gltf"]["1k"]["gltf"]
        for path, part in f["include"].items():
            p = os.path.join(d, path)
            os.makedirs(os.path.dirname(p), exist_ok=True)
            Path(p).write_bytes(get(part["url"]))
        os.makedirs(d, exist_ok=True)
        Path(done).write_bytes(get(f["url"]))
        print(i, flush=True)
    os.makedirs(os.path.join(out, "textures"), exist_ok=True)
    for name in TEXTURES:
        have = json.loads(get("https://api.polyhaven.com/files/" + name))
        for part, kind, suffix in (("Diffuse", "diff", "jpg"), ("Rough", "rough", "jpg"), ("Displacement", "disp", "png")):
            to = Path(out, "textures", f"{name}_{kind}.{suffix}")
            if not to.exists():
                to.write_bytes(get(have[part]["1k"][suffix]["url"]))
                print(to.name, flush=True)
