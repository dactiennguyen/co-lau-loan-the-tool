"""Cắt lưới Codex của một lớp (nón / áo), sinh khung còn lại bằng phép biến đổi của views.py, đóng tấm + .meta v3.

  /usr/bin/python3 set151/build.py <bộ> <non|ao> <nam|nu> <lần> [g2=<lần> ...]      (bộ = khoá sets.SET151)
  -> <thư mục tấm của bộ>/out/<tấm mới>.png + <tấm mới + 99>.meta.bytes, <thư mục tấm>/<lớp>_<giới>/frames/<i>.png

Khung gốc: phần Codex vẽ trong ô, đưa về toạ độ khung khuôn (ô đặt khung khuôn ở px, py, tỉ lệ s), phần vẽ tràn ra ngoài
khung khuôn được giữ, (dx, dy) của mọi bước dùng khung đó dời theo. Khung sinh: cùng hình cỡ lớn, lật / xoay / co theo
cách khung khuôn j khớp với khung khuôn gốc i, rồi mới thu về cỡ game một lần (nét không bị mềm hai lần). Mỗi khung được
clean151.clean ở cỡ lớn trước khi thu (bỏ vân vụn, viền tối); trước đây là outline.darken sau khi thu nên viền nhoè 1 điểm.
Nón: phần ôm đầu (trong HAT_KEEP điểm quanh tâm mặt) giữ nguyên, phần nhô lên (mào, lông, cánh nón) kéo về phía đầu
theo HAT_PULL, mạnh nhất ở hướng thẳng lên, ngang tai thì không kéo. Thu đều cả nón thì tóc nhỏ hơn đầu và lộ da đầu.
Cần numpy: chạy bằng /opt/homebrew/bin/python3.13.
"""
import json
import sys

from PIL import Image

import common as K
import clean151 as CL
import gear_sheet as GS  # noqa: E402
from common import C, GA, S

CS, COLS = 512, 3
GRID = (1536, 1024)
MARG = 70          # lề quanh khung khuôn (điểm ảnh game) cho phần vẽ tràn
HAT_KEEP = 40      # bán kính (điểm ảnh game) quanh tâm mặt giữ nguyên: tóc và vành nón ôm đầu
HAT_PULL = 0.7     # phần nhô ra ngoài HAT_KEEP còn 70% (hướng thẳng lên); nón 151 cao hơn nón 101 khoảng 33 điểm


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
        art = K.key(k, cx.crop((x0, y0, x0 + CS, y0 + CS)))
        if 'under' in L:            # lưới armfix_grid.py: bỏ bóng thân màu khoá
            art = K.key_flood(art, tuple(L['under']))
            if 'under2' in L:
                art = K.key_flood(art, tuple(L['under2']))
        art = GA.big_parts(art)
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


def pull_top(img, p, keep, k):
    """Kéo phần ảnh ở trên tâm p, xa hơn keep, về phía p: khoảng cách ngoài keep nhân k khi thẳng lên, 1 khi ngang."""
    import numpy as np
    a = np.asarray(img.convert('RGBA'), dtype=np.float32)
    a[..., :3] *= a[..., 3:4] / 255         # pha màu theo độ trong để mép không viền đen
    h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx, dy = xx - p[0], yy - p[1]
    d = np.hypot(dx, dy)
    up = np.clip(-dy / np.maximum(d, 1e-3), 0, 1)
    kk = 1 - (1 - k) * up
    src = np.where(d > keep, keep + (d - keep) / kk, d) / np.maximum(d, 1e-3)
    sx, sy = p[0] + dx * src, p[1] + dy * src
    x0, y0 = np.floor(sx).astype(int), np.floor(sy).astype(int)
    fx, fy = (sx - x0)[..., None], (sy - y0)[..., None]

    def at(x, y):
        ok = (x >= 0) & (x < w) & (y >= 0) & (y < h)
        return np.where(ok[..., None], a[np.clip(y, 0, h - 1), np.clip(x, 0, w - 1)], 0)
    o = (at(x0, y0) * (1 - fx) * (1 - fy) + at(x0 + 1, y0) * fx * (1 - fy)
         + at(x0, y0 + 1) * (1 - fx) * fy + at(x0 + 1, y0 + 1) * fx * fy)
    al = o[..., 3:4]
    o[..., :3] = np.where(al > 0, o[..., :3] * 255 / np.maximum(al, 1e-3), 0)
    return Image.fromarray(np.clip(o, 0, 255).astype(np.uint8), 'RGBA')


def face_pivots(acts, g):
    """-> {khung: tâm mặt trong toạ độ khung đó}, lấy ở bước đầu tiên dùng khung (mặt cùng bố cục động tác với nón)."""
    ff, fa, _, _ = C.meta(K.BODY[g][1])
    out = {}
    for a, steps in enumerate(acts):
        for st, (j, dx, dy) in enumerate(steps):
            if j in out or a >= len(fa) or st >= len(fa[a]):
                continue
            fi, fx, fy = fa[a][st]
            w, h = ff[fi][2], ff[fi][3]
            if w:
                out[j] = (fx + w / 2 - dx, fy + h / 2 - dy)
    return out


def main(v, layer, g, run, over):
    tpl, new = K.tpl(v, layer, g), K.new_id(v, layer, g)
    frames, acts, img, kind = C.meta(tpl)
    views = json.loads((K.VIEWS / f'{tpl}.json').read_text())['map']
    base = S.sheet_dir(v, layer, g)
    got = {}
    for d in sorted(base.glob('g*')):
        got.update(cells(v, d, over.get(d.name, run)))
    piv = face_pivots(acts, g) if layer == 'non' else {}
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
        pad = 8                     # chừa chỗ cho viền và làm mềm mép
        big = Image.new('RGBA', (art.width + 2 * pad, art.height + 2 * pad))
        big.alpha_composite(art.convert('RGBA'), (pad, pad))
        origin = (origin[0] + pad, origin[1] + pad)
        if j in piv:                # nón: kéo phần nhô lên về phía đầu
            px, py = piv[j]
            big = pull_top(big, (origin[0] + px * s, origin[1] + py * s), HAT_KEEP * s, HAT_PULL)
        art = CL.clean(big, s, **CL.SHEET)
        im, ox, oy = place(art, origin, s, (f[2], f[3]))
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
