#!/usr/bin/env bash
# Downloads open elevation tiles (AWS Terrain Tiles, Terrarium format) covering Legon
# into terrain/ so the "Real Legon" mode can show the real hills.
# Data: Mapzen/Linux Foundation Terrain Tiles (SRTM and other public sources),
# https://registry.opendata.aws/terrain-tiles/
set -uo pipefail
cd "$(dirname "$0")/.."
Z=15
mkdir -p terrain
python3 - "$Z" <<'PY' > /tmp/ug-tiles.txt
import math, sys
z = int(sys.argv[1])
def tile(lat, lon):
    n = 2 ** z
    x = (lon + 180) / 360 * n
    y = (1 - math.log(math.tan(math.radians(lat)) + 1 / math.cos(math.radians(lat))) / math.pi) / 2 * n
    return int(x), int(y)
x0, y0 = tile(5.6620, -0.2010)
x1, y1 = tile(5.6370, -0.1780)
for x in range(x0, x1 + 1):
    for y in range(y0, y1 + 1):
        print(x, y)
PY
ok=0; files=()
while read -r x y; do
  f="terrain/${Z}_${x}_${y}.png"
  if curl -sS --fail --ipv4 --connect-timeout 15 --max-time 60 -o "$f" \
       "https://s3.amazonaws.com/elevation-tiles-prod/terrarium/${Z}/${x}/${y}.png"; then
    ok=$((ok+1)); files+=("{\"x\":$x,\"y\":$y,\"file\":\"$f\"}")
  else
    echo "Tile $Z/$x/$y failed"
  fi
done < /tmp/ug-tiles.txt
if [ "$ok" -gt 0 ]; then
  (IFS=,; echo "{\"zoom\":$Z,\"tiles\":[${files[*]}]}") > terrain/index.json
  echo "Downloaded $ok terrain tiles"
else
  echo "Terrain download failed; the site will try live tiles or stay flat."
fi
exit 0
