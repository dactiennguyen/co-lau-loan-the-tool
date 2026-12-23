"""Làm nét lại một tấm thú đã xong, giữ nguyên màu và chi tiết bên trong (Kim Thiềm 06/12, người dùng: "chỉ làm nét lại",
"nhiều gợn", "mờ"). Từng khung, ở cỡ tấm (×2), không vẽ lại:

1. Dáng: mảng lớn (≥ 250 điểm; chữ zZ, ruồi, xu bay giữ nguyên) phóng ×4, làm mờ Gauss sigma, cắt ở 50 %, thu về ×1 bằng
   BOX -> mép trơn không bướu, khử răng cưa một điểm như Slime.
2. Viền: điểm trong dáng mới cách nền ≤ 2 điểm (phía trên-trái) / ≤ 3 điểm (dưới-phải), như bề dày viền bản cũ (ink_stats
   2/3); màu = màu điểm viền cũ gần nhất (dải viền cũ = điểm sát nền cùng bề dày đó), nên nâu sẫm vẫn nâu sẫm, bong bóng vẫn
   sáng; điểm nửa trong suốt ngoài mép cũng lấy màu đó.
3. Trong: giữ đúng điểm cũ; chỗ trước là viền hoặc nền mà nay vào trong (khấc được lấp) lấy màu điểm trong cũ gần nhất.
4. Hạt: điểm trong lệch sáng/tối > speck mức so với trung vị 3×3 và gần như không có điểm giống nó quanh (≤ 1) -> trung vị.

  /usr/bin/python3 line_clean.py <png vào> <pet.bytes> <png ra> [sigma=1.2] [speck=48]"""
import colorsys
import json
import sys

from PIL import Image, ImageFilter

TL, BR = 2, 3          # bề dày viền trên-trái / dưới-phải (điểm tấm ×2)
BIG = 250


def comps(mask, W, H):
    """Mảng liền 8 hướng của tập điểm: [(set điểm)]."""
    seen, out = set(), []
    for p in mask:
        if p in seen:
            continue
        st, cur = [p], set([p])
        seen.add(p)
        while st:
            x, y = st.pop()
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    q = (x + dx, y + dy)
                    if q in mask and q not in seen:
                        seen.add(q)
                        cur.add(q)
                        st.append(q)
        out.append(cur)
    return out


OFFS = [(dx, dy) for dx in range(-TL, BR + 1) for dy in range(-TL, BR + 1)
        if (dx / ((TL + 0.5) if dx < 0 else (BR + 0.5))) ** 2 + (dy / ((TL + 0.5) if dy < 0 else (BR + 0.5))) ** 2 <= 1
        and (dx, dy) != (0, 0)]


def band(solid, W, H):
    """Điểm của solid có nền trong tầm OFFS (dải viền)."""
    return {(x, y) for (x, y) in solid if any((x + dx, y + dy) not in solid for dx, dy in OFFS)}


def nearest(p, pool, maxr=8):
    x, y = p
    for r in range(1, maxr + 1):
        best = None
        for dx in range(-r, r + 1):
            for dy in range(-r, r + 1):
                if max(abs(dx), abs(dy)) != r:
                    continue
                q = (x + dx, y + dy)
                if q in pool:
                    d = dx * dx + dy * dy
                    if best is None or d < best[0]:
                        best = (d, q)
        if best:
            return best[1]
    return None


