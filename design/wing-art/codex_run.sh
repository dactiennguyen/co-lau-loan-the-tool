#!/bin/bash
# Một lần chạy Codex: codex_run.sh <khoá> <số lần> — ai/<khoá>/grid_in.png + grid_prompt.txt -> ai/<khoá>/codex_<số>.png.
# Thư mục chạy ai/<khoá>/run_<số>/ (git bỏ qua), log codex.log ở đó.
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
D=$HERE/ai/$1; RUN=$D/run_$2
mkdir -p "$RUN"
cp "$D/grid_in.png" "$RUN/grid_in.png"
REF=()
# ai/<khoá>/ref.png (nếu có): bản vẽ thiết kế đã duyệt, Codex nhận làm ảnh thứ hai
if [ -f "$D/ref.png" ]; then cp "$D/ref.png" "$RUN/ref.png"; REF=(-i ref.png); fi
cd "$RUN"
codex exec ${CODEX_MODEL:+-m "$CODEX_MODEL"} --skip-git-repo-check -s workspace-write -C . -i grid_in.png ${REF[@]+"${REF[@]}"} - < "$D/grid_prompt.txt" > codex.log 2>&1
if [ -f out.png ]; then cp out.png "$D/codex_$2.png"; echo "ok $1 $2"; else echo "KHÔNG CÓ ẢNH RA: $RUN"; fi
