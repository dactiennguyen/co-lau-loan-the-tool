#!/bin/bash
# Chạy Codex trên một ảnh vào trong thư mục chạy riêng: codex_run.sh <thư mục chạy> <ảnh vào> <prompt> <tên ảnh vào>
# Ảnh vào được chép thành tên mà prompt nhắc (stand_in.png, portrait_in.png). Log ở <thư mục chạy>/codex.log.
set -u
RUN=$1; IN=$2; PROMPT=$3; NAME=$4
mkdir -p "$RUN"
cp "$IN" "$RUN/$NAME"
cp "$PROMPT" "$RUN/prompt.txt"
cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i "$NAME" - < prompt.txt > codex.log 2>&1
ls "$RUN" | grep -E '_out\.png' || echo "KHÔNG CÓ ẢNH RA: $RUN"
