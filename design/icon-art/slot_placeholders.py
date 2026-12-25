"""Ô trang bị trống (ui/x1/equip_slot_placeholders: 10 ô 59x59, thứ tự nón áo cải-trang danh-hiệu vũ-khí nhẫn cánh thú giày dây-chuyền).

Codex vẽ màu theo icon gốc của game (in.png = icon gốc cùng loại đã bỏ thẻ; prompt ở jobs/slot_placeholders.txt, thú cưng
jobs/slot_placeholders_pet.txt), rồi ở đây: tách nền hồng (icon.key_out), chuyển xám bạc, đặt lên nền ô trống slot_empty_cell.png
(dựng từ ảnh gốc của game: mỗi điểm là trung vị của các ô mà ở đó điểm ấy là nền).

python3.13 slot_placeholders.py OUT.png JOB:RUN:Ô x10    mỗi ô lấy ô thứ Ô của raw/JOB/out_RUN.png (slotC lưới 5x2, slotPet 3x2)
Bản đang dùng (25/12): slotC:2:0 slotC:2:1 slotC:2:2 slotC:3:3 slotC:2:4 slotC:2:5 slotC:2:6 slotPet:1:3 slotC:2:8 slotC:2:9
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
import icon

HERE = Path(__file__).resolve().parent
N, C, BOX = 10, 59, 46          # số ô, cạnh ô, cạnh dài nhất của hình trong ô
GRID = {'slotC': (5, 2), 'slotPet': (3, 2)}


def cells(sheet, cols, rows):
    a = np.asarray(sheet.convert('RGB'))
    h, w = a.shape[:2]
    for i in range(cols * rows):
        c, r = i % cols, i // cols
        part = a[round(r * h / rows):round((r + 1) * h / rows), round(c * w / cols):round((c + 1) * w / cols)]
        im = Image.fromarray(icon.key_out(part, (255, 0, 255)).clip(0, 255).astype(np.uint8))
        yield im.crop(im.getbbox())


def silver(im):
    """Xám bạc như hình ô trống gốc, hơi ngả lạnh."""
    a = np.asarray(im).astype(float)
    g = a[..., :3] @ [0.30, 0.55, 0.15]
    g = np.clip((g - 128) * 1.08 + 136, 0, 255)
    return Image.fromarray(np.dstack([g, g, g * 1.03, a[..., 3]]).clip(0, 255).astype(np.uint8))


def place(ic, base):
    ic = silver(ic)
    k = BOX / max(ic.size)
    ic = ic.resize((max(1, round(ic.width * k)), max(1, round(ic.height * k))), Image.LANCZOS)
    c = base.copy()
    c.alpha_composite(ic, ((C - ic.width) // 2, (C - ic.height) // 2))
    return c


def strip(picks):
    base = Image.open(HERE / 'slot_empty_cell.png').convert('RGBA')
    s = Image.new('RGBA', (N * C, C))
    for i, p in enumerate(picks):
        job, run, k = p.split(':')
        ic = list(cells(Image.open(HERE / f'raw/{job}/out_{run}.png'), *GRID[job]))[int(k)]
        s.paste(place(ic, base), (i * C, 0))
    return s


if __name__ == '__main__':
    assert len(sys.argv) == 2 + N, __doc__
    strip(sys.argv[2:]).save(sys.argv[1])
    print(sys.argv[1])
