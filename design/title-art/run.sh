#!/bin/zsh
# run.sh JOB [JOB ...]: Codex draws jobs/JOB.txt with raw/JOB/in.png (made beforehand), all in parallel -> raw/JOB/out.png
H=${0:A:h}
one() {
  local d=$H/raw/$1
  if [[ -f $d/out.png ]]; then echo "skipped, has a picture: $1"; return; fi
  cp $H/jobs/$1.txt $d/prompt.txt && cd $d
  codex exec --skip-git-repo-check -s workspace-write -C . -i in.png - < prompt.txt > log.txt 2>&1
  [[ -f out.png ]] && echo "ok $1" || echo "NO PICTURE: $d/log.txt"
}
for j in $@; do one $j & done
wait
