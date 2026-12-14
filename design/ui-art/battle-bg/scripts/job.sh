#!/bin/zsh
# job.sh raw/<tên> : Codex đọc in.png (+ map.png) + prompt.txt, ghi out.png
cd $1 || exit 1; a=(-i in.png); [[ -f map.png ]] && a+=(-i map.png)
codex exec --skip-git-repo-check -s workspace-write -C . $a - < prompt.txt > log.txt 2>&1
echo "$1 exit $? $(sips -g pixelWidth -g pixelHeight out.png 2>/dev/null | awk '/pixel/{printf $2" "}')"
