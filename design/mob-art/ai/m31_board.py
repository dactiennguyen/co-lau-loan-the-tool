"""Bảng xem bộ quái M31 (ai/m31.py) sau `mob_job.py build`: ai/m31_tong.png (mỗi con một hàng: mọi bước trận rồi 8 bước đi
bộ đầu), ai/m31_dang_dung.png (dáng đứng cả 8 con cạnh Gà Điên 100000, cỡ tấm ×1, chân trên một vạch đất) và
ai/m31_xem/<khoá>.gif (đứng → vung đòn → lao → đau, rồi đi bộ, nhịp 40 ms như game).
Chạy: /usr/bin/python3 design/mob-art/ai/m31_board.py"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
sys.path.insert(0, str(HERE))
import mob_sheets as M  # noqa: E402
import preview as PV  # noqa: E402
from m31 import SPECS  # noqa: E402

BG = (215, 215, 215, 255)


def load(key):
    s = SPECS[key]
    d, n = HERE / key / 'out', s['n']
    return ((Image.open(d / f'{n}.png').convert('RGBA'), M.parse(d / f'{n + 9}.fx.bytes')),
            (Image.open(d / f'{n + 8}.png').convert('RGBA'), M.parse(d / f'{n + 8}.fx.bytes')))


def tight(f):
    bb = f.getbbox()
    return f.crop(bb) if bb else f


def row(key):
    (bim, bfx), (wim, wfx) = load(key)
    cells = [tight(PV.frame(bim, bfx, a, s)) for a, act in enumerate(bfx['acts']) for s in range(len(act['steps']))]
    n = len(wfx['acts'][0]['steps'])
    cells += [tight(PV.frame(wim, wfx, 0, round(i * n / 8) % n)) for i in range(8)]
    return cells


def tong():
    rows = [(k, row(k)) for k in SPECS]
    W = max(sum(c.width + 8 for c in r) for _, r in rows) + 8
    H = sum(max(c.height for c in r) + 26 for _, r in rows) + 8
    out = Image.new('RGBA', (W, H), (255, 255, 255, 255))
    d = ImageDraw.Draw(out)
    y = 4
    for k, r in rows:
        h = max(c.height for c in r)
        d.text((8, y), f"{k} {SPECS[k]['n']}: battle steps | walk", fill=(0, 0, 0, 255))
        x = 8
        for c in r:
            bg = Image.new('RGBA', (c.width, h), BG)
            bg.alpha_composite(c, (0, h - c.height))
            out.alpha_composite(bg, (x, y + 16))
            x += c.width + 8
        y += h + 26
    out.convert('RGB').save(HERE / 'm31_tong.png')


def dang_dung():
    figs = [('100000', tight(PV.frame(*M.load(100000), 0, 0)))]
    figs += [(k, tight(PV.frame(*load(k)[0], 0, 0))) for k in SPECS]
    h = max(f.height for _, f in figs)
    W = sum(f.width + 24 for _, f in figs) + 24
    out = Image.new('RGBA', (W, h + 60), BG)
    d = ImageDraw.Draw(out)
    x = 24
    for k, f in figs:
        out.alpha_composite(f, (x, 20 + h - f.height))
        d.text((x, h + 32), k, fill=(0, 0, 0, 255))
        x += f.width + 24
    out.convert('RGB').save(HERE / 'm31_dang_dung.png', dpi=(144, 144))


def gifs():
    (HERE / 'm31_xem').mkdir(exist_ok=True)
    for k in SPECS:
        (bim, bfx), (wim, wfx) = load(k)
        seq = []
        for a, loops in ((0, 2), (1, 1), (2, 6), (3, 1)):
            act = bfx['acts'][a]
            seq += [(bim, bfx, a, t) for t in (act['ticks'] or [0]) * loops]
        seq += [(wim, wfx, 0, t) for t in wfx['acts'][0]['ticks']]
        size = (max(f[1]['acts'][f[2]]['w'] for f in seq) + 2 * PV.MARGIN,
                max(f[1]['acts'][f[2]]['h'] for f in seq) + 2 * PV.MARGIN)
        frames = []
        for im, fx, a, t in seq:
            c = Image.new('RGBA', size, BG)
            if t >= 0:
                f = PV.frame(im, fx, a, t)
                c.alpha_composite(f, (0, size[1] - f.height))
            frames.append(c.convert('P', palette=Image.ADAPTIVE))
        frames[0].save(HERE / 'm31_xem' / f'{k}.gif', save_all=True, append_images=frames[1:], duration=40, loop=0,
                       disposal=2)


if __name__ == '__main__':
    tong()
    dang_dung()
    gifs()
