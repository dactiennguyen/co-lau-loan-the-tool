"""Xếp các khung của tấm mới dựng vào đúng ô của tấm cũ (cùng .pet.bytes, chỉ đổi png): mỗi khung đặt theo neo (ax, ay),
phần tràn ra ngoài ô cũ bị cắt. Dùng khi làm nét lại một thú đã gắn (Kim Thiềm 06/12) để gắn lại chỉ cần thay png.

  /usr/bin/python3 pet_repack.py <png mới> <pet.bytes mới> <pet.bytes cũ> <png ra>
In số điểm bị cắt từng khung (alpha > 0 và max alpha)."""
import json
import sys

from PIL import Image


def main(new_png, new_pet, old_pet, out_png):
    n, o = json.load(open(new_pet)), json.load(open(old_pet))
    assert n['states'] == o['states'] and len(n['frames']) == len(o['frames']), 'khác trạng thái / số khung'
    im = Image.open(new_png).convert('RGBA')
    k = im.width / n['size'][0]
    out = Image.new('RGBA', (round(o['size'][0] * k), round(o['size'][1] * k)), (0, 0, 0, 0))
    for i, (a, b) in enumerate(zip(o['frames'], n['frames'])):
        assert a.get('lift') == b.get('lift')
        f = im.crop(tuple(round(v * k) for v in (b['x'], b['y'], b['x'] + b['w'], b['y'] + b['h'])))
        ox, oy = round((b['ax'] - a['ax']) * k), round((b['ay'] - a['ay']) * k)
        cell = f.crop((ox, oy, ox + round(a['w'] * k), oy + round(a['h'] * k)))
        al = f.getchannel('A').load()
        lost = [al[x, y] for y in range(f.height) for x in range(f.width)
                if al[x, y] and not (ox <= x < ox + a['w'] * k and oy <= y < oy + a['h'] * k)]
        if lost:
            print(f'khung {i}: cắt {len(lost)} điểm (alpha lớn nhất {max(lost)})')
        out.paste(cell, (round(a['x'] * k), round(a['y'] * k)))
    out.save(out_png)
    print(out_png, out.size)


if __name__ == '__main__':
    main(*sys.argv[1:5])
