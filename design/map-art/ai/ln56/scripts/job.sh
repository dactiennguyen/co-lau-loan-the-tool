#!/bin/zsh
# Một job Codex: thư mục có in.png + prompt.txt → out.png (log.txt), ghi kết quả vào ../done.txt.
d=$1; (cd $d && codex exec --skip-git-repo-check -s workspace-write -C . -i in.png - < prompt.txt > log.txt 2>&1; echo "$d exit $?" >> ../done.txt)
