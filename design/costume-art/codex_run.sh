#!/bin/bash
# codex_run.sh <thư mục dưới ai/> <số lần>: ai/<dir>/grid_in.png + grid_prompt.txt -> ai/<dir>/codex_<n>.png
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
D=$HERE/ai/$1; RUN=$D/run_$2
mkdir -p "$RUN"; cp "$D/grid_in.png" "$RUN/grid_in.png"; cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i grid_in.png - < "$D/grid_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_$2.png"; echo "ok $1 $2"; else echo "NO IMAGE: $RUN"; fi
