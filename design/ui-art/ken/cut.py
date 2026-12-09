"""Cắt tấm 4 × 3 của Codex (nền hồng #FF00FF) thành 12 icon Ken có alpha, rồi dựng bảng duyệt.
cut.py -> out/ken_NN.png (cắt sát, cỡ gốc), out/board.png (to + cỡ thật trong game cạnh icon Xu)."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = Path(__file__).parent
ASSETS = HERE.parents[2] / 'games/Assets/GameAssets'
COLS, ROWS = 4, 3


def key(im):
    """Tách nền hồng: chỉ vùng hồng NỐI VỚI MÉP ô là nền (đá tím, sen hồng bên trong giữ nguyên màu); mép 2 px quanh
    nền lấy alpha theo độ hồng và khử viền hồng."""
    rgb = im.convert('RGB')
    a = np.asarray(rgb).astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    dist = np.sqrt((r - 255) ** 2 + g ** 2 + (b - 255) ** 2)
    close = Image.fromarray(((dist < 120) * 255).astype(np.uint8), 'L').copy()
    w, h = close.size
    for xy in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1), (w // 2, 0), (w // 2, h - 1), (0, h // 2), (w - 1, h // 2)):
        if close.getpixel(xy) == 255:
            ImageDraw.floodfill(close, xy, 128)
    bg = (np.asarray(close) == 128) | (dist < 60)      # dist < 60: lỗ kín (lỗ vuông của đồng tiền)
    near = np.asarray(Image.fromarray((bg * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5))) > 0
    band = near & ~bg
    mag = np.clip((np.minimum(r, b) - g) / 255, 0, 1)
    alpha = np.where(bg, 0.0, 1.0)
    alpha = np.where(band, 1 - mag, alpha)
    out = a.copy()
    spill = np.clip(np.minimum(r, b) - g, 0, None) * band
    out[..., 0] = r - spill
    out[..., 2] = b - spill
    rgba = np.dstack([np.clip(out, 0, 255), alpha * 255]).astype(np.uint8)
    return Image.fromarray(rgba, 'RGBA')


def cells(sheet):
    w, h = sheet.width // COLS, sheet.height // ROWS
    for i in range(COLS * ROWS):
        c = key(sheet.crop(((i % COLS) * w, (i // COLS) * h, (i % COLS + 1) * w, (i // COLS + 1) * h)))
        al = c.getchannel('A').point(lambda v: 255 if v > 24 else 0)
        yield c.crop(al.getbbox())


def fit(im, h):
    return im.resize((max(1, round(im.width * h / im.height)), h), Image.LANCZOS)


def main():
    out = HERE / 'out'
    out.mkdir(exist_ok=True)
    icons = list(cells(Image.open(HERE / 'raw/sheet1/out.png')))
    for i, c in enumerate(icons, 1):
        c.save(out / f'ken_{i:02d}.png')
    xu = Image.open(ASSETS / 'unclassified/m-xu.png').convert('RGBA')
    old = Image.open(ASSETS / 'unclassified/m-gold.png').convert('RGBA')
    font = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 34)
    small = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 30)
    cw, ch = 330, 430
    board = Image.new('RGBA', (COLS * cw + 40, ROWS * ch + 150), (52, 44, 40, 255))
    d = ImageDraw.Draw(board)
    d.text((20, 14), 'KEN - 12 mau icon. Hang duoi moi o: co that trong game (canh icon Xu)', font=small, fill=(255, 230, 170))
    # dòng mẫu cũ
    d.text((20, 62), 'Hien tai:', font=small, fill=(200, 200, 200))
    board.alpha_composite(xu, (190, 58)); board.alpha_composite(old, (250, 62))
    for i, c in enumerate(icons):
        x, y = 20 + (i % COLS) * cw, 130 + (i // COLS) * ch
        d.rounded_rectangle((x + 6, y + 6, x + cw - 6, y + ch - 6), 18, fill=(245, 236, 214, 255), outline=(120, 86, 50, 255), width=3)
        big = fit(c, 220) if c.width <= c.height * 1.25 else c.resize((270, round(c.height * 270 / c.width)), Image.LANCZOS)
        board.alpha_composite(big, (x + (cw - big.width) // 2, y + 24 + (230 - big.height) // 2))
        d.text((x + 22, y + 16), str(i + 1), font=font, fill=(120, 60, 20))
        # cỡ thật: thanh tiền của game (nâu), icon cao 46 px (= 23 đơn vị × 2), cạnh Xu
        bx, by = x + 26, y + 290
        d.rounded_rectangle((bx, by, bx + cw - 52, by + 110), 12, fill=(92, 62, 40, 255))
        board.alpha_composite(xu, (bx + 12, by + 8)); d.text((bx + 68, by + 14), '12.500', font=small, fill=(255, 255, 255))
        ic = fit(c, 46)
        board.alpha_composite(ic, (bx + 12 + (48 - ic.width) // 2, by + 58)); d.text((bx + 68, by + 64), '1.280', font=small, fill=(255, 230, 120))
        ic1 = fit(c, 23)
        board.alpha_composite(ic1, (bx + cw - 52 - 40, by + 70))
    board.convert('RGB').save(out / 'board.png', dpi=(144, 144))
    print('ok', len(icons), [c.size for c in icons])


if __name__ == '__main__':
    main()
