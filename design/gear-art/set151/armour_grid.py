"""Lưới Codex cho áo: ô 0 = nhân vật đã duyệt (mẫu thiết kế), 5 ô sau = khung gốc (views.py, ngưỡng 0.88) của tấm khuôn.

  /usr/bin/python3 set151/armour_grid.py <bộ> <nam|nu> <lần dáng đứng>      (bộ = khoá sets.SET151)
  -> <thư mục tấm của bộ>/ao_<giới>/g<i>/grid_in.png + grid_lay.json + grid_prompt.txt
Khung xếp theo thứ tự động tác (các khung cùng động tác nằm cùng lưới để Codex giữ một kiểu trong một động tác).
"""
import json
import sys

from PIL import Image

import common as K
from common import C, S

CS, COLS, ROWS = 512, 3, 2
PER = COLS * ROWS - 1
VIEW = {'nam': 'man', 'nu': 'woman'}


def ref(v, g, run):
    im = Image.open(S.stand_dir(v) / f'{run}_{g}.png').convert('RGBA')
    k = min(CS * 0.96 / im.width, CS * 0.96 / im.height)
    return im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)


def main(v, g, run):
    tpl = K.tpl(v, 'ao', g)
    frames, acts, img, _ = C.meta(tpl)
    reps = json.loads((K.VIEWS / f'{tpl}.json').read_text())['reps']
    sc = min(3.0, CS * 0.84 / max(max(frames[i][2], frames[i][3]) for i in reps))     # một tỉ lệ cho cả tấm
    for gi in range(0, len(reps), PER):
        part = reps[gi:gi + PER]
        d = S.sheet_dir(v, 'ao', g) / f'g{gi // PER + 1}'
        d.mkdir(parents=True, exist_ok=True)
        G = Image.new('RGBA', (CS * COLS, CS * ROWS), K.MAG)
        h = ref(v, g, run)
        G.alpha_composite(h, ((CS - h.width) // 2, (CS - h.height) // 2))
        lay = []
        for c, fi in enumerate(part, start=1):
            x, y, w, hh = frames[fi]
            im = img.crop((x, y, x + w, y + hh)).resize((round(w * sc), round(hh * sc)), Image.LANCZOS)
            px, py = (c % COLS) * CS + (CS - im.width) // 2, (c // COLS) * CS + (CS - im.height) // 2
            G.alpha_composite(im, (px, py))
            lay.append(dict(frame=fi, cell=c, px=px, py=py, s=sc))
        G.save(d / 'grid_in.png')
        (d / 'grid_lay.json').write_text(json.dumps(lay))
        pr = K.fill('armour', v, who=VIEW[g], n=str(len(part)), design=K.design_line(v, g, 'armour'))
        (d / 'grid_prompt.txt').write_text(pr)
        print(d / 'grid_in.png', part, 'x%.2f' % sc)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3])
