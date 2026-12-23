"""Ý tưởng cánh mới theo nét các cánh đang chạy trong game (Tiên, Quỷ gốc + Phượng Hoàng, Thanh Long vẽ theo nét gốc), giữ cỡ cũ.

/usr/bin/python3 idea.py in            -> style_in.png: khung 0 (dang thấp) của 4 cánh trong game ×SC trên magenta, chỗ trống dưới
   codex (gpt-6.3-astra) sửa style_in.png theo c<N>.txt -> w<N>.png
/usr/bin/python3 idea.py board N...    -> cắt cánh ở chỗ trống, đặt vào khung 0/1 của Cánh Tiên (đúng hộp hình cũ, không to hơn),
                                         ghép lên nhân vật đứng như trong game -> board.png (cỡ game và ×1,5)
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
WA = HERE.parents[2]                      # design/wing-art
sys.path.insert(0, str(WA))
import wing_art as W  # noqa: E402

REFS = (130000, 130100, 130200, 130300, 130400)
SC = 2.5
CW, CH, TOP = 380, 380, 20                # ô mỗi cánh mẫu; chỗ trống bên dưới cùng cỡ
CANVAS = (len(REFS) * CW, 2 * CH + 2 * TOP)
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 14)


def cmd_in():
    g = Image.new('RGBA', CANVAS, (255, 0, 255, 255))
    for i, n in enumerate(REFS):
        im, fx = W.load(n)
        f = W.frame(im, fx, 0)
        f = f.resize((round(f.width * SC), round(f.height * SC)), Image.LANCZOS)
        g.alpha_composite(f, (i * CW + (CW - f.width) // 2, TOP + (CH - f.height) // 2))
    g.convert('RGB').save(HERE / 'style_in.png')
    print(HERE / 'style_in.png', g.size)


def new_wing(n):
    """Cánh mới ở nửa dưới w<n>.png, bỏ magenta, cắt sát."""
    out = Image.open(HERE / f'w{n}.png').convert('RGBA')
    sx, sy = out.width / CANVAS[0], out.height / CANVAS[1]
    part = out.crop((0, round((TOP + CH) * sy), out.width, out.height))
    keyed = W.P.key(part)
    W.main_part(keyed, min_px=200)
    return keyed.crop(keyed.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox())


def wing_sheet(n):
    """Tấm Cánh Tiên, khung 0..3 thay bằng cánh mới đặt đúng hộp hình của Tiên khung 0 (không to hơn), 1 và 3 = lật."""
    im, fx = W.load(130000)
    im = im.copy()
    f0 = W.frame(im, fx, 0)
    box = f0.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox()
    bw, bh = box[2] - box[0], box[3] - box[1]
    nw = new_wing(n)
    s = min(bw / nw.width, bh / nw.height)
    nw = nw.resize((round(nw.width * s), round(nw.height * s)), Image.LANCZOS)
    for fi in range(4):
        x, y, w, h = fx['frames'][fi]
        cell = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        src = nw if fi % 2 == 0 else nw.transpose(Image.FLIP_LEFT_RIGHT)
        bx = box[0] + (bw - src.width) // 2 if fi % 2 == 0 else (w - box[2]) + (bw - src.width) // 2
        cell.alpha_composite(src, (max(0, min(w - src.width, bx)), max(0, min(h - src.height, box[1] + (bh - src.height)))))
        im.paste(cell, (x, y))
    return im, fx


def stand(layers, wing, flip=False):
    c = W.composite(layers, wing, 0, 0, 0, flip)
    return c.crop((0, 0, c.width, c.height - 40))


def silhouette(img, size=(64, 64)):
    a = img.getchannel('A').point(lambda v: 255 if v > 100 else 0)
    a = a.crop(a.getbbox()).resize(size, Image.BILINEAR).point(lambda v: 1 if v > 127 else 0)
    return list(a.getdata())


def iou(p, q):
    inter = sum(1 for x, y in zip(p, q) if x and y)
    return inter / max(1, sum(1 for x, y in zip(p, q) if x or y))


def cmd_board(ns, names):
    layers = W.hero_layers()
    rows = [('Tien (game)', W.load(130000)), ('Quy (game)', W.load(130100)), ('Phuong (game)', W.load(130200)),
            ('Thanh Long (game)', W.load(130300)), ('Tinh Ha (game)', W.load(130400))]
    rows += [(names.get(n, str(n)), wing_sheet(n)) for n in ns if (HERE / f'w{n}.png').exists()]
    olds = {lab: silhouette(W.frame(*wg, 0)) for lab, wg in rows[:5]}
    for n in ns:
        if (HERE / f'w{n}.png').exists():
            sv = silhouette(new_wing(n))
            print(names.get(n, n), ' '.join(f"{k} {iou(sv, v):.2f}" for k, v in olds.items()))
    cells = []
    for label, wing in rows:
        a = stand(layers, wing)
        game = a.resize((a.width // 2, a.height // 2), Image.LANCZOS)          # cỡ trong game (tấm ×2 vẽ ở 0,5)
        big = a.resize((round(a.width * 1.5), round(a.height * 1.5)), Image.LANCZOS)
        cells.append((label, game, big))
    per = 5
    gw = max(c[2].width + c[1].width * 2 + 30 for c in cells)
    gh = max(c[2].height for c in cells) + 30
    cols = per
    nrows = (len(cells) + cols - 1) // cols
    board = Image.new('RGBA', (cols * gw, nrows * gh), (205, 214, 196, 255))
    d = ImageDraw.Draw(board)
    for i, (label, game, big) in enumerate(cells):
        x, y = (i % cols) * gw, (i // cols) * gh
        d.text((x + 6, y + 4), label, fill=(20, 20, 20, 255), font=FONT)
        board.alpha_composite(big, (x + 4, y + 26))
        g2 = game.resize((game.width * 2, game.height * 2), Image.NEAREST)   # cỡ game phóng ×2 không nội suy
        board.alpha_composite(g2, (x + big.width + 16, y + 26 + big.height - g2.height))
    board.save(HERE / 'board.png', dpi=(144, 144))
    print(HERE / 'board.png', board.size)


if __name__ == '__main__':
    cmd, *a = sys.argv[1:]
    if cmd == 'in':
        cmd_in()
    else:
        names = {1: '1 Bang Phach', 2: '2 Diep Vuong', 3: '3 Loi Dieu', 4: '4 Lien Hoa', 5: '5 Kim Giap',
                 6: '6 Lam Diem'}
        cmd_board([int(v) for v in a], names)
