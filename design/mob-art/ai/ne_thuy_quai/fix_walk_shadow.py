"""Nê Thủy Quái: bóng tấm đi (102508) ở vài bước mỏng nửa, mép răng cưa (Codex vẽ bóng nhạt, gỡ xong còn vụn). Vẽ lại elip bóng
đặc cho mọi bước: cỡ = trung vị rộng, cao lớn nhất của các bước, tâm x và đáy theo bóng cũ của từng bước; thân đè lên trên.
Chạy lại sau mỗi lần `mob_job.py build m33 ne_thuy_quai` (trước `roam_fx.py apply`, lệnh đó chỉ sửa tấm trận).
Dùng: fix_walk_shadow.py [thư mục out]"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402
from mob_build import SHADOW                           # noqa: E402

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / 'out'
SHEET, FX = OUT / '102508.png', OUT / '102508.fx.bytes'
TOL = 22                                               # viền chân nâu sẫm (~70, 35, 25) cách màu bóng xa hơn mức này
BAND = 40                                              # bóng nằm trong 40 px đáy khung


def is_shadow(p):
    return p[3] and max(abs(p[i] - SHADOW[i]) for i in range(3)) <= TOL


im = Image.open(SHEET).convert('RGBA')
frames = M.parse(FX)['frames']
boxes = []
for x, y, w, h in frames:
    rows = {j: [i for i in range(w) if is_shadow(im.getpixel((x + i, y + j)))] for j in range(max(0, h - BAND), h)}
    top = max(len(r) for r in rows.values())
    rows = {j: r for j, r in rows.items() if len(r) >= 0.3 * top}   # hàng của elip; viền chân tối lẻ tẻ không tính
    xs = [i for r in rows.values() for i in r]
    boxes.append((min(xs), min(rows), max(xs), max(rows)))
ws = sorted(b[2] - b[0] + 1 for b in boxes)
rw = ws[len(ws) // 2] / 2
rh = max(b[3] - b[1] + 1 for b in boxes) / 2
print('bóng cũ:', boxes, '-> elip', 2 * rw, 'x', 2 * rh)
for (x, y, w, h), b in zip(frames, boxes):
    cell = im.crop((x, y, x + w, y + h))
    px = cell.load()
    for j in range(max(0, b[1] - 2), h):
        for i in range(w):
            if is_shadow(px[i, j]) or (px[i, j][3] < 255 and j > b[1] and max(px[i, j][:3]) < 70):
                px[i, j] = (0, 0, 0, 0)
    cx, bottom = (b[0] + b[2] + 1) / 2, b[3] + 1
    k = 4                                              # vẽ ×4 rồi thu: mép mềm ~1 px như bóng gốc
    big = Image.new('L', (w * k, h * k), 0)
    ImageDraw.Draw(big).ellipse(((cx - rw) * k, (bottom - 2 * rh) * k, (cx + rw) * k, bottom * k), fill=255)
    mask = big.resize((w, h), Image.LANCZOS)
    layer = Image.new('RGBA', (w, h), SHADOW[:3] + (0,))
    layer.putalpha(mask)
    layer.alpha_composite(cell)
    im.paste(layer, (x, y))
im.save(SHEET)
print(SHEET.name, 'vẽ lại bóng', len(frames), 'bước')
