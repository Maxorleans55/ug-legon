#!/usr/bin/env bash
# Builds "Santa Is Coming" (https://github.com/Puppo/santa-is-coming, MIT, by Luca Del Puppo)
# into ./santa so it is served at <site>/santa/ next to the Christmas Village.
# Pinned to a tested commit; bump SANTA_REF to update.
set -uo pipefail
cd "$(dirname "$0")/.."
SANTA_REPO="https://github.com/Puppo/santa-is-coming.git"
SANTA_REF="e9aa4513227999c07e874867918dc1a30d83fc5a"
BASE="${SANTA_BASE_PATH:-/ug-legon/santa/}"

work="$(mktemp -d)"
git clone -q "$SANTA_REPO" "$work/santa" || { echo "Clone failed"; exit 0; }
cd "$work/santa" && git checkout -q "$SANTA_REF" || { echo "Checkout failed"; exit 0; }
npx -y pnpm@9.5.0 install --frozen-lockfile || { echo "Install failed"; exit 0; }
BASE_PATH="$BASE" npx -y pnpm@9.5.0 run build || { echo "Build failed; the village will link to the live Santa site instead."; exit 0; }
cd - >/dev/null
rm -rf santa && cp -r "$work/santa/dist" santa
cp "$work/santa/LICENSE" santa/LICENSE.txt
cp "$work/santa/CREDITS.md" santa/CREDITS.md
echo "Santa's Village built into ./santa for base $BASE"
exit 0
