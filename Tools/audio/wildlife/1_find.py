"""Step 1: finds recordings of each species whose licence allows use in a game that is sold (CC0, CC BY)."""

import json
import time
import urllib.parse
import urllib.request
from pathlib import Path
from typing import Any

UA = {"User-Agent": "IdukkiGameTools/1.0 (open-world game; licence-checked sound search)"}


def get(u):
    for _k in range(3):
        try:
            return json.load(urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=40))
        except Exception as e:
            err = e
            time.sleep(4)
    print("ERR", u[:90], err)
    return {}


B = {
    "koel": "Eudynamys scolopaceus",
    "barbet_white_cheeked": "Psilopogon viridis",
    "barbet_coppersmith": "Psilopogon haemacephalus",
    "crow_house": "Corvus splendens",
    "crow_large": "Corvus macrorhynchos",
    "myna": "Acridotheres tristis",
    "bulbul_whiskered": "Pycnonotus jocosus",
    "bulbul_vented": "Pycnonotus cafer",
    "magpie_robin": "Copsychus saularis",
    "whistling_thrush": "Myophonus horsfieldii",
    "dove": "Spilopelia chinensis",
    "coucal": "Centropus sinensis",
    "tailorbird": "Orthotomus sutorius",
    "sunbird": "Leptocoma zeylonica",
    "parakeet": "Psittacula krameri",
    "kingfisher": "Halcyon smyrnensis",
    "cuckoo": "Cuculus micropterus",
    "hawk_cuckoo": "Hierococcyx varius",
    "babbler": "Argya striata",
    "drongo": "Dicrurus macrocercus",
    "racket_drongo": "Dicrurus paradiseus",
    "lapwing": "Vanellus indicus",
    "junglefowl": "Gallus sonneratii",
    "peafowl": "Pavo cristatus",
    "hornbill": "Ocyceros griseus",
    "kite": "Haliastur indus",
    "serpent_eagle": "Spilornis cheela",
    "oriole": "Oriolus kundoo",
    "treepie": "Dendrocitta vagabunda",
    "hill_myna": "Gracula indica",
    "scimitar_babbler": "Pomatorhinus horsfieldii",
    "iora": "Aegithina tiphia",
    "owlet": "Glaucidium radiatum",
    "nightjar": "Caprimulgus atripennis",
    "scops_owl": "Otus bakkamoena",
    "cicada": "Cicadidae",
    "cricket": "Gryllidae",
    "tree_cricket": "Oecanthidae",
    "frog_bush": "Raorchestes",
    "frog_tree": "Polypedates",
    "frog_cricket": "Minervarya",
}
out: dict[str, list[dict[str, Any]]] = {}
for k, n in B.items():
    t = get("https://api.inaturalist.org/v1/taxa?per_page=1&q=" + urllib.parse.quote(n)).get("results") or []
    time.sleep(1)
    rows: list[dict[str, Any]] = []
    if t:
        for place in ["&place_id=6681", ""] if t[0]["rank_level"] <= 10 else ["&place_id=6681"]:
            r = get(
                f"https://api.inaturalist.org/v1/observations?taxon_id={t[0]['id']}&sound_license=cc0,cc-by&quality_grade=research,needs_id&per_page=60&order_by=votes{place}"
            )
            time.sleep(1)
            for o in r.get("results", []):
                for s in o["sounds"]:
                    if s.get("license_code") in ("cc0", "cc-by") and s.get("file_url") and not any(x["url"] == s["file_url"] for x in rows):
                        rows.append(
                            {
                                "url": s["file_url"],
                                "lic": s["license_code"],
                                "credit": s.get("attribution"),
                                "obs": o["uri"],
                                "place": o.get("place_guess"),
                                "taxon": (o.get("taxon") or {}).get("name"),
                                "india": bool(place),
                                "grade": o["quality_grade"],
                            }
                        )
    out[k] = rows
    print(f"{k:22}{(t[0]['name'] if t else '-'):28} india {sum(r['india'] for r in rows):3}  all {len(rows)}", flush=True)
Path("found.json").write_text(json.dumps(out, indent=1), encoding="utf-8")
