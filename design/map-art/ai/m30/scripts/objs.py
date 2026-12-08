"""M30 Tuyết Lĩnh (chép từ M17 objs2.py): hậu kỳ nhà, cổng, cây, bụi Codex vẽ. Chạy trong thư mục các job Codex
(mỗi job một thư mục có out.png). Tách nền magenta, cắt sát, thu về cỡ game, chỉ `tone` khi độ bão hòa vượt khoảng của
game gốc, `soft_lines` cho nhà, khử viền, đặt vào khung bội số 96 px (đáy sát đáy khung) -> objs/<tên>.png.
python3 objs2.py [tên ...]"""
import os
import sys

sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/map-art')
from PIL import Image

from postfix import defringe, key, soft_lines, stats

CELL = 96
# tên: (thư mục job, ('w'|'h', cỡ px))
JOBS = {
    'tram': ('tram', ('w', 560)),       # Trạm Biên, 6 ô
    'tu': ('tu', ('w', 660)),           # Hàn Sơn Tự, 7 ô
    'camp': ('camp', ('w', 560)),       # trại thợ săn, 6 ô
    'cave': ('cave', ('w', 470)),       # Băng Động, 5 ô
    'gate': ('gate', ('w', 570)),       # BĂNG MÔN trên đỉnh, 6 ô
    'rcamp': ('rcamp', ('w', 560)),     # trại luyện binh, 6 ô
    'pine': ('pine', ('h', 380)),
    'plum': ('plum', ('h', 330)),
    'bare': ('bare', ('h', 320)),
    'bush': ('bush', ('h', 92)),
    'ice': ('ice', ('h', 90)),
    'lamp': ('lamp', ('w', 94)),       # đèn lồng thò ra: giữ trong 1 ô
}
HOUSES = ('tram', 'tu', 'camp', 'cave', 'gate', 'rcamp')
S_MAX = 0.55                            # M30 theo art-style 07/12 (rực hơn M17 0.45): vượt S_MAX thì kéo về


def process(name):
    d, (ax, size) = JOBS[name]
    im = key(Image.open(f'{d}/out.png'))
    im = im.crop(im.getbbox())
    im = stroke(im, STROKE)
    sc = size / (im.width if ax == 'w' else im.height)
    im = im.resize((round(im.width * sc), round(im.height * sc)), Image.LANCZOS)
    before = stats(im)
    if before['S_med'] > S_MAX:
        im = tone_to(im, S_MAX / before['S_med'])
    # M30: không soft_lines. Nét Codex ở đây không đen (dark V 0.22–0.54, M16 là 0.13–0.19); soft_lines kéo nét xanh than
    # trên tuyết về xám nâu nên viền tuyết thành nét đứt lốm đốm (nhìn AI). Nhà vẫn theo house_rules trong prompt.
    im = defringe_pink(im)
    W = -(-im.width // CELL) * CELL
    H = -(-im.height // CELL) * CELL
    c = Image.new('RGBA', (W, H))
    c.alpha_composite(im, ((W - im.width) // 2, H - im.height))
    os.makedirs('objs', exist_ok=True)
    c.save(f'objs/{name}.png')
    print(name, im.size, '->', (W // CELL, H // CELL), 'trước', before, 'sau', stats(im))


def is_pink(c, t):
    """Ám magenta: xanh lá thấp hơn cả đỏ lẫn lam quá t, và lam gần bằng đỏ (đỏ thẫm của hoa mai, đèn lồng có lam thấp)."""
    return min(c[0], c[2]) - c[1] > t and c[2] > 0.6 * c[0] and c[0] > 0.45 * c[2]


STROKE = 3      # px ở cỡ Codex (≈ 1,2–1,5 px sau khi thu): viền ngoài liền


def stroke(im, w):
    """Viền ngoài liền dày w px (ảnh Codex cỡ gốc, trước khi thu). Nét Codex quanh tuyết chỉ ~2 px, thu 0,4 lần thì đứt
    thành chấm (nhìn AI). Mỗi pixel trong suốt cách bóng ≤ w lấy màu tối nhất (V thấp nhất) trong bán kính 4 của mép đặc:
    chính màu nét Codex đã vẽ (xanh than trên tuyết, nâu trên gỗ). Pixel mép nửa trong suốt hay ám hồng (key để lại) cũng
    bị thay, nên viền không lốm đốm đỏ tím. Vòng ngoài cùng nửa trong suốt để khử răng cưa."""
    import colorsys
    W, H = im.size
    px = im.load()
    from PIL import ImageFilter
    clean = lambda c: c[3] == 255 and not is_pink(c, 10)
    # chỉ mép (trong 3 px của nền trong suốt) mới bị thay: mái đỏ nâu bên trong có thể "ám hồng" theo phép thử mà vẫn đúng màu
    near0 = im.split()[3].point(lambda v: 255 if v == 0 else 0).filter(ImageFilter.MaxFilter(7)).load()
    a = [[clean(px[x, y]) or (px[x, y][3] > 0 and not near0[x, y]) for x in range(W)] for y in range(H)]
    dist = {}
    front = [(x, y) for y in range(H) for x in range(W) if a[y][x]]
    seen = set(front)
    for r in range(1, w + 1):
        nxt = []
        for x, y in front:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
                q = (x + dx, y + dy)
                if 0 <= q[0] < W and 0 <= q[1] < H and q not in seen:
                    seen.add(q)
                    dist[q] = r
                    nxt.append(q)
        front = nxt
    out = im.copy()
    po = out.load()
    for (x, y), r in dist.items():
        best, bv = None, 2.0
        for dy in range(-4, 5):
            for dx in range(-4, 5):
                xx, yy = x + dx, y + dy
                if 0 <= xx < W and 0 <= yy < H and a[yy][xx]:
                    c = px[xx, yy]
                    v = max(c[:3]) / 255
                    if v < bv:
                        bv, best = v, c
        if best:
            po[x, y] = (best[0], best[1], best[2], 255 if r < w else 150)
    return out


def defringe_pink(im, r=3):
    """Như postfix.defringe nhưng chỉ sửa pixel còn ám hồng (magenta lọt vào). defringe gốc thay MỌI pixel mép bằng màu
    trung bình bên trong, nên viền ngoài 1–2 px sau khi thu bị xoá thành màu tuyết (viền đứt)."""
    W, H = im.size
    src = im.copy().load()
    px = im.load()
    pink = lambda c: is_pink(c, 25)
    for y in range(H):
        for x in range(W):
            c = src[x, y]
            if c[3] == 0 or not pink(c):
                continue
            acc, n = [0, 0, 0], 0
            for dy in range(-r, r + 1):
                for dx in range(-r, r + 1):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H:
                        q = src[xx, yy]
                        if q[3] == 255 and not pink(q):
                            acc = [acc[0] + q[0], acc[1] + q[1], acc[2] + q[2]]
                            n += 1
            if n:
                px[x, y] = (acc[0] // n, acc[1] // n, acc[2] // n, c[3])
    return im


def tone_to(im, k):
    """Nhân độ bão hòa với k (một đường cong cho cả ảnh, mảng phẳng vẫn phẳng)."""
    import colorsys
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            rr, gg, bb = colorsys.hsv_to_rgb(h, s * k, v)
            px[x, y] = (int(rr * 255 + .5), int(gg * 255 + .5), int(bb * 255 + .5), a)
    return im


if __name__ == '__main__':
    for n in (sys.argv[1:] or JOBS):
        if os.path.exists(JOBS[n][0] + '/out.png'):
            process(n)
        else:
            print('chưa có', n)
