#!/bin/bash
# Screenshot the phone (read-only: no taps, no login). Ask the user before using the phone.
#   phone-shot.sh OUT.png [serial]
set -euo pipefail
OUT=${1:?usage: phone-shot.sh OUT.png [serial]}
ADB=${ADB:-$HOME/Library/Android/sdk/platform-tools/adb}
# Serial: argument, else $ANDROID_SERIAL, else the first device adb lists (an emulator may also be attached).
SERIAL=${2:-${ANDROID_SERIAL:-$("$ADB" devices | awk 'NR > 1 && $2 == "device" { print $1; exit }')}}
[ -n "$SERIAL" ] || { echo "no adb device; pass the serial (ip:5555 or USB serial)" >&2; exit 1; }
case "$SERIAL" in *:*) "$ADB" connect "$SERIAL" >/dev/null 2>&1 || true;; esac
echo "game pid: $("$ADB" -s "$SERIAL" shell pidof com.lotasoft.colauloanthe || echo 'not running')"
"$ADB" -s "$SERIAL" exec-out screencap -p > "$OUT"
echo "wrote $OUT"
