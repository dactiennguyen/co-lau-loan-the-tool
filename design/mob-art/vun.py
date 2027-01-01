"""Chạy sau hong.py: dọn quanh bóng dưới chân. Điểm đen tuyền của bóng Codex còn sót -> màu bóng của game; vụn rời (không dính hình, ≤ 40 điểm)
ở phần tư dưới khung -> xoá. Chạy lại không đổi gì thêm.
python3 vun.py <map> [khoá...]     ví dụ: python3 vun.py m16 ky_lan"""
import importlib
import sys
from pathlib import Path

D = Path(__file__).resolve().parent / 'ai'
sys.path.insert(0, str(D.parent))
sys.path.insert(0, str(D))
import mob_sheets as M  # noqa: E402
from mob_build import SHADOW  # noqa: E402

SPECS = importlib.import_module(sys.argv[1]).SPECS


def clean(px, box):
    """(số điểm tô lại, số điểm xoá) của một khung"""
    x0, y0, w, h = box
    low, tint, seen, gone = y0 + round(h * .75), 0, set(), 0
    for y in range(y0 + round(h * .8), y0 + h):
        for x in range(x0, x0 + w):
            p = px[x, y]
            if p[3] and max(p[:3]) <= 24:
                px[x, y] = (*SHADOW[:3], p[3])
                tint += 1
    for y in range(low, y0 + h):
        for x in range(x0, x0 + w):
            if (x, y) in seen or not px[x, y][3]:
                continue
            comp, todo = [], [(x, y)]
            seen.add((x, y))
            while todo:
                a, b = todo.pop()
                comp.append((a, b))
                for q in ((a + i, b + j) for i in (-1, 0, 1) for j in (-1, 0, 1)):
                    if x0 <= q[0] < x0 + w and y0 <= q[1] < y0 + h and q not in seen and px[q][3]:
                        seen.add(q)
                        todo.append(q)
            if len(comp) <= 40 and min(b for _, b in comp) >= low:
                for q in comp:
                    px[q] = (0, 0, 0, 0)
                gone += len(comp)
    return tint, gone


if __name__ == '__main__':
    for k in sys.argv[2:] or SPECS:
        M.MOBS = D / k / 'out'
        for walk in (False, True):
            n = SPECS[k]['n']
            im, fx = M.load(n, walk)
            im = im.convert('RGBA')
            px = im.load()
            r = [clean(px, f) for f in fx['frames']]
            im.save(D / k / 'out' / f'{n + 8 * walk}.png')
            print(k, n + 8 * walk, 'về màu bóng', sum(a for a, _ in r), 'xoá vụn', sum(b for _, b in r))
