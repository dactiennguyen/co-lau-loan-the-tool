#!/bin/bash
# Run the full EditMode suite of a worktree in its own mirror project (never the user's open games/ project).
#   unity-tests.sh <worktree> <mirror-dir> [results.xml]
# - copies <worktree>/games/{Assets,Packages,ProjectSettings} into <mirror-dir> (Library kept between runs;
#   seeded from SEED_LIBRARY when the mirror has none, which saves the 20-minute first import)
# - puts <worktree>/game-server/tests/vectors/*.txt (protocol.txt, battle-replay.txt) at <mirror-dir>/../game-server/tests/vectors/
#   (the protocol and replay tests read them from there)
# - prints total/passed/failed/skipped and the failing test names
# Net*Tests need a live server and skip; 0 failed is the bar.
set -euo pipefail
WT=$(cd "$1" && pwd); M=$2; OUT=${3:-$M.results.xml}
UNITY=${UNITY:-/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity}
MAPS=${CLLT_MAPS_DIR:-/Volumes/D/TEST/co-lau-loan-the/game-server/data/maps}
mkdir -p "$M"
if [ ! -d "$M/Library" ] && [ -n "${SEED_LIBRARY:-}" ] && [ -d "$SEED_LIBRARY" ]; then
  rsync -a "$SEED_LIBRARY/" "$M/Library/"
fi
rsync -a --delete "$WT/games/Assets/" "$M/Assets/"
rsync -a --delete "$WT/games/Packages/" "$M/Packages/"
rsync -a "$WT/games/ProjectSettings/" "$M/ProjectSettings/"
if [ -d "$WT/game-server/tests/vectors" ]; then
  mkdir -p "$M/../game-server/tests/vectors"
  cp "$WT"/game-server/tests/vectors/*.txt "$M/../game-server/tests/vectors/"
fi
CLLT_MAPS_DIR="$MAPS" "$UNITY" -batchmode -nographics -projectPath "$M" -runTests -testPlatform EditMode \
  -testResults "$OUT" -logFile "$OUT.log" || true
if [ ! -f "$OUT" ]; then echo "no results; see $OUT.log (compile error?)"; grep -m5 "error CS" "$OUT.log" || true; exit 1; fi
grep -o '<test-run [^>]*' "$OUT" | grep -o 'total="[0-9]*"\|passed="[0-9]*"\|failed="[0-9]*"\|skipped="[0-9]*"' | tr '\n' ' '; echo
grep -o '<test-case [^>]*result="Failed"[^>]*' "$OUT" | grep -o 'fullname="[^"]*"' || true
