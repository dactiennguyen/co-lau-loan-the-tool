"""Ngạc Đầm Lầy: bóng dưới cầu nước (fx/0.png, fx/1.png, Codex vẽ xám mép lởm) -> elip đặc màu bóng (35, 18, 28) đúng hộp cũ.
Chạy sau `roam_fx.py cut ngac_dam ...`, trước `apply`."""
from pathlib import Path
from PIL import Image, ImageDraw

D = Path(__file__).parent / 'fx'
for i in (0, 1):
    im = Image.open(D / f'{i}.png').convert('RGBA')
    px = im.load()
    pts = [(x, y) for y in range(im.height) for x in range(im.width)
           if px[x, y][3] and max(px[x, y][:3]) - min(px[x, y][:3]) < 30 and max(px[x, y][:3]) < 150]
    y1 = max(y for _, y in pts)
    pts = [(x, y) for x, y in pts if y >= y1 - 11]        # bóng tách hẳn dưới cầu, cao ~8 px như khuôn 100100
    x0, x1, y0 = min(x for x, _ in pts), max(x for x, _ in pts), min(y for _, y in pts)
    for x, y in pts:
        px[x, y] = (0, 0, 0, 0)
    big = Image.new('L', (im.width * 4, im.height * 4), 0)
    ImageDraw.Draw(big).ellipse((x0 * 4, y0 * 4, (x1 + 1) * 4, (y1 + 1) * 4), fill=255)
    sh = Image.new('RGBA', im.size, (35, 18, 28, 255))
    sh.putalpha(big.resize(im.size, Image.LANCZOS))
    sh.alpha_composite(im)
    sh.save(D / f'{i}.png')
    print(i, 'elip', (x0, y0, x1, y1))
