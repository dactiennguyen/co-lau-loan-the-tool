"""Gấu Băng, chạy sau khi dựng: vụn bóng thò dưới hoặc ngoài elip bóng của tấm trận -> xoá; sắc đỏ sẫm còn
sót trong elip -> màu bóng. Elip đo từ mảng màu bóng: hai đầu là cột ngoài cùng của hàng rộng nhất."""
import sys
from collections import Counter
from pathlib import Path

D = Path(__file__).resolve().parent
sys.path.insert(0, str(D.parents[1]))
import mob_sheets as M  # noqa: E402

SHADOW = (35, 18, 28)


def tidy(folder, n):
    M.MOBS = folder
    im, fx = M.load(n, False)
    im = im.convert('RGBA')
    px, inside, outside = im.load(), 0, 0
    for x0, y0, w, h in fx['frames']:
        ink = [(x, y) for y in range(y0 + h * 7 // 10, y0 + h) for x in range(x0, x0 + w) if px[x, y][3] > 200 and px[x, y][:3] == SHADOW]
        rows = Counter(q[1] for q in ink)
        span = {y: [x for x, v in ink if v == y] for y in rows}
        wide = {y: max(v) - min(v) for y, v in span.items()}
        mid = [y for y in wide if wide[y] >= .97 * max(wide.values())]
        cy = sum(mid) / len(mid)
        a, b = min(min(span[y]) for y in mid), max(max(span[y]) for y in mid)
        cx, rx = (a + b) / 2, (b - a) / 2 + 1
        # đáy elip: hàng thấp nhất còn dài ít nhất 15 % bề ngang (vụn ngắn hơn không tính)
        low = max(y for y in rows if rows[y] >= .3 * rx)
        ry = max(3, low - cy) + 1.5
        for y in range(int(cy) - 6, y0 + h):
            for x in range(x0, x0 + w):
                r, g, bl, al = px[x, y]
                if not al or max(r, g, bl) >= 78 or r < bl - 4 or r - g > 60:
                    continue
                d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
                if d > 1.12 and (y > cy or x < a or x > b) and (r, g, bl) != (0, 0, 0):
                    px[x, y] = (0, 0, 0, 0)
                    outside += 1
                elif d <= 1 and (r, g, bl) != SHADOW and max(r, g, bl) < 60:
                    px[x, y] = (*SHADOW, al)
                    inside += 1
    im.save(folder / f'{n}.png')
    print('vẽ lại bóng: trong', inside, 'ngoài', outside)


if __name__ == '__main__':
    tidy(D / 'out', 102240)
