#!/bin/zsh
d=$1; (cd $d && codex exec --skip-git-repo-check -s workspace-write -C . -i in.png - < prompt.txt > log.txt 2>&1; echo "$d exit $?" >> /Volumes/D/TEST/co-lau-loan-the/design/ui-art/login/raw2/done.txt)
