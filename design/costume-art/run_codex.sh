#!/bin/bash
# run_codex.sh <key> <thư mục trong pose/> <n>: ai/<key>/pose/<thư mục>/ grid_in.png + grid_prompt.txt -> codex_<n>.png
set -u
D=$(cd "$(dirname "$0")" && pwd)/ai/$1/pose/$2; RUN=$D/run_$3
mkdir -p "$RUN"; cp "$D/grid_in.png" "$RUN/"; cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i grid_in.png - < "$D/grid_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_$3.png"; echo "ok $1 $2 $3"; else echo "NO IMAGE: $RUN"; tail -5 codex.log; fi
