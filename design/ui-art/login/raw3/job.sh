#!/bin/zsh
# zsh raw3/job.sh raw3/<thư mục>: Codex (gpt-6.3-astra) đọc in.png (+ ref.png, ref2.png nếu có) và prompt.txt, ghi out.png.
d=$1; cd $d || exit 1
refs=(-i in.png); for f in ref.png ref2.png; do [[ -f $f ]] && refs+=(-i $f); done
codex exec -m gpt-6.3-astra --skip-git-repo-check -s workspace-write -C . $refs - < prompt.txt > log.txt 2>&1
echo "$d exit $? $(ls out.png 2>/dev/null)"
