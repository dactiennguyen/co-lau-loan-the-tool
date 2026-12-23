"""frames.py: mọi khung của Nhật Nguyệt Luân từ f0.png (+ off.txt) theo khuôn Vũ Phiến 400300, kiểu VÒNG NÉM (mức 1: chỉ hình).
- khung loop: affine của khuôn (wfx_400399 subs[i]) áp lên khung 0 mới (vòng nằm trong tay);
- khung smear 3 (2.1) và 4 (2.2): vòng RỜI TAY: bỏ mảnh đuôi cán, xoay quanh tâm vòng (đang quay), đặt ở điểm bay
  (THROW: tâm vòng trong toạ độ khung khuôn i, góc xoay). 2.1 = bay ra trước mặt, 2.2 = đang vòng về; 2.3 (khung 5) đã về tay.
- vệt: sheet/trail_mask_<i>.png sinh bằng code: dải bay từ tay tới vòng (thon ở tay, to ở vòng) + 2 cung xoáy quanh vòng.
Ra: sheet/frame_<i>.png + sheet/frames.json {i: [dx, dy]} (lệch so với góc khung khuôn i) + sheet/throw.json (tâm, bán kính)."""
import sys, json, math
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageDraw, ImageFilter
import grip, compose as C

T = 400300
fr, acts, img, _ = C.meta(T)
wfx = json.load(open('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/_wfx_src/wfx_400399.json'))
for _i, _A in json.load(open('affine_fix.json'))['affine'].items():   # khung 1, 13: affine khuôn cầm ngược
    wfx['subs'][int(_i)]['affine'] = _A
f0 = Image.open('f0.png').convert('RGBA'); ox0, oy0 = map(int, open('off.txt').read().split())
HAND = {3: (76, 149), 4: (75, 88)}            # tay trên khung khuôn 3, 4 (đo trên tpl_attack_grid.png)
THROW = {3: ((-30, 92), 70), 4: ((-62, 22), 150)}   # tâm vòng (toạ độ khung khuôn i), góc xoay độ
ARC = {3: None, 4: None}                      # (bỏ: dải cong về nhìn rối); 2.2 = vòng bay xa hơn, dải mảnh hơn

def put(src, A, sox, soy):
    """src đặt ở (sox, soy) trong toạ độ khung 0, biến đổi A (khung 0 -> khung i), dựng 3× -> ảnh + lệch."""
    a, b, c, d, e, f = A
    det = a * e - b * d
    ia, ib, id_, ie = e / det, -b / det, -d / det, a / det
    big = 3
    xs = [a * (sox + u) + b * (soy + v) + c for u in (0, src.width) for v in (0, src.height)]
    ys = [d * (sox + u) + e * (soy + v) + f for u in (0, src.width) for v in (0, src.height)]
    x0, y0 = math.floor(min(xs)) - 2, math.floor(min(ys)) - 2
    W, H = math.ceil(max(xs)) + 2 - x0, math.ceil(max(ys)) + 2 - y0
    cu = ia * (x0 - c) + ib * (y0 - f) - sox
    cv = id_ * (x0 - c) + ie * (y0 - f) - soy
    cf = (ia, ib, cu * big, id_, ie, cv * big)
    big_src = src.resize((src.width * big, src.height * big), Image.LANCZOS)
    out = big_src.transform((W * big, H * big), Image.AFFINE, cf, Image.BICUBIC).resize((W, H), Image.LANCZOS)
    bb = out.getbbox()
    return out.crop(bb), (x0 + bb[0], y0 + bb[1])

def comps(a, thr=60):
    w, h = a.size; px = a.load(); seen = bytearray(w * h); out = []
    for y in range(h):
        for x in range(w):
            if px[x, y] < thr or seen[y * w + x]: continue
            st = [(x, y)]; seen[y * w + x] = 1; pts = []
            while st:
                cx, cy = st.pop(); pts.append((cx, cy))
                for nx, ny in ((cx+1, cy), (cx-1, cy), (cx, cy+1), (cx, cy-1)):
                    if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx] and px[nx, ny] >= thr:
                        seen[ny * w + nx] = 1; st.append((nx, ny))
            out.append(pts)
    return sorted(out, key=len, reverse=True)

