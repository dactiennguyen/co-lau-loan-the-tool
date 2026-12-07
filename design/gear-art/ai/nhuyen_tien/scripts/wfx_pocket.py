"""wfx_pocket.py: chạy sau wfx_warp.py, trước wfx_hang.py. Uốn theo tia kéo lửa / sét / băng ngoài của lưỡi liềm khuôn
thành vệt dài trong CHỖ LÕM giữa vệt roi và thân roi (khung smear 3, 4). Xoá hiệu ứng trong chỗ lõm = bao lồi của bóng
mới trừ bóng mới nới POCKET_KEEP px (mép mềm), giữ quầng sát mép bóng; rồi bỏ mảnh rời không chạm bóng."""
import sys, json
from pathlib import Path
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import compose as C, gear_wfx as G

HERE = Path('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/nhuyen_tien')
C.EXTRA = [HERE / 'sheet/out']
NEW = 89700; WF = HERE / 'wfx'; POCKET_KEEP = 3; LUM = 45      # LUM: quầng mờ dưới ngưỡng không nối mảnh rời
d = json.loads((WF / f'wfx_{NEW + 99}.json').read_text())
nf, _, nimg, _ = C.meta(NEW)

def hull(pts):
    pts = sorted(set(pts))
    def half(ps):
        h = []
        for p in ps:
            while len(h) >= 2 and (h[-1][0] - h[-2][0]) * (p[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (p[0] - h[-2][0]) <= 0: h.pop()
            h.append(p)
        return h
    lo, up = half(pts), half(pts[::-1]); return lo[:-1] + up[:-1]

def attached(cell, sil):
    """mặt nạ L: các mảng sáng (độ sáng > LUM) chạm bóng roi nới 4 px; mảnh rời bị bỏ (mép mềm)."""
    lum = cell.convert('L').point(lambda v: 255 if v > LUM else 0); seed = sil.filter(ImageFilter.MaxFilter(9))
    a, sd = lum.load(), seed.load(); w, h = lum.size; ok = bytearray(w * h)
    st = [(x, y) for y in range(h) for x in range(w) if sd[x, y] and a[x, y]]
    for x, y in st: ok[y * w + x] = 1
    while st:
        x, y = st.pop()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not ok[ny * w + nx] and a[nx, ny]: ok[ny * w + nx] = 1; st.append((nx, ny))
    m = Image.new('L', (w, h)); m.putdata([255 if v else 0 for v in ok])
    return m.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(1.5))

def pocket(fi):
    """-> (mặt nạ L 'giữ' trong toạ độ khung mới fi, lề P, bóng mới trên nền lề P): 255 = giữ, 0 = xoá."""
    x, y, w, h = nf[fi]; a = nimg.crop((x, y, x + w, y + h)).getchannel('A').point(lambda v: 255 if v > 60 else 0)
    px = a.load(); pts = [(i, j) for j in range(h) for i in range(w) if px[i, j]]
    P = 200; m = Image.new('L', (w + 2 * P, h + 2 * P)); ImageDraw.Draw(m).polygon([(p[0] + P, p[1] + P) for p in hull(pts)], fill=255)
    sil = Image.new('L', m.size); sil.paste(a, (P, P))
    pk = ImageChops.subtract(m, sil.filter(ImageFilter.MaxFilter(2 * POCKET_KEEP + 1)))
    pk = pk.filter(ImageFilter.GaussianBlur(3))
    return ImageChops.invert(pk), P, sil

for fi in (3, 4):
    keep, P, sil = pocket(fi)
    for el in G.ELEMENTS:
        page = Image.open(WF / f'wfx_{NEW + 99}_{el}.png').convert('RGB')
        for tier, fr in d['elements'][el]['smear'][str(fi)].items():
            x, y, w, h = fr['rect']; ox, oy = fr['origin']
            box = (round(ox) + P, round(oy) + P, round(ox) + P + w, round(oy) + P + h)
            k = keep.crop(box)
            cell = ImageChops.multiply(page.crop((x, y, x + w, y + h)), Image.merge('RGB', (k, k, k)))
            k2 = attached(cell, sil.crop(box))
            cell = ImageChops.multiply(cell, Image.merge('RGB', (k2, k2, k2)))
            page.paste(cell, (x, y))
        page.save(WF / f'wfx_{NEW + 99}_{el}.png')
    print('pocket', fi)
