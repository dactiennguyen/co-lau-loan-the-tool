#!/bin/bash
# codex_pose.sh <key> <grid> <n>: ai/<key>/pose/g<grid>/ grid_in.png + grid_prompt.txt -> codex_<n>.png
set -u
D=$(cd "$(dirname "$0")" && pwd)/ai/$1/pose/g$2; RUN=$D/run_$3
mkdir -p "$RUN"; cp "$D/grid_in.png" "$RUN/"; cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i grid_in.png - < "$D/grid_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_$3.png"; echo "ok $1 g$2 $3"; else echo "NO IMAGE: $RUN"; fi
