#!/bin/zsh
# Chạy một job Codex: job.sh <thư mục job> (có in.png, prompt.txt; job đất có thêm style.png)
d=$1; imgs=(-i in.png); [[ -f $d/style.png ]] && imgs=(-i in.png -i style.png)
(cd $d && codex exec --skip-git-repo-check -s workspace-write -C . $imgs - < prompt.txt > log.txt 2>&1; echo "$d exit $?" >> ../done.txt)
