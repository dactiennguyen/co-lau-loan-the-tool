#!/bin/zsh
# run.sh JOB RUN [JOB RUN ...]: Codex draws raw/JOB/in.png + prompt.txt, all pairs in parallel -> raw/JOB/out_RUN.png
# MODEL=gpt-6.3-astra ./run.sh ...: another Codex model than the one in ~/.codex/config.toml.
# A run that already has a picture is skipped: take the next run number.
H=${0:A:h}
one() {
  local d=$H/raw/$1/run_$2
  if [[ -f $d/out.png ]]; then echo "skipped, has a picture: $1 $2"; return; fi
  mkdir -p $d && cp $H/raw/$1/in.png $H/raw/$1/prompt.txt $d/ && cd $d
  codex exec ${MODEL:+-m} ${MODEL:+$MODEL} --skip-git-repo-check -s workspace-write -C . -i in.png - < prompt.txt > log.txt 2>&1
  if [[ -f out.png ]]; then cp out.png ../out_$2.png; echo "ok $1 $2"; else echo "NO PICTURE: $d/log.txt"; fi
}
while (( $# >= 2 )); do one $1 $2 & shift 2; done
wait
