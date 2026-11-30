#!/bin/bash
# Phone helpers for the mock-ui skill: source this (bash). Lock, guarded taps (focus + banner check), relogin, Frida grabs.
# Frida: native hooks / memory reads only, short sessions; never kill frida-server started by someone else.
HERE=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
S=192.168.2.1:5555; ADB=$HOME/Library/Android/sdk/platform-tools/adb
LOCK=/Volumes/D/TEST/co-lau-loan-the/captures/phone.lock
OUT=${OUT:-/Volumes/D/TEST/co-lau-loan-the/captures/frida}
mkdir -p $OUT
lock() { for i in $(seq 1 120); do mkdir $LOCK 2>/dev/null && echo LOCKED && return 0; sleep 5; done; echo "NO LOCK"; return 1; }
unlock() { rmdir $LOCK 2>/dev/null && echo UNLOCKED; }
focus() { $ADB -s $S shell dumpsys window | grep mCurrentFocus | head -1; }
gamepid() { $ADB -s $S shell pidof com.lotasoft.colauloanthe; }
shot() { $ADB -s $S exec-out screencap -p > $OUT/$1.png; sips -s format jpeg -s formatOptions 60 -Z 1000 $OUT/$1.png --out $OUT/$1-s.jpg >/dev/null; }
tap() { $ADB -s $S shell input tap $1 $2; sleep ${W:-1.2}; f=$(focus); case "$f" in *colauloanthe*) ;; *) echo "FOCUS LOST: $f"; $ADB -s $S shell monkey -p com.lotasoft.colauloanthe -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1; sleep 2;; esac; }
fstart() { # fstart NAME SECONDS : run frida logger in background
  $ADB -s $S forward tcp:27042 tcp:27042 >/dev/null
  pid=$(gamepid); [ -z "$pid" ] && { echo "GAME NOT RUNNING"; return 1; }
  ( timeout ${2:-35} frida -H 127.0.0.1:27042 -p $pid -l $HERE/nativecolors.js -q > $OUT/$1.log 2>&1 ) &
  FPID=$!; sleep 4; head -c 300 $OUT/$1.log; echo; }
fwait() { wait $FPID 2>/dev/null; echo "frida done; game pid=$(gamepid)"; }
relogin() { if [ -z "$(gamepid)" ]; then $ADB -s $S shell monkey -p com.lotasoft.colauloanthe -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1; sleep 45; W=1.5 tap 1253 619; W=7 tap 990 706; W=2 tap 1253 691; fi; focus; echo pid=$(gamepid); }
grab() { # grab NAME SECS
  timeout $(( ${2:-10} + 15 )) frida -H 127.0.0.1:27042 -p $(gamepid) -l $HERE/${JS:-nativecolors}.js -q -t ${2:-10} > $OUT/$1.log 2>&1; echo "grab $1 done: $(grep -o '"k":"[A-Z]*"' $OUT/$1.log | sort | uniq -c | tr '\n' ' ') pid=$(gamepid)"; }
cap() { JS=nativecolors grab $1-n 7; JS=stagewalk grab $1-s 5; shot $1; }
nobanner() { for i in $(seq 1 15); do $ADB -s $S exec-out screencap -p > /tmp/cllt-nb.png 2>/dev/null || $ADB -s $S exec-out screencap -p > $OUT/.nb.png; f=/tmp/cllt-nb.png; [ -s $f ] || f=$OUT/.nb.png; r=$(/usr/bin/python3 -c "
from PIL import Image
im=Image.open('$f').convert('RGB'); px=im.load()
# Zalo heads-up: dark translucent bar with the blue Zalo logo at about x 700, y 95 (phone px)
blue=sum(1 for x in range(650,800,3) for y in range(50,150,3) if px[x,y][0]<20 and 90<px[x,y][1]<120 and px[x,y][2]>240)  # Zalo logo blue 0,104,255
print(1 if blue>8 else 0)"); [ "$r" = 0 ] && return 0; sleep 2; done; echo "banner persists"; }
