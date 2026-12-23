"""Bảng kiểm 10 động tác: hàng trên bộ 101 khuôn, hàng dưới bộ mới, mỗi bước một ô; + GIF đứng / chạy / chém.

  /usr/bin/python3 set151/board.py <bộ> <nam|nu> [vk=<tấm vũ khí>|0]      (bộ = khoá sets.SET151; vũ khí mặc định của bộ)
  -> <thư mục tấm của bộ>/board_[<phương án>_]<giới>.png, anim_[...].gif (×2)
"""
import sys

from PIL import Image, ImageDraw

import common as K
from common import C, S

BG = (86, 92, 110, 255)
BODY = K.BODY
STEPS = (2, 6, 4, 2, 3, 4, 3, 1, 1, 1)


def main(k, g, wpn):
    s = S.SET151[k]
    out = S.out_dir(k)
    if out not in C.EXTRA:
        C.EXTRA.append(out)
    name = f"{s['var']}_{g}" if s['var'] else g
    h0, a0, h1, a1 = K.tpl(k, 'non', g), K.tpl(k, 'ao', g), K.new_id(k, 'non', g), K.new_id(k, 'ao', g)
    w = [wpn] if wpn else []
    old, new = BODY[g] + [h0, a0] + w, BODY[g] + [h1, a1] + w
    cw, ch = 168 + 2 * C.M, 162 + 2 * C.M
    W = 200  # bề ngang một ô: đủ cho tóc / nón rộng, không cắt mất
    cells = [(act, st) for act, n in enumerate(STEPS) for st in range(n)]
    per = (len(cells) + 1) // 2  # hai dải cho vừa màn hình
    B = Image.new('RGBA', (per * W, ch * 4), BG)
    for i, (act, st) in enumerate(cells):
        x, y = (i % per) * W, (i // per) * ch * 2
        for r, L in enumerate((old, new)):
            im = C.compose(L, act, st)
            B.alpha_composite(im.crop(((cw - W) // 2, 0, (cw + W) // 2, ch)), (x, y + r * ch))
        ImageDraw.Draw(B).text((x + 2, y + 2), f'{act}.{st}', fill=(255, 255, 0, 255))
    B.save(out.parent / f'board_{name}.png')
    seq = [(0, 0)] * 2 + [(0, 1)] * 2 + [(1, s) for s in range(6)] * 2 + [(2, s) for s in range(4) for _ in (0, 1)] + [(4, s) for s in range(3)] + [(5, s) for s in range(4)]
    fr = []
    for act, st in seq:
        im = C.compose(new, act, st)
        bg = Image.new('RGBA', im.size, BG)
        bg.alpha_composite(im)
        fr.append(bg.resize((im.width * 2, im.height * 2), Image.LANCZOS).convert('P', palette=Image.ADAPTIVE))
    fr[0].save(out.parent / f'anim_{name}.gif', save_all=True, append_images=fr[1:], duration=120, loop=0)
    print(out.parent / f'board_{name}.png', B.size)


if __name__ == '__main__':
    a = sys.argv[1:]
    wpn = S.SET151[a[0]]['weapon']
    if len(a) > 2:
        wpn = int(a[2].split('=')[1])
    main(a[0], a[1], wpn)
