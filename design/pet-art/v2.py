#!/usr/bin/env python3
"""Vẽ lại thú Codex cho NÉT (07/12, người dùng: "rất mờ, Chồn nét hơn").

BỎ (07/12): bản chuẩn "ít chi tiết" đổi hình ảnh gốc (rồng mất sừng cong, vảy; chim mất lông cánh), người dùng: "ko được
đổi hình của ảnh gốc". Dùng v3.py; tệp này còn giữ vì v3.py và attack_orig.py dùng các hàm chung (old, down, cut_grid…).

Bản cũ mờ vì Codex trả lưới 10 dáng ở ~1550 điểm (mỗi dáng ~1,8 điểm Codex cho một điểm khung) và tự vẽ vân vảy li ti.
Cách mới: một bản chuẩn to, ít chi tiết (ai/<key>/v2/master.png, Codex vẽ lại dáng đứng cũ ở 1254 điểm), rồi mỗi lưới
2×2 chỉ 3 dáng: ô 1 là bản chuẩn, 3 ô kia là khung cũ (ai/<key>/out) làm dáng giữ chỗ, phóng to; mỗi dáng ~4–5 điểm
Codex cho một điểm khung. Thu về bằng Lanczos (premultiplied), không làm mịn trung vị. Tấm mới giữ nguyên trạng thái,
thứ tự khung, neo, hold, lift của .pet cũ; chỉ hình khung đổi.

  grids <key>            ai/<key>/v2/g<N>_in.png + g<N>_lay.json + g<N>_prompt.txt
  run   <key> [N...]     chạy Codex các lưới (song song 4), ra v2/g<N>_r<k>/out.png
  build <key>            lấy v2/g<N>.png (hoặc lần chạy đầu có ảnh) -> v2/out/pet_<id>.png + .pet.bytes, bảng xem
"""
import json
import re
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageDraw

import pet_art as A

HERE = Path(__file__).resolve().parent
SIDE = 1254          # cỡ ảnh Codex trả (vuông)
GAP = 36             # lề magenta giữa các ô (điểm ảnh vào)
MARGIN = 10          # lề quanh vùng hình trong ô (điểm khung)
GROUP = 3

PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout: every figure stays inside its own cell, at exactly the same position and size as in in.png, with magenta between the cells. Nothing crosses from one cell into another. Empty cells stay plain magenta.

in.png is a sprite sheet of {name}, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is the FINISHED pet: clean vector-style mascot art with one very thick smooth dark outline, big simple shapes, smooth gradients, no texture. Keep the top-left cell exactly as it is.

The other cells are OLD, BLURRY DRAFTS of the same pet in other animation frames. Redraw each draft as THE FINISHED PET of the top-left cell: the same face, eyes, colours, shapes, outline thickness and level of detail (big simple shapes, NO scales, NO fur strokes, NO tiny details), at the same size as the top-left cell. Copy from the draft ONLY the pose: the body lean, head angle, leg/wing/tail positions, the facial expression, the position and size in the cell, and any effect (fire, sparks, hearts, tears, sweat drops, stars, spiral eyes, "z Z" letters, thought bubbles, food). Redraw those effects as clean bold flat shapes with a thick outline in the same style. Never copy the draft's blurry, grainy rendering.

NO grain, NO noise, NO texture, NO blur, NO specks, NO hatching, NO jagged or lumpy lines. No other text. No shadow on the ground.

