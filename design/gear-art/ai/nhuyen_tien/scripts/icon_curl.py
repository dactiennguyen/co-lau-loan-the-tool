"""icon_curl.py <độ cong> <tên>: roi cuộn ở cỡ master (whip.lash, cán nằm ngang bên phải, đốt cong lên) -> icon/curl_<tên>.png,
làm nguồn cho icon.py (tham số 6)."""
import sys, math
sys.path[:0] = ['scripts', '../..']
from PIL import Image
import whip
bend, name = float(sys.argv[1]), sys.argv[2]
def put(src, A):
    a, b, c, d, e, f = A; det = a * e - b * d
    ia, ib, id_, ie = e / det, -b / det, -d / det, a / det
    W, H = 1800, 1000; ox, oy = 300, 400                      # khung lớn, gốc dời (ox, oy)
    # điểm ra (X, Y) -> nguồn: A^-1 (X - ox, Y - oy)
    cx = -(ia * (c + ox) + ib * (f + oy)); cy = -(id_ * (c + ox) + ie * (f + oy))
    out = src.transform((W, H), Image.AFFINE, (ia, ib, cx, id_, ie, cy), Image.BICUBIC)
    return out, (0, 0)
F = (1, 0, 600, 0, 1, 0)        # master dời sang phải 600 px
parts, _, _ = whip.lash(F, lambda u: bend * u ** 1.4, put)
im = Image.new('RGBA', parts[0][0].size)
for p, _ in parts: im.alpha_composite(p)
im = im.crop(im.getbbox()); im.save(f'icon/curl_{name}.png'); print(im.size)
