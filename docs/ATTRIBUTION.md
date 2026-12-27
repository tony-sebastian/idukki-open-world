# Attribution

## World data
- Elevation: produced using Copernicus WorldDEM-30 (c) DLR e.V. 2010-2014 and (c) Airbus Defence and Space GmbH
  2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved.
- Map data: (c) OpenStreetMap contributors, available under the Open Database License (ODbL) 1.0.
  https://www.openstreetmap.org/copyright
- Land cover: (c) ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by
  ESA WorldCover consortium, licensed CC BY 4.0. https://esa-worldcover.org

## Agent skills (not shipped in the game)
Referenced as git submodules under `.claude/skills/idukki-game/external/`; none of their content is copied into this repository.
- Unity-Technologies/skills: Unity Companion License. tjboudreaux/cc-plugin-unity-gamedev: MIT.
  Besty0728/Unity-Skills: MIT. gamedev-skills/awesome-gamedev-agent-skills: Apache 2.0.

## Engine and packages
- Unity 6.3 LTS, Universal Render Pipeline, Input System, Cinemachine (Unity Technologies, Unity terms).

## Art and audio
No audio is in the project yet. Every asset gets a row here before it is committed.
All Poly Haven and ambientCG assets are CC0 (public domain); attribution is given by choice.

| Asset | Path | Author | Licence | Source URL | Changes made |
|---|---|---|---|---|---|
| Ground, road, wall, roof, door and bark textures (`forest_leaves_03`, `brown_mud_leaves_01`, `forrest_ground_01`, `rock_face_03`, `red_laterite_soil_stones`, `asphalt_02`, `stony_dirt_path`, `painted_plaster_wall`, `clay_roof_tiles_02`, `corrugated_iron`, `concrete_floor_worn_001`, `rough_pine_door`, `bark_brown_02`, `palm_tree_bark`) | `Game/Assets/_Project/Art/ThirdParty/PolyHaven/<Name>/` | Poly Haven | CC0 | https://polyhaven.com/a/<id> | 1k (asphalt 2k); mask map repacked (metallic, occlusion, height, smoothness) by `Tools/assets/fetch_polyhaven.py` |
| Sky `kloofendal_48d_partly_cloudy_puresky` | `Game/Assets/_Project/Art/ThirdParty/PolyHaven/Sky/HDR_PartlyCloudy.hdr` | Poly Haven | CC0 | https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky | 4k, unchanged |
| Leaf and grass scans `LeafSet022`, `Foliage008`, `Foliage001` | composed into `Game/Assets/_Project/Art/Vegetation/Textures/T_*_Albedo.png` | ambientCG | CC0 | https://ambientcg.com/a/<id> | cut out, tinted and arranged by `Tools/assets/make_foliage_textures.py` |
| Human body, skeleton and skin weights (MakeHuman base mesh and targets, MPFB2 `mixamo_unity` rig) | `Game/Assets/_Project/Art/Characters/Human_A/SM_Character_Human_A.fbx` | MakeHuman community | CC0 | https://github.com/makehumancommunity/mpfb2 (`LICENSE.ASSETS.md`) | proportions set, posed, clothed and exported by `Tools/blender/make_human.py` |
| Skin `young_asian_male`, eyes `low-poly`, `eyebrow006`, `eyelashes02`, hair `short04`, clothes `male_casualsuit03`, `shoes01` | `Game/Assets/_Project/Art/Characters/Human_A/` (mesh parts and `T_Human_A_*.png`) | MakeHuman community (system assets pack) | CC0 ("explicitly released as CC0 in september 2020", stated in each asset file) | https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/ | skin tinted, textures resized, hidden skin removed |
| Motion capture clips 07_01 (walk), 16_55 (run), 82_08 (standing), 14_30 (seated) | `Game/Assets/_Project/Art/Characters/Human_A/Animations/ANIM_Human_*.fbx` | Carnegie Mellon University Graphics Lab; BVH conversion by B. Hahne | "free for use in research and commercial projects worldwide" | http://mocap.cs.cmu.edu, https://github.com/una-dinosauria/cmu-mocap | cut to loops, resampled, scaled by `Tools/blender/make_human_anims.py` |
| Trees, palm, cardamom, jeep and auto rickshaw models | `Game/Assets/_Project/Art/Vegetation/Models/`, `Art/Vehicles/Jeep/`, `Art/Vehicles/Auto/` | this project | project licence | built by `Tools/blender/make_trees.py`, `make_jeep.py`, `make_auto.py` | original work, modelled from published dimensions; no maker's badge or name is shown |
| Canopy, water-ripple and sky-data files | `Game/Assets/_Project/Art/Environment/` | this project | project licence | built by `Tools/assets/make_environment_data.py` | original work, sky data derived from the CC0 sky above |

## Acknowledgment asked for by a source
The motion data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.
