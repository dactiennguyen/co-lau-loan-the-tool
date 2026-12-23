"""M17 Mẫu Sơn: hậu kỳ mọi vật Codex vẽ (như M16): tách nền, cắt sát, thu về cỡ game, `tone` về ảnh gốc làm mẫu,
`soft_lines` cho nhà, khử viền, đặt vào khung bội số 96 px (đáy sát đáy khung)."""
import sys, os; sys.path.insert(0, '.')
from fix import key, defringe, stats, tone, soft_lines
from PIL import Image
CELL = 96
# tên: (thư mục, ảnh mẫu gốc, ('w'|'h', cỡ px), khớp màu?)
JOBS = {
    'gate': ('gate', 'gate/ref.png', ('w', 720), True),
    'den': ('den', 'den/ref.png', ('w', 528), True),
    'dao': ('dao', 'dao/ref.png', ('w', 624), True),
    'hut': ('hut', 'hut/ref.png', ('w', 384), True),
    'san': ('san', 'san/ref.png', ('w', 528), True),
    'blossom': ('blossom', 'tree_c.png', ('h', 330), False),
    'fir': ('fir', 'tree_c.png', ('h', 380), True),
    'hawthorn': ('hawthorn', 'tree_c.png', ('h', 300), True),
    'maple': ('maple', 'tree_c.png', ('h', 320), True),
    'lamp': ('lamp', 'lamp/ref.png', ('h', 340), False),
    'fern': ('fern', 'fern/ref.png', ('h', 94), True),
    'rocks': ('rocks', 'fern/ref.png', ('h', 94), True),
}
HOUSES = ('gate', 'den', 'dao', 'hut', 'san')
PURPLE = ('fern',)                                  # hoa tím gần màu nền magenta: chỉ khử viền sát nền
def process(name):
    d, ref, (ax, size), do_match = JOBS[name]
    purple = name in PURPLE
    im = key(Image.open(f'{d}/out.png'), edges_only=purple); im = im.crop(im.getbbox())
    sc = size / (im.width if ax == 'w' else im.height)
    im = im.resize((round(im.width * sc), round(im.height * sc)), Image.LANCZOS)
    if do_match: im = tone(im, Image.open(ref).convert("RGBA"))
    if name in HOUSES: im = soft_lines(im)
    im = defringe(im, purple=purple)
    W = -(-im.width // CELL) * CELL; H = -(-im.height // CELL) * CELL
    c = Image.new('RGBA', (W, H)); c.alpha_composite(im, ((W - im.width) // 2, H - im.height))
    os.makedirs('objs', exist_ok=True); c.save(f'objs/{name}.png')
    print(name, im.size, '->', (W // CELL, H // CELL), stats(im))
if __name__ == '__main__':
    for n in (sys.argv[1:] or JOBS):
        if os.path.exists(JOBS[n][0] + '/out.png'): process(n)
        else: print('chưa có', n)
