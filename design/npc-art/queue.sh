#!/bin/bash
# Chạy Codex lần lượt trong một hàng (bản 2, 06/12: tối đa 2 hàng song song, mỗi hàng một NPC tại một lúc): queue.sh <job> <khoá:lần>...
# job = stand | portrait. Ảnh ra ở ai/<khoá>/run_<job><lần>/<job>_out.png
cd "$(dirname "$0")"
JOB=$1; shift
for kv in "$@"; do
  k=${kv%%:*}; i=${kv##*:}
  [ -f "ai/$k/run_$JOB$i/${JOB}_out.png" ] && continue
  ./codex_run.sh "$PWD/ai/$k/run_$JOB$i" "ai/$k/${JOB}_in.png" "ai/$k/${JOB}_prompt.txt" "${JOB}_in.png"
done
echo DONE