def ink_at(q, px, old_band, r=3):
    """Màu viền ở q: trung vị (theo V) các điểm viền cũ tối (V < 0,3) trong bán kính r, nên viền đều một màu sẫm thay vì
    lấy cả dải chuyển sáng của viền cũ; không có điểm tối (bong bóng, chữ) thì lấy điểm viền cũ gần nhất."""
    x, y = q
    dark = []
    for dx in range(-r, r + 1):
        for dy in range(-r, r + 1):
            n = (x + dx, y + dy)
            if n in old_band:
                c = px[n]
                if colorsys.rgb_to_hsv(c[0] / 255, c[1] / 255, c[2] / 255)[2] < 0.3:
                    dark.append(c)
    if dark:
        dark.sort(key=lambda c: max(c[:3]))
        return dark[len(dark) // 2]
    n = nearest(q, old_band)
    return px[n] if n else None


def lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def clean_frame(f, sigma=1.2, speck=48):
    W, H = f.size
    P = 6                                   # lề để làm mờ không chạm mép khung
    src = Image.new('RGBA', (W + 2 * P, H + 2 * P))
    src.paste(f, (P, P))
    W2, H2 = src.size
    px = src.load()
    solid = {(x, y) for y in range(H2) for x in range(W2) if px[x, y][3] >= 128}
    big = set()
    for c in comps(solid, W2, H2):
        if len(c) >= BIG:
            big |= c
    # 1. dáng mới
    m = Image.new('L', (W2, H2), 0)
    mp = m.load()
    for q in big:
        mp[q] = 255
    hi = m.resize((W2 * 4, H2 * 4), Image.NEAREST).filter(ImageFilter.GaussianBlur(sigma * 4))
    hi = hi.point(lambda v: 255 if v >= 128 else 0)
    alpha = hi.resize((W2, H2), Image.BOX)
    ap = alpha.load()
    nsolid = {(x, y) for y in range(H2) for x in range(W2) if ap[x, y] >= 128}
    old_band = band(big, W2, H2)
    old_in = big - old_band
    new_band = band(nsolid, W2, H2)
    near = Image.new('L', (W2, H2), 0)
    npx = near.load()
    for q in big:
        npx[q] = 255
    near = near.filter(ImageFilter.MaxFilter(5)).load()
    out = Image.new('RGBA', (W2, H2))
    op = out.load()
    # ngoài quanh mảng lớn (cách > 2 điểm) giữ đúng điểm cũ: chữ zZ, ruồi, xu bay, điểm mờ của chúng
    for y in range(H2):
        for x in range(W2):
            if not near[x, y]:
                op[x, y] = px[x, y]
    changed = 0
    for y in range(H2):
        for x in range(W2):
            a = ap[x, y]
            if not a:
                continue
            q = (x, y)
            if q in nsolid and q not in new_band and q in old_in:
                op[q] = px[q]
                continue
            if q in new_band or q not in nsolid:
                c = ink_at(q, px, old_band)
            else:
                n = nearest(q, old_in) or nearest(q, big)
                c = px[n] if n else None
            if c is None:
                continue
            op[q] = (c[0], c[1], c[2], 255 if q in nsolid else a)
            if q not in big or px[q][:3] != c[:3]:
                changed += 1
    # 4. hạt
    specks = 0
    inner = [q for q in nsolid if q not in new_band]
    inset = set(inner)
    snap = out.copy().load()
    for (x, y) in inner:
        c = snap[x, y]
        nb = [snap[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (dx or dy) and (x + dx, y + dy) in inset]
        if len(nb) < 6:
            continue
        ls = sorted(lum(v) for v in nb)
        med = ls[len(ls) // 2]
        if abs(lum(c) - med) > speck and sum(1 for v in nb if abs(lum(v) - lum(c)) < speck / 2) <= 1:
            mc = tuple(sorted(v[i] for v in nb)[len(nb) // 2] for i in range(3))
            op[x, y] = (*mc, 255)
            specks += 1
    # bong bóng mũi (xanh nhạt, dán từ Slime) giữ nguyên cả vùng quanh nó (nới 2 điểm): làm trơn dáng ở đó cắt bóng
    bub = Image.new('L', (W2, H2), 0)
    bp = bub.load()
    for q in solid:
        c = px[q]
        h, s_, v = colorsys.rgb_to_hsv(c[0] / 255, c[1] / 255, c[2] / 255)
        if 0.42 <= h <= 0.62 and v > 0.55:
            bp[q] = 255
    bub = bub.filter(ImageFilter.MaxFilter(5)).load()
    for y in range(H2):
        for x in range(W2):
            if bub[x, y]:
                op[x, y] = px[x, y]
    # mảng nhỏ sát mảng lớn (bong bóng nhỏ, xu bay chạm đầu) giữ nguyên
    for q in solid - big:
        if op[q][3] == 0:
            op[q] = px[q]
    res = out.crop((P, P, P + W, P + H))
    lost = sum(1 for y in range(H2) for x in range(W2)
               if op[x, y][3] and not (P <= x < P + W and P <= y < P + H))
    return res, dict(changed=changed, specks=specks, lost=lost)


def main(png, pet, out, sigma=1.2, speck=48):
    d = json.load(open(pet))
    im = Image.open(png).convert('RGBA')
    k = im.width // d['size'][0]
    sheet = Image.new('RGBA', im.size)
    sheet.paste(im)
    for i, f in enumerate(d['frames']):
        box = tuple(v * k for v in (f['x'], f['y'], f['x'] + f['w'], f['y'] + f['h']))
        fr, st = clean_frame(im.crop(box), float(sigma), float(speck))
        sheet.paste(Image.new('RGBA', fr.size), box[:2])
        sheet.paste(fr, box[:2])
        print(f'khung {i:2}: đổi {st["changed"]:4} điểm viền/khấc, {st["specks"]:3} hạt, tràn khung {st["lost"]}')
    sheet.save(out)
    print(out)


if __name__ == '__main__':
    main(*sys.argv[1:6])
