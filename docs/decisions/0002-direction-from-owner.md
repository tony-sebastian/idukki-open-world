# 0002 - Creative and production direction

Date: 2026-12-26. Status: accepted. Source: answers from the project owner.

| Question | Decision |
|---|---|
| Time period | Present day. |
| Spoken language | Malayalam, with English subtitles. |
| Art source | Free CC0 libraries now; Blender models from the owner's friends later; models may also be built in Blender by the agent. All follow `docs/standards/ART.md`. |
| Look and feel | Realistic, never cartoonish. From the first scene, driving must feel real: vehicle physics, camera behaviour, first-person and third-person views. This is the top priority after the ground. |
| Home region | Perinjamkutty, Melechinnar, Manjappara, Karithodu, Kailasam, Ponnamala, Parathodu, Panickankudy and Mullarikudy, in one continuous map. |
| River | The main river runs from Melechinnar through Perinjamkutty towards Murickassery. Water must never flow uphill. |
| Scale | True 1:1 scale; views must feel like the real place. |
| Dev tools | Every build carries god mode (free flight) for inspecting the world. |
| Music | Original, composed in code on top of the owner's existing music workflow, Kerala-rooted (see `docs/standards/AUDIO.md`). |

## Map imagery
The owner asked to build from Google Maps and Street View. Decision: Google imagery may be viewed as a visual
reference by a person, the same way an artist looks at photographs, but no terrain, depth, tiles, measurements
or textures are extracted from it, and nothing from it is stored in the repository. Geometry comes from open
data; appearance comes from the owner's and friends' own photos, Mapillary, and local knowledge.
