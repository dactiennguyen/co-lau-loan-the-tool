"""Nền gần 10058 (M16), 21/12: mây bị xén đứng ở mép phải tấm (lặp suốt map) và vạch ngang giữa trời và biển mây.
  - gỡ mảnh mây ở mép phải, đặt một đám mây trọn vẹn (lấy từ đám mây thứ hai, lật, thu 0,8) vắt qua mép: phần thừa quấn sang mép trái
  - biển mây đổi dần từ màu đáy trời (10057) sang màu của nó trong FADE px thay vì bắt đầu bằng một vạch; núi, đảo nhô lên khỏi vạch
    giữ nguyên. Không làm mờ bằng alpha: trong game nền xa chỉ phủ tới hàng 316 của tấm này (SEAM), dưới đó là đen.
Chạy: python3.13 bg_fix_2112.py <10058.png cũ> <10058.png mới> <10057.png>"""
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

HORIZON, FADE, SEAM = 300, 110, 316
im = Image.open(sys.argv[1]).convert('RGBA')
a = np.asarray(im).astype(float)
H, W = a.shape[:2]
# mây
sky, n = nd.label(a[:HORIZON, :, 3] > 8)
cut = sky[:, W - 1]
for k in np.unique(cut[cut > 0]):
    ys, xs = np.nonzero(sky == k)
    if ys.max() < 215:
        a[:HORIZON][nd.binary_dilation(sky == k, iterations=2)] = 0
cloud = sky[80, 680]
ys, xs = np.nonzero(sky == cloud)
c = Image.fromarray(a[ys.min():ys.max() + 1, xs.min():xs.max() + 1].astype('uint8'), 'RGBA').transpose(Image.FLIP_LEFT_RIGHT)
c = np.asarray(c.convert('RGBa').resize((round(c.width * .8), round(c.height * .72)), Image.LANCZOS).convert('RGBA')).astype(float)
x0, y0 = W - 95, 128
for i in range(c.shape[1]):
    col = a[y0:y0 + c.shape[0], (x0 + i) % W]
    m = c[:, i, 3] > col[:, 3]
    col[m] = c[m, i]
# vạch chân trời: núi, đảo nhô qua vạch khoanh tay (màu núi gần màu mây nên tách theo màu bị lem)
KEEP = [
    [(222, 290), (222, 300), (230, 305), (230, 325), (245, 345), (262, 387), (272, 372), (280, 395), (292, 430), (302, 427), (306, 385),
     (318, 350), (325, 330), (347, 312), (352, 300), (352, 290)],
    [(524, 285), (522, 318), (505, 325), (492, 333), (484, 350), (474, 362), (468, 440), (740, 440), (716, 412), (695, 400), (682, 370),
     (664, 358), (669, 345), (660, 337), (610, 337), (604, 330), (598, 305), (590, 285)],
    [(828, 285), (820, 300), (812, 322), (797, 328), (775, 346), (795, 350), (780, 354), (738, 376), (760, 386), (764, 400), (776, 440),
     (944, 440), (957, 402), (959, 376), (940, 364), (926, 350), (905, 352), (890, 341), (876, 330), (868, 310), (866, 285)],
    [(370, 377), (386, 383), (410, 385), (423, 400), (416, 430), (402, 440), (340, 440), (331, 420), (350, 400)],
]
m = Image.new('L', (W, H), 0)
for q in KEEP:
    ImageDraw.Draw(m).polygon(q, fill=255)
mask = nd.gaussian_filter(np.asarray(m).astype(float) / 255, 1.6)
y = np.arange(H)[:, None] - HORIZON
x = np.arange(W)[None] / W * 2 * np.pi
t = np.clip((y + (14 * np.sin(x * 3) + 8 * np.sin(x * 7 + 1)) * np.clip(y / 40, 0, 1)) / FADE, 0, 1)
t = t * t * (3 - 2 * t)
k = np.maximum(t, mask)[..., None]
sky_rgb = np.asarray(Image.open(sys.argv[3]).convert('RGB')).astype(float)[-6:].mean((0, 1))
low = np.arange(H) >= HORIZON
a[low, :, :3] = (sky_rgb * (1 - k) + a[..., :3] * k)[low]
# HORIZON → SEAM: nền xa còn nằm dưới, hiện dần cho khỏi lộ mép; từ SEAM trở xuống đặc hẳn
rise = np.clip((np.arange(H) - HORIZON) / (SEAM - 2 - HORIZON), 0, 1)[:, None]
a[low, :, 3] = (255 * np.maximum(rise, mask))[low]
Image.fromarray(a.clip(0, 255).round().astype('uint8'), 'RGBA').save(sys.argv[2], optimize=True)
