"""Cắt lưới Codex của một lớp (nón / áo), sinh khung còn lại bằng phép biến đổi của views.py, đóng tấm + .meta v3.

  /usr/bin/python3 set151/build.py <bộ> <non|ao> <nam|nu> <lần> [g2=<lần> ...]      (bộ = khoá sets.SET151)
  -> <thư mục tấm của bộ>/out/<tấm mới>.png + <tấm mới + 99>.meta.bytes, <thư mục tấm>/<lớp>_<giới>/frames/<i>.png

Khung gốc: phần Codex vẽ trong ô, đưa về toạ độ khung khuôn (ô đặt khung khuôn ở px, py, tỉ lệ s), phần vẽ tràn ra ngoài
khung khuôn được giữ, (dx, dy) của mọi bước dùng khung đó dời theo. Khung sinh: cùng hình cỡ lớn, lật / xoay / co theo
cách khung khuôn j khớp với khung khuôn gốc i, rồi mới thu về cỡ game một lần (nét không bị mềm hai lần). Mỗi khung qua outline.darken (viền tối).
"""
import json
import sys

from PIL import Image

import common as K
import outline as OL
import gear_sheet as GS  # noqa: E402
from common import C, GA, S

CS, COLS = 512, 3
GRID = (1536, 1024)
MARG = 70          # lề quanh khung khuôn (điểm ảnh game) cho phần vẽ tràn


def tmask(img, f, s):
    x, y, w, h = f
    a = img.crop((x, y, x + w, y + h)).getchannel('A')
    return a.resize((round(w * s), round(h * s)), Image.BILINEAR).point(lambda v: 255 if v > 60 else 0)


def cells(k, d, run):
    """-> {khung gốc: (ảnh ô đã bỏ nền, gốc khung trong ô (fx, fy), s)}"""
    f = d / f'codex_{run}.png'
    if not f.exists():
        print('thiếu', f)
        return {}
    cx = Image.open(f).convert('RGBA')
    if cx.size != GRID:
        cx = cx.resize(GRID, Image.LANCZOS)
    out = {}
    for L in json.loads((d / 'grid_lay.json').read_text()):
        c = L['cell']
        x0, y0 = (c % COLS) * CS, (c // COLS) * CS
        art = GA.big_parts(K.key(k, cx.crop((x0, y0, x0 + CS, y0 + CS))))
        out[L['frame']] = (art, (L['px'] - x0, L['py'] - y0), L['s'])
    return out


def place(art, origin, s, size):
    """Hình cỡ lớn có gốc khung ở origin -> (ảnh khung cỡ game đã cắt sát, dời x, dời y)."""
    w, h = size
    ox, oy = round(MARG * s - origin[0]), round(MARG * s - origin[1])
    tmp = Image.new('RGBA', (round((w + 2 * MARG) * s), round((h + 2 * MARG) * s)))
    tmp.paste(art, (ox, oy))
    small = tmp.resize((w + 2 * MARG, h + 2 * MARG), Image.LANCZOS)
    a = small.getchannel('A').point(lambda v: 0 if v < 20 else v)
    small.putalpha(a)
    bb = small.getbbox()
    if bb is None:
        return Image.new('RGBA', (1, 1)), 0, 0
    return small.crop(bb), bb[0] - MARG, bb[1] - MARG


def derive(art, origin, s, fi, fj, img, flip, ang):
    """Hình của khung gốc i -> hình cỡ lớn của khung j + gốc khung j trong ảnh đó."""
    ti = Image.new('L', art.size)
    ti.paste(tmask(img, fi, s), (round(origin[0]), round(origin[1])))
    if flip:
        art, ti = art.transpose(Image.FLIP_LEFT_RIGHT), ti.transpose(Image.FLIP_LEFT_RIGHT)
    if ang:
        art = art.rotate(ang, expand=True, resample=Image.BICUBIC)
        ti = ti.rotate(ang, expand=True, resample=Image.BILINEAR)
    bx0, by0, bx1, by1 = ti.point(lambda v: 255 if v > 127 else 0).getbbox()
    mj = tmask(img, fj, s)
    jx0, jy0, jx1, jy1 = mj.getbbox()
    sx, sy = (jx1 - jx0) / (bx1 - bx0), (jy1 - jy0) / (by1 - by0)
    art = art.resize((max(1, round(art.width * sx)), max(1, round(art.height * sy))), Image.LANCZOS)
    return art, (bx0 * sx - jx0, by0 * sy - jy0)


def main(v, layer, g, run, over):
    tpl, new = K.tpl(v, layer, g), K.new_id(v, layer, g)
    frames, acts, img, kind = C.meta(tpl)
    views = json.loads((K.VIEWS / f'{tpl}.json').read_text())['map']
    base = S.sheet_dir(v, layer, g)
    got = {}
    for d in sorted(base.glob('g*')):
        got.update(cells(v, d, over.get(d.name, run)))
    fd = base / 'frames'
    fd.mkdir(exist_ok=True)
    res = {}
    for j, f in enumerate(frames):
        if not f[2]:
            continue
        i, flip, ang, _ = views[str(j)]
        if i not in got:
            continue
        art, origin, s = got[i]
        if i != j:
            art, origin = derive(art, origin, s, frames[i], f, img, flip, ang)
        im, ox, oy = place(art, origin, s, (f[2], f[3]))
        im = OL.darken(im)          # viền tối như đồ gốc (outline.py)
        im.save(fd / f'{j}.png')
        res[j] = (im, ox, oy)
    ims = [res[i][0] if i in res else Image.new('RGBA', (0, 0)) for i in range(len(frames))]
    pos, h = GS.pack([im.size for im in ims])
    sheet = Image.new('RGBA', (1024, h))
    nf = []
    for im, (x, y) in zip(ims, pos):
        if im.width:
            sheet.alpha_composite(im, (x, y))
        nf.append((x, y, im.width, im.height))
    nacts = [[(fi, dx + res[fi][1], dy + res[fi][2]) if fi in res else (fi, dx, dy) for fi, dx, dy in steps] for steps in acts]
    out = S.out_dir(v)
    out.mkdir(parents=True, exist_ok=True)
    sheet.save(out / f'{new}.png')
    GS.write_meta(out / f'{new + 99}.meta.bytes', new, sheet.size, 0, nf, nacts)
    print(out / f'{new}.png', sheet.size, len(res), '/', sum(1 for f in frames if f[2]), 'khung')


if __name__ == '__main__':
    a = sys.argv[1:]
    over = dict(x.split('=') for x in a[4:])
    main(a[0], a[1], a[2], a[3], over)
