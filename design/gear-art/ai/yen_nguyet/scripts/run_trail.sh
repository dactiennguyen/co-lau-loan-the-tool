#!/bin/bash
# run_trail.sh <lần>: Codex vẽ vệt trên trail/grid_in.png theo trail/grid_prompt.txt -> trail/codex_<lần>.png
set -u
D=$(cd "$(dirname "$0")/.." && pwd)/trail; RUN=$D/run_$1; mkdir -p "$RUN"; cp "$D/grid_in.png" "$RUN/"; cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i grid_in.png - < "$D/grid_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_$1.png"; echo "ok trail $1"; else echo "KHÔNG CÓ ẢNH: $RUN"; fi
