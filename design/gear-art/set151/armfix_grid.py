"""Lưới Codex sửa độ khớp của áo / nón 151 với thân: lớp đã vẽ đặt lên bóng thân (lớp 99000, tô một màu khoá; với nón
thêm vùng mặt tô màu khoá đậm hơn), để Codex chỉnh cổ áo, tay áo, tóc và vành nón ôm đúng thân. Lưới cũ chỉ có lớp
khuôn đứng một mình nên Codex không biết thân, đầu, mặt nằm đâu (rõ nhất lúc đứng có cánh = nhảy bước 1, và lúc bay).

  /usr/bin/python3 set151/armfix_grid.py <bộ> <ao|non> <nam|nu> <lưới> <khung,khung,...> [mat|cap|cap=<điểm>]
      (tối đa 5 khung, lưới g9a...)
  -> <thư mục tấm>/<lớp>_<giới>/<lưới>/grid_in.png + grid_lay.json + grid_prompt.txt
Ô 0 chép từ grid_in của g1 trong gear-art-drafts (mẫu thiết kế đã duyệt). Ô sau: ô Codex cũ của khung đó (lấy từ gear-art-drafts), đã tách nền, đè lên
bóng thân. grid_lay.json có "under": màu bóng thân; build.py bỏ màu đó khỏi ảnh Codex trả về. Lưới tên g9* xếp sau
g1–g5 nên khung trong lưới này thay khung cũ khi dựng tấm. Ô cũ lấy từ lưới mới nhất xếp trước g9a (g9b lấy cả g9a).

Thêm `mat` ở cuối: vùng mặt mà lớp 101 cùng loại, cùng bước để lộ được tô màu mặt ĐÈ LÊN lớp đã vẽ, như khoét sẵn.
Nón: prompt hat_fringe bảo Codex vẽ lại mép tóc mái gọn quanh chỗ khoét (tóc mái che mắt nhiều hơn nón 101). Áo: bóng
mặt vẽ dưới áo, chỗ khoét tô màu KEEP (màu khoá riêng "under3", nổi hơn màu mặt: Codex bỏ qua chỗ khoét màu mặt), prompt
armour_face bảo Codex vẽ lại cổ áo, lông vai, cổ tay áo gọn quanh chỗ đó (áo che miệng, cằm, má nhiều hơn áo 101).

Thêm `cap` hay `cap=<điểm>` (chỉ nón): nền phía trên đỉnh nón 101 cùng bước, nâng lên <điểm> điểm game (mặc định
CAP_PAD, bằng HAT_TOP_PAD của build.py; số âm thì hạ xuống), tô xanh lam #0000FF dưới hình nón nên mào thò lên vẫn thấy.
Prompt hat_crest bảo Codex vẽ mào gọn hơn, cùng chi tiết, để cả nón nằm dưới dải xanh. Dải xanh là "under3", build.py
bỏ đi như bóng thân. Dùng khi mào cao hơn nón 101 mà kéo bằng máy thì mào bẹp; số âm để một khung (ví dụ quay lưng)
gọn bằng các khung đã vẽ lại.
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
CAP = (0, 0, 255)   # dải trên đỉnh nón 101 (lưới `cap`)
KEEP = {'a': (255, 0, 0)}   # áo `mat`: vùng mặt phải để trống, màu không có trong bộ (mặc định CAP)
KEEP_NAME = {(0, 0, 255): 'flat pure blue #0000FF', (255, 0, 0): 'flat pure red #FF0000'}
CAP_PAD = 10        # mặc định: mào được cao hơn đỉnh nón 101 tối đa 10 điểm game (= build.HAT_TOP_PAD)
HAT_101 = {'nam': 94300, 'nu': 98300}
AO_101 = {'nam': 74300, 'nu': 78300}
VIEW = {'nam': 'man', 'nu': 'woman'}


def old_cell(v, layer, g, fi, upto='g9a'):
    """-> (ảnh ô 512 mới nhất của khung fi trong các lưới xếp trước `upto`, đã bỏ màu khoá bóng thân; mục lay; thư mục)"""
    base = S.sheet_dir(v, layer, g)
    found = None
    for d in sorted(base.glob('g*')):
        if d.name >= upto:
            break
        for L in json.loads((d / 'grid_lay.json').read_text()):
            if L['frame'] == fi:
                found = (L, d)
    if not found:
        raise SystemExit(f'không thấy khung {fi}')
    L, d = found
    fs = sorted((DRAFTS / d.relative_to(K.GEAR / 'ai')).glob('codex_*.png'))
    cx = Image.open(fs[0]).convert('RGBA')
    c = L['cell']
    x0, y0 = (c % COLS) * CS, (c // COLS) * CS
    art = K.key(v, cx.crop((x0, y0, x0 + CS, y0 + CS)))
    for u in ('under', 'under2', 'under3'):
        if u in L:
            art = K.key_flood(art, tuple(L[u]))
    return art, L, d


def eyes_open(g, a, st, dx, dy, s, col, layer='non'):
    """Phần mặt mà lớp 101 (nón / áo) cùng bước để lộ (mặt trừ lớp 101), nở thêm 2 điểm, tô màu col, toạ độ khung có
    gốc (dx, dy)."""
    from PIL import ImageChops, ImageFilter
    face, ref = K.BODY[g][1], (HAT_101 if layer == 'non' else AO_101)[g]
    f = C.compose([face], a, st).getchannel('A').point(lambda t: 255 if t > 110 else 0)
    h = C.compose([ref], a, st).getchannel('A').point(lambda t: 255 if t > 110 else 0)
    m = ImageChops.subtract(f, h).filter(ImageFilter.MaxFilter(5))
    bb = m.getbbox()
    if not bb:
        return None
    m = m.crop(bb)
    m = m.resize((round(m.width * s), round(m.height * s)), Image.LANCZOS).point(lambda t: 255 if t > 110 else 0)
    im = Image.new('RGBA', m.size, col + (255,))
    im.putalpha(m)
    return im, (bb[0] - C.M - dx) * s, (bb[1] - C.M - dy) * s


def cap_y(g, a, st, dy, pad):
    """Đỉnh nón 101 (y khung ảnh của nó) ở bước (a, st) nâng lên pad điểm, toạ độ khung có gốc dy -> y hoặc None."""
    hf, ha, _, _ = C.meta(HAT_101[g])
    if a >= len(ha) or st >= len(ha[a]):
        return None
    fi, _, hy = ha[a][st]
    return hy - dy - pad if hf[fi][2] else None


def first_step(tpl, fi):
    frames, acts, _, _ = C.meta(tpl)
    for a, steps in enumerate(acts):
        for st, (j, dx, dy) in enumerate(steps):
            if j == fi:
                return a, st, dx, dy
    raise SystemExit(f'khung {fi} không có bước nào')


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


def main(v, layer, g, name, fis, mode=''):
    mode, _, pad = mode.partition('=')
    pad = int(pad) if pad else CAP_PAD
    tpl = K.tpl(v, layer, g)
    col = UNDER[v]
    face = (K.BODY[g][1], FACE[col][0]) if layer == 'non' or mode == 'mat' else None
    base = S.sheet_dir(v, layer, g)
    d = base / name
    d.mkdir(exist_ok=True)
    G = Image.new('RGBA', (CS * COLS, CS * 2), K.MAG)
    ref = Image.open(DRAFTS / base.relative_to(K.GEAR / 'ai') / 'g1' / 'grid_in.png').convert('RGBA').crop((0, 0, CS, CS))
    G.paste(ref, (0, 0))
    lay = []
    for c, fi in enumerate(fis, start=1):
        art, L, _ = old_cell(v, layer, g, fi, name)
        oc = L['cell']
        fx, fy = L['px'] - (oc % COLS) * CS, L['py'] - (oc // COLS) * CS      # gốc khung khuôn trong ô
        cell = Image.new('RGBA', (CS, CS), K.MAG)
        if mode == 'cap':           # nền trên đỉnh nón 101 tô xanh: giới hạn chiều cao, mào phải nằm dưới
            a, st, dx, dy = first_step(tpl, fi)
            cy = cap_y(g, a, st, dy, pad)
            if cy is not None and fy + cy * L['s'] > 0:
                cell.paste(CAP + (255,), (0, 0, CS, round(fy + cy * L['s'])))
        for b, bx, by in body_under(tpl, fi, L['s'], col, face):
            cell.alpha_composite(b, (round(fx + bx), round(fy + by)))
        cell.alpha_composite(art)
        if mode == 'mat':           # khoét chỗ mặt lớp 101 để lộ, tô màu mặt đè lên lớp đã vẽ
            a, st, dx, dy = first_step(tpl, fi)
            e = eyes_open(g, a, st, dx, dy, L['s'], face[1] if layer == 'non' else KEEP.get(v, CAP), layer)
            if e:
                cell.alpha_composite(e[0], (round(fx + e[1]), round(fy + e[2])))
        x0, y0 = (c % COLS) * CS, (c // COLS) * CS
        G.paste(cell, (x0, y0))
        lay.append(dict(frame=fi, cell=c, px=x0 + fx, py=y0 + fy, s=L['s'], under=list(col)))
        if face:
            lay[-1]['under2'] = list(face[1])
        if mode == 'cap':
            lay[-1]['under3'] = list(CAP)
        if mode == 'mat' and layer == 'ao':
            lay[-1]['under3'] = list(KEEP.get(v, CAP))
            lay[-1]['keep_edge'] = True     # build.py: kẻ viền mép chỗ khoét, trả ngọc trùng màu bóng thân
    G.save(d / 'grid_in.png')
    (d / 'grid_lay.json').write_text(json.dumps(lay))
    prompt = {'mat': 'hat_fringe' if layer == 'non' else 'armour_face', 'cap': 'hat_crest'}.get(mode, PROMPT[layer])
    pr = K.fill(prompt, v, who=VIEW[g], n=str(len(fis)), under=NAME[col], face=FACE[col][1], keep=KEEP_NAME[KEEP.get(v, CAP)],
                design=K.design_line(v, g, 'armour' if layer == 'ao' else 'headpiece'))
    (d / 'grid_prompt.txt').write_text(pr)
    print(d / 'grid_in.png', fis)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], [int(x) for x in sys.argv[5].split(',')],
         sys.argv[6] if len(sys.argv) > 6 else '')
