#!/bin/bash
# Codex vẽ tấm 6 dáng của một sứ quân: trials12.sh <khoá>
cd "$(cd "$(dirname "$0")" && pwd)/trials12/$1" || exit 1
codex exec --skip-git-repo-check -s workspace-write -C . -i in.png - < prompt.txt > codex.log 2>&1
[ -f out.png ] && echo "XONG $1" || echo "KHÔNG CÓ ẢNH $1"
