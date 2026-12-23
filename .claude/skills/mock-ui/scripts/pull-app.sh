#!/bin/bash
# Pull the game binary installed on the phone and prepare it for reading. Read-only on the phone (pm path,
# dumpsys, adb pull); the game keeps running. Ask the user before using the phone.
#
#   pull-app.sh [out_dir] [serial]
#     out_dir  default captures/apk-<versionName>-vc<versionCode>   (captures/ is gitignored)
#
# Result:
#   OUT/*.apk                         base + split APKs as installed
#   OUT/lib/libgdx-flashds.so         protected Java bodies compiled to arm64 (read with native.py)
#   OUT/jadx/                         decompiled Java (constructors, static fields, class shapes)
#   OUT/version.txt
set -euo pipefail
PKG=com.lotasoft.colauloanthe
ROOT=$(cd "$(dirname "$0")/../../../.." && pwd)
ADB=${ADB:-$HOME/Library/Android/sdk/platform-tools/adb}
SERIAL=${2:-${ANDROID_SERIAL:-$("$ADB" devices | awk 'NR > 1 && $2 == "device" { print $1; exit }')}}
[ -n "$SERIAL" ] || { echo "no adb device; pass the serial" >&2; exit 1; }
A() { "$ADB" -s "$SERIAL" "$@"; }

VN=$(A shell dumpsys package $PKG | awk -F= '/versionName=/{print $2; exit}' | tr -d '\r')
VC=$(A shell dumpsys package $PKG | awk '/versionCode=/{sub(/.*versionCode=/,""); print $1; exit}' | tr -d '\r')
OUT=${1:-$ROOT/captures/apk-$VN-vc$VC}
mkdir -p "$OUT/lib"
echo "$PKG $VN (versionCode $VC) from $SERIAL" | tee "$OUT/version.txt"

for p in $(A shell pm path $PKG | tr -d '\r' | sed 's/^package://'); do
  A pull "$p" "$OUT/$(basename "$p")" >/dev/null
  echo "pulled $(basename "$p")"
done

SPLIT=$(ls "$OUT"/split_config.arm64_v8a.apk 2>/dev/null || true)
SRC=${SPLIT:-$OUT/base.apk}
unzip -o -j -q "$SRC" 'lib/arm64-v8a/*.so' -d "$OUT/lib" || echo "no arm64 libs in $SRC" >&2
ls -la "$OUT/lib"

if command -v jadx >/dev/null; then
  echo "jadx (several minutes)..."
  jadx -d "$OUT/jadx" --no-res -j 8 "$OUT/base.apk" >/dev/null 2>&1 || true   # exits 3 on partial errors
  echo "jadx: $(find "$OUT/jadx" -name '*.java' | wc -l | tr -d ' ') classes"
else
  echo "jadx not installed (brew install jadx)" >&2
fi
echo "done: $OUT"
