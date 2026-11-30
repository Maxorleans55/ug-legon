#!/usr/bin/env bash
# Downloads University of Ghana (Legon) map data from OpenStreetMap via the Overpass API
# and saves it as ug-osm.json for the "Real Legon" mode.
# Map data © OpenStreetMap contributors, ODbL — https://www.openstreetmap.org/copyright
set -uo pipefail
cd "$(dirname "$0")/.."

ENDPOINTS=(
  "https://overpass-api.de/api/interpreter"
  "https://overpass.private.coffee/api/interpreter"
  "https://maps.mail.ru/osm/tools/overpass/api/interpreter"
  "https://overpass.kumi.systems/api/interpreter"
)

AREA_QUERY='[out:json][timeout:120][bbox:5.6300,-0.2080,5.6700,-0.1700];
(way["amenity"="university"]["name"="University of Ghana"];relation["amenity"="university"]["name"="University of Ghana"];)->.uni;
.uni out geom;
.uni map_to_area->.campus;
(way["building"](area.campus);relation["building"](area.campus);way["highway"](area.campus);way["leisure"](area.campus);way["landuse"](area.campus);way["natural"](area.campus);way["amenity"="parking"](area.campus);node["natural"="tree"](area.campus);node["barrier"="gate"](area.campus););
out geom;'

BBOX_QUERY='[out:json][timeout:120][bbox:5.6370,-0.2010,5.6620,-0.1780];
(way["building"];relation["building"];way["highway"];way["leisure"];way["landuse"];way["natural"];way["amenity"="parking"];node["natural"="tree"];node["barrier"="gate"];);
out geom;'

count_buildings() {
  python3 -c 'import json,sys
try:
  d=json.load(open(sys.argv[1])); print(sum(1 for e in d.get("elements",[]) if e.get("tags",{}).get("building")))
except Exception: print(0)' "$1"
}

run_query() {
  local query="$1" out="$2"
  for ep in "${ENDPOINTS[@]}"; do
    for attempt in 1 2; do
      echo "Overpass: $ep (attempt $attempt)"
      if curl -sS --fail --ipv4 --connect-timeout 15 --max-time 100 -H "User-Agent: ug-legon-christmas-3d (GitHub Actions)" \
           --data-urlencode "data=$query" "$ep" -o "$out"; then
        return 0
      fi
      sleep 5
    done
  done
  return 1
}

run_query "$AREA_QUERY" /tmp/ug-osm-area.json || true
n=$(count_buildings /tmp/ug-osm-area.json 2>/dev/null || echo 0)
echo "Campus-area query: $n buildings"
if [ "${n:-0}" -ge 50 ]; then
  mv /tmp/ug-osm-area.json ug-osm.json
else
  run_query "$BBOX_QUERY" /tmp/ug-osm-bbox.json || { echo "Overpass download failed; the site will fetch live instead."; exit 0; }
  n=$(count_buildings /tmp/ug-osm-bbox.json)
  echo "Bounding-box query: $n buildings"
  [ "${n:-0}" -gt 0 ] && mv /tmp/ug-osm-bbox.json ug-osm.json
fi
[ -f ug-osm.json ] && ls -la ug-osm.json
exit 0
