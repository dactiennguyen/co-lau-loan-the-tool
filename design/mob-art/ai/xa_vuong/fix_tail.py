"""Vạn Độc Xà Vương: giữa khúc đuôi vàng và bóng dưới thân còn dải cam hồng (nền magenta lẫn vào mép vàng khi tách nền). Boss không
có màu cam đỏ hợp lệ ở 30 % dưới mỗi khung (miệng đỏ ở trên đầu), nên điểm sắc 330–30° có S > 0,3 ở đó tô về vàng tối của bụng
(sắc 38°, giữ độ sáng). Chạy lại sau mỗi lần `mob_job.py build m33 xa_vuong`, cho cả tấm trận (102510) và tấm đi (102518).

Thêm: Codex để quầng tím mờ giữa các mũi chĩa, tách nền xong thành đốm tím hồng (khung 6–8). Boss không có màu tím: điểm sắc
265–340° có S > 0,4, V > 0,43 (viền tím than không đụng) lấy màu trung vị các điểm không tím quanh nó (bán kính 2), quanh đó trống thì xoá."""
import colorsys
import sys
from pathlib import Path

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402

M.MOBS = HERE / 'out'
for n, walk in ((102510, False), (102510, True)):
    im, fx = M.load(n, walk)
    im = im.convert('RGBA')
    px = im.load()
    fixed = 0
    for fx0, fy0, w, h in fx['frames']:
        for y in range(fy0 + int(h * 0.7), fy0 + h):
            for x in range(fx0, fx0 + w):
                r, g, b, a = px[x, y]
                if not a:
                    continue
                hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                if s > 0.3 and v > 0.25 and (hh * 360 >= 330 or hh * 360 <= 30):
                    rr, gg, bb = colorsys.hsv_to_rgb(38 / 360, max(s, 0.75), v)
                    px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
                    fixed += 1
    violet = lambda p: p[3] and colorsys.rgb_to_hsv(p[0] / 255, p[1] / 255, p[2] / 255)[1] > 0.4 and \
        265 <= colorsys.rgb_to_hsv(p[0] / 255, p[1] / 255, p[2] / 255)[0] * 360 <= 340 and max(p[:3]) > 110
    spots = [(x, y) for y in range(im.height) for x in range(im.width) if violet(px[x, y])]
    src = {q: px[q] for q in spots}
    gone = 0
    for x, y in spots:
        near = [px[x + i, y + j] for j in range(-2, 3) for i in range(-2, 3)
                if 0 <= x + i < im.width and 0 <= y + j < im.height and (x + i, y + j) not in src and px[x + i, y + j][3] > 128]
        if len(near) >= 6:
            px[x, y] = tuple(sorted(q[c] for q in near)[len(near) // 2] for c in range(3)) + (src[(x, y)][3],)
        else:
            px[x, y] = (0, 0, 0, 0)
            gone += 1
    print(len(spots), 'điểm tím,', gone, 'xoá')
    name = f'{n + 8}.png' if walk else f'{n}.png'
    im.save(M.MOBS / name)
    print(name, 'tô lại', fixed, 'điểm')
