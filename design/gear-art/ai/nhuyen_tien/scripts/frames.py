"""frames.py: sinh mọi khung của Nhuyễn Tiên từ f0.png (+ off.txt) theo khuôn Tiên Kiếm 89100.
- khung loop: affine của khuôn (wfx_89199 subs[i]) áp lên khung 0 mới (roi thẳng như kiếm), kể cả khung chĩa xuống 7, 8, 9
  (HANG rỗng từ 22/12; trước đó dựng bằng whip.lash cho roi rủ rồi cong ra trước);
- khung smear 3 (2.1) và 4 (2.2): ROI QUẤT (whip.py): cán đặt như kiếm khuôn (đồng dạng mũi → mũi, đuôi → đuôi),
  các đốt xếp dọc đường cong BEND[i] (góc cộng thêm theo u = độ dài / tổng dài);
  vệt chém sinh bằng code: sheet/trail_mask_<i>.png (quạt giữa roi hiện tại và bóng roi xoay lùi quanh tay),
  góc mặt nạ trong sheet/throw.json {i: {mask_off}} (toạ độ khung khuôn), như Nhật Nguyệt Luân.
Ra: sheet/frame_<i>.png + sheet/frames.json {i: [dx, dy]} (lệch so với góc khung khuôn i)."""
import sys, json, math
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import grip, haft, compose as C, whip

T = 89100
fr, acts, img, _ = C.meta(T)
wfx = json.load(open('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/_wfx_src/wfx_89199.json'))
FIX = json.load(open('affine_fix.json'))          # haft.py: giữa cán trùng tâm nắm tay ở từng dáng
HAND0 = FIX['hand']                             # chỗ nắm trên khung 0
BACK = 10                                       # leo thang: quay lưng, không thấy tay cầm
for _i, _A in FIX['affine'].items():
    wfx['subs'][int(_i)]['affine'] = _A
f0 = Image.open('f0.png').convert('RGBA'); ox0, oy0 = map(int, open('off.txt').read().split())
tf0 = None
def crop(i):
    x, y, w, h = fr[i]; return img.crop((x, y, x + w, y + h))
TIP0, STUB0 = (1, 80.8), (169, 31.5)            # đo bằng fit.py trên khung 0 khuôn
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

# khung roi chĩa xuống (3.1, 4.0, 4.1/4.2): 07/12 dựng rủ xuống rồi cong ra trước; 22/12 chủ game chê "nhìn cong xấu" -> thẳng
# như kiếm khuôn (đứng có cánh, nhảy, rơi). Muốn uốn lại: {i: lambda u: 150 * u ** 1.1} cho 7, 8, 9 rồi chạy wfx_hang.py
HANG = {}
EXTRA = 1.0                                   # cỡ roi so với kiếm khuôn (fit.py EXTRA)
BEND = {3: lambda u: 135 * u ** 1.5, 4: lambda u: 12 * u + 75 * u ** 3}

def master_to_f0():
    """phép master -> khung 0 giống fit.py (EXTRA, mặc định 1.0 — người dùng chọn 07/12, ×1.3 trông dài quá): neo khe tay (mép trái đuôi cán rời), xoay theo mũi -> khe."""
    ns = {}; exec(open('scripts/fit.py').read().split('EXTRA =')[0], ns)
    Ts, Gs = ns['anchors'](Image.open('tien_f0.png')); Tb, Gb = ns['anchors'](whip.M)
    vs = (Gs[0] - Ts[0], Gs[1] - Ts[1]); vb = (Gb[0] - Tb[0], Gb[1] - Tb[1])
    k = math.hypot(*vs) / math.hypot(*vb) * EXTRA; t = math.atan2(vs[1], vs[0]) - math.atan2(vb[1], vb[0])
    a, b, d, e = k * math.cos(t), -k * math.sin(t), k * math.sin(t), k * math.cos(t)
    return (a, b, Gs[0] - a * Gb[0] - b * Gb[1], d, e, Gs[1] - d * Gb[0] - e * Gb[1])

def sim(tip, stub):
    vs = (STUB0[0] - TIP0[0], STUB0[1] - TIP0[1]); vt = (stub[0] - tip[0], stub[1] - tip[1])
    k = math.hypot(*vt) / math.hypot(*vs); ang = math.atan2(vt[1], vt[0]) - math.atan2(vs[1], vs[0])
    a, b, d, e = k * math.cos(ang), -k * math.sin(ang), k * math.sin(ang), k * math.cos(ang)
    return (a, b, tip[0] - a * TIP0[0] - b * TIP0[1], d, e, tip[1] - d * TIP0[0] - e * TIP0[1])

TRAIL = {3: dict(rot=70, keep=0.35), 4: dict(rot=40, keep=0.8)}
# vệt kiểu quạt (như kiếm khuôn): vùng giữa roi hiện tại và BÓNG ROI vừa qua = cùng độ dài, xoay lùi rot độ quanh tay
# (về phía roi vừa quét tới), độ cong còn keep × độ cong hiện tại (roi trễ nên thẳng hơn).

