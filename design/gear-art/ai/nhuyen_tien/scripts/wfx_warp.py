"""wfx_warp.py (Nhuyễn Tiên): khung 0 (loop) = cách của wfx_elements (xoá bóng khuôn + viền sáng theo nét roi);
khung smear 3, 4 = uốn hiệu ứng khuôn theo tia từ tâm (cách của Nhật Nguyệt Luân), vì vệt roi lệch chỗ vệt kiếm khuôn.
Chạy wfx_hang.py sau script này.
wfx_elements.py (vòng): uốn hiệu ứng khuôn quạt theo dáng vòng thay vì xoá + lấp.
Bản gốc (PQB/BLĐ): ảnh hệ lửa / sét / băng mới cho 89600 từ ảnh của khuôn 400399 (gear_wfx.py build đã chép nguyên ảnh khuôn).
Ảnh khuôn là ảnh cộng sáng (đen = không có gì) gồm hai phần: viền sáng theo nét của Vũ Phiến + ngọn lửa / tia sét / bông
băng bên ngoài. Với mỗi ô (12 vòng × 4 bậc ở khung 0, smear khung 3, 4 × 4 bậc):
  - xoá phần trong bóng kiếm khuôn và bóng bút (nới 2 px, mép mềm): mất viền kiếm cũ;
  - thêm viền sáng theo nét bút: độ sáng nét (gradient độ sáng của khung bút + mép alpha) × màu trung bình của phần viền vừa
    xoá, cùng tổng độ sáng trên mỗi điểm ảnh bóng;
  - ô mới = hợp ô cũ và bóng bút nới 4 px, xếp lại trang, sửa rect/origin trong wfx_89699.json.
Ảnh khuôn gốc lấy từ games/ (không đọc lại ảnh đã ghi)."""
import sys, json
from pathlib import Path
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageChops, ImageFilter
import compose as C, gear_wfx as G
HERE = Path('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/nhuyen_tien')
C.EXTRA = [HERE / 'sheet/out']
OLD, NEW = 89100, 89700
WF = HERE / 'wfx'
G.build('nhuyen_tien', OLD, NEW)   # json + ảnh khuôn mới tinh mỗi lần chạy
d = json.loads((WF / f'wfx_{NEW + 99}.json').read_text())
o = G.offsets(OLD, NEW)
of, _, oimg, _ = C.meta(OLD)
nf, _, nimg, _ = C.meta(NEW)

def fimg(frames, img, i):
    x, y, w, h = frames[i]; return img.crop((x, y, x + w, y + h))

def edge_map(fr):
    """độ sáng nét của khung mới (L): gradient độ sáng trong bóng + mép alpha."""
    a = fr.getchannel('A')
    lum = Image.new('RGB', fr.size); lum.paste(fr, mask=a); lum = lum.convert('L')
    g = ImageChops.add(lum.filter(ImageFilter.FIND_EDGES), a.filter(ImageFilter.FIND_EDGES))
    g = ImageChops.multiply(g, a.filter(ImageFilter.MaxFilter(3)))
    return g.filter(ImageFilter.GaussianBlur(0.6))

E = {i: edge_map(fimg(nf, nimg, i)) for i in (0, 3, 4)}
NA = {i: fimg(nf, nimg, i).getchannel('A') for i in (0, 3, 4)}
TA = {i: fimg(of, oimg, i).getchannel('A') for i in (0, 3, 4)}

def place(mask, pos, size):
    m = Image.new('L', size); m.paste(mask, pos); return m

def fill(img, valid):
    """màu trung bình có trọng số của vùng hợp lệ quanh mỗi điểm (blur(img·v) / blur(v)), bán kính 3 → 12."""
    W, H = img.size; res = None; got = None
    for r in (3, 6, 12):
        num = [im.filter(ImageFilter.GaussianBlur(r)) for im in img.split()]
        den = valid.filter(ImageFilter.GaussianBlur(r))
        dd = list(den.getdata()); cs = [list(c.getdata()) for c in num]
        cur = [tuple(min(255, round(c[i] * 255 / dd[i])) if dd[i] > 8 else 0 for c in cs) for i in range(W * H)]
        ok = [v > 8 for v in dd]
        if res is None: res, got = cur, ok
        else:
            res = [res[i] if got[i] else cur[i] for i in range(W * H)]; got = [got[i] or ok[i] for i in range(W * H)]
    out = Image.new('RGB', (W, H)); out.putdata(res); return out


import math
M = 110                                   # lề hiệu ứng quanh bóng mới
NB = 720                                 # số tia (0.5°)

