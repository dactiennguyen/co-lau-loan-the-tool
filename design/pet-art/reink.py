"""Vẽ lại viền ngoài ở cỡ cuối (tấm ×2), mảnh 1–2 điểm như Slime 9302 (Kim Thiềm 06/12: viền 3–4 điểm của bản cũ bị chê
dày, mờ). Không làm mờ, không đổi dáng:

1. Viền cũ = dải điểm tối (V < 0,42, màu nâu/đỏ/cam) liền từ nền vào, tối đa 5 điểm, quét 4 hướng.
2. Viền mới = điểm đặc có nền trong tầm 1 điểm (trên, trái) / 2 điểm (dưới, phải): mỏng trên-trái, đậm dưới-phải.
3. Màu viền = H của điểm thân gần nhất (không phải viền), S 1, V = vline (Slime 0,16): vàng ra hổ phách sẫm, dây đỏ ra
   đỏ sẫm, mắt ra tím sẫm như viền xanh két sẫm của Slime.
4. Điểm viền cũ nằm ngoài viền mới (phần dày thừa) lấy màu điểm thân gần nhất. Điểm nửa trong suốt ở mép lấy màu viền.
Mảng nhỏ màu tím (chữ zZ) giữ nguyên.

  /usr/bin/python3 reink.py <png vào> <pet.bytes> <png ra> [vline=0.17] [tl=1] [br=2] [png cũ] [pet.bytes cũ] [gamma=1]

Có png cũ: trước khi vẽ viền, kéo V thân vàng (theo phân vị, khung 0) và S trung vị về tấm cũ, một đường cong cho cả tấm; gamma > 1 đậm thêm phần bóng (Kim Thiềm 1,2: V p50 = cũ)."""
import colorsys
import json
import sys

from PIL import Image

sys.path.insert(0, __import__('os').path.dirname(__file__))
from line_clean import comps, nearest  # noqa: E402


def hsv(c):
    return colorsys.rgb_to_hsv(c[0] / 255, c[1] / 255, c[2] / 255)


def outline_like(c):
    h, s, v = hsv(c)
    return v < 0.42 and (h < 0.14 or h > 0.9)


def reink_frame(f, vline=0.17, tl=1, br=2):
    P = 3
    src = Image.new('RGBA', (f.width + 2 * P, f.height + 2 * P))
    src.paste(f, (P, P))
    W, H = src.size
    px = src.load()
    solid = {(x, y) for y in range(H) for x in range(W) if px[x, y][3] >= 128}
    keep = set()
    for c in comps(solid, W, H):
        purple = sum(1 for q in c if 0.62 < hsv(px[q])[0] < 0.88)
        if len(c) < 30 or purple > len(c) / 2:
            keep |= c
    body = solid - keep
    # 1. viền cũ
    old = set()
    for seqs in ([[(x, y) for x in range(W)] for y in range(H)], [[(x, y) for x in range(W - 1, -1, -1)] for y in range(H)],
                 [[(x, y) for y in range(H)] for x in range(W)], [[(x, y) for y in range(H - 1, -1, -1)] for x in range(W)]):
        for seq in seqs:
            k = 0
            while k < len(seq):
                while k < len(seq) and seq[k] not in body:
                    k += 1
                n = 0
                while k < len(seq) and seq[k] in body and n < 5 and outline_like(px[seq[k]]):
                    old.add(seq[k])
                    k += 1
                    n += 1
                while k < len(seq) and seq[k] in body:
                    k += 1
    # 2. viền mới
    offs = [(dx, dy) for dx in range(-tl, br + 1) for dy in range(-tl, br + 1)
            if (dx / ((tl + 0.5) if dx < 0 else (br + 0.5))) ** 2 + (dy / ((tl + 0.5) if dy < 0 else (br + 0.5))) ** 2 <= 1
            and (dx, dy) != (0, 0)]
    # nền ở phía trên/trái trong tầm tl, phía dưới/phải trong tầm br
    ring = {(x, y) for (x, y) in body if any((x + dx, y + dy) not in solid for dx, dy in offs)}
    inner = body - ring - old
    out = src.copy()
    op = out.load()
    for q in ring:
        n = nearest(q, inner, 6)
        h = hsv(px[n])[0] if n else 0.08
        if n and hsv(px[n])[1] < 0.2:          # quanh trắng (bóng, lòng trắng): hổ phách
            h = 0.08
        r, g, b = colorsys.hsv_to_rgb(h, 1.0, vline)
        op[q] = (round(r * 255), round(g * 255), round(b * 255), 255)
    for q in old - ring:
        n = nearest(q, inner, 6)
        if n:
            op[q] = px[n][:3] + (255,)
    for y in range(H):
        for x in range(W):
            a = px[x, y][3]
            if 0 < a < 128:
                n = nearest((x, y), ring, 2)
                if n:
                    op[x, y] = op[n][:3] + (a,)
    return out.crop((P, P, P + f.width, P + f.height)), len(ring), len(old - ring)


