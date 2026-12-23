"""Icon túi của cánh dựng thẳng từ một ô của lưới Codex (độ phân giải cao), không vẽ lại: như icon Tinh Hà i346.

python3.13 icon_from_cell.py <khoá> <lần> <icon> [khung=2] [cỡ=80x84]
  -> ai/icons/i<icon>.png: ô khung (mặc định 2, dang cao) của ai/<khoá>/codex_<lần>.png, bỏ magenta, chỉnh màu theo tone của cánh, thu LANCZOS một lần
     cho vừa hộp 80×84 (như i341/i346), đặt giữa ô trống ai/icons/frame_empty.png, rồi icon_glow.py thêm quầng vàng ~4 px.
"""
import json
import subprocess
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[0] / 'map-art'))
sys.path.insert(0, str(HERE.parents[0] / 'mob-art'))
import postfix as P  # noqa: E402
import mob_build as B  # noqa: E402
from wings import SPECS  # noqa: E402


def main(key, run, icon, fi=2, box=(80, 84)):
    d = HERE / 'ai' / key
    lay = json.load(open(d / 'grid_lay.json'))
    out = Image.open(d / f'codex_{run}.png').convert('RGBA')
    W, H = lay['size']
    fx, fy = out.width / W, out.height / H
    c = next(c for c in lay['cells'] if c['frame'] == fi)
    x, y, cw, ch = c['cell']
    part = out.crop((round(x * fx), round(y * fy), round((x + cw) * fx), round((y + ch) * fy)))
    keyed = B.key_tight(part) if SPECS[key].get('key_tight') else P.key(part)
    if SPECS[key].get('hue_fix'):
        import wing_art
        keyed = wing_art.hue_fix(keyed, *SPECS[key]['hue_fix'])   # cùng chỉnh dải sắc như khi cắt tấm
    if SPECS[key].get('tone'):
        B.adjust(keyed, *SPECS[key]['tone'])   # cùng mức chỉnh màu như tấm cánh (build)
    keyed = keyed.crop(keyed.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox())
    s = min(box[0] / keyed.width, box[1] / keyed.height)
    wing = keyed.resize((round(keyed.width * s), round(keyed.height * s)), Image.LANCZOS)
    card = Image.open(HERE / 'ai' / 'icons' / 'frame_empty.png').convert('RGBA')
    card.alpha_composite(wing, ((96 - wing.width) // 2, (96 - wing.height) // 2))
    dest = HERE / 'ai' / 'icons' / f'i{icon}.png'
    card.save(dest)
    subprocess.run([sys.executable, str(HERE / 'icon_glow.py'), str(HERE / 'ai' / 'icons' / 'frame_empty.png'), str(dest)],
                   check=True)
    print(dest, wing.size)


if __name__ == '__main__':
    a = sys.argv[1:]
    box = tuple(int(v) for v in a[4].split('x')) if len(a) > 4 else (80, 84)
    main(a[0], a[1], int(a[2]), int(a[3]) if len(a) > 3 else 2, box)
