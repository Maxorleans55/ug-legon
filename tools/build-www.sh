#!/usr/bin/env bash
# Copies the static site into www/ for the Android app (Capacitor).
# Run tools/fetch-osm.sh, tools/fetch-terrain.sh and tools/build-santa.sh first
# (with SANTA_BASE_PATH=/santa/) to bundle map data, terrain and Santa's Village.
set -euo pipefail
cd "$(dirname "$0")/.."
rm -rf www && mkdir -p www
cp index.html manifest.webmanifest city3d.js ug-campus.js ug-photos.js ug-osm.js ug-santa.js ug-icons.js ug-guide.js ug-game.js ug-responsive.js ug-install.js three.min.js OrbitControls.js www/
for f in music.mp3 card-photo.jpg ascii-tree.html ascii-tulips.html ug-osm.json; do [ -f "$f" ] && cp "$f" www/; done
for d in assets vendor terrain santa; do [ -d "$d" ] && cp -r "$d" www/; done
echo "www/ ready: $(du -sh www | cut -f1)"
