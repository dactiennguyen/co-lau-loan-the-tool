"""M33 Vạn Độc Trạch (chép từ M31): hai lớp nền Codex vẽ -> nền lặp ngang đúng cỡ (như M17 bgfix.py). Chạy trong thư mục làm việc có
bgfar/out.png, bgnear/out.png. Lớp gần: tách magenta chỉ ở mép (edges_only), 160 px trên cùng pha dần sang màu đáy lớp
xa (vẫn đặc: lớp xa không phủ tới đó, trong suốt thì lộ dải đen của camera). Ra bgfar/fixed.png, bgnear/fixed.png.
python3 bgfix.py"""
import sys

sys.path.insert(0, str(__import__('pathlib').Path(__file__).resolve().parents[3]))
from PIL import Image

from postfix import key


def seamless(src, W, H, k):
    im = src.resize((W + k, H), Image.LANCZOS)
    out = im.crop((0, 0, W, H))
    a = im.crop((W, 0, W + k, H))
    b = out.crop((0, 0, k, H))
    m = Image.linear_gradient('L').rotate(90, expand=True).resize((k, H))
    out.paste(Image.composite(b, a, m), (0, 0))
    return out


def main():
    far = seamless(Image.open('bgfar/out.png').convert('RGBA'), 960, 600, 160)
    far.save('bgfar/fixed.png')
    near = seamless(key(Image.open('bgnear/out.png'), edges_only=True), 960, 984, 160)
    # phần magenta trên cùng: Codex vẽ ranh không thẳng; cắt thẳng ở hàng đầu tiên mà cả hàng đặc
    px = near.load()
    W, H = near.size
    y0 = next(y for y in range(H) if all(px[x, y][3] > 200 for x in range(0, W, 4)))
    for y in range(y0):
        for x in range(W):
            px[x, y] = (0, 0, 0, 0)
    fp = far.load()
    acc, n = [0, 0, 0], 0
    for y in range(far.height - 30, far.height):
        for x in range(far.width):
            c = fp[x, y]
            acc = [acc[i] + c[i] for i in range(3)]
            n += 1
    fc = [v // n for v in acc]
    F = 160
    for y in range(y0, min(H, y0 + F)):
        k = (y - y0) / F
        k = k * k * (3 - 2 * k)
        for x in range(W):
            r, g, b, a = px[x, y]
            px[x, y] = (int(fc[0] + (r - fc[0]) * k), int(fc[1] + (g - fc[1]) * k), int(fc[2] + (b - fc[2]) * k), 255)
    near.save('bgnear/fixed.png')
    t = Image.new('RGBA', (W * 2, H), (0, 0, 0, 255))
    for x in (0, W):
        t.alpha_composite(far, (x, 0))
        t.alpha_composite(near, (x, 0))
    t.resize((W, H // 2)).save('bgnear/tile2.png')
    print('lớp gần đặc từ hàng', y0, '| màu đáy lớp xa', fc)


if __name__ == '__main__':
    main()
