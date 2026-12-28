"""Icon Hộp Như Ý chọn món (hộp chọn đúng thú cưng, cánh, món 915–918 -> i477–i480): hình Codex của design/icon-art, cắt mềm
như Hộp Như Ý chọn loại đồ (costume_cut.soft), cùng màu thân với rương ngẫu nhiên cùng loại (744–747).

    cd design/icon-art && python3.13 icon.py prep hop_chon_mon_a && ./run.sh hop_chon_mon_a 1 …     (hình khổ lớn, git bỏ qua)
    python3.13 design/pet-chest/pick_cut.py OUT.png          bảng các lượt vẽ, mỗi hộp một hàng
    python3.13 design/pet-chest/pick_cut.py OUT.png install  chép PICK vào games/ và data/icons
"""
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'icon-art'))
from costume_cut import soft  # noqa: E402
from icon import meta_from, pieces  # noqa: E402
from wing_cut import ITEMS, ROOT  # noqa: E402

HERE = Path(__file__).resolve().parents[1] / 'icon-art'

# Các lượt vẽ đưa chủ game chọn, đánh số 1..4 trên bảng: ý A (ba món khác màu trong rương), ý B (một món + cây như ý).
RUNS = (('hop_chon_mon_a', 1), ('hop_chon_mon_a', 2), ('hop_chon_mon_b', 1), ('hop_chon_mon_b', 2))
BOXES = ('Như Ý Thú Cưng 915', 'Như Ý Thần Thú 916', 'Như Ý Phi Vũ 917', 'Như Ý Thiên Dực 918')
SAME = (406, 407, 408, 409)       # rương ngẫu nhiên cùng loại, để so màu
FIRST = 477
PICK = (('hop_chon_mon_a', 1),) * 4   # (job, lần) chủ game chọn cho từng hộp: số 1 cả bốn (28/12)
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 22)


def cut(job, run):
    return [soft(p) for p in pieces(job, run)]


def main(out, install):
    cells = [cut(*r) for r in RUNS]
    b = Image.new('RGBA', (10 + 5 * 300, len(BOXES) * 330 + 10), (225, 235, 245, 255))
    d = ImageDraw.Draw(b)
    for row, name in enumerate(BOXES):
        y = row * 330 + 8
        d.text((10, y), f'{name}  (trái: rương ngẫu nhiên đang có)', (180, 30, 30), FONT)
        same = Image.open(ITEMS / f'i{SAME[row]}.png').convert('RGBA')
        b.alpha_composite(same.resize((192, 192), Image.NEAREST), (10, y + 34))
        b.alpha_composite(same, (58, y + 230))
        for k, ic in enumerate(c[row] for c in cells):
            x = 10 + (k + 1) * 300
            d.text((x, y + 34), str(k + 1), (20, 20, 20), FONT)
            b.alpha_composite(ic.resize((192, 192), Image.NEAREST), (x + 30, y + 34))
            b.alpha_composite(ic, (x + 78, y + 230))
    b.save(out, dpi=(144, 144))
    if install:
        for row, pick in enumerate(PICK):
            p = ITEMS / f'i{FIRST + row}.png'
            cut(*pick)[row].save(p)
            if not Path(f'{p}.meta').exists():
                meta_from(ITEMS / 'i413.png.meta', Path(f'{p}.meta'), f'cllt-icon-art-{p.name}')
            subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(p), '-o', str(ROOT / 'data' / 'icons' / f'i{FIRST + row}.webp')], check=True)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:] == ['install'])
