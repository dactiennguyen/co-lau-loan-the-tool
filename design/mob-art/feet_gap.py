"""Chân có sát đất không: mỗi bước của dáng đứng (tấm trận) và đi bộ, khoảng từ đáy chân tới đáy bóng (px tấm, ×0,5 trong
game), quái mới cạnh quái khuôn. Quái gốc (06/12): đứng trận trung vị 0 (chân chạm đáy bóng), đi trung vị 5 (p25 1, p75 8).
Quái mới cao hơn khuôn quá ~2 px là "bay".
Bước mà đáy không tối (không có bóng) thì "không đo được": mở board_walk.png xem.
python3 feet_gap.py <thư mục tấm mới> <tấm mới> <tấm khuôn>     ví dụ: python3 feet_gap.py ai/gau_ngua/out 102060 100290"""
import statistics as st
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import mob_build as B  # noqa: E402
import mob_sheets as M  # noqa: E402
import preview as P  # noqa: E402


def gap(im, new=False):
    """Đáy bóng (hàng thấp nhất có điểm đặc) trừ đáy thân (mob_build.base_feet); None nếu đáy không tối (không bóng)."""
    W, H = im.size
    px = im.load()
    bb = im.getchannel('A').point(lambda v: 255 if v >= 160 else 0).getbbox()
    if not bb:
        return None
    v = [max(px[x, y][:3]) for y in range(bb[3] - 3, bb[3]) for x in range(W) if px[x, y][3] >= 200]
    if not v or st.median(v) >= 110:
        return None
    f = B.base_feet(im, 12 if new else 45)      # khung mới: bóng đúng màu SHADOW, viền chân tối không lẫn vào bóng
    return None if f is None else bb[3] - 1 - f


def steps(d, n, walk, new=False):
    s = n + 8 if walk else n
    if Path(d) == M.MOBS:                       # khuôn gốc hay khuôn ảo phóng to (mob_sheets.SCALED)
        im, fx = M.load(n, walk)
    else:
        im = Image.open(Path(d) / f'{s}.png').convert('RGBA')
        fx = M.parse(Path(d) / f'{s + (0 if walk else 9)}.fx.bytes')
    return [gap(P.frame(im, fx, 0, k), new) for k in range(len(fx['acts'][0]['steps']))]


def line(name, g):
    ok = [x for x in g if x is not None]
    med = st.median(ok) if ok else None
    return med, f'{name}: trung vị {med}, {min(ok) if ok else "-"}..{max(ok) if ok else "-"}, không đo được {len(g) - len(ok)}/{len(g)}'


def main(d, n, base):
    worst = 0
    for walk, label in ((False, 'đứng'), (True, 'đi')):
        mn, a = line('mới', steps(d, n, walk, True))
        mb, b = line('khuôn', steps(M.MOBS, base, walk))
        diff = None if mn is None or mb is None else mn - mb
        worst = max(worst, diff or 0)
        print(f'{label:5s} {a} | {b} | cao hơn khuôn {diff}')
    return worst


if __name__ == '__main__':
    sys.exit(1 if main(sys.argv[1], int(sys.argv[2]), int(sys.argv[3])) > 2 else 0)
