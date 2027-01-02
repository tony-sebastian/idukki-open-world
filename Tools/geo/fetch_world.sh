#!/bin/bash
# Downloads the open data the world is built from into a folder outside the repository (about 400 MB), then builds WorldData/idukki from it.
#   Tools/geo/fetch_world.sh [folder]      default /tmp/geo; what is already there is not fetched again
# Elevation: Copernicus DEM GLO-30. Land cover: ESA WorldCover 2021. Roads, rivers, buildings, names: OpenStreetMap, in pieces its API allows, one every 1.5 s.
set -e
ROOT=$(git -C "$(dirname "$0")" rev-parse --show-toplevel); GEO=${1:-/tmp/geo}; mkdir -p "$GEO/osm"; cd "$GEO"
for t in N09_00_E076 N09_00_E077 N10_00_E076 N10_00_E077; do
  f=Copernicus_DSM_COG_10_${t}_00_DEM; [ -s $f.tif ] || curl -fsS -o $f.tif https://copernicus-dem-30m.s3.amazonaws.com/$f/$f.tif
done
[ -s ESA_WorldCover_N09E075_Map.tif ] || curl -fsS -o ESA_WorldCover_N09E075_Map.tif https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/map/ESA_WorldCover_10m_2021_v200_N09E075_Map.tif
for s in 9.68 9.75 9.82 9.89 9.96 10.03; do n=$(python3 -c "print(f'{min(10.10, $s + 0.07):.4f}')"); for w in 76.89 76.96 77.03 77.10 77.17; do
  e=$(python3 -c "print(f'{$w + 0.07:.4f}')"); f=$(printf 'osm/%.4f_%.4f_%s_%s.osm' "$w" "$s" "$e" "$n"); [ -s "$f" ] && continue
  curl -fsS -A "idukki-open-world (github tony-sebastian)" -o "$f" "https://api.openstreetmap.org/api/0.6/map?bbox=$w,$s,$e,$n"; sleep 1.5
done; done
python3 "$ROOT/Tools/geo/build_world.py" --osm-dir osm --dem Copernicus_*.tif --landcover ESA_WorldCover_N09E075_Map.tif --out "$ROOT/WorldData/idukki" \
  --south 9.73 --west 76.93063917420898 --middle 9.841138 --tiles-x 13 --tiles-z 16 \
  --squares "5-12,0-11 1-4,6 2-4,5 3-4,11 3-7,12 2-5,13 1-3,14 0-2,15 1-2,12 1,13 4-5,14 4-5,15"      # the first country, the Idukki dams, Ponmudi, Kallarkutty and Adimali, then the Lower Periyar and Sengulam dams
python3 "$ROOT/Tools/assets/make_sign_atlas.py"
