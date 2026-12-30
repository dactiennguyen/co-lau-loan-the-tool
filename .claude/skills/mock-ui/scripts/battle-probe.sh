#!/bin/bash
# Play real battles in the Unity client against a LOCAL game-server and log every BattleFlow event (BattleProbe.cs).
#
#   battle-probe.sh [out_dir] [scenarios]
#     out_dir    default: captures/battle-probe/<yyyymmdd-hhmmss>
#     scenarios  comma list of normal,auto,timed (default: all three), or trials alone (Thập Nhị Ải; needs PROBE_DATA)
#   env: PROBE_WT       worktree whose games/ and game-server/ are used (default: this checkout)
#        PROBE_MIRROR   Unity mirror project (default: /Volumes/D/TEST/unity-mirror-battle-probe; never games/ itself)
#        SEED_LIBRARY   Library to seed a new mirror with (saves the first import)
#        GAME_SERVER_BIN prebuilt game-server (default: $PROBE_WT/game-server/target/debug/game-server)
#        PROBE_DATA     world.toml for the server (default: the worktree's); trials needs one with [trials] enabled = true
#        PROBE_PORT / PROBE_ADMIN_PORT  default 27877 / 27880 (NetTests use 27777)
#        UNITY          Unity binary
#        PROBE_TIMEOUT_MIN  whole-run limit in minutes (default 40), counted from BattleProbe.Batch (after Unity's startup
#                       and import): BattleProbe exits itself at this limit, the script kills Unity and the server
#                       PROBE_KILL_GRACE_MIN (default 5) minutes later
#        PROBE_IMPORT_MIN   limit for Unity's startup + import before Batch runs (default 60)
# Output: events.log (timestamped events), verdicts.txt (PASS/FAIL/UNVERIFIED per check), NN-*.png, unity.log, server.log.
# The server runs in memory with throwaway accounts and is killed at the end. Never point this at dev/production.
# The mirror's productName gets the suffix " probe" (BattleProbe.ProductSuffix): Editor PlayerPrefs and persistentDataPath follow
# company + product name, so the mirror never reads or writes the prefs of the user's open games/ Editor (net mode, Ghi nhớ).
set -uo pipefail
ROOT=$(cd "$(dirname "$0")/../../../.." && pwd)
WT=${PROBE_WT:-$ROOT}
OUT=${1:-$ROOT/captures/battle-probe/$(date +%Y%m%d-%H%M%S)}
SCEN=${2:-normal,auto,timed}
MIRROR=${PROBE_MIRROR:-/Volumes/D/TEST/unity-mirror-battle-probe}; MIRROR=${MIRROR%/}
UNITY=${UNITY:-/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity}
BIN=${GAME_SERVER_BIN:-$WT/game-server/target/debug/game-server}
PORT=${PROBE_PORT:-27877}; APORT=${PROBE_ADMIN_PORT:-27880}
ADMIN_USER=ci-tester; ADMIN_PASS=ci-local-only-password   # local CI test value, in-memory server only
LIMIT_MIN=${PROBE_TIMEOUT_MIN:-40}; GRACE_MIN=${PROBE_KILL_GRACE_MIN:-5}; IMPORT_MIN=${PROBE_IMPORT_MIN:-60}
for v in "PROBE_TIMEOUT_MIN=$LIMIT_MIN" "PROBE_KILL_GRACE_MIN=$GRACE_MIN" "PROBE_IMPORT_MIN=$IMPORT_MIN"; do
  [[ "${v#*=}" =~ ^[1-9][0-9]*$ ]] || { [ "$v" = "PROBE_KILL_GRACE_MIN=0" ] || { echo "$v: need a whole number of minutes" >&2; exit 2; }; }
done
SUFFIX=" probe"

case "$MIRROR" in */games|*/games/) echo "Refusing to run Unity in a games/ checkout: $MIRROR" >&2; exit 2;; esac
[ -x "$BIN" ] || { echo "no game-server binary: $BIN (cargo build in $WT/game-server, or set GAME_SERVER_BIN)" >&2; exit 2; }
for p in $PORT $APORT; do
  if lsof -nP -iTCP:$p -sTCP:LISTEN >/dev/null 2>&1; then echo "port $p busy" >&2; exit 2; fi
done
# Before touching the mirror: another Unity on it would see its files rewritten under it.
if pgrep -if "projectPath $MIRROR( |$)" >/dev/null || lsof "$MIRROR/Temp/UnityLockfile" >/dev/null 2>&1; then
  echo "mirror is open in another Unity: $MIRROR" >&2; exit 2
fi
mkdir -p "$OUT"

SPID=; UPID=
cleanup() {
  if [ -n "$UPID" ] && kill -0 "$UPID" 2>/dev/null; then
    kill "$UPID" 2>/dev/null
    for _ in 1 2 3 4 5 6 7 8 9 10; do kill -0 "$UPID" 2>/dev/null || break; sleep 1; done
    kill -9 "$UPID" 2>/dev/null
  fi
  [ -n "$SPID" ] && kill "$SPID" 2>/dev/null
}
trap cleanup EXIT
trap 'exit 130' INT TERM HUP

