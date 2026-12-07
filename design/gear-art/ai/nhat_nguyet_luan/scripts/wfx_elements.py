"""wfx_elements.py: ảnh hệ lửa / sét / băng mới cho 89600 từ ảnh của khuôn 400399 (gear_wfx.py build đã chép nguyên ảnh khuôn).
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
HERE = Path('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/nhat_nguyet_luan')
C.EXTRA = [HERE / 'sheet/out']
OLD, NEW = 400300, 89600
WF = HERE / 'wfx'
G.build('nhat_nguyet_luan', OLD, NEW)   # json + ảnh khuôn mới tinh mỗi lần chạy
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

def remake(src, origin, fi):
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
        im, org = remake(page.crop((x, y, x + w, y + h)), fr['origin'], fi)
        ims.append(im); fr['origin'] = org
    width = max(page.width, max(im.width for im in ims) + 2)
    pos, h = G.pack([im.size for im in ims], width)
    P = Image.new('RGB', (width, h))
    for (fr, _), im, p in zip(items, ims, pos):
        P.paste(im, p); fr['rect'] = [p[0], p[1], im.width, im.height]
    P.save(WF / f'wfx_{NEW + 99}_{el}.png'); print(el, P.size, len(items))
(WF / f'wfx_{NEW + 99}.json').write_text(json.dumps(d, ensure_ascii=False))
