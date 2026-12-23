#!/bin/bash
# Bước 1 dáng mới: codex_draw.sh <khoá> <số lần> — ai/<khoá>/draw_in.png + draw_prompt.txt -> ai/<khoá>/codex_draw_<số>.png
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
D=$HERE/ai/$1; RUN=$D/run_draw_$2
mkdir -p "$RUN"
cp "$D/draw_in.png" "$RUN/draw_in.png"
cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i draw_in.png - < "$D/draw_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_draw_$2.png"; echo "ok $1 draw $2"; else echo "KHÔNG CÓ ẢNH RA: $RUN"; fi
