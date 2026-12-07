#!/usr/bin/env python3
"""Thú Codex cho NÉT mà KHÔNG đổi hình ảnh gốc (07/12, người dùng: "vẽ nó phải ko được đổi hình của ảnh gốc nha check kỹ").

v2 (bản chuẩn Codex vẽ lại "ít chi tiết") đã đổi hình: rồng mất sừng cong và vảy, chim mất lông cánh, màu tươi hơn. Bỏ.
Ảnh gốc = ai/<key>/pick_stand.png (dáng đứng Codex vẽ lần đầu, ~5,6 điểm cho một điểm khung). Dáng đứng cũ mờ do cách cắt
(BOX + làm mịn mảng + tô nét trong), không do ảnh gốc. Nên:
- khung 0 = ảnh gốc thu về bằng Lanczos premultiplied, chỉ calm_greens + tô viền ngoài (ink, không tô nét trong) +
  tone.json như bản cũ: đúng từng nét của ảnh gốc;
- lưới 2×2 mỗi lưới 3 dáng: ô 1 là chính ảnh gốc (thu từ 5,6 về ~4 điểm cho một điểm khung), 3 ô kia là khung cũ làm dáng
  giữ chỗ; Codex chép y nguyên thú ở ô 1 sang dáng của ô nháp;
- khung khoá (spec lock: chớp mắt, vẫy đuôi...) = khung khoá mới + đúng phần đổi (mặt nạ khác biệt của khung cũ) lấy từ ô
  Codex, đã dời cho khớp: thân giữ y khung đứng gốc; khung `same` = khung gốc của nó + phần khác (chữ zZ của Dơi) lấy y từ
  khung cũ;
- màu từng dải sắc (thân, bờm, bụng…) của từng khung kéo về khung 0 (match_bands).
Kiểm: v3/check/board_1x.png (cũ trên, mới dưới), GIF, shape.txt (độ trùng dáng mỗi khung so với khung cũ).

  grids <key> | run <key> [N...] | build <key>
"""
import json
import math
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

import pet_art as A
import v2

HERE = Path(__file__).resolve().parent
SIDE, GAP, MARGIN, GROUP = v2.SIDE, v2.GAP, v2.MARGIN, v2.GROUP

PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout: every figure stays inside its own cell, at exactly the same position and size as in in.png, with magenta between the cells. Nothing crosses from one cell into another. Empty cells stay plain magenta.

in.png is a sprite sheet of {name}, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is THE ORIGINAL ARTWORK of the pet. Keep the top-left cell exactly as it is, pixel for pixel.

The other cells are small, blurry drafts of the same pet in other animation frames. Redraw each draft as an EXACT COPY of the original artwork of the top-left cell, only moved into the draft's pose. The character design must not change at all: the same silhouette proportions, the same head, face, eyes, horns, ears, mane/crest locks, whiskers, wings and feathers, tail, legs and claws, the same number and shape of every part, the same scale/feather pattern and inner lines, the same colours and shading, the same dark outline. Do NOT simplify, do NOT restyle, do NOT add or remove any part, do NOT change any colour. The finished cells must look like the top-left artwork, as sharp and clean as it is.
Copy from the draft ONLY: the body lean, the head angle, the leg/wing/tail positions, the facial expression (eyes, mouth), the position and size in the cell, and any effect (fire, sparks, hearts, tears, sweat drops, stars, spiral eyes, "z Z" letters, bubbles, food). Draw those effects clean and crisp. Never copy the draft's blurry rendering or its darker colours.

No grain, no noise, no blur, no specks. No other text. No shadow on the ground.