def rays(mask, c, thr=40, sm=3):
    """bán kính mép ngoài cùng của bóng (L > 40) theo từng tia từ tâm c (toạ độ ảnh mask)."""
    px = mask.load(); W, H = mask.size; R = [0.0] * NB
    for k in range(NB):
        t = 2 * math.pi * k / NB; dx, dy = math.cos(t), math.sin(t); r = 0.0; last = 0.0
        while True:
            x, y = c[0] + dx * r, c[1] + dy * r
            if not (0 <= x < W and 0 <= y < H): break
            if px[int(x), int(y)] > thr: last = r
            r += 0.5
        R[k] = last
    # làm mượt nhẹ (tránh răng cưa ở khe tay / mũi lưỡi)
    return [sum(R[(k + j) % NB] for j in range(-sm, sm + 1)) / (2 * sm + 1) for k in range(NB)]

def centroid(mask, thr=40):
    px = mask.load(); W, H = mask.size; sx = sy = n = 0
    for y in range(H):
        for x in range(W):
            if px[x, y] > thr: sx += x; sy += y; n += 1
    return sx / n, sy / n

GEO = {}
TD = {i: TA[i].filter(ImageFilter.MaxFilter(5)) for i in TA}
def geo(fi):
    """mỗi khung: khung vẽ (lề M), tâm + tia bóng mới, tâm + tia bóng khuôn (toạ độ khung mới)."""
    if fi in GEO: return GEO[fi]
    oi = o.get(fi, (0, 0))
    na, ta = NA[fi], TA[fi]
    cN = centroid(na); RN = rays(na, cN, 40, 12)
    cT0 = centroid(ta, 10); RT = rays(ta, cT0, 10, 12); cT = (cT0[0] - oi[0], cT0[1] - oi[1])
    W, H = na.width + 2 * M, na.height + 2 * M
    tab = []
    for y in range(H):
        for x in range(W):
            px_, py_ = x - M, y - M
            dx, dy = px_ - cN[0], py_ - cN[1]; r = math.hypot(dx, dy)
            k = int(round((math.atan2(dy, dx) % (2 * math.pi)) / (2 * math.pi) * NB)) % NB
            d = r - RN[k]
            if d <= -1.5: tab.append(None); continue
            u = (dx / r, dy / r) if r else (1, 0)
            rr = RT[k] + max(d, -1.5)
            tab.append((cT[0] + u[0] * rr, cT[1] + u[1] * rr, min(1.0, (d + 1.5) / 2)))
    GEO[fi] = (W, H, tab); return GEO[fi]

def remake_el(src, origin, fi):
    """src RGB ô khuôn, origin (toạ độ khung mới fi) -> (ảnh RGB mới, origin mới)."""
    oi = o.get(fi, (0, 0)) if fi else o.get(0, (0, 0))
    ox, oy = origin
    na = NA[fi]; pad = 4
    x0 = min(ox, -pad); y0 = min(oy, -pad)
    x1 = max(ox + src.width, na.width + pad); y1 = max(oy + src.height, na.height + pad)
    W, H = round(x1 - x0), round(y1 - y0)
    sx, sy = round(ox - x0), round(oy - y0)
    big = Image.new('RGB', (W, H)); big.paste(src, (sx, sy))
    t = place(TA[fi].point(lambda v: 255 if v > 40 else 0), (round(-oi[0] - x0), round(-oi[1] - y0)), (W, H))
    n = place(na.point(lambda v: 255 if v > 40 else 0), (round(-x0), round(-y0)), (W, H))
    kill = ImageChops.lighter(t, n).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1))
    # màu + độ sáng của viền cũ (phần sắp xoá, trong bóng kiếm khuôn)
    inside = list(zip(big.getdata(), t.getdata()))
    tot = [0, 0, 0]; cnt = 0
    for (r, g, b), m in inside:
        if m: tot[0] += r; tot[1] += g; tot[2] += b; cnt += 1
    keep = ImageChops.invert(kill)
    out = ImageChops.multiply(big, Image.merge('RGB', (keep, keep, keep)))
    # chỗ chỉ có kiếm khuôn (ngoài bóng bút) không để lỗ đen giữa lửa: lấp bằng màu hiệu ứng quanh đó
    nd = n.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1))
    hole = ImageChops.subtract(kill, nd)
    out = ImageChops.add(out, ImageChops.multiply(fill(out, keep), Image.merge('RGB', (hole, hole, hole))))
    if cnt:
        mean = [v / cnt for v in tot]                       # trung bình trên mỗi điểm ảnh bóng khuôn
        e = place(E[fi], (round(-x0), round(-y0)), (W, H))
        nb = sum(1 for v in n.getdata() if v)
        esum = sum(e.getdata()) / 255 or 1
        k = nb / esum                                      # cùng tổng sáng trên mỗi điểm ảnh bóng
        lay = Image.merge('RGB', tuple(e.point(lambda v, c=c: min(255, round(v / 255 * c * k))) for c in mean))
        out = ImageChops.add(out, lay)
    bb = out.getbbox() or (0, 0, 1, 1)
    return out.crop(bb), [round(x0 + bb[0], 2), round(y0 + bb[1], 2)]

