"""Đọc tấm ảnh quái của game (games/Assets/GameAssets/mobs) để xem và đo style trước khi vẽ quái mới (docs/remake/mob-art.md).

Mỗi loại quái n có hai tấm: tấm trận `n.png` + `(n+9).fx.bytes` và tấm đi bộ `(n+8).png` + `(n+8).fx.bytes`.
`.fx` (big endian, docs/app/events/06-map-mobs.md#ảnh-quái): khung trên tấm, động tác, bước (mảnh = khung + dx, dy), bảng nhịp.

python3 design/mob-art/mob_sheets.py contact <thư mục ra>        ảnh tổng hợp dáng đứng của cả 86 quái (30 quái mỗi tấm)
python3 design/mob-art/mob_sheets.py strip <tấm> <thư mục ra>    mọi bước của mọi động tác + 1/3 số bước đi bộ của một quái
python3 design/mob-art/mob_sheets.py stats                        viền, độ sáng, bão hoà, bóng, số màu của từng quái
python3 design/mob-art/mob_sheets.py groups                       các nhóm quái cùng hình khác màu (bóng hình trùng > 90%)
python3 design/mob-art/mob_sheets.py fx <tấm>                     in động tác, số bước, bảng nhịp của tấm trận và tấm đi bộ"""
import colorsys
import os
import statistics as st
import struct
import sys
from pathlib import Path

from PIL import Image, ImageDraw

MOBS = Path(__file__).resolve().parents[2] / 'games' / 'Assets' / 'GameAssets' / 'mobs'
ACTIONS = ('đứng', 'vung đòn', 'lao tới', 'trúng đòn', 'ngã', 'hiệu ứng 5', 'hiệu ứng 6', 'hiệu ứng 7')


def parse(path):
    b = Path(path).read_bytes()
    o = 0

    def r(fmt):
        nonlocal o
        v = struct.unpack_from('>' + fmt, b, o)
        o += struct.calcsize('>' + fmt)
        return v

    _, sheet, w, h, _, nf = r('BiHHBH')
    frames = [r('HHHH') for _ in range(nf)]
    (na,) = r('B')
    acts = []
    for _ in range(na):
        aid, aw, ah, anchor, loop, extra, ns = r('BHHBBHB')
        steps = []
        for _ in range(ns):
            (np_,) = r('B')
            steps.append([r('Hhh') for _ in range(np_)])
        (n,) = r('H')
        ticks = list(r('h' * n)) if n else []
        acts.append(dict(id=aid, w=aw, h=ah, anchor=anchor, loop=loop, extra=extra, steps=steps, ticks=ticks))
    assert o == len(b), f'{path}: đọc {o}/{len(b)} byte'
    return dict(sheet=sheet, w=w, h=h, frames=frames, acts=acts)


def battle_sheets():
    return sorted(int(f[:-4]) for f in os.listdir(MOBS) if f.endswith('.png') and int(f[:-4]) % 10 == 0)


# Khuôn ảo = khuôn gốc phóng to đều (khung, dx, dy, hộp × k; neo đáy-trái nên chân vẫn ở đáy hộp, nhịp giữ nguyên), cho boss
# cần to hơn khuôn cùng dáng: cut() thu ô Codex theo tỉ lệ khung chứ không theo cỡ hình, nên cỡ quái mới = cỡ khuôn.
# Vệ Xích Hóa Ma (102140, boss cuối M17): Vệ Xích gốc 101050 (hình đứng 174×180) × 1,25.
# Hắc Viêm Ma (102340, boss M31): ma kiếm khách áo choàng 100750 (hình đứng 190×180) × 1,25.
# Ma Trơi (102380, Luyện Ngục 6): slime hồng 100110 (hình đứng 138×104) × 1,3 cho bằng quái thường cùng tầng (11/12, chủ game:
# "to ra" nhưng không mờ; phóng tấm đã dựng bằng `scale` thì mềm nét).
SCALED = {191050: (101050, 1.25), 190750: (100750, 1.25), 190110: (100110, 1.3)}


