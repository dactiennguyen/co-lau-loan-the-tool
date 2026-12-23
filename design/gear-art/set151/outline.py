"""Viền tối như đồ gốc (09/12): đo trên tấm 51/101, đồ gốc có 20–46 % điểm tối (V < 0.3), chủ yếu là viền ngoài dày nâu đen;
đồ 151 do Codex vẽ có viền mảnh cùng màu mảng (0.3–14 %), ở cỡ thật nhìn nhoè và "AI". Hạ sáng viền ngoài (2 điểm sát nền
trong suốt) và nét trong (điểm tối hẳn hơn hàng xóm), giữ nguyên màu mảng (hạ sáng cả hình thì màu đục, vàng ngả ô liu).

  darken(ảnh RGBA cỡ game) -> ảnh mới;   /usr/bin/python3 set151/outline.py <vào.png> <ra.png>
"""
import colorsys
import sys

from PIL import Image

LINE = 0.32     # hệ số sáng của viền ngoài (độ rực ×1.1)
INNER = 0.6     # hệ số sáng của nét trong
NEAR = ((1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2))


def _tone(c, vm, sm):
    r, g, b, a = c
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    r, g, b = colorsys.hsv_to_rgb(h, min(1, s * sm), v * vm)
    return round(r * 255), round(g * 255), round(b * 255), a


def darken(im, line=LINE, inner=INNER):
    im = im.convert('RGBA')
    w, h = im.size
    p = im.load()
    o = im.copy()
    q = o.load()
    for y in range(h):
        for x in range(w):
            c = p[x, y]
            if c[3] == 0:
                continue
            if any(not (0 <= x + dx < w and 0 <= y + dy < h) or p[x + dx, y + dy][3] < 128 for dx, dy in NEAR):
                q[x, y] = _tone(c, line, 1.1)
                continue
            lum = c[0] + c[1] + c[2]
            for dx, dy in NEAR[:4]:
                n = p[x + dx, y + dy]
                if n[3] > 128 and n[0] + n[1] + n[2] - lum > 150:
                    q[x, y] = _tone(c, inner, 1.0)
                    break
    return o


if __name__ == '__main__':
    darken(Image.open(sys.argv[1])).save(sys.argv[2])
