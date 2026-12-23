"""Lưới Codex sửa độ khớp của áo / nón 151 với thân: lớp đã vẽ đặt lên bóng thân (lớp 99000, tô một màu khoá; với nón
thêm vùng mặt tô màu khoá đậm hơn), để Codex chỉnh cổ áo, tay áo, tóc và vành nón ôm đúng thân. Lưới cũ chỉ có lớp
khuôn đứng một mình nên Codex không biết thân, đầu, mặt nằm đâu (rõ nhất lúc đứng có cánh = nhảy bước 1, và lúc bay).

  /usr/bin/python3 set151/armfix_grid.py <bộ> <ao|non> <nam|nu> <lưới> <khung,khung,...> [mat|head|worn|cap|cap=<điểm>]
      (tối đa 5 khung, lưới g9a...)
  -> <thư mục tấm>/<lớp>_<giới>/<lưới>/grid_in.png + grid_lay.json + grid_prompt.txt
Ô 0 chép từ grid_in của g1 trong gear-art-drafts (mẫu thiết kế đã duyệt). Ô sau: ô Codex cũ của khung đó (lấy từ gear-art-drafts), đã tách nền, đè lên
bóng thân. grid_lay.json có "under": màu bóng thân; build.py bỏ màu đó khỏi ảnh Codex trả về. Lưới tên g9* xếp sau
g1–g5 nên khung trong lưới này thay khung cũ khi dựng tấm. Ô cũ lấy từ lưới mới nhất xếp trước g9a (g9b lấy cả g9a).
`<khung>@<lưới>` (ví dụ 19@g9k): ô cũ lấy từ lưới mới nhất xếp trước <lưới> đó, khi lượt vẽ gần nhất đã làm mất chi tiết.
Khung chưa có lưới nào trước đó thì lấy từ tấm đang cài trong game (sheet_cell).

Thêm `mat` ở cuối: vùng mặt mà lớp 101 cùng loại, cùng bước để lộ được tô màu mặt ĐÈ LÊN lớp đã vẽ, như khoét sẵn.
Nón: prompt hat_fringe bảo Codex vẽ lại mép tóc mái gọn quanh chỗ khoét (tóc mái che mắt nhiều hơn nón 101). Áo: bóng
mặt vẽ dưới áo, chỗ khoét tô màu KEEP (màu khoá riêng "under3", nổi hơn màu mặt: Codex bỏ qua chỗ khoét màu mặt), prompt
armour_face bảo Codex vẽ lại cổ áo, lông vai, cổ tay áo gọn quanh chỗ đó (áo che miệng, cằm, má nhiều hơn áo 101).

Thêm `head`: như `mat` của áo, nhưng vùng giữ là cả đầu (da đầu, má, cằm của thân 99000 + mặt) mà nón 151 của bộ không
che. Áo 101 có bao tay rồng che má theo thiết kế nên so với áo 101 thì cổ áo 151 trồi lên má vẫn lọt. Với nón: vùng giữ là
phần đầu mà mũ 101 cùng bước để lộ, prompt hat_face bảo Codex cho lọn tóc vắt qua mặt (khung nghiêng) vòng ra ngoài.

Thêm `cap` hay `cap=<điểm>` (chỉ nón): nền phía trên đỉnh nón 101 cùng bước, nâng lên <điểm> điểm game (mặc định
CAP_PAD, bằng HAT_TOP_PAD của build.py; số âm thì hạ xuống), tô xanh lam #0000FF dưới hình nón nên mào thò lên vẫn thấy.
Prompt hat_crest bảo Codex vẽ mào gọn hơn, cùng chi tiết, để cả nón nằm dưới dải xanh. Dải xanh là "under3", build.py
bỏ đi như bóng thân. Dùng khi mào cao hơn nón 101 mà kéo bằng máy thì mào bẹp; số âm để một khung (ví dụ quay lưng)
gọn bằng các khung đã vẽ lại.

Thêm `worn` (chỉ áo): tay áo, găng, giày sai dáng so với thân (fit.py đo phần thân lộ). Bóng thân có thêm nét trong
(BODY_LINE) để thấy hai tay, hai chân; mặt mà nón 151 không che tô màu KEEP; kèm pose.png = cùng ô, thân mặc bộ 101 khuôn.
Prompt armour_worn bảo Codex vẽ lại áo bọc kín tay, chân; build.py nắn áo theo thân và lấp khe còn lại (fit.wear).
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


def sheet_cell(v, layer, g, fi, s=3.0):
    """Khung fi chưa từng có ô Codex (build.py suy từ khung khác): lấy hình từ tấm đang cài, phóng s lần, thân giữa ô."""
    n = K.new_id(v, layer, g)
    a, st, dx, dy = first_step(K.tpl(v, layer, g), fi)
    im = C.compose([n], a, st)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    bb = C.compose([99000], a, st).getbbox()
    ox, oy = round(CS / 2 - (bb[0] + bb[2]) / 2 * s), round(CS - 60 - bb[3] * s)
    art = Image.new('RGBA', (CS * 3, CS * 3))
    art.paste(im, (CS + ox, CS + oy))
    L = dict(frame=fi, cell=0, px=ox + (C.M + dx) * s, py=oy + (C.M + dy) * s, s=s)
    return art.crop((CS, CS, CS * 2, CS * 2)), L, None


def old_cell(v, layer, g, fi, upto='g9a'):
    """-> (ảnh ô 512 mới nhất của khung fi trong các lưới xếp trước `upto`, đã bỏ màu khoá bóng thân; mục lay; thư mục)"""
    base = S.sheet_dir(v, layer, g)
    found = None
    for d in sorted(base.glob('g*')):
        if d.name >= upto:
            break
        if not (d / 'grid_lay.json').exists():
            continue
        for L in json.loads((d / 'grid_lay.json').read_text()):
            if L['frame'] == fi:
                found = (L, d)
    if not found:
        return sheet_cell(v, layer, g, fi)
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


def head_mask(g, a, st):
    """Đầu (da đầu, má, cằm của lớp 99000 + mặt) ở bước (a, st), ảnh L cỡ khung ghép, hay None. Mỗi hàng từ đỉnh tới
    đáy mặt + 2 lấy đoạn da liền chứa tâm mặt; dưới hàng đầu rộng nhất (tìm trên nửa trên mặt) đoạn không được rộng hơn
    hàng trên, gần cằm hẹp dần 2 điểm mỗi hàng: tay giơ ngang cằm dính vào đầu không bị tính."""
    f = C.compose([K.BODY[g][1]], a, st).getchannel('A').point(lambda t: 255 if t > 100 else 0)
    bb = f.getbbox()
    if not bb:
        return None
    b = C.compose([99000], a, st).getchannel('A').point(lambda t: 255 if t > 100 else 0)
    W = b.width
    bp, x0, y0, x1, y1 = b.load(), bb[0], bb[1], bb[2] - 1, bb[3] - 1
    cx = (x0 + x1) // 2
    runs = {}
    for y in range(y1 + 3):
        on = [x for x in range(x0, x1 + 1) if bp[x, y]]
        if not on:
            continue
        c = cx if bp[cx, y] else on[len(on) // 2]
        l = r = c
        while l > 0 and bp[l - 1, y]:
            l -= 1
        while r < W - 1 and bp[r + 1, y]:
            r += 1
        runs[y] = (l, r)
    ys = sorted(runs)
    top = [y for y in ys if y <= (y0 + y1) // 2] or ys
    wide = max(top, key=lambda y: runs[y][1] - runs[y][0])
    pl, pr = runs[wide]
    m = Image.new('L', b.size)
    for y in ys:
        l, r = runs[y]
        if y > wide:
            k = 2 if y > y1 - 8 else 0
            l, r = max(l, pl + k), min(r, pr - k)
            pl, pr = l, r
            if r < l:
                continue
        m.paste(255, (l, y, r + 1, y + 1))
    from PIL import ImageChops
    return ImageChops.lighter(m, f)


def head_open(v, g, a, st, dx, dy, s, col, layer='ao'):
    """Như eyes_open cho áo, nhưng vùng giữ là cả đầu (head_mask) trừ nón 151 của bộ: áo không được trồi lên má, cằm.
    Nón: cả đầu trừ nón 101 cùng bước, tức phần mặt mũ 101 để lộ: lọn tóc không được vắt qua mặt."""
    from PIL import ImageChops, ImageFilter
    m = head_mask(g, a, st)
    if m is None:
        return None
    hat = HAT_101[g] if layer == 'non' else S.SET151[v]['new'][0 if g == 'nam' else 2]
    h = C.compose([hat], a, st).getchannel('A').point(lambda t: 255 if t > 110 else 0)
    m = ImageChops.subtract(m, h).filter(ImageFilter.MaxFilter(3))
    if layer == 'non':      # chỉ quanh mắt, miệng (nét mặt nở 6 điểm): tai, gáy, tóc hông vẫn che như cũ
        f = C.compose([K.BODY[g][1]], a, st).getchannel('A').point(lambda t: 255 if t > 110 else 0)
        m = ImageChops.multiply(m, f.filter(ImageFilter.MaxFilter(13)))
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


BODY_LINE = (0, 210, 210)       # nét trong của bóng thân (lưới `worn`): đủ gần cyan để key_flood bỏ luôn
BODY_LINE_A = (0, 190, 0)


def mannequin(tpl, fi, s, col):
    """Bóng thân 99000 một màu, nét trong của thân (viền tay, chân) tô đậm hơn một chút -> (ảnh, dời x, dời y)."""
    a, st, dx, dy = first_step(tpl, fi)
    im, bx, by = silhouette(99000, a, st, dx, dy, s, col)
    bf, ba, bimg, _ = C.meta(99000)
    x, y, w, h = bf[ba[a][st][0]]
    src = bimg.crop((x, y, x + w, y + h)).convert('RGBA')
    flat = Image.new('RGBA', src.size, (255, 205, 170, 255))
    flat.alpha_composite(src)
    line = flat.convert('L').resize(im.size, Image.LANCZOS).point(lambda t: 255 if t < 130 else 0)
    ink = Image.new('RGBA', im.size, (BODY_LINE if col[2] else BODY_LINE_A) + (255,))
    al = im.getchannel('A')
    im = Image.composite(ink, im, line)
    im.putalpha(al)
    return im, bx, by


def pose_cell(v, g, tpl, fi, s, fx, fy):
    """Ô 512 của pose.png: thân + mặt + bộ 101 khuôn ở bước của khung fi, cùng chỗ với ô lưới."""
    a, st, dx, dy = first_step(tpl, fi)
    im = C.compose(K.BODY[g] + [K.tpl(v, 'non', g) if g == 'nam' else HAT_101[g], tpl], a, st)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    cell = Image.new('RGBA', (CS, CS), (235, 235, 235, 255))
    big = Image.new('RGBA', (CS * 3, CS * 3))
    big.paste(im, (CS + round(fx - (C.M + dx) * s), CS + round(fy - (C.M + dy) * s)))
    cell.alpha_composite(big.crop((CS, CS, CS * 2, CS * 2)))
    return cell


def face_open(v, g, a, st, dx, dy, s, col):
    """Mặt mà nón 151 của bộ không che, tô màu col."""
    from PIL import ImageChops
    hat = S.SET151[v]['new'][0 if g == 'nam' else 2]
    f = C.compose([K.BODY[g][1]], a, st).getchannel('A').point(lambda t: 255 if t > 110 else 0)
    m = ImageChops.subtract(f, C.compose([hat], a, st).getchannel('A').point(lambda t: 255 if t > 110 else 0))
    bb = m.getbbox()
    if not bb:
        return None
    m = m.crop(bb)
    m = m.resize((round(m.width * s), round(m.height * s)), Image.LANCZOS).point(lambda t: 255 if t > 110 else 0)
    im = Image.new('RGBA', m.size, col + (255,))
    im.putalpha(m)
    return im, (bb[0] - C.M - dx) * s, (bb[1] - C.M - dy) * s


def main(v, layer, g, name, fis, mode=''):
    mode, _, pad = mode.partition('=')
    if mode == 'worn' and layer != 'ao':
        raise SystemExit('worn chỉ dùng cho áo')
    pad = int(pad) if pad else CAP_PAD
    tpl = K.tpl(v, layer, g)
    col = UNDER[v]
    keep = (layer == 'ao' and mode == 'mat') or mode in ('head', 'worn')     # vùng giữ tô màu KEEP (under3)
    face = (K.BODY[g][1], FACE[col][0]) if layer == 'non' or mode in ('mat', 'head') else None
    base = S.sheet_dir(v, layer, g)
    d = base / name
    d.mkdir(exist_ok=True)
    G = Image.new('RGBA', (CS * COLS, CS * 2), K.MAG)
    ref = Image.open(DRAFTS / base.relative_to(K.GEAR / 'ai') / 'g1' / 'grid_in.png').convert('RGBA').crop((0, 0, CS, CS))
    G.paste(ref, (0, 0))
    pose = Image.new('RGBA', G.size, (235, 235, 235, 255))
    lay = []
    for c, (fi, upto) in enumerate(fis, start=1):
        art, L, _ = old_cell(v, layer, g, fi, upto or name)
        oc = L['cell']
        fx, fy = L['px'] - (oc % COLS) * CS, L['py'] - (oc // COLS) * CS      # gốc khung khuôn trong ô
        cell = Image.new('RGBA', (CS, CS), K.MAG)
        if mode == 'cap':           # nền trên đỉnh nón 101 tô xanh: giới hạn chiều cao, mào phải nằm dưới
            a, st, dx, dy = first_step(tpl, fi)
            cy = cap_y(g, a, st, dy, pad)
            if cy is not None and fy + cy * L['s'] > 0:
                cell.paste(CAP + (255,), (0, 0, CS, round(fy + cy * L['s'])))
        under = [mannequin(tpl, fi, L['s'], col)] if mode == 'worn' else body_under(tpl, fi, L['s'], col, face)
        for b, bx, by in under:
            cell.alpha_composite(b, (round(fx + bx), round(fy + by)))
        cell.alpha_composite(art)
        if mode == 'mat':           # khoét chỗ mặt lớp 101 để lộ, tô màu mặt đè lên lớp đã vẽ
            a, st, dx, dy = first_step(tpl, fi)
            e = eyes_open(g, a, st, dx, dy, L['s'], face[1] if layer == 'non' else KEEP.get(v, CAP), layer)
            if e:
                cell.alpha_composite(e[0], (round(fx + e[1]), round(fy + e[2])))
        if mode == 'head':          # áo: cả đầu dưới nón 151 của bộ; nón: phần mặt mũ 101 để lộ
            a, st, dx, dy = first_step(tpl, fi)
            e = head_open(v, g, a, st, dx, dy, L['s'], KEEP.get(v, CAP), layer)
            if e:
                cell.alpha_composite(e[0], (round(fx + e[1]), round(fy + e[2])))
        x0, y0 = (c % COLS) * CS, (c // COLS) * CS
        if mode == 'worn':
            a, st, dx, dy = first_step(tpl, fi)
            e = face_open(v, g, a, st, dx, dy, L['s'], KEEP.get(v, CAP))
            if e:
                cell.alpha_composite(e[0], (round(fx + e[1]), round(fy + e[2])))
            pose.paste(pose_cell(v, g, tpl, fi, L['s'], fx, fy), (x0, y0))
        G.paste(cell, (x0, y0))
        lay.append(dict(frame=fi, cell=c, px=x0 + fx, py=y0 + fy, s=L['s'], under=list(col)))
        if face:
            lay[-1]['under2'] = list(face[1])
        if mode == 'cap':
            lay[-1]['under3'] = list(CAP)
        if mode == 'worn':
            lay[-1]['worn'] = True          # build.py: khung thân trùng dáng (build.SAME) dùng chung hình này
        if keep:
            lay[-1]['under3'] = list(KEEP.get(v, CAP))
            lay[-1]['keep_edge'] = True     # build.py: kẻ viền mép chỗ khoét, trả ngọc trùng màu bóng thân
    G.save(d / 'grid_in.png')
    if mode == 'worn':
        pose.convert('RGB').save(d / 'pose.png')
    (d / 'grid_lay.json').write_text(json.dumps(lay))
    prompt = {'mat': 'hat_fringe' if layer == 'non' else 'armour_face', 'head': 'hat_face' if layer == 'non' else 'armour_face',
              'cap': 'hat_crest', 'worn': 'armour_worn'}.get(mode, PROMPT[layer])
    pr = K.fill(prompt, v, who=VIEW[g], n=str(len(fis)), under=NAME[col], face=FACE[col][1], keep=KEEP_NAME[KEEP.get(v, CAP)],
                design=K.design_line(v, g, 'armour' if layer == 'ao' else 'headpiece'))
    (d / 'grid_prompt.txt').write_text(pr)
    print(d / 'grid_in.png', [fi for fi, _ in fis])


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], [(int(x.partition('@')[0]), x.partition('@')[2]) for x in sys.argv[5].split(',')],
         sys.argv[6] if len(sys.argv) > 6 else '')