def remake(src, origin, fi):
    W, H, tab = geo(fi)
    ox, oy = origin; sp = src.load(); sw, sh = src.size
    oi = o.get(fi, (0, 0)); tm = TD[fi]; tp = tm.load(); tw, th = tm.size
    out = Image.new('RGB', (W, H)); op = out.load()
    for i, t in enumerate(tab):
        if t is None: continue
        qx, qy = t[0] - ox, t[1] - oy
        x0, y0 = math.floor(qx), math.floor(qy); fx, fy = qx - x0, qy - y0
        acc = [0.0, 0.0, 0.0]
        for (xx, yy, w) in ((x0, y0, (1 - fx) * (1 - fy)), (x0 + 1, y0, fx * (1 - fy)), (x0, y0 + 1, (1 - fx) * fy), (x0 + 1, y0 + 1, fx * fy)):
            if 0 <= xx < sw and 0 <= yy < sh and w:
                p = sp[xx, yy]; acc[0] += p[0] * w; acc[1] += p[1] * w; acc[2] += p[2] * w
        tx_, ty_ = int(t[0] + oi[0]), int(t[1] + oi[1])
        if 0 <= tx_ < tw and 0 <= ty_ < th and tp[tx_, ty_] > 10: continue
        if acc[0] + acc[1] + acc[2] > 0:
            edge = min(qx, qy, sw - 1 - qx, sh - 1 - qy)          # mờ dần ở biên ô khuôn (ô khuôn có chỗ bị cắt thẳng)
            cx_, cy_ = i % W, i // W
            wgt = t[2] * max(0.0, min(1.0, edge / 10)) * min(1.0, min(cx_, cy_, W - 1 - cx_, H - 1 - cy_) / 14)
            op[i % W, i // W] = tuple(int(v * wgt) for v in acc)
    # lấp vạch tối mảnh (tia đi qua mũi bóng khuôn)
    fillv = out.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1.2))
    out = ImageChops.lighter(out, Image.eval(fillv, lambda v: int(v * 0.8)))
    # viền sáng theo nét vòng: màu trung bình viền khuôn (trong bóng khuôn) như bản gốc
    oi = o.get(fi, (0, 0))
    t = Image.new('L', src.size); t.paste(TA[fi].point(lambda v: 255 if v > 40 else 0), (round(-oi[0] - ox), round(-oi[1] - oy)))
    tot = [0, 0, 0]; cnt = 0
    for (r, g, b), m in zip(src.getdata(), t.getdata()):
        if m: tot[0] += r; tot[1] += g; tot[2] += b; cnt += 1
    n = place(NA[fi].point(lambda v: 255 if v > 40 else 0), (M, M), (W, H))
    # trong bóng vòng: không có hiệu ứng khuôn
    out = ImageChops.multiply(out, Image.merge('RGB', (ImageChops.invert(n),) * 3))
    if cnt:
        mean = [v / cnt for v in tot]
        e = place(E[fi], (M, M), (W, H))
        nb = sum(1 for v in n.getdata() if v); esum = sum(e.getdata()) / 255 or 1; k = nb / esum
        out = ImageChops.add(out, Image.merge('RGB', tuple(e.point(lambda v, c=c: min(255, round(v / 255 * c * k))) for c in mean)))
    bb = out.getbbox() or (0, 0, 1, 1)
    return out.crop(bb), [bb[0] - M, bb[1] - M]

for el in G.ELEMENTS:
    page = Image.open(G.VFX / f'wfx_{OLD + 99}_{el}.png').convert('RGB')
    e = d['elements'][el]; items = []
    for tier, frs in e['loop'].items():
        for fr in frs: items.append((fr, 0))
    for fi, by in e.get('smear', {}).items():
        for fr in by.values():
            if fr: items.append((fr, int(fi)))
    ims = []
    for fr, fi in items:
        x, y, w, h = fr['rect']
        im, org = (remake if fi else remake_el)(page.crop((x, y, x + w, y + h)), fr['origin'], fi)
        ims.append(im); fr['origin'] = org
    width = max(page.width, max(im.width for im in ims) + 2)
    pos, h = G.pack([im.size for im in ims], width)
    P = Image.new('RGB', (width, h))
    for (fr, _), im, p in zip(items, ims, pos):
        P.paste(im, p); fr['rect'] = [p[0], p[1], im.width, im.height]
    P.save(WF / f'wfx_{NEW + 99}_{el}.png'); print(el, P.size, len(items))
(WF / f'wfx_{NEW + 99}.json').write_text(json.dumps(d, ensure_ascii=False))