THE CELLS (left to right, top to bottom):
1. The finished pet (keep exactly).
{cells}
"""


def spec(key):
    s = A.spec(key)
    s['v2'] = s['dir'] / 'v2'
    s['v2'].mkdir(exist_ok=True)
    return s


def old(s):
    """Tấm cũ (ai/<key>/out) và khung chung: neo, cỡ, mọi khung đặt lên khung chung."""
    src = s['dir'] / 'out'
    d = json.loads((src / f"pet_{s['id']}.pet.bytes").read_text())
    im = Image.open(src / f"pet_{s['id']}.png").convert('RGBA')
    k = im.width / d['size'][0]
    L = max(round(f['ax'] * k) for f in d['frames']) + MARGIN * 3
    R = max(round((f['w'] - f['ax']) * k) for f in d['frames']) + MARGIN * 3
    T = max(round(f['ay'] * k) for f in d['frames']) + MARGIN * 3
    B_ = max(round((f['h'] - f['ay']) * k) for f in d['frames']) + MARGIN * 3
    size, anchor = (L + R, T + B_), (L, T)
    canv = []
    for f in d['frames']:
        c = Image.new('RGBA', size, (0, 0, 0, 0))
        fr = im.crop(tuple(round(v * k) for v in (f['x'], f['y'], f['x'] + f['w'], f['y'] + f['h'])))
        c.alpha_composite(fr, (L - round(f['ax'] * k), T - round(f['ay'] * k)))
        canv.append(c)
    return d, k, size, anchor, canv


def orig_index(s):
    """Khung j của tấm cũ ứng với khung gốc nào trong spec (build xếp theo sorted(khung gốc))."""
    keys = {0}
    for g in s['grids']:
        keys.update(g)
    return sorted(keys)


def keyed(im):
    return A.P.key(im, edges_only=True)


def master_fig(s):
    m = keyed(Image.open(s['v2'] / 'master.png'))
    return m.crop(m.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox())


def down(img, size):
    return img.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')


def stand_canvas(s, size, canv0):
    """Khung 0 mới: bản chuẩn thu về bằng bề ngang hình đứng cũ, đáy và tâm ngang như cũ."""
    m = master_fig(s)
    bb = canv0.getchannel('A').point(lambda v: 255 if v > 160 else 0).getbbox()
    w = bb[2] - bb[0]
    h = round(m.height * w / m.width)
    fig = down(m, (w, h))
    c = Image.new('RGBA', size, (0, 0, 0, 0))
    c.alpha_composite(fig, ((bb[0] + bb[2]) // 2 - w // 2, bb[3] - h))
    return c, ((bb[0] + bb[2]) // 2 - w // 2, bb[3] - h, w, h)


def bbox(img, thr=8):
    return img.getchannel('A').point(lambda v: 255 if v > thr else 0).getbbox()


def cmd_grids(key):
    s = spec(key)
    d, k, size, anchor, canv = old(s)
    st, (sx, sy, sw, sh) = stand_canvas(s, size, canv[0])
    st.save(s['v2'] / 'stand.png')
    m = master_fig(s)
    oi = orig_index(s)
    text = s.get('text', {})
    groups = [list(range(j, min(j + GROUP, len(canv)))) for j in range(1, len(canv), GROUP)]
    for gi, fr in enumerate(groups):
        boxes = [bbox(st)] + [bbox(canv[j]) for j in fr]
        rx0 = max(0, min(b[0] for b in boxes) - MARGIN)
        ry0 = max(0, min(b[1] for b in boxes) - MARGIN)
        rx1 = min(size[0], max(b[2] for b in boxes) + MARGIN)
        ry1 = min(size[1], max(b[3] for b in boxes) + MARGIN)
        rw, rh = rx1 - rx0, ry1 - ry0
        S = min((SIDE - 3 * GAP) / (2 * rw), (SIDE - 3 * GAP) / (2 * rh))
        cw, ch = round(rw * S), round(rh * S)
        W, H = 2 * cw + 3 * GAP, 2 * ch + 3 * GAP
        g = Image.new('RGBA', (W, H), (255, 0, 255, 255))
        cells = []
        for c in range(4):
            x, y = GAP + (c % 2) * (cw + GAP), GAP + (c // 2) * (ch + GAP)
            cells.append([x, y, cw, ch])
            if c == 0:
                fig = down(m, (round(sw * S), round(sh * S)))
                g.alpha_composite(fig, (x + round((sx - rx0) * S), y + round((sy - ry0) * S)))
            elif c - 1 < len(fr):
                ph = canv[fr[c - 1]].crop((rx0, ry0, rx1, ry1)).resize((cw, ch), Image.LANCZOS)
                g.alpha_composite(ph, (x, y))
        g.convert('RGB').save(s['v2'] / f'g{gi}_in.png')
        json.dump({'size': [W, H], 'cells': cells, 'frames': fr, 'region': [rx0, ry0, rx1, ry1], 'S': S},
                  open(s['v2'] / f'g{gi}_lay.json', 'w'))
        lines = []
        for c, j in enumerate(fr):
            t = text.get(oi[j]) if j < len(oi) else None
            t = re.sub(r'\{cell:\d+\}', 'another frame', t.replace('{cell:0}', 'cell 1')) if t else 'copy the pose of the draft'
            lines.append(f'{c + 2}. {t[0].upper() + t[1:]}.')
        for c in range(len(fr), 3):
            lines.append(f'{c + 2}. Empty: plain magenta.')
        (s['v2'] / f'g{gi}_prompt.txt').write_text(PROMPT.format(name=s['prompt_name'], cells='\n'.join(lines)))
    print(f'{key}: {len(groups)} lưới, khung chung {size}, neo {anchor}')


def cmd_run(key, which, tries=1, par=4):
    s = spec(key)
    n = len(list(s['v2'].glob('g*_lay.json')))
    which = which or list(range(n))
    jobs = [(gi, t) for gi in which for t in range(1, tries + 1)]

    def one(job):
        gi, t = job
        run = s['v2'] / f'g{gi}_r{t}'
        subprocess.run(['./codex_run.sh', str(run), str(s['v2'] / f'g{gi}_in.png'), str(s['v2'] / f'g{gi}_prompt.txt'), 'in.png'],
                       cwd=HERE, capture_output=True)
        return gi, t, (run / 'out.png').exists()

    with ThreadPoolExecutor(par) as ex:
        for gi, t, ok in ex.map(one, jobs):
            print(f'g{gi} r{t}: {"có ảnh" if ok else "KHÔNG CÓ ẢNH"}', flush=True)


def pick(s, gi):
    p = s['v2'] / f'g{gi}.png'
    if p.exists():
        return p
    runs = sorted(s['v2'].glob(f'g{gi}_r*/out.png'))
    return runs[0] if runs else None


def cut_grid(png, lay, size):
    out = Image.open(png).convert('RGB')
    W, H = lay['size']
    fx, fy = out.width / W, out.height / H
    if abs(fx / fy - 1) > 0.03:
        raise ValueError(f'{png}: Codex đổi tỉ lệ ({out.size} so với {W}x{H})')
    rx0, ry0, rx1, ry1 = lay['region']
    res = []
    for x, y, cw, ch in lay['cells']:
        part = out.crop((round(x * fx), round(y * fy), round((x + cw) * fx), round((y + ch) * fy)))
        part = keyed(part)
        part = down(part, (rx1 - rx0, ry1 - ry0))
        A.clean_edge(part)
        c = Image.new('RGBA', size, (0, 0, 0, 0))
        c.alpha_composite(part, (rx0, ry0))
        res.append(c)
    return res


def mean_rgb(img):
    n = r = g = b = 0
    for pr, pg, pb, pa in img.getdata():
        if pa > 230:
            n += 1
            r += pr
            g += pg
            b += pb
    return (r / n, g / n, b / n) if n else (1, 1, 1)


def gain(img, gn):
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (min(255, round(r * gn[0])), min(255, round(g * gn[1])), min(255, round(b * gn[2])), a)


def cmd_build(key):
    s = spec(key)
    d, k, size, anchor, canv = old(s)
    st = Image.open(s['v2'] / 'stand.png').convert('RGBA')
    ref = mean_rgb(st)
    final = {0: st}
    n = len(list(s['v2'].glob('g*_lay.json')))
    for gi in range(n):
        lay = json.load(open(s['v2'] / f'g{gi}_lay.json'))
        png = pick(s, gi)
        if not png:
            print(f'g{gi}: CHƯA CÓ ẢNH, giữ khung cũ {lay["frames"]}')
            for j in lay['frames']:
                final[j] = canv[j]
            continue
        res = cut_grid(png, lay, size)
        m0 = mean_rgb(res[0])
        gn = tuple(max(0.88, min(1.12, a / b)) for a, b in zip(ref, m0))
        for j, img in zip(lay['frames'], res[1:]):
            gain(img, gn)
            ob, nb = bbox(canv[j], 160), bbox(img, 160)
            if nb is None:
                print(f'khung {j}: ô trống, giữ khung cũ')
                img = canv[j]
            else:
                img = A.shift(img, 0, ob[3] - nb[3])           # đáy hình như khung cũ (chân chạm đất, độ cao khi bay)
            final[j] = img
        print(f'g{gi}: {png.relative_to(s["dir"])}, màu × {tuple(round(v, 3) for v in gn)}')
    # xếp tấm, giữ trạng thái + hold + lift
    frames = []
    for j in range(len(canv)):
        img = final[j]
        bb = bbox(img)
        x0, y0 = bb[0] - (bb[0] - anchor[0]) % 2, bb[1] - (bb[1] - anchor[1]) % 2
        x1, y1 = bb[2] + (bb[2] - x0) % 2, bb[3] + (bb[3] - y0) % 2
        frames.append((img.crop((x0, y0, x1, y1)), (anchor[0] - x0) // 2, (anchor[1] - y0) // 2))
    import math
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
    o = s['v2'] / 'out'
    o.mkdir(exist_ok=True)
    sheet.save(o / f"pet_{s['id']}.png")
    (o / f"pet_{s['id']}.pet.bytes").write_bytes(A.write_pet(nd))
    print(f"pet_{s['id']}: tấm {sheet.size}, {len(frames)} khung")
    # bảng xem 1:1 (cũ trên, mới dưới) và GIF từng trạng thái ×2 NEAREST
    cdir = s['v2'] / 'check'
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
