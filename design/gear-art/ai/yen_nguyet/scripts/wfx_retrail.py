"""wfx_retrail.py <tấm cũ 88900.png> <meta cũ 88999.meta.bytes>: vẽ lại vệt chém khung 3, 4 thì ô hệ smear 3, 4 (lửa / sét / băng, 4 bậc)
vẫn mang viền sáng theo nét của vệt cũ (22/12: vằn sóng, lông hạc của vệt cũ hiện lên trong vệt lửa mới ở +16 băng). Với mỗi ô đó:
xoá phần trong bóng khung cũ và khung mới (nới 2 px, mép mềm), chỗ chỉ thuộc khung cũ lấp bằng màu hiệu ứng quanh đó, thêm viền sáng
theo nét khung mới với màu trung bình của phần viền vừa xoá (cách của wfx_elements.py). Ô vòng (khung 0) giữ nguyên từng điểm; xếp lại
trang, sửa rect / origin trong wfx/wfx_88999.json. Chạy sau pack.py, trước khi chép vào game; tấm mới đọc ở sheet/out/."""
import json
import shutil
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

HERE = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(HERE.parents[1]))
import compose as C  # noqa: E402
import gear_wfx as G  # noqa: E402

NEW = 88900
WF = HERE / 'wfx'
SMEAR = ('3', '4')


def frames_of(folder):
    C._cache.pop(NEW, None)
    C.EXTRA = [folder]
    fr, _, img, _ = C.meta(NEW)
    C._cache.pop(NEW, None)
    return {int(i): img.crop((x, y, x + w, y + h)) for i, (x, y, w, h) in enumerate(fr) if str(i) in SMEAR}


old_dir = Path(tempfile.mkdtemp())
shutil.copy(sys.argv[1], old_dir / f'{NEW}.png')
shutil.copy(sys.argv[2], old_dir / f'{NEW + 99}.meta.bytes')
OLD_FR, NEW_FR = frames_of(old_dir), frames_of(HERE / 'sheet' / 'out')
for i in OLD_FR:
    assert OLD_FR[i].size == NEW_FR[i].size, ('khung đổi cỡ', i)


def edge_map(fr):
    a = fr.getchannel('A')
    lum = Image.new('RGB', fr.size)
    lum.paste(fr, mask=a)
    lum = lum.convert('L')
    g = ImageChops.add(lum.filter(ImageFilter.FIND_EDGES), a.filter(ImageFilter.FIND_EDGES))
    g = ImageChops.multiply(g, a.filter(ImageFilter.MaxFilter(3)))
    return g.filter(ImageFilter.GaussianBlur(0.6))


def place(mask, pos, size):
    m = Image.new('L', size)
    m.paste(mask, pos)
    return m


def fill(img, valid):
    """màu trung bình có trọng số của vùng hợp lệ quanh mỗi điểm, bán kính 3 → 12 (như wfx_elements.py)."""
    W, H = img.size
    res = got = None
    for r in (3, 6, 12):
        num = [c.filter(ImageFilter.GaussianBlur(r)) for c in img.split()]
        dd = list(valid.filter(ImageFilter.GaussianBlur(r)).getdata())
        cs = [list(c.getdata()) for c in num]
        cur = [tuple(min(255, round(c[i] * 255 / dd[i])) if dd[i] > 8 else 0 for c in cs) for i in range(W * H)]
        ok = [v > 8 for v in dd]
        if res is None:
            res, got = cur, ok
        else:
            res = [res[i] if got[i] else cur[i] for i in range(W * H)]
            got = [got[i] or ok[i] for i in range(W * H)]
    out = Image.new('RGB', (W, H))
    out.putdata(res)
    return out


def remake(src, origin, fi):
    ox, oy = origin
    na, oa = NEW_FR[fi].getchannel('A'), OLD_FR[fi].getchannel('A')
    pad = 4
    x0, y0 = min(ox, -pad), min(oy, -pad)
    x1, y1 = max(ox + src.width, na.width + pad), max(oy + src.height, na.height + pad)
    W, H = round(x1 - x0), round(y1 - y0)
    big = Image.new('RGB', (W, H))
    big.paste(src, (round(ox - x0), round(oy - y0)))
    at = (round(-x0), round(-y0))
    t = place(oa.point(lambda v: 255 if v > 40 else 0), at, (W, H))
    n = place(na.point(lambda v: 255 if v > 40 else 0), at, (W, H))
    kill = ImageChops.lighter(t, n).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1))
    tot, cnt = [0, 0, 0], 0
    for (r, g, b), m in zip(big.getdata(), t.getdata()):
        if m:
            tot[0] += r
            tot[1] += g
            tot[2] += b
            cnt += 1
    keep = ImageChops.invert(kill)
    out = ImageChops.multiply(big, Image.merge('RGB', (keep, keep, keep)))
    nd = n.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1))
    hole = ImageChops.subtract(kill, nd)
    out = ImageChops.add(out, ImageChops.multiply(fill(out, keep), Image.merge('RGB', (hole, hole, hole))))
    if cnt:
        mean = [v / cnt for v in tot]
        e = place(edge_map(NEW_FR[fi]), at, (W, H))
        nb = sum(1 for v in n.getdata() if v)
        k = nb / (sum(e.getdata()) / 255 or 1)
        out = ImageChops.add(out, Image.merge('RGB', tuple(e.point(lambda v, c=c: min(255, round(v / 255 * c * k))) for c in mean)))
    bb = out.getbbox() or (0, 0, 1, 1)
    return out.crop(bb), [round(x0 + bb[0], 2), round(y0 + bb[1], 2)]


d = json.loads((WF / f'wfx_{NEW + 99}.json').read_text())
for el in G.ELEMENTS:
    page = Image.open(WF / f'wfx_{NEW + 99}_{el}.png').convert('RGB')
    e = d['elements'][el]
    items = [(fr, 0) for frs in e['loop'].values() for fr in frs]
    items += [(fr, int(fi)) for fi, by in e.get('smear', {}).items() for fr in by.values() if fr]
    ims = []
    for fr, fi in items:
        x, y, w, h = fr['rect']
        cell = page.crop((x, y, x + w, y + h))
        if str(fi) in SMEAR:
            cell, fr['origin'] = remake(cell, fr['origin'], fi)
        ims.append(cell)
    width = max(page.width, max(im.width for im in ims) + 2)
    pos, h = G.pack([im.size for im in ims], width)
    out = Image.new('RGB', (width, h))
    for (fr, _), im, p in zip(items, ims, pos):
        out.paste(im, p)
        fr['rect'] = [p[0], p[1], im.width, im.height]
    out.save(WF / f'wfx_{NEW + 99}_{el}.png')
    print(el, out.size, len(items))
(WF / f'wfx_{NEW + 99}.json').write_text(json.dumps(d, ensure_ascii=False))
