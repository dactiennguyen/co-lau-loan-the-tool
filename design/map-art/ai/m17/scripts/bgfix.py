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
    if d == 'bgnear': im = key(im, edges_only=True)   # hoa đào hồng gần magenta: chỉ khử viền sát nền
    out = seamless(im, W, H, 160); out.save(f'{d}/fixed.png')
    t = Image.new('RGBA', (W * 2, H), (150, 190, 230, 255)); t.alpha_composite(out, (0, 0)); t.alpha_composite(out, (W, 0))
    t.resize((W, H // 2)).save(f'{d}/tile2.png')
m = Image.linear_gradient('L').rotate(90, expand=True); print('grad left px', m.getpixel((0, 128)), 'right', m.getpixel((255, 128)))

# M17: dải trời xanh nhạt trên cùng của lớp gần cắt thẳng ngang trên nền trời tím hồng: 160 px đầu pha dần sang màu đáy
# lớp xa (vẫn đặc: lớp xa không phủ tới đây, làm trong suốt thì lộ nền đen của camera).
F = 160
im = Image.open('bgnear/fixed.png').convert('RGBA'); px = im.load(); W, H = im.size
far = Image.open('bgfar/fixed.png').convert('RGBA')
fp = far.load(); n = 0; acc = [0, 0, 0]
for y in range(far.height - 30, far.height):
    for x in range(far.width):
        c = fp[x, y]; acc[0] += c[0]; acc[1] += c[1]; acc[2] += c[2]; n += 1
fc = [v // n for v in acc]
y0 = next(y for y in range(H) if px[W // 2, y][3] > 200)
for y in range(y0, min(H, y0 + F)):
    k = (y - y0) / F; k = k * k * (3 - 2 * k)
    for x in range(W):
        r, g, b, a = px[x, y]
        px[x, y] = (int(fc[0] + (r - fc[0]) * k), int(fc[1] + (g - fc[1]) * k), int(fc[2] + (b - fc[2]) * k), a)
im.save('bgnear/fixed.png')
t2 = Image.new('RGBA', (W * 2, H), (0, 0, 0, 255))
for x in (0, W): t2.alpha_composite(far, (x, 0)); t2.alpha_composite(im, (x, 0))
t2.resize((W, H // 2)).save('bgnear/tile2.png')
print('lớp gần pha màu lớp xa từ hàng', y0, 'màu', fc)
