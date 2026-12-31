#!/bin/bash
# Codex vẽ một tấm ba sứ quân: trials_all.sh <tấm 1–4> <lần>
set -u
D="$(cd "$(dirname "$0")" && pwd)/trials_all"; RUN="$D/run_$1_$2"
[ -f "$RUN/pick_out.png" ] && exit 0
mkdir -p "$RUN"; cp "$D/in.png" "$RUN/in.png"; cp "$D/$1_prompt.txt" "$RUN/prompt.txt"
cd "$RUN" || exit 1
codex exec --skip-git-repo-check -s workspace-write -C . -i in.png - < prompt.txt > codex.log 2>&1
[ -f pick_out.png ] && echo "XONG $1 $2" || echo "KHÔNG CÓ ẢNH $1 $2"
