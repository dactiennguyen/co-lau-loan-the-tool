"""Lưới Codex cho nón: ô 0 = đầu nhân vật đã duyệt (mẫu thiết kế), các ô sau = khung gốc (views.py) của tấm khuôn, phóng to.

  /usr/bin/python3 set151/hat_grid.py <bộ> <nam|nu> <lần dáng đứng>      (bộ = khoá sets.SET151)
  -> <thư mục tấm của bộ>/non_<giới>/g<i>/grid_in.png + grid_lay.json + grid_prompt.txt
"""
import json
import sys

from PIL import Image

import common as K
from common import C, S

CS, COLS, ROWS = 512, 3, 2
PER = COLS * ROWS - 1
VIEW = {'nam': 'man', 'nu': 'woman'}


def head_ref(v, g, run):
    im = Image.open(S.stand_dir(v) / f'{run}_{g}.png').convert('RGBA')
    im = im.crop((0, 0, im.width, round(im.height * 0.62)))
    im = im.crop(im.getbbox())
    k = min(CS * 0.94 / im.width, CS * 0.94 / im.height)
    return im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)


def main(v, g, run):
    tpl = K.tpl(v, 'non', g)
    frames, acts, img, _ = C.meta(tpl)
    reps = json.loads((K.VIEWS / f'{tpl}.json').read_text())['reps']
    for gi in range(0, len(reps), PER):
        part = reps[gi:gi + PER]
        sc = min(3.0, CS * 0.80 / max(max(frames[i][2], frames[i][3]) for i in part))
        d = S.sheet_dir(v, 'non', g) / f'g{gi // PER + 1}'
        d.mkdir(parents=True, exist_ok=True)
        G = Image.new('RGBA', (CS * COLS, CS * ROWS), K.MAG)
        h = head_ref(v, g, run)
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
        pr = K.fill('hat', v, who=VIEW[g], n=str(len(part)), design=K.design_line(v, g, 'headpiece'))
        (d / 'grid_prompt.txt').write_text(pr)
        print(d / 'grid_in.png', part, 'x%.2f' % sc)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3])
