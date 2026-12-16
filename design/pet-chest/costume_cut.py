"""Icon Rương Cải Trang (i414, món 802), Rương Thiên Diện (i415, món 803): hình Codex của design/icon-art, cắt mềm như rương cánh
(wing_cut.py): viền ngả theo màu món, thu nhỏ một lần, không nắn alpha nên mép không gai.

    cd design/icon-art && python3.13 icon.py prep ruong_cai_trang && ./run.sh ruong_cai_trang 1 …     (hình khổ lớn, git bỏ qua)
    /opt/homebrew/bin/python3.13 design/pet-chest/costume_cut.py OUT.png          bảng mọi bản, đánh số
    /opt/homebrew/bin/python3.13 design/pet-chest/costume_cut.py OUT.png install  chép PICK vào games/ và data/icons
"""
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

from wing_cut import BOX, ITEMS, ROOT, card, image, shrink
from icon import meta_from, pieces

INK = (52, 26, 30)      # viền ngoài của rương gốc i326/i327: nâu sẫm ngả đỏ, không đen
PICK = {414: ('ruong_cai_trang', 1, 1), 415: ('ruong_thien_dien', 1, 2)}
JOBS = ('ruong_cai_trang', 'ruong_thien_dien')     # rương thường, rương quý
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 22)


def soft(piece):
    p = np.pad(np.asarray(piece).astype(float), ((20, 20), (20, 20), (0, 0)))
    body = p[..., 3] > 127
    inside = nd.distance_transform_edt(body)
    lum = p[..., :3] @ [.3, .59, .11]
    rim = np.clip((20 - inside) / 6, 0, 1) * np.clip((90 - lum) / 40, 0, 1)      # chỉ dải viền ngoài, không đụng nét trong
    p[..., :3] += (np.array(INK, float) - p[..., :3]) * rim[..., None]
    ys, xs = np.where(body)
    s = min(BOX[0] / np.ptp(xs), (BOX[1] - 2) / np.ptp(ys))
    ic = image(card('xam')).convert('RGBA')
    ic.alpha_composite(shrink(p, s, dict(colour=0.95, sharp=0.3)))
    return ic


def main(out, install):
    rows = [(job, [(r, n, soft(pc)) for r in (1, 2) for n, pc in enumerate(pieces(job, r), 1)]) for job in JOBS]
    old = [Image.open(ITEMS / f'i{n}.png').convert('RGBA') for n in (324, 326, 327, 406, 407, 408, 409)]
    b = Image.new('RGBA', (8 * 250 + 10, 3 * 330), (225, 235, 245, 255))
    d = ImageDraw.Draw(b)
    for i, im in enumerate(old):
        b.alpha_composite(im.resize((192, 192), Image.NEAREST), (i * 250 + 10, 34))
        b.alpha_composite(im, (i * 250 + 58, 230))
        d.text((i * 250 + 10, 4), 'có sẵn', (90, 90, 110), FONT)
    for y, (job, cells) in enumerate(rows, 1):
        for i, (r, n, im) in enumerate(cells):
            b.alpha_composite(im.resize((192, 192), Image.NEAREST), (i * 250 + 10, y * 330 + 34))
            b.alpha_composite(im, (i * 250 + 58, y * 330 + 230))
            d.text((i * 250 + 10, y * 330 + 4), f'{"Thường" if y == 1 else "Quý"} {i + 1}', (180, 30, 30), FONT)
    b.save(out, dpi=(144, 144))
    if install:
        for num, (job, r, n) in PICK.items():
            p = ITEMS / f'i{num}.png'
            soft(pieces(job, r)[n - 1]).save(p)
            if not Path(f'{p}.meta').exists():
                meta_from(ITEMS / 'i413.png.meta', Path(f'{p}.meta'), f'cllt-icon-art-{p.name}')
            subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(p), '-o', str(ROOT / 'data' / 'icons' / f'i{num}.webp')], check=True)


if __name__ == '__main__':
    main(sys.argv[1], 'install' in sys.argv)
