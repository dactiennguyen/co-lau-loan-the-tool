"""Xích Hoàn Xà: bước đi cuối (khung 7 của 102458) có mẩu đuôi tối rời khỏi thân (~70 điểm, Codex vẽ chóp đuôi tách ra). Xoá
mọi mảng rời dưới 150 điểm trong tấm đi; thân và bóng mỗi bước là một mảng liền hơn 10 000 điểm.
Chạy lại sau mỗi lần `mob_job.py build m33 truc_diep_thanh`. Dùng: fix_bits.py [thư mục out]"""
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / 'out'
SHEET = OUT / '102458.png'
MAX_PX = 150

im = Image.open(SHEET).convert('RGBA')
px = im.load()
gone = 0
for x, y, w, h in M.parse(OUT / '102458.fx.bytes')['frames']:
    seen = set()
    for j in range(y, y + h):
        for i in range(x, x + w):
            if px[i, j][3] <= 40 or (i, j) in seen:
                continue
            stack, part = [(i, j)], []
            seen.add((i, j))
            while stack:
                a, b = stack.pop()
                part.append((a, b))
                for q in ((a + da, b + db) for da in (-1, 0, 1) for db in (-1, 0, 1)):
                    if x <= q[0] < x + w and y <= q[1] < y + h and q not in seen and px[q][3] > 40:
                        seen.add(q)
                        stack.append(q)
            if len(part) < MAX_PX:
                for q in part:                         # cả quầng mờ quanh mẩu (alpha ≤ 40) cũng xoá
                    for r in ((q[0] + da, q[1] + db) for da in (-1, 0, 1) for db in (-1, 0, 1)):
                        if x <= r[0] < x + w and y <= r[1] < y + h and px[r][3] <= 40:
                            px[r] = (0, 0, 0, 0)
                    px[q] = (0, 0, 0, 0)
                gone += len(part)
im.save(SHEET)
print(SHEET.name, 'xoá', gone, 'điểm rời')
