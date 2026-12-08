"""M17 Mẫu Sơn: thang gỗ người Dao (Codex vẽ một cây thang dài) -> ô thang 33–37 của sheet đất (luật layout_ts3).
python3 ladder_cells.py <ladder/out.png> <terrain.png (sửa tại chỗ)>
Đo chu kỳ bậc thang P (ảnh gốc), thu ảnh sao cho 3 bậc = 96 px, cắt một đoạn đúng 3P ở giữa thang -> đoạn lặp liền.
33 = ô mặt 6 + đầu thang (đỉnh cột ở y≈4, pha bậc khớp đoạn lặp ở đáy ô); 34 = ô thân 19 + đoạn; 35 = ô đáy 28 + đoạn;
36, 37 = đoạn (37 chân thang chạm mặt đất bên dưới ở mép ô)."""
import sys

sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/map-art')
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
    small = defringe(soft_lines(small))
    x0 = (small.width - CELL) // 2

    def window(y):
        y = round(y * s)
        c = Image.new('RGBA', (CELL, CELL))
        c.alpha_composite(small.crop((x0, max(0, y), x0 + CELL, y + CELL)), (0, max(0, -y)))
        return c
    print('chu kỳ bậc', round(P, 1), 'px gốc, tỉ lệ', round(s, 3), 'thang rộng', small.width, 'px, đỉnh trong ô 33 ở',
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
