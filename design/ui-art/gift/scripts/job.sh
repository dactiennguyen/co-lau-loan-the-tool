#!/bin/zsh
# run one Codex edit in raw/<job>[/<try>]: codex reads in.png + prompt.txt, writes out.png
d=$1; (cd $d && codex exec --skip-git-repo-check -s workspace-write -C . -i in.png - < prompt.txt > log.txt 2>&1; echo "$d exit $?" >> /Volumes/D/TEST/co-lau-loan-the/design/ui-art/gift/raw/done.txt)
