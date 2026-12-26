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
| Trees, palm, cardamom, jeep models | `Game/Assets/_Project/Art/Vegetation/Models/`, `Art/Vehicles/Jeep/` | this project | project licence | built by `Tools/blender/make_trees.py`, `make_jeep.py` | original work |
| Canopy, water-ripple and sky-data files | `Game/Assets/_Project/Art/Environment/` | this project | project licence | built by `Tools/assets/make_environment_data.py` | original work, sky data derived from the CC0 sky above |