GOLD = (0.04, 0.20)


def gold_px(img):
    """Điểm thân vàng (alpha ≥ 200, H 0,04–0,20, S > 0,25, V > 0,30): [(x, y, h, s, v)]."""
    px = img.load()
    out = []
    for y in range(img.height):
        for x in range(img.width):
            c = px[x, y]
            if c[3] >= 200:
                h, s, v = hsv(c)
                if GOLD[0] <= h <= GOLD[1] and s > 0.25 and v > 0.30:
                    out.append((x, y, h, s, v))
    return out


QS = (0.02, 0.1, 0.25, 0.5, 0.75, 0.9, 0.98)


def lum(c):
    return (0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]) / 255


def curve_from(ref, img):
    """Đường cong độ sáng L (theo phân vị) kéo thân vàng của img về ref (khung cũ). Đo bằng L, không bằng V: vàng sáng
    của Codex có R = 255 nên V phẳng 1,0 (rồi 0,76 sau tone) cả vùng sáng, chỗ sáng tối nằm ở G, B. Đường cong đơn điệu,
    áp bằng nhân đều R, G, B (giữ H, S), nên đậm rồi nhạt như cũ mà không loang."""
    pr, pi = ref.load(), img.load()
    a = sorted(lum(pr[x, y]) for x, y, *_ in gold_px(ref))
    b = sorted(lum(pi[x, y]) for x, y, *_ in gold_px(img))
    q = lambda v, p: v[min(len(v) - 1, int(p * len(v)))]
    return [(q(b, p), q(a, p)) for p in QS], 1.0


GAMMA = [1.0]


def apply_curve(img, pts, smul=1.0):
    px = img.load()
    for x, y, h, s, v in gold_px(img):
        c = px[x, y]
        L = lum(c)
        if L <= pts[0][0]:
            nl = L * pts[0][1] / pts[0][0]
        elif L >= pts[-1][0]:
            nl = pts[-1][1] + (L - pts[-1][0]) * pts[-1][1] / pts[-1][0]
        else:
            for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
                if x0 <= L <= x1:
                    nl = y0 + (L - x0) * (y1 - y0) / max(1e-6, x1 - x0)
                    break
        if nl < pts[-1][1]:                 # GAMMA > 1: bóng đậm hơn, chỗ sáng nhất (≥ phân vị 98 của cũ) giữ nguyên
            nl = pts[-1][1] * (nl / pts[-1][1]) ** GAMMA[0]
        k = nl / max(L, 1e-6)
        px[x, y] = tuple(min(255, round(ch * k)) for ch in c[:3]) + (c[3],)
    return img


def main(png, pet, out, vline=0.17, tl=1, br=2, ref_png=None, ref_pet=None, gamma=1.0):
    GAMMA[0] = float(gamma)
    d = json.load(open(pet))
    im = Image.open(png).convert('RGBA')
    k = im.width // d['size'][0]
    sheet = im.copy()
    curve = None
    if ref_png:
        # một đường cong cho cả tấm, đo trên khung 0 (đứng) của tấm cũ và tấm mới
        dr = json.load(open(ref_pet))
        old0 = Image.open(ref_png).convert('RGBA')
        fo = dr['frames'][0]
        f0 = d['frames'][0]
        curve = curve_from(old0.crop(tuple(v * k for v in (fo['x'], fo['y'], fo['x'] + fo['w'], fo['y'] + fo['h']))),
                           im.crop(tuple(v * k for v in (f0['x'], f0['y'], f0['x'] + f0['w'], f0['y'] + f0['h']))))
        print('đường cong L', [(round(a, 3), round(b, 3)) for a, b in curve[0]])
    for i, f in enumerate(d['frames']):
        box = tuple(v * k for v in (f['x'], f['y'], f['x'] + f['w'], f['y'] + f['h']))
        fr0 = im.crop(box)
        if curve:
            apply_curve(fr0, *curve)
        fr, nr, nt = reink_frame(fr0, float(vline), int(tl), int(br))
        sheet.paste(Image.new('RGBA', fr.size), box[:2])
        sheet.paste(fr, box[:2])
        print(f'khung {i:2}: viền mới {nr} điểm, bỏ viền dày {nt} điểm')
    sheet.save(out)
    print(out)


if __name__ == '__main__':
    main(*sys.argv[1:10])