def _scaled(n, walk, k):
    im, fx = load(n, walk)
    frames, tiles = [], []
    x = y = rowh = 0
    for fx0, fy0, w, h in fx['frames']:                       # từng khung phóng riêng (phóng cả tấm thì lem khung bên cạnh)
        # NEAREST: LANCZOS / BILINEAR làm viền tối của mũi đao 101050 lan xuống hàng bóng, base_shadow vẽ thêm một elip rời
        # dưới mũi đao; NEAREST giữ đúng số elip và hộp bóng ×1,25 ở mọi bước
        t = im.crop((fx0, fy0, fx0 + w, fy0 + h)).resize((max(1, round(w * k)), max(1, round(h * k))), Image.NEAREST)
        if x + t.width > 2048:
            x, y, rowh = 0, y + rowh + 2, 0
        frames.append((x, y, t.width, t.height))
        tiles.append(t)
        x, rowh = x + t.width + 2, max(rowh, t.height)
    sheet = Image.new('RGBA', (2048, y + rowh), (0, 0, 0, 0))
    for (px, py, _, _), t in zip(frames, tiles):
        sheet.alpha_composite(t, (px, py))
    acts = [dict(a, w=round(a['w'] * k), h=round(a['h'] * k),
                 steps=[[(fi, round(dx * k), round(dy * k)) for fi, dx, dy in st] for st in a['steps']]) for a in fx['acts']]
    return sheet, dict(fx, w=sheet.width, h=sheet.height, frames=frames, acts=acts)


def load(n, walk=False):
    if n in SCALED:
        return _scaled(*SCALED[n][:1], walk, SCALED[n][1])
    s = n + 8 if walk else n
    return Image.open(MOBS / f'{s}.png').convert('RGBA'), parse(MOBS / f'{s + (0 if walk else 9)}.fx.bytes')


def pose(im, fx, action, step, bg=(0, 0, 0, 0)):
    a = fx['acts'][action]
    c = Image.new('RGBA', (a['w'], a['h']), bg)
    for fi, dx, dy in a['steps'][step]:
        x, y, w, h = fx['frames'][fi]
        c.alpha_composite(im.crop((x, y, x + w, y + h)), (max(0, dx), max(0, dy)))
    return c


