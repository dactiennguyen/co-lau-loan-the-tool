"""Hậu kỳ mọi vật Codex vẽ: tách nền, cắt sát, thu về cỡ game, khớp màu với ảnh gốc làm mẫu, nét màu, khử viền,
đặt vào khung bội số 96 px (đáy sát đáy khung)."""
import sys, os; sys.path.insert(0, '.')
from fix import key, defringe, stats, tone, soft_lines
from PIL import Image
CELL = 96
# tên: (thư mục, ảnh mẫu gốc, ('w'|'h', cỡ px), khớp màu?)
JOBS = {
    'gate': ('r_h_gate', 'h_gate/ref.png', ('w', 768), True),
    'hall': ('r_h_hall', 'temple.png', ('w', 576), True),
    'library': ('r_h_lib', 'h_lib/ref.png', ('h', 560), True),
    'moon': ('r_h_moon', 'h_moon/ref.png', ('w', 864), True),
    'tower': ('r_house', 'temple.png', ('w', 504), True),
    'pine': ('tree', 'tree_c.png', ('h', 384), True),
    'peach': ('t_peach', 't_peach/ref.png', ('h', 400), False),
    'grass': ('r_grass', 'p_grass/ref.png', ('w', 340), True),
    'lamp': ('p_lamp', 'p_lamp/ref.png', ('h', 372), False),
    'round': ('t_round', 'tree_c.png', ('h', 280), True),
    'plum': ('t_plum', 'tree_c.png', ('h', 330), True),
    'bush': ('bush', 'p_grass/ref.png', ('w', 384), True),
}
HOUSES = ('gate', 'hall', 'library', 'moon', 'tower')
def process(name):
    d, ref, (ax, size), do_match = JOBS[name]
    purple = name == 'grass'                      # hoa tím gần màu nền magenta: chỉ khử viền sát nền
    im = key(Image.open(f'{d}/out.png'), edges_only=purple); im = im.crop(im.getbbox())
    sc = size / (im.width if ax == 'w' else im.height)
    im = im.resize((round(im.width * sc), round(im.height * sc)), Image.LANCZOS)
    # bản vector sạch: không khớp histogram, không tô lại nét (cả hai làm vỡ mảng phẳng thành hạt)
    if do_match: im = tone(im, Image.open(ref).convert("RGBA"))
    if name in HOUSES: im = soft_lines(im)          # nét nâu ấm, không tối hơn V≈0.30 như gốc
    im = defringe(im, purple=purple)
    W = -(-im.width // CELL) * CELL; H = -(-im.height // CELL) * CELL
    c = Image.new('RGBA', (W, H)); c.alpha_composite(im, ((W - im.width) // 2, H - im.height))
    os.makedirs('objs', exist_ok=True); c.save(f'objs/{name}.png')
    print(name, im.size, '->', (W // CELL, H // CELL), stats(im))
if __name__ == '__main__':
    for n in (sys.argv[1:] or JOBS):
        if os.path.exists(JOBS[n][0] + '/out.png'): process(n)
        else: print('chưa có', n)
