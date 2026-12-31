#!/bin/zsh
# run.sh NAME...: Codex vẽ raw/NAME (ref.png, grid.png, prompt.txt) -> raw/NAME/out.png, các lần chạy song song.
H=${0:A:h}
for n in $@; do
  ( cd $H/raw/$n && i=(-i ref.png); [[ $n == f* ]] || i+=(-i grid.png); codex exec --skip-git-repo-check -s workspace-write -C . $i - < prompt.txt > log.txt 2>&1; [[ -f out.png ]] && echo "ok $n" || echo "NO PICTURE $n" ) &
done
wait