def trail_mask(curve, rot, keep, whip_im, whip_off):
    """-> (mặt nạ L, góc trong toạ độ khung khuôn)."""
    x, y, th0, _ = curve[0]; ds = curve[1][3] - curve[0][3]
    ghost = []
    for cx, cy, th, s in curve:
        ghost.append((x, y)); t = th0 + math.radians(rot) + keep * (th - th0)
        x += ds * math.cos(t); y += ds * math.sin(t)
    cur = [(c[0], c[1]) for c in curve]
    pad = 6; hx, hy = cur[0]; tx, ty = cur[-1]; R = math.hypot(tx - hx, ty - hy)
    allp = cur + ghost + [(hx + R * math.cos(math.radians(a)), hy + R * math.sin(math.radians(a))) for a in range(0, 360, 5)]
    Lx, Tp = math.floor(min(q[0] for q in allp)) - pad, math.floor(min(q[1] for q in allp)) - pad
    Wd, Hd = math.ceil(max(q[0] for q in allp)) + pad - Lx, math.ceil(max(q[1] for q in allp)) + pad - Tp
    S = 4; m = Image.new('L', (Wd * S, Hd * S)); d = ImageDraw.Draw(m)
    T = lambda q: ((q[0] - Lx) * S, (q[1] - Tp) * S)
    # mép ngoài = đường ngọn roi vừa đi qua: cung quanh tay từ mũi hiện tại tới mũi bóng (lồi ra ngoài)
    hx, hy = cur[0]; tx, ty = cur[-1]; gx, gy = ghost[-1]; arc = []
    for k in range(41):
        t = k / 40; a = math.radians(rot) * t
        rx = hx + (tx - hx) * math.cos(a) - (ty - hy) * math.sin(a); ry = hy + (tx - hx) * math.sin(a) + (ty - hy) * math.cos(a)
        ex, ey = (gx - (hx + (tx - hx) * math.cos(math.radians(rot)) - (ty - hy) * math.sin(math.radians(rot))),
                  gy - (hy + (tx - hx) * math.sin(math.radians(rot)) + (ty - hy) * math.cos(math.radians(rot))))
        arc.append((rx + t * ex, ry + t * ey))
    d.polygon([T(q) for q in cur[::2] + arc + ghost[::-2]], fill=255)
    m = m.resize((Wd, Hd), Image.LANCZOS).point(lambda v: 255 if v > 110 else 0)
    rm = Image.new('L', m.size); rm.paste(whip_im.getchannel('A').point(lambda v: 255 if v > 30 else 0), (whip_off[0] - Lx, whip_off[1] - Tp))
    m = ImageChops.subtract(m, rm.filter(ImageFilter.MaxFilter(3)))
    bb = m.getbbox(); return m.crop(bb), [Lx + bb[0], Tp + bb[1]]

out, info, hang = {}, {}, {}
for i, s in enumerate(wfx['subs']):
    A = s['affine'] if s.get('affine') else sim(*SMEAR[i])
    if i in SMEAR:
        F = whip.compose(A, master_to_f0())
        parts, curve, Lw = whip.lash(F, BEND[i], lambda src, B: put(src, B, 0, 0))
        x0 = min(o[0] for _, o in parts); y0 = min(o[1] for _, o in parts)
        x1 = max(o[0] + p.width for p, o in parts); y1 = max(o[1] + p.height for p, o in parts)
        im = Image.new('RGBA', (x1 - x0, y1 - y0))
        for p, o in parts: im.alpha_composite(p, (o[0] - x0, o[1] - y0))
        off = (x0, y0)
        m, moff = trail_mask(curve, TRAIL[i]['rot'], TRAIL[i]['keep'], im, off)
        m.save(f'sheet/trail_mask_{i}.png'); info[i] = {'mask_off': moff}
    elif i in HANG:
        parts, curve, Lw = whip.lash(whip.compose(A, master_to_f0()), HANG[i], lambda src, B: put(src, B, 0, 0))
        hang[i] = {'A': list(A), 'L': Lw, 'curve': [list(c) for c in curve[::2]]}
        x0 = min(o[0] for _, o in parts); y0 = min(o[1] for _, o in parts)
        x1 = max(o[0] + p.width for p, o in parts); y1 = max(o[1] + p.height for p, o in parts)
        im = Image.new('RGBA', (x1 - x0, y1 - y0))
        for p, o in parts: im.alpha_composite(p, (o[0] - x0, o[1] - y0))
        off = (x0, y0)
    else:
        im, off = put(f0, A, ox0, oy0)
    if i != BACK:
        near = (A[0] * HAND0[0] + A[1] * HAND0[1] + A[2], A[3] * HAND0[0] + A[4] * HAND0[1] + A[5])
        im, off = grip.hold(T, i, im, off, near, False, haft.fist(i, im.size, off, near))      # tay phải nằm trước cán
    im.save(f'sheet/frame_{i}.png'); out[i] = list(off)
json.dump(out, open('sheet/frames.json', 'w')); json.dump(info, open('sheet/throw.json', 'w'))
M0 = master_to_f0(); hx, hy = whip.pieces()[-1][1]
json.dump({'F0': list(M0), 'hand0': list(whip.ap(M0, (hx, hy))), 'tip0': list(whip.ap(M0, (hx - 100, hy))), 'frames': hang}, open('sheet/hang.json', 'w'))   # cho wfx_hang.py
print(out); print(info)
