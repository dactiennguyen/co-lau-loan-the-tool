"""Icon Hộp Như Ý (hộp chọn loại đồ, món 837–840 -> i455–i458): hình Codex của design/icon-art, cắt mềm như rương cải trang
(costume_cut.soft); số +14 … +20 đặt bằng code ở góc trên trái (góc dưới phải là số lượng của ô đồ).

    cd design/icon-art && python3.13 icon.py prep hop_chon_ruong4 && ./run.sh hop_chon_ruong4 1 …     (hình khổ lớn, git bỏ qua)
    python3.13 design/pet-chest/choose_cut.py OUT.png          bảng các lượt vẽ
    python3.13 design/pet-chest/choose_cut.py OUT.png install  chép PICK vào games/ và data/icons
"""
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'icon-art'))
from costume_cut import soft  # noqa: E402
from icon import meta_from, pieces  # noqa: E402
from title import COLOURS, S, line  # noqa: E402
from wing_cut import ITEMS, ROOT  # noqa: E402

HERE = Path(__file__).resolve().parents[1] / 'icon-art'

ROWS = (('hop_chon_ruong4', 1, 'B1 mới'), ('hop_chon_ruong4', 2, 'B2 mới'))
PLUS = ('+14', '+16', '+18', '+20')      # bốn ô của mỗi tấm, theo thứ tự
FIRST = 455
PICK = ('hop_chon_ruong4', 1)     # áo trắng viền đỏ, kiếm chuôi lam, nhẫn ngọc: đồ khác màu thân rương
WIDE, HIGH, LEFT, TOP = 40, 24, 7, 6     # khung số
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 22)


def icons(job, run):
    for piece, plus in zip(pieces(job, run), PLUS, strict=True):
        lay = Image.new('RGBA', (96 * S, 96 * S))
        lay.alpha_composite(line(plus, WIDE, HIGH, COLOURS['vang']), (LEFT * S, TOP * S))
        ic = soft(piece)
        ic.alpha_composite(lay.resize((96, 96), Image.BOX))
        yield ic


def main(out, install):
    rows = [r for r in ROWS if (HERE / 'raw' / r[0] / f'out_{r[1]}.png').exists()]
    b = Image.new('RGBA', (1210, len(rows) * 400 + 40), (225, 235, 245, 255))
    d = ImageDraw.Draw(b)
    for r, (job, run, name) in enumerate(rows):
        x, y = 10, r * 400 + 8
        d.text((x, y), name, (180, 30, 30), FONT)
        for k, ic in enumerate(icons(job, run)):
            b.alpha_composite(ic.resize((288, 288), Image.NEAREST), (x + k * 300, y + 32))
            b.alpha_composite(ic, (x + k * 300 + 96, y + 326))
    b.save(out, dpi=(144, 144))
    if install:
        for num, ic in enumerate(icons(*PICK), FIRST):
            p = ITEMS / f'i{num}.png'
            ic.save(p)
            if not Path(f'{p}.meta').exists():
                meta_from(ITEMS / 'i413.png.meta', Path(f'{p}.meta'), f'cllt-icon-art-{p.name}')
            subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(p), '-o', str(ROOT / 'data' / 'icons' / f'i{num}.webp')], check=True)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:] == ['install'])
