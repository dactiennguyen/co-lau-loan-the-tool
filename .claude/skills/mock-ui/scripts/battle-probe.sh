#!/bin/bash
# Play real battles in the Unity client against a LOCAL game-server and log every BattleFlow event (BattleProbe.cs).
#
#   battle-probe.sh [out_dir] [scenarios]
#     out_dir    default: captures/battle-probe/<yyyymmdd-hhmmss>
#     scenarios  comma list of normal,auto,timed (default: all three)
#   env: PROBE_WT       worktree whose games/ and game-server/ are used (default: this checkout)
#        PROBE_MIRROR   Unity mirror project (default: /Volumes/D/TEST/unity-mirror-battle-probe; never games/ itself)
#        SEED_LIBRARY   Library to seed a new mirror with (saves the first import)
#        GAME_SERVER_BIN prebuilt game-server (default: $PROBE_WT/game-server/target/debug/game-server)
#        PROBE_PORT / PROBE_ADMIN_PORT  default 27877 / 27880 (NetTests use 27777)
#        UNITY          Unity binary
# Output: events.log (timestamped events), verdicts.txt (PASS/FAIL/UNVERIFIED per check), NN-*.png, unity.log, server.log.
# The server runs in memory with throwaway accounts and is killed at the end. Never point this at dev/production.
set -uo pipefail
ROOT=$(cd "$(dirname "$0")/../../../.." && pwd)
WT=${PROBE_WT:-$ROOT}
OUT=${1:-$ROOT/captures/battle-probe/$(date +%Y%m%d-%H%M%S)}
SCEN=${2:-normal,auto,timed}
MIRROR=${PROBE_MIRROR:-/Volumes/D/TEST/unity-mirror-battle-probe}
UNITY=${UNITY:-/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity}
BIN=${GAME_SERVER_BIN:-$WT/game-server/target/debug/game-server}
PORT=${PROBE_PORT:-27877}; APORT=${PROBE_ADMIN_PORT:-27880}
ADMIN_USER=ci-tester; ADMIN_PASS=ci-local-only-password   # local CI test value, in-memory server only

case "$MIRROR" in */games|*/games/) echo "Refusing to run Unity in a games/ checkout: $MIRROR" >&2; exit 2;; esac
[ -x "$BIN" ] || { echo "no game-server binary: $BIN (cargo build in $WT/game-server, or set GAME_SERVER_BIN)" >&2; exit 2; }
for p in $PORT $APORT; do
  if lsof -nP -iTCP:$p -sTCP:LISTEN >/dev/null 2>&1; then echo "port $p busy" >&2; exit 2; fi
done
mkdir -p "$OUT"

# Mirror: exact copy of the worktree's Assets/Packages/ProjectSettings, own Library (seeded once).
mkdir -p "$MIRROR"
if [ ! -d "$MIRROR/Library" ] && [ -n "${SEED_LIBRARY:-}" ] && [ -d "$SEED_LIBRARY" ]; then rsync -a "$SEED_LIBRARY/" "$MIRROR/Library/"; fi
rsync -a --delete "$WT/games/Assets/" "$MIRROR/Assets/"
rsync -a --delete "$WT/games/Packages/" "$MIRROR/Packages/"
rsync -a "$WT/games/ProjectSettings/" "$MIRROR/ProjectSettings/"
if [ -f "$MIRROR/Temp/UnityLockfile" ] && pgrep -f "projectPath $MIRROR" >/dev/null; then echo "mirror is open in another Unity: $MIRROR" >&2; exit 2; fi

# Local in-memory server (no DATABASE_URL), maps from the worktree.
( cd "$WT/game-server" && GAME_MAPS="$PWD/data/maps" GAME_DATA="$PWD/data/world.toml" GAME_SERVER_ADDR=127.0.0.1:$PORT \
  GAME_ADMIN_ADDR=127.0.0.1:$APORT GAME_ADMIN_USER=$ADMIN_USER GAME_ADMIN_PASSWORD=$ADMIN_PASS GAME_CONNS_PER_IP=0 GAME_REGISTERS_PER_IP=0 \
  exec env -u DATABASE_URL "$BIN" ) > "$OUT/server.log" 2>&1 &
SPID=$!
trap 'kill $SPID 2>/dev/null' EXIT
for i in $(seq 1 60); do curl -s -o /dev/null "http://127.0.0.1:$APORT/swagger/doc.json" && break; sleep 1; done
kill -0 $SPID 2>/dev/null || { echo "server did not start:" >&2; tail -5 "$OUT/server.log" >&2; exit 1; }
echo "server pid $SPID on $PORT/$APORT; Unity in $MIRROR -> $OUT"

# Batch mode WITH graphics (screenshots render through the camera, as mock.sh).
PROBE_OUT="$OUT" PROBE_SCENARIOS="$SCEN" PROBE_SERVER_URI="tcp://127.0.0.1:$PORT" PROBE_ADMIN_URI="http://127.0.0.1:$APORT" \
PROBE_ADMIN_USER=$ADMIN_USER PROBE_ADMIN_PASSWORD=$ADMIN_PASS CLLT_MAPS_DIR="$WT/game-server/data/maps" \
  "$UNITY" -batchmode -projectPath "$MIRROR" -executeMethod Games.EditorTools.BattleProbe.Batch -logFile "$OUT/unity.log"
CODE=$?
if [ -f "$OUT/verdicts.txt" ]; then cat "$OUT/verdicts.txt"; else
  echo "no verdicts.txt (Unity exit $CODE); compile errors / last lines:" >&2
  grep -E "error CS" "$OUT/unity.log" | head -20 >&2; tail -20 "$OUT/unity.log" >&2
fi
exit $CODE
