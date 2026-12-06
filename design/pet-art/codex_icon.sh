#!/bin/bash
# Icon túi bằng Codex: codex_icon.sh <khoá> <lần> — ai/icons/<khoá>_in.png + <khoá>_ref.png + <khoá>_prompt.txt
# -> ai/icons/codex_<khoá>_<lần>.png. Thư mục chạy ai/icons/run_<khoá>_<lần>/. MỘT lần chạy một lúc (người dùng 05/12).
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
D=$HERE/ai/icons; RUN=$D/run_$1_$2
mkdir -p "$RUN"
cp "$D/$1_in.png" "$RUN/icon_in.png"; cp "$D/$1_ref.png" "$RUN/ref.png"
cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i icon_in.png -i ref.png - < "$D/$1_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_$1_$2.png"; echo "ok $1 $2"; else echo "KHÔNG CÓ ẢNH RA: $RUN"; fi
