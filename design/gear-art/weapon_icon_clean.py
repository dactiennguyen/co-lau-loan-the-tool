"""16/12: icon trong game do icons151_soft.py dựng (bản ở đây kẻ viền sau khi thu nên răng cưa), đừng chạy file này để ghi vào games/.

Icon túi 6 vũ khí 151 làm sạch: dựng như ai/<vũ khí>/scripts/icon.py (khung be, viền ngoài đỏ thẫm 1 px), nhưng làm
sạch ở cỡ to bằng clean151.clean(**WEAPON) trước khi thu về 96 × 96, như các tấm vũ khí. Trước khi làm sạch, lấp các
khe alpha nhỏ kín trong hình (khe giữa nét lông Phán Quan Bút), nếu không viền ngoài kẻ quanh khe thành vệt tối.
Tham số (góc, cỡ, dời x, dời y) là bộ đã chọn cho icon cũ (icon.py với S 4 ra đúng từng điểm icon cũ).
  /opt/homebrew/bin/python3.13 weapon_icon_clean.py [thư mục ra]
Ghi i<số>.png vào games/Assets/GameAssets/items (hoặc thư mục ra) và data/icons/i<số>.webp (cwebp q 90)."""
import subprocess
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
from scipy import ndimage as nd
import clean151 as CL
import gear_art as A

ROOT = Path(__file__).resolve().parents[2]
AI = Path(__file__).resolve().parent / 'ai'
S = 6   # điểm ảnh to cho 1 điểm icon
# vũ khí -> (số icon, ảnh nguồn, (góc, cỡ, dời x, dời y))
ICONS = {
    'phan_quan_but': (347, 'master.png', (30, 112, 6, 4)),
    'bao_lien_dang': (348, 'master.png', (30, 124, 10, 0)),
    'nhat_nguyet_luan': (349, 'master.png', (30, 124, 20, -10)),
    'nhuyen_tien': (350, 'icon/curl_a.png', (15, 84, 4, 0)),
    'kiem_rong': (351, 'master.png', (30, 110, 6, 4)),
    'yen_nguyet': (400, 'master.png', (30, 150, 22, -8)),
}


def fill_gaps(img, cut=200):
    """Lấp vùng alpha < cut nhỏ, kín trong hình, bằng màu điểm đặc gần nhất."""
    x = np.array(img)
    al = x[..., 3]
    lab, n = nd.label(al < cut)
    if n:
        sz = nd.sum(np.ones_like(al), lab, range(1, n + 1))
        small = np.isin(lab, 1 + np.where(sz < (S * 3) ** 2)[0]) & (lab > 0)
        if small.any():
            _, (iy, ix) = nd.distance_transform_edt(al < cut, return_indices=True)
            x[small, :3] = x[iy[small], ix[small], :3]
            x[small, 3] = 255
    return Image.fromarray(x)


def build(src, ang, size, dx, dy, clean=True):
    m = Image.open(src).convert('RGBA')
    k = size * S / m.width
    m = m.resize((round(m.width * k), round(m.height * k)), Image.LANCZOS).rotate(ang, Image.BICUBIC, expand=True)
    canvas = Image.new('RGBA', (96 * S, 96 * S))
    canvas.alpha_composite(m, (round((48 + dx) * S - m.width / 2), round((48 + dy) * S - m.height / 2)))
    if clean:
        canvas = CL.clean(fill_gaps(canvas), S, **CL.WEAPON)
    item = canvas.resize((96, 96), Image.LANCZOS)
    a = item.getchannel('A')
    ring = ImageChops.subtract(a.filter(ImageFilter.MaxFilter(3)), a)
    out = A.frame('vk').copy()
    o = Image.new('RGBA', (96, 96), (92, 12, 18, 255))
    o.putalpha(ring)
    lay = Image.new('RGBA', (96, 96))
    lay.alpha_composite(o)
    lay.alpha_composite(item)
    clip = Image.new('L', (96, 96))
    ImageDraw.Draw(clip).rounded_rectangle((5, 5, 90, 90), 5, fill=255)
    lay.putalpha(ImageChops.multiply(lay.getchannel('A'), clip))
    out.alpha_composite(lay)
    return out


def main():
    dst = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / 'games/Assets/GameAssets/items'
    for key, (n, src, p) in ICONS.items():
        f = dst / f'i{n}.png'
        build(AI / key / src, *p).save(f)
        if len(sys.argv) == 1:
            subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(f), '-o', str(ROOT / f'data/icons/i{n}.webp')], check=True)
        print(key, f)


if __name__ == '__main__':
    main()
