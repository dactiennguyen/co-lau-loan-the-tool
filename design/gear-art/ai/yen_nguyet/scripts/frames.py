"""frames.py: sinh mọi khung của Đại Đao Yển Nguyệt từ f0.png (+ off.txt) theo khuôn Tiên Kiếm 89100.
- khung loop: affine của khuôn (wfx_89199 subs[i]) áp lên khung 0 mới;
- khung smear 3 (2.1) và 4 (2.2): bút đặt bằng phép đồng dạng mũi → mũi, đuôi cán → đuôi cán (điểm đo tay trên khuôn);
  vệt chém để riêng: sheet/trail_mask_<i>.png = bóng vệt của khuôn (khung khuôn trừ bóng kiếm).
Ra: sheet/frame_<i>.png + sheet/frames.json {i: [dx, dy]} (lệch so với góc khung khuôn i)."""
import sys, json, math
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageChops
import grip, haft, compose as C

T = 89100
fr, acts, img, _ = C.meta(T)
wfx = json.load(open('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/_wfx_src/wfx_89199.json'))
_fix = json.load(open('affine_fix.json'))
for _i, _A in _fix['affine'].items():   # khung 2 lưỡi dựng; 7, 8, 9 (đứng có cánh, nhảy, rơi) cầm chéo, lưỡi chúc xuống trước
    wfx['subs'][int(_i)]['affine'] = _A
NEAR = {int(k): tuple(v) for k, v in _fix.get('near', {}).items()}   # khe tay của khuôn ở khung đã xoay
f0 = Image.open('f0.png').convert('RGBA'); ox0, oy0 = map(int, open('off.txt').read().split())
tf0 = None
def crop(i):
    x, y, w, h = fr[i]; return img.crop((x, y, x + w, y + h))
TIP0, STUB0 = (1, 80.8), (169, 31.5)            # đo bằng fit.py trên khung 0 khuôn
HAND0 = (167.5, 32)                             # khe tay của khuôn trên khung 0
BACK = 10                                       # leo thang: quay lưng, không thấy tay cầm
TO_FACE = (1, 11, 12)                           # chạy / bay, thủ: đuôi cán chĩa về mặt
SMEAR = {3: ((25, 212), (194, 162)), 4: ((30, 150), (199, 103))}   # mũi, mép trái đuôi cán trên khung khuôn (đo tay)

def put(src, A, sox, soy, P=80):
    """src đặt ở (sox, soy) trong toạ độ khung 0, biến đổi A (toạ độ khung 0 -> khung i) -> ảnh + lệch."""
    a, b, c, d, e, f = A
    # điểm khung i (X, Y) -> khung 0: nghịch đảo
    det = a * e - b * d
    ia, ib, id_, ie = e / det, -b / det, -d / det, a / det
    big = 3
    W = H = 0
    xs = [a * (sox + u) + b * (soy + v) + c for u in (0, src.width) for v in (0, src.height)]
    ys = [d * (sox + u) + e * (soy + v) + f for u in (0, src.width) for v in (0, src.height)]
    x0, y0 = math.floor(min(xs)) - 2, math.floor(min(ys)) - 2
    W, H = math.ceil(max(xs)) + 2 - x0, math.ceil(max(ys)) + 2 - y0
    # pixel ra (p, q) ở 3× -> khung i (x0 + p/big, y0 + q/big) -> khung 0 -> src
    def coef():
        # src_u = ia*(X - c) + ib*(Y - f) - sox, X = x0 + p/big
        cu = ia * (x0 - c) + ib * (y0 - f) - sox
        cv = id_ * (x0 - c) + ie * (y0 - f) - soy
        return (ia / big, ib / big, cu, id_ / big, ie / big, cv)
    big_src = src.resize((src.width * big, src.height * big), Image.LANCZOS)
    cf = coef(); cf = (cf[0] * big, cf[1] * big, cf[2] * big, cf[3] * big, cf[4] * big, cf[5] * big)
    out = big_src.transform((W * big, H * big), Image.AFFINE, cf, Image.BICUBIC).resize((W, H), Image.LANCZOS)
    bb = out.getbbox()
    return out.crop(bb), (x0 + bb[0], y0 + bb[1])

def sim(tip, stub):
    vs = (STUB0[0] - TIP0[0], STUB0[1] - TIP0[1]); vt = (stub[0] - tip[0], stub[1] - tip[1])
    k = math.hypot(*vt) / math.hypot(*vs); ang = math.atan2(vt[1], vt[0]) - math.atan2(vs[1], vs[0])
    a, b, d, e = k * math.cos(ang), -k * math.sin(ang), k * math.sin(ang), k * math.cos(ang)
    return (a, b, tip[0] - a * TIP0[0] - b * TIP0[1], d, e, tip[1] - d * TIP0[0] - e * TIP0[1])

out = {}
tien0 = crop(0)
for i, s in enumerate(wfx['subs']):
    A = s['affine'] if s.get('affine') else sim(*SMEAR[i])
    im, off = put(f0, A, ox0, oy0)
    if i != BACK:
        near = NEAR.get(i) or (A[0] * HAND0[0] + A[1] * HAND0[1] + A[2], A[3] * HAND0[0] + A[4] * HAND0[1] + A[5])
        im, off = grip.hold(T, i, im, off, near, i in TO_FACE, haft.fist(i, im.size, off, near))      # tay phải nằm trước cán
    im.save(f'sheet/frame_{i}.png'); out[i] = list(off)
    if i in SMEAR:   # bóng vệt khuôn = khung khuôn trừ kiếm khuôn đặt cùng phép
        sw, so = put(tien0, A, 0, 0)
        tm = Image.new('L', crop(i).size); tm.paste(sw.getchannel('A'), so)
        tm = tm.point(lambda v: 255 if v > 30 else 0)
        from PIL import ImageFilter
        tm = tm.filter(ImageFilter.MaxFilter(5))
        trail = ImageChops.subtract(crop(i).getchannel('A').point(lambda v: 255 if v > 60 else 0), tm)
        trail.save(f'sheet/trail_mask_{i}.png')
json.dump(out, open('sheet/frames.json', 'w'))
print(out)
