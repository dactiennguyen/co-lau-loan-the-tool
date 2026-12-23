"""M17 Mẫu Sơn (bản 2, đất nâu đỏ + cỏ tranh): hậu kỳ nhà, cổng, cây, bụi Codex vẽ. Chạy trong thư mục các job Codex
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
    'villa': ('h1', ('w', 560)),        # biệt thự Pháp đổ nát, 6×5
    'dao': ('h2', ('w', 840)),          # nhà gỗ người Dao Đỏ, 9×4
    'market': ('h3', ('w', 740)),       # chợ phiên, 8×4
    'den': ('den', ('w', 660)),         # Đền Mẫu, 7×4
    'gate': ('gate', ('w', 560)),       # cổng MẪU SƠN trên đỉnh, 6×5
    'pine': ('pine', ('h', 380)),
    'anise': ('anise', ('h', 340)),
    'peach': ('peach', ('h', 280)),
    'cogon': ('cogon', ('h', 92)),
    'rocks': ('rocks', ('h', 80)),
}
HOUSES = ('villa', 'dao', 'market', 'den', 'gate')
S_MAX = 0.45                            # S trung vị game gốc 0.15–0.64, nhà gốc M14 0.37: vượt S_MAX thì kéo về


def process(name):
    d, (ax, size) = JOBS[name]
    im = key(Image.open(f'{d}/out.png'))
    im = im.crop(im.getbbox())
    sc = size / (im.width if ax == 'w' else im.height)
    im = im.resize((round(im.width * sc), round(im.height * sc)), Image.LANCZOS)
    before = stats(im)
    if before['S_med'] > S_MAX:
        im = tone_to(im, S_MAX / before['S_med'])
    if name in HOUSES:
        im = soft_lines(im)
    im = defringe(im)
    W = -(-im.width // CELL) * CELL
    H = -(-im.height // CELL) * CELL
    c = Image.new('RGBA', (W, H))
    c.alpha_composite(im, ((W - im.width) // 2, H - im.height))
    os.makedirs('objs', exist_ok=True)
    c.save(f'objs/{name}.png')
    print(name, im.size, '->', (W // CELL, H // CELL), 'trước', before, 'sau', stats(im))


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