# vòng bay: chỉ mảnh lớn nhất (vòng + lưỡi + cán ngắn), bỏ đuôi cán; tâm = tâm hộp bao phần tròn (bỏ cán: lấy cạnh trái + cao)
A0 = f0.getchannel('A'); main = comps(A0)[0]
keep = Image.new('L', f0.size); kp = keep.load()
for p in main: kp[p] = 255
keep = keep.filter(ImageFilter.MaxFilter(3))
ring = f0.copy(); ring.putalpha(Image.composite(A0, Image.new('L', f0.size), keep))
mx0 = min(p[0] for p in main); my0 = min(p[1] for p in main); my1 = max(p[1] for p in main)
R = (my1 - my0) / 2
c0 = (ox0 + mx0 + R, oy0 + my0 + R)          # tâm vòng trong toạ độ khung 0

out, info = {}, {}
for i, s in enumerate(wfx['subs']):
    if s.get('affine'):
        im, off = put(f0, s['affine'], ox0, oy0)
    else:
        (tx, ty), deg = THROW[i]; t = math.radians(deg); co, si = math.cos(t), math.sin(t)
        A = (co, -si, tx - (co * c0[0] - si * c0[1]), si, co, ty - (si * c0[0] + co * c0[1]))
        im, off = put(ring, A, ox0, oy0)
        # mặt nạ vệt (toạ độ khung khuôn i, có thể âm -> dựng trên nền rộng rồi ghi lệch)
        hx, hy = HAND[i]; pad = 40
        L = min(hx, tx - R) - pad; Tp = min(hy, ty - R) - pad
        Rr = max(hx, tx + R) + pad; Bt = max(hy, ty + R) + pad
        if ARC[i]: L = min(L, ARC[i][0] - R); Tp = min(Tp, ARC[i][1] - R); Bt = max(Bt, ARC[i][1] + R)
        L, Tp = math.floor(L), math.floor(Tp)
        S = 4; m = Image.new('L', ((math.ceil(Rr) - L) * S, (math.ceil(Bt) - Tp) * S)); d = ImageDraw.Draw(m)
        # dải bay: chuỗi tròn từ tay (nhỏ) tới vòng (gần bằng vòng), qua điểm xa nhất nếu có (Bezier bậc 2)
        P0, P2 = (hx, hy), (tx, ty); P1 = ARC[i] or ((hx + tx) / 2, (hy + ty) / 2 - 10)
        if ARC[i]:   # vòng về: đi từ điểm xa nhất (to) về vị trí hiện tại; đuôi thon ở điểm xa
            P0 = (ARC[i][0] - 10, ARC[i][1] + 40); P1 = ARC[i]
        n = 60
        for k in range(n + 1):
            u = k / n
            x = (1 - u) ** 2 * P0[0] + 2 * u * (1 - u) * P1[0] + u * u * P2[0]
            y = (1 - u) ** 2 * P0[1] + 2 * u * (1 - u) * P1[1] + u * u * P2[1]
            r = (2 + ((0.62 if i == 3 else 0.5) * R - 2) * u ** (1.6 if i == 3 else 2.4)) * S
            d.ellipse(((x - L) * S - r, (y - Tp) * S - r, (x - L) * S + r, (y - Tp) * S + r), fill=255)
        # 2 cung xoáy quanh vòng (vành khuyên 1.08R–1.32R, mỗi cung 110°, đối xứng qua tâm)
        cx, cy = (tx - L) * S, (ty - Tp) * S
        for st in (deg + 200, deg + 20):
            for k in range(41):
                ang = math.radians(st + 110 * k / 40); w = (0.06 + 0.18 * math.sin(math.pi * k / 40)) * R * S
                rr = 1.18 * R * S
                x, y = cx + rr * math.cos(ang), cy + rr * math.sin(ang)
                d.ellipse((x - w, y - w, x + w, y + w), fill=255)
        m = m.resize((m.width // S, m.height // S), Image.LANCZOS).point(lambda v: 255 if v > 110 else 0)
        # bỏ chỗ vòng che (vệt nằm dưới vòng)
        rm = Image.new('L', m.size); rm.paste(im.getchannel('A').point(lambda v: 255 if v > 30 else 0), (off[0] - L, off[1] - Tp))
        from PIL import ImageChops
        m = ImageChops.subtract(m, rm.filter(ImageFilter.MaxFilter(3)))
        m.save(f'sheet/trail_mask_{i}.png'); info[i] = {'mask_off': [L, Tp], 'center': [tx, ty], 'R': R}
    im, off = grip.join('nhat_nguyet_luan', i, im, off)          # leo thang: nối liền cán
    im.save(f'sheet/frame_{i}.png'); out[i] = list(off)
json.dump(out, open('sheet/frames.json', 'w')); json.dump(info, open('sheet/throw.json', 'w'))
print(out); print(info)
