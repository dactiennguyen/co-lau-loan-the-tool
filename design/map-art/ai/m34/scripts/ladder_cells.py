"""M34 (chép từ M33): thang tre (Codex vẽ một cây thang dài) -> ô thang 33–37 của sheet đất (luật layout_ts3).
python3 ladder_cells.py <ladder/out.png> <terrain.png (sửa tại chỗ)>
Đo chu kỳ bậc thang P (ảnh gốc), thu ảnh sao cho 3 bậc = 96 px, cắt một đoạn đúng 3P ở giữa thang -> đoạn lặp liền.
33 = ô mặt 6 + đầu thang (đỉnh cột ở y≈4, pha bậc khớp đoạn lặp ở đáy ô); 34 = ô thân 19 + đoạn; 35 = ô đáy 28 + đoạn;
36, 37 = đoạn (37 chân thang chạm mặt đất bên dưới ở mép ô).
Khung bao của thang tre Codex gồm cả đuôi dải vải đỏ bên phải, canh giữa theo khung thì mất cột trái: canh giữa theo hai cột
(rails), bỏ phần ngoài cột phải (đuôi vải; nút buộc trên cột vẫn giữ). Tre xanh chanh (độ rực 0,88) như nhựa: bamboo() kéo về
tre khô vàng rêu."""
import sys

sys.path.insert(0, str(__import__('pathlib').Path(__file__).resolve().parents[3]))
from PIL import Image

from postfix import defringe, key, soft_lines

CELL = 96


def rows_profile(im):
    """Số pixel đặc mỗi hàng ở dải giữa hai cột thang (chỉ bậc thang mới phủ dải này)."""
    a = im.split()[3].load()
    W, H = im.size
    xs = range(int(W * 0.35), int(W * 0.65))
    return [sum(1 for x in xs if a[x, y] > 128) / len(xs) for y in range(H)]


def rungs(prof):
    """Tâm các bậc (đoạn hàng mà dải giữa phủ > 60%)."""
    out, y = [], 0
    while y < len(prof):
        if prof[y] > 0.6:
            y0 = y
            while y < len(prof) and prof[y] > 0.6:
                y += 1
            out.append((y0 + y - 1) / 2)
        y += 1
    return out


def bamboo(im):
    """Xanh lá (sắc 55–150°) -> tre khô: sắc kéo về 62°, độ rực ≤ 0,55, sáng ≤ 0,77; nét tối giữ (đường cong theo độ sáng)."""
    import colorsys
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            d = h * 360
            if 55 <= d <= 150 and s > 0.2:
                k = min(1, (d - 55) / 8, (150 - d) / 8)
                nh = d + (62 - d) * 0.75 * k
                ns = s + (min(s, 0.30 + 0.25 * s) - s) * k
                nv = v + (min(v, 0.82) * 0.94 - v) * k
                px[x, y] = tuple(int(c * 255 + .5) for c in colorsys.hsv_to_rgb(nh / 360, ns, nv)) + (a,)
    return im


def rails(im):
    """(trái, phải) của hai cột thang: các cột pixel đặc trên 80 % chiều cao."""
    a = im.split()[3].load()
    xs = [x for x in range(im.width) if sum(1 for y in range(im.height) if a[x, y] > 128) > 0.8 * im.height]
    return xs[0], xs[-1]


def cells(src):
    im = key(Image.open(src))
    im = im.crop(im.getbbox())
    cs = rungs(rows_profile(im))
    gaps = [b - a for a, b in zip(cs, cs[1:])]
    P = sorted(gaps)[len(gaps) // 2]
    s = CELL / (3 * P)
    top = 0                                   # đỉnh cột (bbox đã cắt sát)
    w33 = top - 4 / s                         # cửa sổ ô 33: đỉnh cột ở 4 px trong ô
    m = round((cs[len(cs) // 2] - w33) / P)   # đoạn lặp: giữa thang, cùng pha với đáy ô 33 (cách w33 đúng m chu kỳ)
    seg_y = w33 + m * P
    small = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    small = bamboo(defringe(soft_lines(small)))
    L, R = rails(small)
    x0 = (L + R + 1) // 2 - CELL // 2
    for y in range(small.height):              # đuôi vải ngoài cột phải
        for x in range(R + 3, small.width):
            small.putpixel((x, y), (0, 0, 0, 0))

    def window(y):
        y = round(y * s)
        c = Image.new('RGBA', (CELL, CELL))
        c.alpha_composite(small.crop((x0, max(0, y), x0 + CELL, y + CELL)), (0, max(0, -y)))
        return c
    print('chu kỳ bậc', round(P, 1), 'px gốc, tỉ lệ', round(s, 3), 'cột thang', L - x0, '–', R - x0, 'px trong ô, đỉnh trong ô 33 ở',
          round((top - w33) * s), 'px')
    return window(w33), window(seg_y)


def main(src, sheet_path):
    sheet = Image.open(sheet_path).convert('RGBA')
    get = lambda n: sheet.crop((((n - 1) % 8) * CELL, ((n - 1) // 8) * CELL, ((n - 1) % 8 + 1) * CELL,
                                ((n - 1) // 8 + 1) * CELL))
    head, seg = cells(src)
    out = {33: get(6), 34: get(19), 35: get(28), 36: Image.new('RGBA', (CELL, CELL)), 37: Image.new('RGBA', (CELL, CELL))}
    for n, base in out.items():
        base.alpha_composite(head if n == 33 else seg)
        sheet.paste(base, (((n - 1) % 8) * CELL, ((n - 1) // 8) * CELL))
    sheet.save(sheet_path)
    print('thang 33–37 ->', sheet_path)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