# Mirror: exact copy of the worktree's Assets/Packages/ProjectSettings, own Library (seeded once), own product name.
mkdir -p "$MIRROR"
if [ ! -d "$MIRROR/Library" ] && [ -n "${SEED_LIBRARY:-}" ] && [ -d "$SEED_LIBRARY" ]; then rsync -a "$SEED_LIBRARY/" "$MIRROR/Library/"; fi
rsync -a --delete "$WT/games/Assets/" "$MIRROR/Assets/" && rsync -a --delete "$WT/games/Packages/" "$MIRROR/Packages/" &&
  rsync -a "$WT/games/ProjectSettings/" "$MIRROR/ProjectSettings/" || { echo "rsync into the mirror failed" >&2; exit 1; }
PS="$MIRROR/ProjectSettings/ProjectSettings.asset"
SUFFIX="$SUFFIX" perl -i -pe 's/^(  productName: .*?)(?:\Q$ENV{SUFFIX}\E)?$/$1$ENV{SUFFIX}/' "$PS"
PRODUCT=$(perl -ne 'print $1 if /^  productName: (.*)$/' "$PS")
case "$PRODUCT" in *"$SUFFIX") ;; *) echo "could not set the mirror productName (got '$PRODUCT'): refusing to share the Editor's PlayerPrefs" >&2; exit 2;; esac
echo "mirror product: $PRODUCT (own PlayerPrefs: ~/Library/Preferences/unity.<company>.$PRODUCT.plist)"

# Local in-memory server (no DATABASE_URL), maps from the worktree.
( cd "$WT/game-server" && GAME_MAPS="$PWD/data/maps" GAME_DATA="${PROBE_DATA:-$PWD/data/world.toml}" GAME_SERVER_ADDR=127.0.0.1:$PORT \
  GAME_ADMIN_ADDR=127.0.0.1:$APORT GAME_ADMIN_USER=$ADMIN_USER GAME_ADMIN_PASSWORD=$ADMIN_PASS GAME_CONNS_PER_IP=0 GAME_REGISTERS_PER_IP=0 \
  exec env -u DATABASE_URL "$BIN" ) > "$OUT/server.log" 2>&1 &
SPID=$!
for i in $(seq 1 60); do curl -s -o /dev/null "http://127.0.0.1:$APORT/swagger/doc.json" && break; sleep 1; done
kill -0 $SPID 2>/dev/null || { echo "server did not start:" >&2; tail -5 "$OUT/server.log" >&2; exit 1; }
echo "server pid $SPID on $PORT/$APORT; Unity in $MIRROR -> $OUT"

# Batch mode WITH graphics (screenshots render through the camera, as mock.sh).
rm -f "$OUT/started"
PROBE_OUT="$OUT" PROBE_SCENARIOS="$SCEN" PROBE_SERVER_URI="tcp://127.0.0.1:$PORT" PROBE_ADMIN_URI="http://127.0.0.1:$APORT" \
PROBE_ADMIN_USER=$ADMIN_USER PROBE_ADMIN_PASSWORD=$ADMIN_PASS PROBE_TIMEOUT_MIN=$LIMIT_MIN CLLT_MAPS_DIR="$WT/game-server/data/maps" \
  "$UNITY" -batchmode -projectPath "$MIRROR" -executeMethod Games.EditorTools.BattleProbe.Batch -logFile "$OUT/unity.log" &
UPID=$!
# Two clocks: startup + import until BattleProbe.Batch writes "started", then the run limit + grace from that moment.
END=$(( $(date +%s) + IMPORT_MIN * 60 )); WHAT="startup/import over $IMPORT_MIN min"; STARTED=
while kill -0 "$UPID" 2>/dev/null && [ "$(date +%s)" -lt "$END" ]; do
  if [ -z "$STARTED" ] && [ -f "$OUT/started" ]; then
    STARTED=1; END=$(( $(date +%s) + (LIMIT_MIN + GRACE_MIN) * 60 )); WHAT="run over $((LIMIT_MIN + GRACE_MIN)) min"
  fi
  sleep 2
done
if kill -0 "$UPID" 2>/dev/null; then
  echo "timeout: $WHAT, killing Unity and the server" >&2
  cleanup; CODE=124
else
  wait "$UPID"; CODE=$?
fi
UPID=
if [ -f "$OUT/verdicts.txt" ]; then cat "$OUT/verdicts.txt"; else
  echo "no verdicts.txt (Unity exit $CODE); compile errors / refusal / last lines:" >&2
  grep -E "error CS|BattleProbe từ chối|BattleProbe: hết giờ" "$OUT/unity.log" | head -20 >&2; tail -20 "$OUT/unity.log" >&2
fi
exit $CODE
