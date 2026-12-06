#!/bin/bash
# Chạy Codex trên một ảnh vào trong thư mục chạy riêng: codex_run.sh <thư mục chạy> <ảnh vào> <prompt> <tên ảnh ra>
# Ảnh vào được chép thành tên mà prompt nhắc (stand_in.png hoặc in.png). Log ở <thư mục chạy>/codex.log.
set -u
RUN=$1; IN=$2; PROMPT=$3; NAME=$4
mkdir -p "$RUN"
cp "$IN" "$RUN/$NAME"
cd "$RUN"
codex exec --skip-git-repo-check -s workspace-write -C . -i "$NAME" - < "$PROMPT" > codex.log 2>&1
ls -la "$RUN" | grep -E 'out\.png' || echo "KHÔNG CÓ ẢNH RA: $RUN"
