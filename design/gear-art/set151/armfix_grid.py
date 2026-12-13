"""Lưới Codex sửa độ khớp của áo / nón 151 với thân: lớp đã vẽ đặt lên bóng thân (lớp 99000, tô một màu khoá; với nón
thêm vùng mặt tô màu khoá đậm hơn), để Codex chỉnh cổ áo, tay áo, tóc và vành nón ôm đúng thân. Lưới cũ chỉ có lớp
khuôn đứng một mình nên Codex không biết thân, đầu, mặt nằm đâu (rõ nhất lúc đứng có cánh = nhảy bước 1, và lúc bay).

  /usr/bin/python3 set151/armfix_grid.py <bộ> <ao|non> <nam|nu> <lưới> <khung,khung,...>   (tối đa 5 khung, lưới g9a...)
  -> <thư mục tấm>/<lớp>_<giới>/<lưới>/grid_in.png + grid_lay.json + grid_prompt.txt
Ô 0 chép từ grid_in của g1 trong gear-art-drafts (mẫu thiết kế đã duyệt). Ô sau: ô Codex cũ của khung đó (lấy từ gear-art-drafts), đã tách nền, đè lên
bóng thân. grid_lay.json có "under": màu bóng thân; build.py bỏ màu đó khỏi ảnh Codex trả về. Lưới tên g9* xếp sau
g1–g5 nên khung trong lưới này thay khung cũ khi dựng tấm.
"""
import json
import sys
from pathlib import Path

from PIL import Image

import common as K
from common import C, S

CS, COLS = 512, 3
DRAFTS = Path('/Volumes/D/TEST/gear-art-drafts')
UNDER = {'a': (0, 255, 0), 'hoa_phuong': (0, 255, 255), 'da_lien': (0, 255, 255), 'lac_hong': (0, 255, 255),
         'nhat_nguyet': (0, 255, 255), 'au_co': (0, 255, 255)}
NAME = {(0, 255, 0): 'flat pure green #00FF00', (0, 255, 255): 'flat pure cyan #00FFFF'}
FACE = {(0, 255, 0): ((0, 190, 60), 'flat darker green #00BE3C'), (0, 255, 255): ((0, 190, 255), 'flat darker blue #00BEFF')}
PROMPT = {'ao': 'armour_arms', 'non': 'hat_fit'}
VIEW = {'nam': 'man', 'nu': 'woman'}


def old_cell(v, layer, g, fi):
    """-> (ảnh ô 512 cũ của khung fi, mục lay của nó)"""
    base = S.sheet_dir(v, layer, g)
    for d in sorted(base.glob('g[1-8]')):
        for L in json.loads((d / 'grid_lay.json').read_text()):
            if L['frame'] == fi:
                fs = sorted((DRAFTS / d.relative_to(K.GEAR / 'ai')).glob('codex_*.png'))
                cx = Image.open(fs[0]).convert('RGBA')
                c = L['cell']
                x0, y0 = (c % COLS) * CS, (c // COLS) * CS
                return cx.crop((x0, y0, x0 + CS, y0 + CS)), L, d
    raise SystemExit(f'không thấy khung {fi}')


def silhouette(n, a, st, dx, dy, s, col):
    """Bóng một màu của lớp n ở bước (a, st), toạ độ khung có gốc (dx, dy) ở tỉ lệ s -> (ảnh, dời x, dời y) hoặc None."""
    bf, ba, bimg, _ = C.meta(n)
    k, bx, by = ba[a][st]
    x, y, w, h = bf[k]
    if not w:
        return None
    m = bimg.crop((x, y, x + w, y + h)).getchannel('A').resize((round(w * s), round(h * s)), Image.LANCZOS)
    m = m.point(lambda t: 255 if t > 110 else 0)
    im = Image.new('RGBA', m.size, col + (255,))
    im.putalpha(m)
    return im, (bx - dx) * s, (by - dy) * s


def body_under(tpl, fi, s, col, face):
    """Bóng thân (và mặt, nếu face) của bước đầu tiên dùng khung fi, toạ độ khung khuôn ở tỉ lệ s -> [(ảnh, x, y)]."""
    frames, acts, _, _ = C.meta(tpl)
    for a, steps in enumerate(acts):
        for st, (j, dx, dy) in enumerate(steps):
            if j == fi:
                out = [silhouette(99000, a, st, dx, dy, s, col)]
                if face:
                    out.append(silhouette(face[0], a, st, dx, dy, s, face[1]))
                return [o for o in out if o]
    raise SystemExit(f'khung {fi} không có bước nào')


def main(v, layer, g, name, fis):
    tpl = K.tpl(v, layer, g)
    col = UNDER[v]
    face = (K.BODY[g][1], FACE[col][0]) if layer == 'non' else None
    base = S.sheet_dir(v, layer, g)
    d = base / name
    d.mkdir(exist_ok=True)
    G = Image.new('RGBA', (CS * COLS, CS * 2), K.MAG)
    ref = Image.open(DRAFTS / base.relative_to(K.GEAR / 'ai') / 'g1' / 'grid_in.png').convert('RGBA').crop((0, 0, CS, CS))
    G.paste(ref, (0, 0))
    lay = []
    for c, fi in enumerate(fis, start=1):
        old, L, _ = old_cell(v, layer, g, fi)
        oc = L['cell']
        fx, fy = L['px'] - (oc % COLS) * CS, L['py'] - (oc // COLS) * CS      # gốc khung khuôn trong ô
        art = K.key(v, old)
        cell = Image.new('RGBA', (CS, CS), K.MAG)
        for b, bx, by in body_under(tpl, fi, L['s'], col, face):
            cell.alpha_composite(b, (round(fx + bx), round(fy + by)))
        cell.alpha_composite(art)
        x0, y0 = (c % COLS) * CS, (c // COLS) * CS
        G.paste(cell, (x0, y0))
        lay.append(dict(frame=fi, cell=c, px=x0 + fx, py=y0 + fy, s=L['s'], under=list(col)))
        if face:
            lay[-1]['under2'] = list(face[1])
    G.save(d / 'grid_in.png')
    (d / 'grid_lay.json').write_text(json.dumps(lay))
    pr = K.fill(PROMPT[layer], v, who=VIEW[g], n=str(len(fis)), under=NAME[col], face=FACE[col][1],
                design=K.design_line(v, g, 'armour' if layer == 'ao' else 'headpiece'))
    (d / 'grid_prompt.txt').write_text(pr)
    print(d / 'grid_in.png', fis)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], [int(x) for x in sys.argv[5].split(',')])
