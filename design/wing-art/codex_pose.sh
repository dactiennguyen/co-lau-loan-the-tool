#!/bin/bash
# Dáng một khung: codex_pose.sh <khoá> <khung> <số lần> — ai/<khoá>/pose<khung>_in.png + prompt -> ai/<khoá>/codex_pose<khung>_<số>.png
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
D=$HERE/ai/$1; RUN=$D/run_pose$2_$3
mkdir -p "$RUN"
cp "$D/pose$2_in.png" "$RUN/pose_in.png"
cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i pose_in.png - < "$D/pose$2_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_pose$2_$3.png"; echo "ok $1 pose$2 $3"; else echo "KHÔNG CÓ ẢNH RA: $RUN"; fi
