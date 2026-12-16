#!/bin/zsh
# build.sh: all sixteen titles -> out/sheet/, then the page out/xem.html
cd ${0:A:h} && mkdir -p out
for t in chua_te chien_than diet_quy doc_co dai_gia phu_kha phuc_ho tho_san nhat_thong minh_chu than_ren thien_cong; do python3.13 $t.py & done
python3.13 arena_anim.py &
wait
python3.13 page.py && python3.13 page.py arena
