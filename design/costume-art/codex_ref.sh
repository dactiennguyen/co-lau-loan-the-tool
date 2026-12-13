#!/bin/bash
# codex_ref.sh <thư mục dưới ai/> <n>: ai/<dir>/grid_in.png + ref.png + grid_prompt.txt -> ai/<dir>/codex_<n>.png
set -u
D=$(cd "$(dirname "$0")" && pwd)/ai/$1; RUN=$D/run_$2
mkdir -p "$RUN"; cp "$D/grid_in.png" "$D/ref.png" "$RUN/"; cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i grid_in.png -i ref.png - < "$D/grid_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_$2.png"; echo "ok $1 $2"; else echo "NO IMAGE: $RUN"; fi
