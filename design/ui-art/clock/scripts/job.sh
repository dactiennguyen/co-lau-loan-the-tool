#!/bin/zsh
# job.sh raw/<name> : Codex reads in.png + ref.png + prompt.txt, writes out.png
cd $1 || exit 1
codex exec --skip-git-repo-check -s workspace-write -C . -i in.png -i ref.png - < prompt.txt > log.txt 2>&1
echo "$1 exit $? $(sips -g pixelWidth -g pixelHeight out.png 2>/dev/null | awk '/pixel/{printf $2" "}')"
