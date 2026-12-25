#!/usr/bin/env bash
# Downloads the named campus places the Unity game needs as landmarks (Main Gate, University Avenue,
# Commonwealth Hall, the Athletic Oval, the Sports Stadium, the Night Market, the Botanical Gardens...)
# and saves them as ug-osm-landmarks.json. Kept separate from fetch-osm.sh so the web app's data is unchanged.
# Map data © OpenStreetMap contributors, ODbL — https://www.openstreetmap.org/copyright
set -uo pipefail
cd "$(dirname "$0")/.."

ENDPOINTS=(
  "https://overpass-api.de/api/interpreter"
  "https://overpass.private.coffee/api/interpreter"
  "https://maps.mail.ru/osm/tools/overpass/api/interpreter"
  "https://overpass.kumi.systems/api/interpreter"
)

QUERY='[out:json][timeout:90][bbox:5.6300,-0.2080,5.6700,-0.1700];
(
  nwr["name"~"commonwealth|vandal|botanical|night ?market|stadium|athletic|oval|main gate|university avenue|university square|central cafeteria|balme|great hall",i];
  nwr["leisure"~"^(stadium|track|sports_centre|garden|park)$"];
  nwr["amenity"="marketplace"];
  node["barrier"="gate"];
);
out geom;'

for ep in "${ENDPOINTS[@]}"; do
  for attempt in 1 2; do
    echo "Overpass: $ep (attempt $attempt)"
    if curl -sS --fail --ipv4 --connect-timeout 15 --max-time 100 -H "User-Agent: ug-legon-christmas-3d (GitHub Actions)" \
         --data-urlencode "data=$QUERY" "$ep" -o /tmp/ug-osm-landmarks.json \
       && python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); assert d.get("elements") is not None' /tmp/ug-osm-landmarks.json; then
      mv /tmp/ug-osm-landmarks.json ug-osm-landmarks.json
      python3 -c 'import json; d=json.load(open("ug-osm-landmarks.json")); print(len(d["elements"]), "landmark elements")'
      exit 0
    fi
    sleep 5
  done
done
echo "Landmark download failed; the converter will use the main map data only."
exit 0
