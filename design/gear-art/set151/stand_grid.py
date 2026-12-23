"""Bước dáng đứng của một bộ 151: lưới cho Codex.

  /usr/bin/python3 set151/stand_grid.py <bộ> [<bộ> ...]        -> <stand>/grid_in.png + grid_prompt.txt + grid_lay.json
  ./codex_run.sh <thư mục stand dưới ai/> <lần>               -> <stand>/codex_<lần>.png
  /usr/bin/python3 set151/stand_cut.py <lần> <bộ> [<bộ> ...]   -> bảng so

Lưới 1536 × 1024 nền magenta: trái = nam, giữa = nữ (bộ 101 `base` làm khuôn thân, dáng, cỡ; KHÔNG cầm vũ khí để thấy nón
+ áo), phải = vũ khí đi cùng làm mẫu chủ đề (bỏ nếu `weapon_ref` là None). Bộ = khoá trong sets.SET151.
"""
import json
import sys

from PIL import Image

import common as K
from common import C, S

Z = 4                       # nhân vật phóng ×4
SIZE = (1536, 1024)
BODY = {'nam': [99000, 60300], 'nu': [99000, 60100]}
CELL = {'nam': (20, 600), 'nu': (600, 1180)}     # dải x của mỗi nhân vật
WBOX = (1190, 60, 330, 620)                      # ô đặt vũ khí mẫu


def base(k, g):
    hm, am, hf, af = S.SET151[k]['base']
    return C.compose(BODY[g] + ([hm, am] if g == 'nam' else [hf, af]), 0, 0)


def prompt(k):
    s = S.SET151[k]
    t = (K.HERE / 'prompts' / 'stand.txt').read_text()
    ref = s.get('weapon_ref')
    rep = dict(
        name=s['name'], en=s['en'], design=S.design_file(k).read_text().strip(), palette=s['palette'], same=s['same'],
        outline=s['outline'], material=s['material'],
        weapon_in=f';\n- TOP RIGHT: {ref}. It is the THEME and COLOUR reference.' if ref else '.',
        weapon_task=', designed to belong with that weapon' if ref else '',
        weapon_keep='Leave the weapon at the top right unchanged. ' if ref else '')
    for a, b in rep.items():
        t = t.replace('{' + a + '}', b)
    assert '{' not in t, t[t.index('{'):][:40]
    return t


def main(k):
    s = S.SET151[k]
    d = S.stand_dir(k)
    d.mkdir(parents=True, exist_ok=True)
    G = Image.new('RGBA', SIZE, K.MAG)
    lay = {}
    for g in ('nam', 'nu'):
        im = base(k, g)
        bb = im.getbbox()
        ch = im.crop(bb)
        ch = ch.resize((ch.width * Z, ch.height * Z), Image.LANCZOS)
        x0, x1 = CELL[g]
        x, y = x0 + (x1 - x0 - ch.width) // 2, 900 - ch.height     # chân ở y = 900
        G.alpha_composite(ch, (x, y))
        lay[g] = dict(x=x, y=y, w=ch.width, h=ch.height, bbox=bb)
    if s.get('weapon_ref'):
        w = C.compose([s['weapon']], 0, 0)
        w = w.crop(w.getbbox())
        z = min(1.6, WBOX[2] / w.width, WBOX[3] / w.height)
        w = w.resize((round(w.width * z), round(w.height * z)), Image.LANCZOS)
        G.alpha_composite(w, (WBOX[0] + (WBOX[2] - w.width) // 2, WBOX[1] + 20))
    G.save(d / 'grid_in.png')
    (d / 'grid_lay.json').write_text(json.dumps(lay))
    (d / 'grid_prompt.txt').write_text(prompt(k))
    print(d / 'grid_in.png', lay)


if __name__ == '__main__':
    for k in sys.argv[1:]:
        main(k)
