"""Dán chỗ đổi (xu treo dưới miệng) của tấm mới vào tấm cũ, từng khung, giữ đúng khung / neo / .pet.bytes cũ.

  /usr/bin/python3 coin_compose.py <png cũ> <pet.bytes cũ> <png mới> <pet.bytes mới> <png ra> [ngưỡng=28] [mảng tối thiểu=12]

Hậu kỳ build có bước theo cả khung (trần màu thân, làm mịn, nâng bóng), nên đổi xu làm cả khung lệch vài mức màu. Ở đây
khung mới đặt theo neo lên khung cũ; mặt nạ = điểm khác mạnh (kênh lệch > ngưỡng hoặc alpha khác), bỏ mảng nhỏ, đóng 3×3,
nới 2 điểm; trong mặt nạ lấy điểm mới, ngoài giữ điểm cũ. In số điểm đổi và số điểm mới rơi ra ngoài khung cũ (bị xén)."""
import colorsys
import json
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pet_art as A  # noqa: E402
from coin_merge import blobs  # noqa: E402


def main(old_png, old_pet, new_png, new_pet, out, thr=28, min_blob=12):
    do, dn = json.load(open(old_pet)), json.load(open(new_pet))
    io, inn = Image.open(old_png).convert('RGBA'), Image.open(new_png).convert('RGBA')
    k = io.width // do['size'][0]
    sheet = io.copy()
    for i, (fo, fn) in enumerate(zip(do['frames'], dn['frames'])):
        a = A.frames_of_sheet(do, io, i)
        b = A.frames_of_sheet(dn, inn, i)
        ox, oy = (fo['ax'] - fn['ax']) * k, (fo['ay'] - fn['ay']) * k     # chỗ của khung mới trong khung cũ
        nb = Image.new('RGBA', a.size)
        nb.paste(b, (ox, oy))
        full = Image.new('L', b.size, 0)
        full.paste(b.getchannel('A').point(lambda v: 255 if v > 40 else 0))
        inside = Image.new('L', a.size, 0)
        inside.paste(full, (ox, oy))
        clipped = sum(1 for v in full.getdata() if v) - sum(1 for v in inside.getdata() if v)
        d = ImageChops.difference(a, nb)
        ch = [c.point(lambda v: 255 if v > int(thr) else 0) for c in d.split()]
        m = ImageChops.lighter(ImageChops.lighter(ch[0], ch[1]), ImageChops.lighter(ch[2], ch[3]))
        keep = Image.new('L', a.size, 0)
        kp = keep.load()
        for area, _, pts in blobs(m):
            if area >= int(min_blob):
                for q in pts:
                    kp[q] = 255
        keep = keep.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(5))
        # bong bóng ngủ cũ (xanh nhạt) và mép mờ của nó: lấy hẳn khung mới ở đó (khung mới không còn bóng)
        bub = Image.new('L', a.size, 0)
        bp, apx = bub.load(), a.load()
        for y in range(a.height):
            for x in range(a.width):
                r, g, bl, al = apx[x, y]
                h, sa, _ = colorsys.rgb_to_hsv(r / 255, g / 255, bl / 255)
                if al and 0.42 <= h <= 0.62 and sa > 0.1 and max(r, g, bl) > 140:
                    bp[x, y] = 255
        keep = ImageChops.lighter(keep, bub.filter(ImageFilter.MaxFilter(7)))
        f = Image.composite(nb, a, keep)
        n = sum(1 for v in keep.getdata() if v)
        sheet.paste(Image.new('RGBA', a.size), (fo['x'] * k, fo['y'] * k))
        sheet.paste(f, (fo['x'] * k, fo['y'] * k))
        print(f'khung {i:2}: đổi {n:4} điểm, xén {clipped} điểm')
    sheet.save(out)
    print(out)


if __name__ == '__main__':
    main(*sys.argv[1:8])
