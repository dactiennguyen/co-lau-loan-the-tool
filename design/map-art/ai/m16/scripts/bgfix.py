import sys; sys.path.insert(0,'.')
from fix import key
from PIL import Image
def seamless(src, W, H, k):
    im = src.resize((W + k, H), Image.LANCZOS)
    out = im.crop((0, 0, W, H))
    a = im.crop((W, 0, W + k, H)); b = out.crop((0, 0, k, H))
    m = Image.linear_gradient('L').rotate(90, expand=True).resize((k, H))   # 0 trái -> 255 phải? kiểm tra
    out.paste(Image.composite(b, a, m), (0, 0))
    return out
for d, W, H in [('bgnear', 960, 984), ('bgfar', 960, 600)]:
    im = Image.open(f'{d}/out.png').convert('RGBA')
    if d == 'bgnear': im = key(im)
    out = seamless(im, W, H, 160); out.save(f'{d}/fixed.png')
    t = Image.new('RGBA', (W * 2, H), (150, 190, 230, 255)); t.alpha_composite(out, (0, 0)); t.alpha_composite(out, (W, 0))
    t.resize((W, H // 2)).save(f'{d}/tile2.png')
m = Image.linear_gradient('L').rotate(90, expand=True); print('grad left px', m.getpixel((0, 128)), 'right', m.getpixel((255, 128)))
