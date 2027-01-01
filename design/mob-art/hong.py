"""Chạy sau cùng, sau mob_job.py build: vài điểm mép còn ám hồng của nền magenta -> lấy màu điểm bên cạnh. Chạy lại không đổi gì thêm.
python3 hong.py <map> [khoá...]     ví dụ: python3 hong.py m30 tuyet_ho"""
import importlib
import sys
from pathlib import Path

from PIL import Image

D = Path(__file__).resolve().parent / 'ai'
sys.path.insert(0, str(D.parent))
sys.path.insert(0, str(D))
SPECS = importlib.import_module(sys.argv[1]).SPECS


def pink(p):
    return p[3] and min(p[0], p[2]) - p[1] > 40


for k in sys.argv[2:] or SPECS:
    for n in (SPECS[k]['n'], SPECS[k]['n'] + 8):
        f = D / k / 'out' / f'{n}.png'
        im = Image.open(f).convert('RGBA')
        px, total = im.load(), 0
        todo = {(x, y) for y in range(im.height) for x in range(im.width) if pink(px[x, y])}
        while todo:
            hit = {}
            for x, y in todo:
                near = [px[a, b] for a in range(max(0, x - 1), min(im.width, x + 2)) for b in range(max(0, y - 1), min(im.height, y + 2))
                        if (a, b) not in todo and px[a, b][3] > 120]
                if near:
                    r, g, b = (sum(c[i] for c in near) // len(near) for i in range(3))
                    hit[x, y] = (r, max(g, min(r, b) - 40), b, px[x, y][3])
            if not hit:
                break
            for q, c in hit.items():
                px[q] = c
            todo -= set(hit)
            total += len(hit)
        for q in todo:                                      # đám mờ không dính vào hình
            px[q] = (0, 0, 0, 0)
        if total or todo:
            im.save(f)
        print(k, n, 'điểm ám hồng', total, 'xoá', len(todo))
