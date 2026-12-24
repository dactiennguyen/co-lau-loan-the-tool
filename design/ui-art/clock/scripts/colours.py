"""Face and digit colours for the clock plate. python3.13 colours.py LAND.png OUT.png (board) or colours.py N OUT.png [job]
(the plate of set N; job = another plate of out/ than JOB)."""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from preview_big import BOX, D, GA, scene
sys.path.insert(0, str(D.parents[1] / 'icon-art'))
from tay import fresh  # noqa: E402

JOB = 'gong_short'

# name: (face, inner shade, digit ramp ink -> shadow -> middle -> light; None = the game's own sheet)
SETS = [
    ('Đang có: xanh đậm, số trắng', None, None),
    ('Đồng sáng, số nâu đậm', ('F2C76B', 'D99F45'), ('4A2012', '6B2E16', '7C3A1C', '9A4E26')),
    ('Đồng đỏ, số vàng kem', ('A8552C', '84401F'), ('3A160C', 'D9902F', 'FFE08A', 'FFF8DC')),
    ('Nâu gỗ, số vàng', ('5A3020', '43210F'), ('2A1208', 'C9822B', 'FFD564', 'FFF1B8')),
    ('Đỏ son, số vàng', ('A62A26', '821C1C'), ('3D0C0C', 'D98E2B', 'FFDC70', 'FFF6CF')),
    ('Giấy kem, số nâu đỏ', ('FBEFD0', 'E8D2A0'), ('4A1A10', '7A2A18', '9C3A20', 'BE5A34')),
    ('Xanh ngọc, số trắng', ('1E9488', '14726F'), None),
    ('Đen than, số vàng', ('2B2730', '1C1920'), ('1A1010', 'C98228', 'FFD25E', 'FFF2BE')),
]
rgb = lambda h: np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


def plate(face):
    im = Image.open(D / f'out/{JOB}.png').convert('RGBA')
    if not face:
        return fresh(im, 5)
    a = np.asarray(im).astype(float).copy()
    cx, cy = -BOX[JOB][0] * 3, -BOX[JOB][1] * 3
    yy, xx = np.mgrid[:a.shape[0], :a.shape[1]]
    r = np.hypot(xx + .5 - cx, yy + .5 - cy)
    navy = np.median(a[r < 60][:, :3], axis=0)
    # how much of the pixel is the navy fill: 1 in the face, 0 in the ink line and the gold rim
    t = np.clip((a[..., 2] - a[..., 0] + 7) / 75, 0, 1) * (r < 82)
    hi, lo = rgb(face[0]), rgb(face[1])
    k = np.clip(r - 67.5, 0, 1)[..., None]  # a flat darker rim inside the gong, cel shading as in the rest of the drawing
    a[..., :3] += ((hi * (1 - k) + lo * k) - navy) * t[..., None]
    return fresh(Image.fromarray(a.round().clip(0, 255).astype(np.uint8), 'RGBA'), 5)


def digits(ramp):
    im = Image.open(GA / 'mb_digits.png').convert('RGBA')
    if not ramp:
        return im
    a = np.asarray(im).astype(float).copy()
    lum = a[..., :3] @ np.array([.299, .587, .114])
    at = [40, 130, 205, 245]
    cols = np.stack([rgb(c) for c in ramp])
    for i in range(3):
        a[..., i] = np.interp(lum, at, cols[:, i])
    return Image.fromarray(a.round().astype(np.uint8), 'RGBA')


def put(bg, u, c, pl, sheet, nums=(2, 9)):
    im = bg.copy()
    x, y, w, h = BOX[JOB]
    im.alpha_composite(pl.resize((round(w * u), round(h * u)), Image.LANCZOS), (round(c[0] + x * u), max(0, round(c[1] + y * u))))
    for i, n in enumerate(nums):
        g = sheet.crop((n * 44, 0, n * 44 + 44, 56)).resize((round(22 * u), round(28 * u)), Image.LANCZOS)
        im.alpha_composite(g, (round(c[0] + (i * 20 - 21.2 + (10 if len(nums) == 1 else 0)) * u), round(c[1] - 14 * u)))
    return im


if __name__ == '__main__':
    land, out, *other = sys.argv[1:]
    if other: JOB = other[0]
    if land.isdigit():
        plate(SETS[int(land)][1]).save(out)
        sys.exit()
    L = scene(land, 1080 / 500, 28)
    F = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 26)
    W, H, N = 520, 690, 4
    B = Image.new('RGB', (W * N, H * 2), (30, 30, 34))
    d = ImageDraw.Draw(B)
    for i, (n, face, ramp) in enumerate(SETS):
        pl, sh = plate(face), digits(ramp)
        red = Image.open(GA / 'mb_digits_red.png').convert('RGBA')
        x, y, c = i % N * W, i // N * H, int(L[2][0])
        d.text((x + 10, y + 8), f'{i}. {n}', fill=(255, 214, 120), font=F)
        l, p = put(*L, pl, sh), put(*L, pl, red, (5,))
        B.paste(l.crop((c - 130, 5, c + 130, 235)).resize((506, 448), Image.LANCZOS).convert('RGB'), (x + 7, y + 46))
        B.paste(l.crop((c - 125, 10, c + 125, 190)).convert('RGB'), (x + 7, y + 502))
        B.paste(p.crop((c - 125, 10, c + 125, 190)).convert('RGB'), (x + 263, y + 502))
    B.save(out, dpi=(144, 144))
