#!/bin/bash
# Một lần chạy Codex: codex_run.sh <thư mục dưới ai/> <số lần> — ai/<thư mục>/grid_in.png + grid_prompt.txt
# -> ai/<thư mục>/codex_<số>.png. Thư mục chạy ai/<thư mục>/run_<số>/ (git bỏ qua), log codex.log ở đó.
# Có pose.png (lưới worn) thì gửi kèm làm ảnh mẫu dáng. Mô hình: gpt-6.3-astra, đổi bằng biến CODEX_MODEL.
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
D=$HERE/ai/$1; RUN=$D/run_$2
mkdir -p "$RUN"
cp "$D/grid_in.png" "$RUN/grid_in.png"
IMG=(-i grid_in.png)
[ -f "$D/pose.png" ] && cp "$D/pose.png" "$RUN/pose.png" && IMG+=(-i pose.png)
cd "$RUN"
codex exec -m "${CODEX_MODEL:-gpt-6.3-astra}" --skip-git-repo-check -s workspace-write -C . "${IMG[@]}" - < "$D/grid_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_$2.png"; echo "ok $1 $2"; else echo "KHÔNG CÓ ẢNH RA: $RUN"; fi
