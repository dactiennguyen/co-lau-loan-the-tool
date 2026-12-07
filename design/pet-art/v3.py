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
- màu thân từng khung kéo về khung 0 (trung vị S, V điểm cùng sắc).
Kiểm: v3/check/board_1x.png (cũ trên, mới dưới), GIF, shape.txt (độ trùng dáng mỗi khung so với khung cũ).

  grids <key> | run <key> [N...] | build <key>
"""
import json
import math
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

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


def spec(key):
    s = v2.spec(key)
    s['v3'] = s['dir'] / 'v3'
    s['v3'].mkdir(exist_ok=True)
    return s


def src_cell(s):
    """Ảnh gốc đã bỏ nền, cắt đúng ô của stand_lay (cỡ cw*fx × ch*fx), fx điểm gốc cho một điểm khung."""
    lay = json.load(open(s['dir'] / 'stand_lay.json'))
    src = Image.open(s['dir'] / 'pick_stand.png').convert('RGBA')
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
    """Như bước cắt cũ nhưng không làm mịn, không tô nét trong: calm_greens, tone.json, tô viền ngoài, sạch mép."""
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
        W, H = 2 * cw + 3 * GAP, 2 * ch + 3 * GAP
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
    n = len(list(s['v3'].glob('g*_lay.json')))
    for gi in range(n):
        lay = json.load(open(s['v3'] / f'g{gi}_lay.json'))
        png = pick(s, gi)
        if not png:
            print(f'g{gi}: CHƯA CÓ ẢNH {lay["frames"]}')
            continue
        res = v2.cut_grid(png, lay, size)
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
        match_body(img, st)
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
        log.append(f'{j}: {how}')
    for j, kj in same.items():
        # khung giống hệt khung kj trừ hiệu ứng dán từ khuôn (chữ zZ): phần khác lấy y từ khung cũ
        mask = A.diff_mask(canv[kj], canv[j], grow=2)
        final[j] = Image.composite(canv[j], final[kj], mask)
        log.append(f'{j}: = {kj} + phần khác từ khung cũ')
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
        dur = [max(80, d['frames'][j].get('hold', stt.get('hold', 3)) * 40) for j in stt['frames']]
        fr[0].save(cdir / f'{name}.gif', save_all=True, append_images=fr[1:], duration=dur, loop=0)
    print('đã ghi', cdir)


if __name__ == '__main__':
    cmd, key = sys.argv[1], sys.argv[2]
    if cmd == 'grids':
        cmd_grids(key)
    elif cmd == 'run':
        cmd_run(key, [int(v) for v in sys.argv[3:]])
    elif cmd == 'build':
        cmd_build(key)
