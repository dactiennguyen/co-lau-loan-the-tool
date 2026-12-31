#!/bin/bash
# Codex vẽ tháp thấp: run.sh <lần>
D="$(cd "$(dirname "$0")" && pwd)"; R="$D/run_$1"; [ -f "$R/out.png" ] && exit 0
mkdir -p "$R"; cp "$D"/{guide,chon,ref}.png "$D/prompt.txt" "$R/"; cd "$R" || exit 1
codex exec --skip-git-repo-check -s workspace-write -C . -i guide.png -i chon.png -i ref.png - < prompt.txt > codex.log 2>&1
[ -f out.png ] && echo "XONG $1" || echo "KHÔNG CÓ ẢNH $1"
