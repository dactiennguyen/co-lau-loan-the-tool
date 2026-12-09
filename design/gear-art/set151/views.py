"""Gom khung của một tấm nón 101 thành ít "góc nhìn": khung j = khung gốc i lật / xoay / co theo trục (như vũ khí, game gốc
vẽ một hình rồi biến đổi). Hình mới chỉ cần vẽ các khung gốc; khung còn lại sinh bằng cùng phép biến đổi.

  /usr/bin/python3 set151/views.py <tấm> [ngưỡng IoU=0.8]   -> in bảng + set151/views/<tấm>.json
  {"reps": [khung gốc...], "map": {khung: [gốc, lật, góc, iou]}}
"""
import json
import sys

from PIL import Image, ImageChops

import common as K
from common import C

ANG = range(-48, 49, 3)


def mask(img, f):
    x, y, w, h = f
    a = img.crop((x, y, x + w, y + h)).getchannel('A').point(lambda v: 255 if v > 60 else 0)
    return a.crop(a.getbbox())


def warp(m, flip, ang, size):
    """Mặt nạ m lật, xoay rồi co cho vừa khít size."""
    if flip:
        m = m.transpose(Image.FLIP_LEFT_RIGHT)
    if ang:
        m = m.rotate(ang, expand=True, resample=Image.BILINEAR)
        m = m.crop(m.point(lambda v: 255 if v > 127 else 0).getbbox())
    return m.resize(size, Image.BILINEAR).point(lambda v: 255 if v > 127 else 0)


def iou(a, b):
    inter = ImageChops.multiply(a, b).histogram()[255]
    uni = ImageChops.lighter(a, b).histogram()[255]
    return inter / max(1, uni)


def best(mi, mj):
    out = (0.0, 0, 0)
    small = (max(8, mj.width // 2), max(8, mj.height // 2))
    tj = mj.resize(small, Image.BILINEAR).point(lambda v: 255 if v > 127 else 0)
    for flip in (0, 1):
        for ang in ANG:
            w = warp(mi, flip, ang, small)
            v = iou(w, tj)
            if v > out[0]:
                out = (v, flip, ang)
    return out


def main(n, th):
    frames, acts, img, kind = C.meta(n)
    ms = {i: mask(img, f) for i, f in enumerate(frames) if f[2]}
    reps, mp = [], {}
    for j, mj in ms.items():
        cand = [(best(ms[i], mj), i) for i in reps]
        (v, flip, ang), i = max(cand, default=((0, 0, 0), -1))
        if v >= th:
            mp[j] = [i, flip, ang, round(v, 3)]
        else:
            reps.append(j)
            mp[j] = [j, 0, 0, 1.0]
    out = K.VIEWS
    out.mkdir(exist_ok=True)
    (out / f'{n}.json').write_text(json.dumps(dict(reps=reps, map=mp)))
    print(n, 'kind', kind, len(ms), 'khung ->', len(reps), 'gốc', reps)
    print('  ', ' '.join(f'{j}<{v[0]}{"m" if v[1] else ""}{v[2]:+d}:{v[3]:.2f}' for j, v in mp.items() if v[0] != j))


if __name__ == '__main__':
    main(int(sys.argv[1]), float(sys.argv[2]) if len(sys.argv) > 2 else 0.8)
