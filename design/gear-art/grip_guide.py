"""grip_guide.py: tấm mẫu chỗ cầm của kiểu kiếm (khuôn 89100) -> grip_guide.png, đưa cho người vẽ hoặc Codex (-i) khi vẽ vũ khí hay áo mới.

Mỗi ô là một khung vũ khí trên người mặc áo 151 làm mờ: vòng đỏ = nắm tay (haft.fist_centre), đường xanh = trục cán, mũi tên chỉ về phía
lưỡi. Số đo lấy từ haft.py nên đổi haft.NUDGE thì chạy lại file này. In ra toạ độ nắm tay trong khung 168 x 162."""
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

import compose as C
import grip
import haft

HERE = Path(__file__).resolve().parent
OUTFIT = (99000, 60300, 94400, 74400)
NAME = {0: 'stand', 1: 'run / fly', 2: 'slash 1 (raised)', 3: 'slash 2 (swing)', 4: 'slash 3 (swing)', 5: 'slash 4', 6: 'jump 1', 7: 'jump 2 / stand with wings',
        8: 'fall 1', 9: 'fall 2', 10: 'climb (on the back)', 11: 'action 6, step 1', 12: 'action 6, step 3', 13: 'action 7', 14: 'action 8', 15: 'action 9'}
AXIS = (-168, 49.3)                          # đuôi cán -> mũi trên khung 0 của khuôn
SWING = {3: (-169, 50), 4: (-169, 47)}       # khung vung: khuôn không có affine
ZOOM, COLUMNS, TITLE, BLADE, STUB, FIST = 3, 4, 22, 48, 26, 11
RED, GREEN = '#e00000', '#00a020'


def pose(frame, subs):
    """(tâm nắm tay trong khung 168 x 162, hướng lưỡi) của một khung; None nếu tay không cầm."""
    if frame == haft.BACK:
        return None
    _, _, dx, dy = grip.first_step(haft.TPL, frame)
    affine = subs[frame].get('affine')
    near = haft.SWING.get(frame) or haft.at(affine, haft.HAND0)
    x, y = SWING.get(frame) or (affine[0] * AXIS[0] + affine[1] * AXIS[1], affine[3] * AXIS[0] + affine[4] * AXIS[1])
    fx, fy = haft.fist_centre(frame, near)
    length = math.hypot(x, y)
    return (dx + fx, dy + fy), (x / length, y / length)


def cell(frame, subs, font):
    action, step, _, _ = grip.first_step(haft.TPL, frame)
    body = C.compose(OUTFIT, action, step, ZOOM)
    faded = Image.new('RGBA', body.size, 'white')
    faded.alpha_composite(body)
    out = Image.blend(Image.new('RGB', body.size, 'white'), faded.convert('RGB'), 0.45)
    draw = ImageDraw.Draw(out)
    held = pose(frame, subs)
    if held:
        (x, y), (u, v) = held
        x, y, r = (x + C.M) * ZOOM, (y + C.M) * ZOOM, FIST * ZOOM
        tip = (x + u * BLADE * ZOOM, y + v * BLADE * ZOOM)
        draw.line((x - u * STUB * ZOOM, y - v * STUB * ZOOM, *tip), fill=GREEN, width=5)
        draw.polygon([(tip[0] + u * 26, tip[1] + v * 26), (tip[0] - v * 13, tip[1] + u * 13), (tip[0] + v * 13, tip[1] - u * 13)], fill=GREEN)
        draw.ellipse((x - r, y - r, x + r, y + r), outline=RED, width=5)
    out = out.crop((20 * ZOOM, 20 * ZOOM, out.width - 20 * ZOOM, out.height - 40 * ZOOM))
    boxed = Image.new('RGB', (out.width, out.height + TITLE), 'white')
    boxed.paste(out, (0, TITLE))
    draw = ImageDraw.Draw(boxed)
    draw.text((6, 2), f'{frame}: {NAME[frame]}', fill='black', font=font)
    draw.rectangle((0, 0, boxed.width - 1, boxed.height - 1), outline='#b0b0b0')
    return boxed, held


def main():
    subs = json.loads((HERE / 'ai/_wfx_src/wfx_89199.json').read_text())['subs']
    font = ImageFont.load_default(17)
    cells = []
    for frame in range(len(subs)):
        image, held = cell(frame, subs, font)
        cells.append(image)
        if held:
            (x, y), (u, v) = held
            print(f'khung {frame:2}: nắm tay ({x:.0f}, {y:.0f}), lưỡi chỉ {math.degrees(math.atan2(-v, u)):.0f} độ')
    w, h = cells[0].size
    rows = math.ceil(len(cells) / COLUMNS)
    sheet = Image.new('RGB', (w * COLUMNS, h * rows), 'white')
    for i, image in enumerate(cells):
        sheet.paste(image, (i % COLUMNS * w, i // COLUMNS * h))
    sheet.quantize(256).save(HERE / 'grip_guide.png', optimize=True)


if __name__ == '__main__':
    main()