THE CELLS (left to right, top to bottom):
1. The original artwork (keep exactly).
{cells}
"""


# 07/12 tối: xem ở cỡ thật trên điện thoại, người dùng thấy dáng đứng v3 (thu thẳng từ pick_stand) và bản Codex đồ lại
# sạch (v3/trace, bỏ vảy/vân lông, bóng phun sơn) đều mờ + "nhìn như AI"; chọn bản đồ lại + TÔ MẢNG (gom về ít tông
# phẳng có ranh giới rõ như Chồn gốc, giữ y dáng và màu). Thú ở đây dùng v4/: master.png = cel(bản đồ lại, n màu),
# khung động tác cũng ép về đúng bảng màu đó; không calm_greens, không tone.json (màu tươi như bản đồ lại).
# (bản đồ lại, số tông, keep): keep = lệch kênh lớn nhất mà vùng nhỏ khác màu (đốm xanh ngọc đuôi chim) bị MEDIANCUT
# gộp sai thì giữ lại và gom riêng (bản đầu không có keep: đốm xanh ngọc thành ô liu, Codex chép theo, phải vẽ lại).
MASTER = {'than_long': ('v3/trace/r2/out.png', 28, None), 'linh_dieu': ('v3/trace/r1/out.png', 40, 60)}


def spec(key):
    s = v2.spec(key)
    if key in MASTER:
        s['v3'] = s['dir'] / 'v4'
        s['v3'].mkdir(exist_ok=True)
        s['master'] = s['v3'] / 'master.png'
        if not s['master'].exists():
            src, n, keep = MASTER[key]
            cel(Image.open(s['dir'] / src), n, keep).save(s['master'])
    else:
        s['v3'] = s['dir'] / 'v3'
        s['v3'].mkdir(exist_ok=True)
    return s


def cel(img, n, keep=None):
    """Tô mảng: bỏ nền hồng, lọc trung vị cho mất vân nhỏ, gom thân thú về n tông phẳng (không pha điểm), lọc mode cho
    ranh giới tông gọn; trả lại ảnh nền hồng như ảnh Codex. keep: điểm lệch màu gốc hơn keep (vùng nhỏ màu riêng bị
    gộp sai: đốm xanh ngọc, má hồng) gom riêng về 15 tông của chính nó."""
    src = A.P.key(img.convert('RGBA'), edges_only=True)
    a = src.getchannel('A')
    rgb = Image.new('RGB', src.size, (40, 20, 10))
    rgb.paste(src.convert('RGB'), mask=a.point(lambda v: 255 if v > 128 else 0))
    med = rgb.filter(ImageFilter.MedianFilter(5))
    q = med.quantize(colors=n, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
    if keep:
        r, g, b = ImageChops.difference(med, q).split()
        far = ImageChops.lighter(r, ImageChops.lighter(g, b)).point(lambda v: 255 if v > keep else 0)
        far = ImageChops.multiply(far, a.point(lambda v: 255 if v > 128 else 0))
        sub = Image.new('RGB', med.size, (0, 0, 0))
        sub.paste(med, mask=far)
        sq = sub.quantize(colors=16, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
        q = Image.composite(sq, q, far)
    q = q.filter(ImageFilter.ModeFilter(7))
    out = Image.new('RGB', src.size, (255, 0, 255))
    out.paste(q, mask=a)
    return out


def palette(s):
    """Bảng màu của master: n tông nhiều điểm nhất (bỏ hồng nền và điểm pha mép), ô thừa lặp màu đầu cho khỏi đen giả."""
    n = MASTER[s['key']][1] + (15 if MASTER[s['key']][2] else 0)
    m = Image.open(s['master']).convert('RGB')
    cols = [c for _, c in sorted(m.getcolors(1 << 20), reverse=True) if c != (255, 0, 255)][:n]
    flat = [v for c in cols + [cols[0]] * (256 - len(cols)) for v in c]
    p = Image.new('P', (1, 1))
    p.putpalette(flat)
    return p


def to_palette(img, pal, tol=26):
    """Điểm thân thú gần bảng màu master (lệch mọi kênh ≤ tol) ép về đúng màu master; hiệu ứng (lửa, tim hồng, nước mắt
    xanh, bong bóng...) lệch xa hơn nên giữ nguyên. Đo lệch theo kênh lớn nhất (đo theo độ sáng làm tim hồng thành be)."""
    rgb = img.convert('RGB')
    q = rgb.quantize(palette=pal, dither=Image.Dither.NONE).convert('RGB')
    r, g, b = ImageChops.difference(rgb, q).split()
    diff = ImageChops.lighter(r, ImageChops.lighter(g, b)).point(lambda v: 255 if v <= tol else 0)
    out = Image.composite(q, rgb, diff).convert('RGBA')
    out.putalpha(img.getchannel('A'))
    return out


def src_cell(s):
    """Ảnh gốc đã bỏ nền, cắt đúng ô của stand_lay (cỡ cw*fx × ch*fx), fx điểm gốc cho một điểm khung."""
    lay = json.load(open(s['dir'] / 'stand_lay.json'))
    src = Image.open(s.get('master', s['dir'] / 'pick_stand.png')).convert('RGBA')
    fx = src.width / lay['size'][0]
    x, y, cw, ch = lay['cells'][0]['cell']
    part = A.P.key(src.crop((round(x * fx), round(y * fx), round((x + cw) * fx), round((y + ch) * fx))), edges_only=True)
    A.B.fill_holes(part, int(6 * fx * fx), int(40 * fx * fx))
    return part, (cw, ch), fx


def offset(s, canv0):
    """Chỗ ô dáng đứng cũ (stand.png) trong khung chung (khớp bbox; đã kiểm ghép lại = khung 0 cũ)."""
    st = Image.open(s['dir'] / 'stand.png').convert('RGBA')
    a, b = v2.bbox(canv0), v2.bbox(st)
    return a[0] - b[0], a[1] - b[1]


def finish(s, img):
    """Như bước cắt cũ nhưng không làm mịn, không tô nét trong: calm_greens, tone.json, tô viền ngoài, sạch mép.
    Thú có master (tô mảng) bỏ calm_greens + tone.json."""
    if 'master' not in s:
        A.B.calm_greens(img)
        tone = json.load(open(s['dir'] / 'tone.json'))
        A.B.adjust(img, *tone)
    inner, A.INK_INNER[0] = A.INK_INNER[0], False
    try:
        A.ink(img)
    finally:
        A.INK_INNER[0] = inner
    A.clean_edge(img)
    return img


def stand(s, size, canv0):
    part, (cw, ch), fx = src_cell(s)
    ox, oy = offset(s, canv0)
    fig = finish(s, v2.down(part, (cw, ch)))
    c = Image.new('RGBA', size, (0, 0, 0, 0))
    c.alpha_composite(fig, (ox, oy))
    return c


def cmd_grids(key):
    s = spec(key)
    d, k, size, anchor, canv = v2.old(s)
    st = stand(s, size, canv[0])
    st.save(s['v3'] / 'stand.png')
    part, (cw0, ch0), fx = src_cell(s)
    ox, oy = offset(s, canv[0])
    oi = v2.orig_index(s)
    text = s.get('text', {})
    groups = [list(range(j, min(j + GROUP, len(canv)))) for j in range(1, len(canv), GROUP)]
    for gi, fr in enumerate(groups):
        boxes = [v2.bbox(st)] + [v2.bbox(canv[j]) for j in fr]
        rx0 = max(0, min(b[0] for b in boxes) - MARGIN)
        ry0 = max(0, min(b[1] for b in boxes) - MARGIN)
        rx1 = min(size[0], max(b[2] for b in boxes) + MARGIN)
        ry1 = min(size[1], max(b[3] for b in boxes) + MARGIN)
        rw, rh = rx1 - rx0, ry1 - ry0
        S = min((SIDE - 3 * GAP) / (2 * rw), (SIDE - 3 * GAP) / (2 * rh), fx)
        cw, ch = round(rw * S), round(rh * S)
        W = H = max(2 * cw + 3 * GAP, 2 * ch + 3 * GAP)     # vuông: ảnh 1232×1254 Codex trả 1133×1388 (chim g1)
        g = Image.new('RGBA', (W, H), (255, 0, 255, 255))
        cells = []
        for c in range(4):
            x, y = GAP + (c % 2) * (cw + GAP), GAP + (c // 2) * (ch + GAP)
            cells.append([x, y, cw, ch])
            if c == 0:
                big = v2.down(part, (round(cw0 * S), round(ch0 * S)))
                cell = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
                cell.paste(big, (round((ox - rx0) * S), round((oy - ry0) * S)), big)
                g.alpha_composite(cell, (x, y))
            elif c - 1 < len(fr):
                g.alpha_composite(canv[fr[c - 1]].crop((rx0, ry0, rx1, ry1)).resize((cw, ch), Image.LANCZOS), (x, y))
        g.convert('RGB').save(s['v3'] / f'g{gi}_in.png')
        json.dump({'size': [W, H], 'cells': cells, 'frames': fr, 'region': [rx0, ry0, rx1, ry1], 'S': S},
                  open(s['v3'] / f'g{gi}_lay.json', 'w'))
        lines = []
        for c, j in enumerate(fr):
            t = text.get(oi[j]) if j < len(oi) else None
            t = v2.re.sub(r'\{cell:\d+\}', 'the original artwork', t.replace('{cell:0}', 'cell 1')) if t else \
                'copy the pose of the draft'
            lines.append(f'{c + 2}. {t[0].upper() + t[1:]}.')
        for c in range(len(fr), 3):
            lines.append(f'{c + 2}. Empty: plain magenta.')
        (s['v3'] / f'g{gi}_prompt.txt').write_text(PROMPT.format(name=s['prompt_name'], cells='\n'.join(lines)))
    print(f'{key}: {len(groups)} lưới, khung chung {size}, ô gốc ở {(ox, oy)}, ảnh gốc {fx:.2f} điểm/điểm khung')


def cmd_run(key, which, tries=1, par=4):
    s = spec(key)
    n = len(list(s['v3'].glob('g*_lay.json')))
    which = which or list(range(n))
    jobs = [(gi, t) for gi in which for t in range(1, tries + 1)]

    def one(job):
        gi, t = job
        run = s['v3'] / f'g{gi}_r{t}'
        subprocess.run(['./codex_run.sh', str(run), str(s['v3'] / f'g{gi}_in.png'), str(s['v3'] / f'g{gi}_prompt.txt'),
                        'in.png'], cwd=HERE, capture_output=True)
        return gi, t, (run / 'out.png').exists()

    with ThreadPoolExecutor(par) as ex:
        for gi, t, ok in ex.map(one, jobs):
            print(f'g{gi} r{t}: {"có ảnh" if ok else "KHÔNG CÓ ẢNH"}', flush=True)


def pick(s, gi):
    p = s['v3'] / f'g{gi}.png'
    if p.exists():
        return p
    runs = sorted(s['v3'].glob(f'g{gi}_r*/out.png'))
    return runs[0] if runs else None


def body_stats(img, hue=None):
    import colorsys
    import statistics as st
    hs, ss, vs = [], [], []
    for r, g, b, a in img.getdata():
        if a > 230:
            h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if sa > 0.3 and v > 0.3 and (hue is None or min(abs(h - hue), 1 - abs(h - hue)) < 0.05):
                hs.append(h)
                ss.append(sa)
                vs.append(v)
    if not hs:
        return None
    return st.median(hs), st.median(ss), st.median(vs)


def match_body(img, ref, slim=(0.85, 1.15), vlim=(0.85, 1.15)):
    """S, V thân (trung vị điểm cùng sắc với thân của ref) về như ref, hệ số kẹp trong slim/vlim; nét tối giữ
    (B.adjust chỉ đổi vùng V ≥ 0,3). Trả chuỗi ghi lại để in."""
    r0 = body_stats(ref)
    r1 = body_stats(img, r0[0]) if r0 else None
    if not r1:
        return 'không đo được, giữ nguyên'
    sm = round(max(slim[0], min(slim[1], r0[1] / r1[1])), 3)
    vm = round(max(vlim[0], min(vlim[1], r0[2] / r1[2])), 3)
    if abs(sm - 1) > 0.02 or abs(vm - 1) > 0.02:
        A.B.adjust(img, sm, 1.0, vm, 0)
    return f'S {r1[1]:.3f}->{r0[1]:.3f}, V {r1[2]:.3f}->{r0[2]:.3f}: S × {sm}, V × {vm}'


BINS = 12           # dải sắc 30°; thêm một dải "nhạt" (S < 0,25: bụng kem, lòng trắng mắt)


def _bin_stats(img):
    import colorsys
    import statistics as st
    acc = {}
    for r, g, b, a in img.getdata():
        if a > 230:
            h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v < 0.3:
                continue
            key = BINS if sa < 0.25 else int(h * BINS) % BINS
            acc.setdefault(key, ([], []))
            acc[key][0].append(sa)
            acc[key][1].append(v)
    return {k: (st.median(s), st.median(v), len(s)) for k, (s, v) in acc.items()}


def match_bands(img, ref, lim=(0.8, 1.25), least=40):
    """Màu từng dải sắc (thân xanh, bờm vàng, bụng kem…) về như ref: hệ số S, V riêng mỗi dải (trung vị điểm V ≥ 0,3),
    nội suy giữa tâm hai dải kề nhau cho mép mượt; dải ít điểm (< least) hoặc nét tối (V < 0,3) giữ nguyên."""
    import colorsys
    r0, r1 = _bin_stats(ref), _bin_stats(img)
    k = {}
    for b in r0:
        if b in r1 and r0[b][2] >= least and r1[b][2] >= least:
            k[b] = tuple(max(lim[0], min(lim[1], r0[b][i] / r1[b][i])) for i in (0, 1))
    if BINS in k:                                   # dải nhạt: S gần 0 nên tỉ số S nhiễu, chỉ chỉnh V
        k[BINS] = (1.0, k[BINS][1])
    if not k:
        return 'không đo được'
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v < 0.3:
                continue
            if sa < 0.25:
                ks, kv = k.get(BINS, (1.0, 1.0))
            else:
                f = h * BINS - 0.5
                lo = int(f // 1) % BINS
                w = f - (f // 1)
                a0, a1 = k.get(lo, (1.0, 1.0)), k.get((lo + 1) % BINS, (1.0, 1.0))
                ks, kv = a0[0] * (1 - w) + a1[0] * w, a0[1] * (1 - w) + a1[1] * w
            ramp = min(1.0, (v - 0.3) / 0.2)            # 0,3–0,5: nét tối đổi dần, như B.adjust
            ks, kv = 1 + (ks - 1) * ramp, 1 + (kv - 1) * ramp
            rr, gg, bb = colorsys.hsv_to_rgb(h, min(1.0, sa * ks), min(1.0, v * kv))
            px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    return ', '.join(f'{b * 30 if b < BINS else "nhạt"}: S×{ks:.2f} V×{kv:.2f}' for b, (ks, kv) in sorted(k.items()))


# dải sắc thân phải khớp sắc với khung 0 (Codex có lưới tô xanh ngả xanh ngọc: rồng khung 17–48 lệch tới 75% điểm sang
# 120–150° trong khi gốc ở 90–120°)
HUE_FIX = {'than_long': [(0.20, 0.50)]}


def match_hue(img, ref, lo, hi, edge=0.03):
    """Xoay sắc các điểm trong [lo, hi] (S > 0,2, V ≥ 0,3) để trung vị sắc bằng của ref; mép dải mềm `edge`."""
    import colorsys
    import statistics as st

    def hues(im):
        return [colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[0] for r, g, b, a in im.getdata()
                if a > 230 and lo <= colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[0] < hi
                and colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[1] > 0.3]
    h0, h1 = hues(ref), hues(img)
    if len(h0) < 40 or len(h1) < 40:
        return 'không đo được'
    dh = st.median(h0) - st.median(h1)
    if abs(dh) < 0.005:
        return f'lệch {dh * 360:+.0f}°, giữ'
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if sa <= 0.2 or not (lo - edge <= h < hi + edge):
                continue
            w = min(1.0, (h - (lo - edge)) / edge, ((hi + edge) - h) / edge)
            rr, gg, bb = colorsys.hsv_to_rgb((h + dh * w) % 1.0, sa, v)
            px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    return f'xoay {dh * 360:+.0f}°'


# mảng màu khớp phân vị (S, V) với khung 0: (sắc thấp, sắc cao). Khớp theo dải 30° cố định bị nhiễu khi khung 0 có ít
# điểm trong dải (rồng khung 22/24: thân V trung vị 0,59 so với gốc 0,44 dù đã khớp dải)
QUANT = {'than_long': [(0.20, 0.50), (0.06, 0.20)]}


def match_quant(img, ref, lo, hi):
    """Điểm có sắc trong [lo, hi), S > 0,25, V ≥ 0,2: S và V mỗi điểm đổi theo phân vị (thứ hạng trong khung này -> giá
    trị cùng thứ hạng ở ref). Giữ thứ tự sáng tối nên giữ nét bóng; mảng tổng thể về đúng độ sáng, độ đậm của gốc."""
    import bisect
    import colorsys

    def take(im):
        S, V = [], []
        for r, g, b, a in im.getdata():
            if a > 230:
                h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                if lo <= h < hi and sa > 0.25 and v >= 0.2:
                    S.append(sa)
                    V.append(v)
        return sorted(S), sorted(V)
    S0, V0 = take(ref)
    S1, V1 = take(img)
    if len(S0) < 100 or len(S1) < 100:
        return 'ít điểm, giữ'

    def mapq(x, src, dst):
        q = bisect.bisect_left(src, x) / len(src)
        return dst[min(len(dst) - 1, int(q * len(dst)))]
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if not (lo <= h < hi and sa > 0.25 and v >= 0.2):
                continue
            rr, gg, bb = colorsys.hsv_to_rgb(h, mapq(sa, S1, S0), mapq(v, V1, V0))
            px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    med = lambda L: L[len(L) // 2]
    return f'{lo * 360:.0f}–{hi * 360:.0f}°: S {med(S1):.2f}->{med(S0):.2f}, V {med(V1):.2f}->{med(V0):.2f}'


def iou(a, b, t=128):
    a = a.getchannel('A').point(lambda v: 255 if v > t else 0)
    b = b.getchannel('A').point(lambda v: 255 if v > t else 0)
    u = ImageChops.lighter(a, b).histogram()[255]
    return ImageChops.multiply(a, b).histogram()[255] / u if u else 1.0


def cmd_build(key):
    s = spec(key)
    d, k, size, anchor, canv = v2.old(s)
    ox, oy = offset(s, canv[0])
    st = Image.open(s['v3'] / 'stand.png').convert('RGBA')
    oi = v2.orig_index(s)
    back = {o: j for j, o in enumerate(oi)}
    lock = {back[a]: back[b] for a, b in s.get('lock', {}).items() if a in back and b in back}
    same = {back[a]: back[b] for a, b in s.get('same', {}).items() if a in back and b in back}
    zone = {back[a]: (z[0] + ox, z[1] + oy, z[2] + ox, z[3] + oy) for a, z in s.get('lock_zone', {}).items() if a in back}
    cells = {0: st}
    pal = palette(s) if 'master' in s else None
    n = len(list(s['v3'].glob('g*_lay.json')))
    for gi in range(n):
        lay = json.load(open(s['v3'] / f'g{gi}_lay.json'))
        png = pick(s, gi)
        if not png:
            print(f'g{gi}: CHƯA CÓ ẢNH {lay["frames"]}')
            continue
        try:
            res = v2.cut_grid(png, lay, size)
        except ValueError as e:
            print(f'g{gi}: BỎ ({e}), giữ khung cũ {lay["frames"]}')
            continue
        for j, img in zip(lay['frames'], res[1:]):
            if v2.bbox(img, 160) is None:
                print(f'khung {j}: ô trống')
                continue
            cells[j] = finish(s, img)
        print(f'g{gi}: {png.relative_to(s["dir"])}')
    final = {0: st}
    order = sorted(range(1, len(canv)), key=lambda j: (j in lock or j in same, j))
    log = []
    for j in order:
        if j in same:
            continue
        if j not in cells:
            final[j] = canv[j]
            log.append(f'{j}: GIỮ KHUNG CŨ (chưa có ô)')
            continue
        img = cells[j]
        hue = '; '.join(match_hue(img, st, lo, hi) for lo, hi in HUE_FIX.get(key, []))
        if key in QUANT:
            bands = '; '.join(match_quant(img, st, lo, hi) for lo, hi in QUANT[key])
        else:
            bands = match_bands(img, st)
        bands += f'; sắc {hue}' if hue else ''
        if 'master' in s:
            img = to_palette(img, pal)
            bands += '; ép bảng màu master'
        if j in lock:
            kj = lock[j]
            mask = A.diff_mask(canv[kj], canv[j])
            img, off = A.lock(final[kj], img, mask, zone.get(j), s.get('lock_keep', 40))
            how = f'khoá theo {kj}, dời {off}'
        else:
            ob, nb = v2.bbox(canv[j], 160), v2.bbox(img, 160)
            img = A.shift(img, 0, ob[3] - nb[3])
            how = 'đáy như khung cũ'
        final[j] = img
        log.append(f'{j}: {how}; màu {bands}')
    # khung giống hệt khung kj trừ hiệu ứng dán từ khuôn (chữ zZ): vùng hiệu ứng = hợp mọi chỗ khác nhau trong nhóm,
    # cả khung kj cũng lấy vùng đó từ khung cũ (Codex vẽ chữ zZ mờ, chỗ chữ chồng nhau giữa hai khung thì vỡ nét)
    for kj in sorted(set(same.values())):
        group = [j for j, k in same.items() if k == kj]
        zone_m = None
        for j in group:
            # không dùng A.diff_mask: bước mở 3×3 của nó xoá nét chữ mảnh 1–2 px
            r, g, b, a = ImageChops.difference(canv[kj], canv[j]).split()
            m = ImageChops.lighter(ImageChops.lighter(r, g), ImageChops.lighter(b, a)).point(lambda v: 255 if v > 40 else 0)
            m = m.filter(ImageFilter.MaxFilter(5))
            zone_m = m if zone_m is None else ImageChops.lighter(zone_m, m)
        # xoá nét thừa Codex vẽ quanh chữ: chỉ giữ điểm nằm trong thân cũ (nới 4 px) hoặc trong vùng chữ
        body = ImageChops.subtract(canv[kj].getchannel('A').point(lambda v: 255 if v > 40 else 0), zone_m)
        keep = ImageChops.lighter(body.filter(ImageFilter.MaxFilter(9)), zone_m)
        base = final[kj].copy()
        base.putalpha(ImageChops.multiply(base.getchannel('A'), keep))
        for j in [kj] + group:
            final[j] = Image.composite(canv[j], base, zone_m)
            log.append(f'{j}: = {kj} + vùng hiệu ứng của nhóm lấy từ khung cũ')
    lines = []
    for j in range(len(canv)):
        lines.append(f'khung {j:2d}: trùng dáng cũ {iou(canv[j], final[j]):.3f}')
    (s['v3'] / 'shape.txt').write_text('\n'.join(log + [''] + lines) + '\n')
    print('\n'.join(l for l in lines if float(l.split()[-1]) < 0.85) or 'mọi khung trùng dáng cũ ≥ 0,85')
    # xếp tấm, giữ trạng thái + hold + lift
    frames = []
    for j in range(len(canv)):
        img = final[j]
        bb = v2.bbox(img)
        x0, y0 = bb[0] - (bb[0] - anchor[0]) % 2, bb[1] - (bb[1] - anchor[1]) % 2
        x1, y1 = bb[2] + (bb[2] - x0) % 2, bb[3] + (bb[3] - y0) % 2
        frames.append((img.crop((x0, y0, x1, y1)), (anchor[0] - x0) // 2, (anchor[1] - y0) // 2))
    width = 2 * round(math.sqrt(sum(f[0].width * f[0].height for f in frames) * 1.3) / 2)
    width = max(width, max(f[0].width for f in frames))
    width += width % 2
    sheet, boxes = A.B.pack([f[0] for f in frames], width)
    if sheet.height % 2:
        sheet = sheet.crop((0, 0, sheet.width, sheet.height + 1))
    nd = json.loads(json.dumps(d))
    nd['size'] = [sheet.width // 2, sheet.height // 2]
    for f, (img, ax, ay), (bx, by, bw, bh) in zip(nd['frames'], frames, boxes):
        f.update({'x': bx // 2, 'y': by // 2, 'w': bw // 2, 'h': bh // 2, 'ax': ax, 'ay': ay})
    o = s['v3'] / 'out'
    o.mkdir(exist_ok=True)
    sheet.save(o / f"pet_{s['id']}.png")
    (o / f"pet_{s['id']}.pet.bytes").write_bytes(A.write_pet(nd))
    print(f"pet_{s['id']}: tấm {sheet.size}, {len(frames)} khung")
    cdir = s['v3'] / 'check'
    cdir.mkdir(exist_ok=True)
    G = (128, 128, 128, 255)
    cols = 10
    rows = (len(canv) + cols - 1) // cols
    bw_, bh_ = size
    board = Image.new('RGBA', (cols * bw_, rows * 2 * bh_), G)
    for j in range(len(canv)):
        x, y = (j % cols) * bw_, (j // cols) * 2 * bh_
        board.alpha_composite(canv[j], (x, y))
        board.alpha_composite(final[j], (x, y + bh_))
        ImageDraw.Draw(board).text((x + 3, y + 2), str(j), fill=(255, 255, 255, 255))
    board.save(cdir / 'board_1x.png')
    for name, stt in d['states'].items():
        fr = [A.on(G, final[j]).resize((bw_ * 2, bh_ * 2), Image.NEAREST).convert('RGB') for j in stt['frames']]
        dur = [max(80, A_hold(d['frames'][j].get('hold', stt.get('hold', 3))) * 40) for j in stt['frames']]
        fr[0].save(cdir / f'{name}.gif', save_all=True, append_images=fr[1:], duration=dur, loop=0)
    print('đã ghi', cdir)


def A_hold(h):
    """hold là số hoặc cặp [min, max] (tick): lấy trung bình."""
    return sum(h) / len(h) if isinstance(h, list) else h


if __name__ == '__main__':
    cmd, key = sys.argv[1], sys.argv[2]
    if cmd == 'grids':
        cmd_grids(key)
    elif cmd == 'run':
        cmd_run(key, [int(v) for v in sys.argv[3:]])
    elif cmd == 'build':
        cmd_build(key)
