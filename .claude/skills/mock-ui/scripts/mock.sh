#!/bin/bash
# Mock the pre-game screens of the Unity remake and save one PNG per screen.
#
#   mock.sh [out_dir] [screens]
#     out_dir  where PNGs + mock.txt go (default: captures/ui-mock)
#     screens  comma list (default: all): splash,login,register,create,create-female,create-colors,lobby,world,world-female
#   env: CLLT_MOCK_SIZE=2307x1080 (default, = game area of the 2400x1080 phone), UNITY=path to Unity binary,
#        CLLT_MOCK_PROJECT=mirror project to run in (default below).
#
# The user's Unity Editor usually has games/ open, and Unity refuses a second instance on the same project.
# So the run happens in a mirror copy (gitignored, under scratchpad/), after syncing Assets/Games and the
# GameAssets .meta files from games/. The mirror keeps its own Library, so only changed files re-import.
set -euo pipefail
ROOT=$(cd "$(dirname "$0")/../../../.." && pwd)
OUT=${1:-$ROOT/captures/ui-mock}
SCREENS=${2:-}
UNITY=${UNITY:-/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity}
DEFAULT_MIRROR=$ROOT/scratchpad/unity-import-y5bxta7p/checkout/games
[ -d "$DEFAULT_MIRROR" ] || DEFAULT_MIRROR=$ROOT/scratchpad/unity-mock/games
MIRROR=${CLLT_MOCK_PROJECT:-$DEFAULT_MIRROR}
SRC=$ROOT/games

if [ ! -d "$MIRROR/Assets" ]; then
  echo "Creating mirror project at $MIRROR (first import of ~2400 assets takes several minutes)"
  mkdir -p "$MIRROR"
  rsync -a --exclude Library --exclude Temp --exclude Logs --exclude Builds --exclude UserSettings "$SRC/" "$MIRROR/"
fi

# Code and generated assets: exact copy. Art: add/update only (the mirror may hold extra files).
rsync -a --delete "$SRC/Assets/Games/" "$MIRROR/Assets/Games/"
rsync -a "$SRC/Assets/GameAssets/" "$MIRROR/Assets/GameAssets/"
rsync -a "$SRC/Packages/" "$MIRROR/Packages/"
rsync -a "$SRC/ProjectSettings/" "$MIRROR/ProjectSettings/"

if [ -f "$MIRROR/Temp/UnityLockfile" ] && pgrep -f "projectPath.*$MIRROR" >/dev/null; then
  echo "Mirror project is open in another Unity instance: $MIRROR" >&2; exit 2
fi

mkdir -p "$OUT"
# Unity runs with the mirror as its working directory: a relative OUT would write the screenshots into the mirror.
OUT=$(cd "$OUT" && pwd)
rm -f "$OUT/mock.txt"
# World screens build the server's Map packet from the server's map layouts (UiMock.MapsDir).
export CLLT_MAPS_DIR="$ROOT/game-server/data/maps"
echo "Running Unity in batch mode ($MIRROR) -> $OUT"
set +e
CLLT_MOCK_OUT="$OUT" CLLT_MOCK_SCREENS="$SCREENS" "$UNITY" -batchmode -projectPath "$MIRROR" \
  -executeMethod Games.EditorTools.UiMock.Batch -logFile "$OUT/unity.log"
CODE=$?
set -e
if [ -f "$OUT/mock.txt" ]; then cat "$OUT/mock.txt"; else
  echo "No mock.txt: Unity stopped before the mock ran. Compile errors:" >&2
  grep -E "error CS|Exception" "$OUT/unity.log" | head -20 >&2
fi
exit $CODE
