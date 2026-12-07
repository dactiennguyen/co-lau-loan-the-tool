"""Vỗ mượt cho cánh lúc đứng (chủ game chọn 07/12, khác game gốc): thêm 3 dáng giữa vào động tác 0 của .fx cánh.

  /usr/bin/python3 flap_mid.py [tấm ...]       mặc định 130000 130100 130200 130300 130400 trong games/Assets/GameAssets/pets-wings

Game gốc: động tác 0 (dang cánh) có 2 bước (mảnh phải + mảnh trái lật), bảng tick 0, 1, giữ 8 tick: vỗ một vòng 0,64 s bằng
2 dáng. Hai dáng thật ra là cùng một cánh nghiêng lệch nhau vài độ quanh gốc cánh. Ở đây: tìm góc xoay + tâm xoay đưa mảnh phải
của bước 0 trùng bước 1 nhiều nhất, rồi làm 3 dáng giữa ở 0,146 / 0,5 / 0,854 góc (đường cos: chậm ở hai đầu như cánh vỗ thật);
dáng ≤ 0,5 xoay từ bước 0, dáng > 0,5 xoay ngược từ bước 1 (trên ảnh nhân sẵn alpha, khỏi viền tối), lật ra mảnh trái theo cùng
trục với bước 0. Dáng giữa thành khung 6–11 (phải, trái từng cặp), dán dưới các khung cũ (tấm cao thêm). Động tác 0 thành 5 bước,
bảng 0, 2, 3, 4, 1, 4, 3, 2, giữ 2 tick: vẫn 0,64 s một vòng, 8 ô thay 2 (12,5 hình/giây). Bản 4 ô giữ 4 tick vẫn giật (07/12).
Động tác 1, 2 giữ nguyên.

Chạy lại không đổi gì (động tác 0 đã quá 2 bước thì bỏ qua). strip() trả .fx về dạng khuôn 6 khung cho wing_art.py build.
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageOps

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PW = ROOT / 'games' / 'Assets' / 'GameAssets' / 'pets-wings'
sys.path.insert(0, str(ROOT / 'design' / 'mob-art'))
import mob_build as B  # noqa: E402
import mob_sheets as M  # noqa: E402

SHEETS = (130000, 130100, 130200, 130300, 130400)
BASE_FRAMES = 6
HOLD_SHIFT = 8          # FxSpec.HoldShift: giữ = byte cao của Extra
OLD_HOLD, NEW_HOLD = 8, 2
# 3 dáng giữa theo đường cos (chậm ở hai đầu, nhanh ở giữa): phần góc 0,146 / 0,5 / 0,854 từ bước 0 tới bước 1
EASE = [(1 - math.cos(math.pi * k / 4)) / 2 for k in (1, 2, 3)]
NEW_TICKS = [0, 2, 3, 4, 1, 4, 3, 2]       # mở, 3 dáng giữa, khép, 3 dáng giữa ngược lại: 8 ô × 2 tick = 0,64 s
PAD = 2                 # khoảng trống giữa các khung mới trên tấm
O = 160                 # lề quanh khung 168 × 162 trên vải tìm góc


def crop(im, fx, i):
    x, y, w, h = fx['frames'][i]
    return im.crop((x, y, x + w, y + h))


def canvas(piece, dx, dy):
    c = Image.new('RGBA', (168 + 2 * O, 162 + 2 * O), (0, 0, 0, 0))
    c.alpha_composite(piece, (dx + O, dy + O))
    return c


def rotate(c, deg, pivot):
    # xoay trên ảnh nhân sẵn alpha (RGBa) để mép trong suốt không kéo màu đen vào nét viền
    return c.convert('RGBa').rotate(deg, resample=Image.BICUBIC, center=pivot).convert('RGBA')


def mask(c):
    return c.getchannel('A').point(lambda v: 255 if v > 100 else 0)


def overlap(a, b):
    i = ImageChops.multiply(a, b).histogram()[255]
    u = ImageChops.lighter(a, b).histogram()[255]
    return i / u if u else 0.0


def fit(a, b):
    """Góc (độ, ngược kim đồng hồ như PIL) và tâm xoay đưa a trùng b nhiều nhất; tâm tìm quanh gốc cánh (nửa dưới bề rộng)."""
    mb = mask(b)
    x0, y0, x1, y1 = a.getbbox()
    best = (overlap(mask(a), mb), 0.0, (x0, y1))
    for px in range(x0 - 20, x1 + 21, 8):
        for py in range(y0, y1 + 41, 8):
            for k in range(-24, 25):
                deg = k * 0.5
                if deg == 0:
                    continue
                v = overlap(mask(a.rotate(deg, center=(px, py))), mb)
                if v > best[0]:
                    best = (v, deg, (px, py))
    # tinh chỉnh quanh chỗ tốt nhất
    _, deg0, (px0, py0) = best
    for px in range(px0 - 6, px0 + 7, 2):
        for py in range(py0 - 6, py0 + 7, 2):
            for k in range(-4, 5):
                deg = deg0 + k * 0.125
                v = overlap(mask(a.rotate(deg, center=(px, py))), mb)
                if v > best[0]:
                    best = (v, deg, (px, py))
    return best


def strip(fx):
    """.fx về dạng khuôn gốc: 6 khung, động tác 0 hai bước, bảng 0, 1, giữ 8."""
    a0 = fx['acts'][0]
    if len(a0['steps']) == 2:
        return fx
    frames = fx['frames'][:BASE_FRAMES]
    h = max(y + fh for _, y, _, fh in frames)
    extra = (a0['extra'] & ((1 << HOLD_SHIFT) - 1)) | (OLD_HOLD << HOLD_SHIFT)
    acts = [dict(a0, steps=a0['steps'][:2], ticks=[0, 1], extra=extra)] + fx['acts'][1:]
    return dict(fx, frames=frames, h=h, acts=acts)


def add(im, fx):
    """Trả (tấm, .fx, số đo) có các dáng giữa; giữ nguyên nếu đã có."""
    a0 = fx['acts'][0]
    if len(a0['steps']) != 2:
        return im, fx, None
    (fr, dxr, dyr), (fl, dxl, dyl) = a0['steps'][0]
    (fr1, dxr1, dyr1), (fl1, dxl1, dyl1) = a0['steps'][1]
    axis2 = dxr + dxl + fx['frames'][fr][2]     # mảnh trái = lật mảnh phải quanh x = axis2 / 2
    # dáng giữa lật ra mảnh trái theo trục và độ cao của bước 0: hai bước phải cùng trục, hai mảnh cùng độ cao
    assert axis2 == dxr1 + dxl1 + fx['frames'][fr1][2] and dyl == dyr and dyl1 == dyr1, f"{fx['sheet']}: mảnh trái không lật đối xứng"
    a = canvas(crop(im, fx, fr), dxr, dyr)
    b = canvas(crop(im, fx, fr1), dxr1, dyr1)
    score, deg, pivot = fit(a, b)
    # phần ≤ 0,5 xoay từ bước 0, phần > 0,5 xoay ngược từ bước 1: nét vẽ mỗi nửa là của dáng gần nó
    poses = [rotate(a, f * deg, pivot) if f <= 0.5 else rotate(b, -(1 - f) * deg, pivot) for f in EASE]
    pieces = []
    for p in poses:
        bx0, by0, bx1, by1 = p.getbbox()
        right = p.crop((bx0, by0, bx1, by1))
        mdx, mdy = bx0 - O, by0 - O
        pieces.append((right, mdx, mdy, ImageOps.mirror(right), axis2 - (mdx + right.width)))
    # dán dưới khung cũ, từng hàng từ trái sang
    top = max(y + fh for _, y, _, fh in fx['frames']) + PAD
    place, x, y, row_h = [], 0, top, 0
    for right, *_ , left, _ldx in pieces:
        for img in (right, left):
            if x + img.width > im.width:
                x, y, row_h = 0, y + row_h + PAD, 0
            place.append((img, x, y))
            x += img.width + PAD
            row_h = max(row_h, img.height)
    sheet = Image.new('RGBA', (im.width, y + row_h), (0, 0, 0, 0))
    sheet.paste(im, (0, 0))
    frames = list(fx['frames'])
    for img, px, py in place:
        sheet.paste(img, (px, py))
        frames.append((px, py, img.width, img.height))
    steps = list(a0['steps'])
    for k, (right, mdx, mdy, left, ldx) in enumerate(pieces):
        ir = len(fx['frames']) + 2 * k
        steps.append([(ir, mdx, mdy), (ir + 1, ldx, mdy)])
    extra = (a0['extra'] & ((1 << HOLD_SHIFT) - 1)) | (NEW_HOLD << HOLD_SHIFT)
    acts = [dict(a0, steps=steps, ticks=NEW_TICKS, extra=extra)] + fx['acts'][1:]
    return sheet, dict(fx, frames=frames, h=sheet.height, acts=acts), (score, deg, pivot)


def main(sheets):
    for n in sheets:
        png, fxp = PW / f'{n}.png', PW / f'{n + 99}.fx.bytes'
        im = Image.open(png).convert('RGBA')
        fx = M.parse(fxp)
        sheet, nfx, info = add(im, fx)
        if info is None:
            print(n, 'đã có dáng giữa, bỏ qua')
            continue
        sheet.save(png)
        fxp.write_bytes(B.write_fx(nfx))
        back = M.parse(fxp)
        assert back['frames'] == nfx['frames'] and len(back['acts'][0]['steps']) == 2 + len(EASE)
        assert strip(back)['frames'] == fx['frames'] and strip(back)['acts'] == fx['acts'], 'strip phải trả đúng .fx cũ'
        score, deg, pivot = info
        print(f"{n}: xoay {deg:+.3f}° quanh ({pivot[0] - O}, {pivot[1] - O}) khớp bước 1 {score:.3f}; "
              f"{len(EASE)} dáng giữa, tấm {sheet.size}")


if __name__ == '__main__':
    main([int(a) for a in sys.argv[1:]] or SHEETS)
