"""Kim Ngưu đủ động tác ở cỡ thật trên ảnh chụp điện thoại p79 (như board.py): đứng, ba bước vung, lao, đau, 4 dáng đi, cạnh
nhân vật và hai boss lang thang. Ra kim_nguu/check/real_poses.png (dpi 144).

    python3 ai/dai_thu_vuong/board_poses.py
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M  # noqa: E402
import board as BD  # noqa: E402
from mob_job import pose_pad  # noqa: E402  (không kẹp dx, dy âm: sừng vượt hộp ở bước lao)

OUT = HERE / 'kim_nguu' / 'out'


def poses(n, walk=False):
    s = n + 8 if walk else n
    im = Image.open(OUT / f'{s}.png').convert('RGBA')
    fx = M.parse(OUT / f'{s + (0 if walk else 9)}.fx.bytes')
    return im, fx


def main():
    im, fx = poses(102430)
    wim, wfx = poses(102430, True)
    take = [('stand', im, fx, 0, 0), ('atk1', im, fx, 1, 0), ('atk2', im, fx, 1, 1), ('atk3', im, fx, 1, 2),
            ('dash', im, fx, 2, 0), ('hurt', im, fx, 3, 0)] + [(f'walk{k}', wim, wfx, 0, k) for k in (0, 6, 12, 18)]
    figs = [(lab, BD.tight(pose_pad(a, f, act, st, 120))) for lab, a, f, act, st in take]
    shot = Image.open(BD.SHOT).convert('RGBA')
    band = shot.crop((0, BD.TOP, 2400, BD.BOT))
    gy = BD.GROUND - BD.TOP
    clean = band.copy()
    clean.paste(band.crop((660, 0, 1095, band.height)), (225, 0))
    clean.paste(band.crop((660, 0, 890, band.height)), (0, 0))
    clean = clean.crop((0, 0, 1700, band.height))
    rows = []
    groups = [[('old: Chan Tinh', BD.existing(102410))] + figs[:3], figs[3:6] + [('old: Ha Ba', BD.existing(102420))],
              figs[6:10]]
    for items in groups:
        real = clean.copy()
        dr = ImageDraw.Draw(real)
        total = sum(f.width for _, f in items)
        gap = max(6, (1110 - 30 - total) // (len(items) + 1))
        x = 30 + gap
        for lab, f in items:
            real.alpha_composite(f, (x, gy - f.height + 6))
            BD.text(dr, (x + f.width // 2, max(16, gy - f.height - 18)), lab, BD.SMALL)
            x += f.width + gap
        rows.append(real)
    W = 1700
    board = Image.new('RGBA', (W, sum(r.height for r in rows)), (0, 0, 0, 255))
    y = 0
    for r in rows:
        board.alpha_composite(r, (0, y))
        y += r.height
    out = HERE / 'kim_nguu' / 'check' / 'real_poses.png'
    board.convert('RGB').save(out, dpi=(144, 144))
    print(out, board.size)


if __name__ == '__main__':
    main()
