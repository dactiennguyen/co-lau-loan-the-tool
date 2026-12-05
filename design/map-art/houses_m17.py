"""Nhà cho M17 Mẫu Sơn (bản cũ: nguyên nhà gốc đổi màu, chưa làm lại thành tổ hợp mới như M16).
Chạy sau build_layouts.py và recolor_m16_m17.py:
  python3 design/map-art/houses_m17.py
Thêm ô vào cuối out/19.png, đặt nhà vào out/M17.bin, ghi out/houses17.png.
Xem docs/remake/map-art.md#3-vẽ-nhà."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from kitbash import OUT, build, grab, preview, rc

# Mẫu Sơn: gỗ nâu sẫm, rơm xỉn, vải chàm, tường trình đất ấm; giữ đèn đỏ.
DARK_WOOD = ('rot', 0, 0.9, 0.82, 0.0)
DULL_THATCH = ('rot', -4, 0.82, 0.95, 0.0)
BAMBOO = ('tint', 34, 0.75, 0.05, 0.92, 0.0)     # tre xanh ngọc -> tre già nâu vàng


def stilt17():
    """Nhà gỗ mái rơm tileset 4 (M13): gỗ sẫm, rơm xỉn."""
    im = grab('M13', 10, 12, 66, 69)
    return rc(im, [(None, 40, 60, lambda h, s, v: s > 0.5 and v > 0.6, DULL_THATCH),
                   (None, 10, 40, None, DARK_WOOD)])


def bamboo17():
    """Nhà tre hai tầng tileset 9 (M4): tre xanh ngọc thành tre già."""
    im = grab('M4', 15, 18, 74, 78)
    return rc(im, [(None, 115, 205, lambda h, s, v: s > 0.12, BAMBOO)])


def aframe17():
    """Nhà mái rơm chữ A tileset 9 (M4): khung đỏ thành gỗ sẫm, rơm xỉn."""
    im = grab('M4', 2, 5, 54, 58)
    return rc(im, [(None, 350, 15, lambda h, s, v: s > 0.4, ('tint', 22, 0.8, 0.0, 0.8, 0.0)),
                   (None, 38, 60, lambda h, s, v: s > 0.45, DULL_THATCH)])


def rammed17():
    """Nhà trình tường mái rơm tileset 13 (M2): tường đất, rơm xỉn."""
    im = grab('M2', 23, 25, 43, 48)
    return rc(im, [(None, 38, 60, lambda h, s, v: s > 0.45, DULL_THATCH)])


if __name__ == '__main__':
    OUT.mkdir(exist_ok=True)
    m17 = {'stilt': stilt17(), 'bamboo': bamboo17(), 'aframe': aframe17(), 'rammed': rammed17()}
    preview(list(m17.values()), OUT / 'houses17.png')
    # (nhà, hàng đáy = hàng ngay trên mặt đất, cột trái)
    build('M17', 19, m17, [('bamboo', 9, 22), ('stilt', 12, 36), ('aframe', 9, 44), ('stilt', 18, 40),
                           ('rammed', 27, 87)], 72, (768, 1248))