def contact(out):
    os.makedirs(out, exist_ok=True)
    cells = []
    for n in battle_sheets():
        im, fx = load(n)
        p = pose(im, fx, 0, 0)
        cells.append((n, p.crop(p.getbbox())))
    size = 170
    for part in range(0, len(cells), 30):
        chunk = cells[part:part + 30]
        sheet = Image.new('RGBA', (size * 6, (size + 14) * ((len(chunk) + 5) // 6)), (225, 225, 225, 255))
        d = ImageDraw.Draw(sheet)
        for i, (n, p) in enumerate(chunk):
            k = min(1, (size - 6) / max(p.size))
            q = p.resize((max(1, int(p.width * k)), max(1, int(p.height * k))), Image.LANCZOS)
            x, y = (i % 6) * size, (i // 6) * (size + 14)
            sheet.alpha_composite(q, (x + (size - q.width) // 2, y + size - q.height))
            d.text((x + 3, y + size), f'{(n - 100000) // 10} ({n}) {p.width}x{p.height}', fill=(0, 0, 0, 255))
        sheet.save(Path(out) / f'contact_{part // 30}.png')


def strip(n, out):
    os.makedirs(out, exist_ok=True)
    im, fx = load(n)
    poses = [pose(im, fx, a, s) for a in range(len(fx['acts'])) for s in range(len(fx['acts'][a]['steps']))]
    wim, wfx = load(n, walk=True)
    walks = [pose(wim, wfx, 0, s) for s in range(0, len(wfx['acts'][0]['steps']), 3)]
    allp = poses + walks
    h = max(p.height for p in allp)
    img = Image.new('RGBA', (sum(p.width + 6 for p in allp), h + 14), (200, 200, 200, 255))
    d = ImageDraw.Draw(img)
    d.text((2, h + 1), f'{n}: tấm trận {len(poses)} bước | đi bộ {len(wfx["acts"][0]["steps"])} bước (vẽ 1/3)', fill=(0, 0, 0, 255))
    x = 0
    for i, p in enumerate(allp):
        img.paste(Image.new('RGBA', p.size, (235, 235, 235, 255) if i < len(poses) else (210, 225, 240, 255)), (x, h - p.height))
        img.alpha_composite(p, (x, h - p.height))
        x += p.width + 6
    img.save(Path(out) / f'{n}.png')


def measure(n):
    im, fx = load(n)
    c = pose(im, fx, 0, 0)
    px = c.load()
    w, h = c.size
    bb = c.getbbox()
    edge, inner = [], []
    ring = ((2, 0), (-2, 0), (0, 2), (0, -2), (1, 0), (-1, 0), (0, 1), (0, -1))
    for j in range(h):
        for i in range(w):
            p = px[i, j]
            if p[3] < 230:
                continue
            hsv = colorsys.rgb_to_hsv(*(q / 255 for q in p[:3]))
            if any(px[min(w - 1, max(0, i + di)), min(h - 1, max(0, j + dj))][3] < 128 for di, dj in ring):
                if j < bb[1] + (bb[3] - bb[1]) * 0.75:     # bỏ 1/4 đáy: bóng dưới chân
                    edge.append(hsv)
            else:
                inner.append(hsv)
    solid = [p for p in c.getdata() if p[3] > 230]
    return dict(
        sheet=n, box=(fx['acts'][0]['w'], fx['acts'][0]['h']), size=(bb[2] - bb[0], bb[3] - bb[1]), actions=len(fx['acts']),
        edge_v=st.median(v for _, _, v in edge), edge_s=st.median(s for _, s, _ in edge),
        fill_v=st.median(v for _, _, v in inner), fill_s=st.median(s for _, s, _ in inner),
        dark=sum(1 for _, _, v in inner if v < 0.25) / len(inner),
        colours=len({(p[0] >> 3, p[1] >> 3, p[2] >> 3) for p in solid}),
    )


def stats():
    rows = [measure(n) for n in battle_sheets()]
    print('tấm    hộp      hình     đt | viền V  S  | trong V  S | tối  | màu 5 bit')
    for r in rows:
        print(f"{r['sheet']} {r['box'][0]}x{r['box'][1]} {r['size'][0]}x{r['size'][1]} {r['actions']} | {r['edge_v']:.2f} {r['edge_s']:.2f} | "
              f"{r['fill_v']:.2f} {r['fill_s']:.2f} | {r['dark']:.2f} | {r['colours']}")
    for k in ('edge_v', 'edge_s', 'fill_v', 'fill_s', 'dark', 'colours'):
        v = sorted(r[k] for r in rows)
        print(f'{k}: p25 {v[len(v) // 4]:.2f}  trung vị {v[len(v) // 2]:.2f}  p75 {v[3 * len(v) // 4]:.2f}')


def groups():
    shapes = {}
    for n in battle_sheets():
        im, fx = load(n)
        p = pose(im, fx, 0, 0)
        shapes[n] = (p.getchannel('A').point(lambda v: 255 if v > 128 else 0), list(p.getdata()))
    seen = set()
    sheets = battle_sheets()
    for i, a in enumerate(sheets):
        if a in seen:
            continue
        g = [a]
        for b in sheets[i + 1:]:
            ma, mb = shapes[a][0], shapes[b][0]
            if ma.size != mb.size:
                continue
            pa, pb = list(ma.getdata()), list(mb.getdata())
            inter = sum(1 for p, q in zip(pa, pb) if p and q)
            union = sum(1 for p, q in zip(pa, pb) if p or q)
            if union and inter / union > 0.9:
                g.append(b)
        if len(g) > 1:
            seen.update(g)
            same = [b for b in g[1:] if shapes[b][1] == shapes[a][1]]
            print('loại', [(n - 100000) // 10 for n in g], '(tấm giống hệt:', [(n - 100000) // 10 for n in same], ')')


def show_fx(n):
    for walk in (False, True):
        _, fx = load(n, walk)
        print('tấm đi bộ' if walk else 'tấm trận', f"{fx['w']}x{fx['h']}, {len(fx['frames'])} khung")
        for a in fx['acts']:
            name = 'đi' if walk else ACTIONS[a['id']] if a['id'] < len(ACTIONS) else a['id']
            print(f"  động tác {a['id']} ({name}): hộp {a['w']}x{a['h']} neo {a['anchor']} lặp {a['loop']}, "
                  f"{len(a['steps'])} bước, nhịp {a['ticks']}")


if __name__ == '__main__':
    cmd = sys.argv[1] if len(sys.argv) > 1 else ''
    if cmd == 'contact':
        contact(sys.argv[2])
    elif cmd == 'strip':
        strip(int(sys.argv[2]), sys.argv[3])
    elif cmd == 'stats':
        stats()
    elif cmd == 'groups':
        groups()
    elif cmd == 'fx':
        show_fx(int(sys.argv[2]))
    else:
        print(__doc__)
