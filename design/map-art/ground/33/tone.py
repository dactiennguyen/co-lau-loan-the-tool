"""M33: chỉnh màu vách, mép Codex vẽ về khoảng màu đá của map gốc (chủ game 30/12: "màu đá AI quá, xem các map đầu").
Đá M8, M13 đo được: sắc 42° (xám ấm), độ rực 0,12–0,17, sáng 0,36–0,58, không có mảng tối dưới 0,25. Vách Codex: xanh ngọc,
rực 0,55, sáng 0,25, nửa ảnh tối. Mỗi lớp màu (đá, rêu, rễ, tím) một đường cong mượt cho cả ảnh, trộn mềm theo sắc,
không đổi từng điểm theo thứ hạng (vỡ hạt).
python3.13 tone.py [sắc đá, mặc định 70]  : wall_codex.png -> wall.png, edge_codex.png -> edge.png (mép: tách nền xanh ở đây, ghi RGBA)"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

HERE = Path(__file__).parent
HUE = float(sys.argv[1]) if len(sys.argv) > 1 else 70.0   # chủ game chọn đá xám ngả xanh rêu (70°) hơn xám ấm M8, M13 (42°)


def hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(-1), a.min(-1); d = mx - mn + 1e-6
    h = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return h, np.where(mx > 0, d / (mx + 1e-6), 0), mx


def rgb(h, s, v):
    c = v * s; x = c * (1 - np.abs(h / 60 % 2 - 1)); m = v - c; k = (h // 60).astype(int) % 6
    z = np.zeros_like(h)
    t = [(c, x, z), (x, c, z), (z, c, x), (z, x, c), (x, z, c), (c, z, x)]
    out = np.zeros(h.shape + (3,))
    for i, (a, b, cc) in enumerate(t):
        sel = k == i
        out[sel] = np.stack([a, b, cc], -1)[sel]
    return out + m[..., None]


def bump(h, c, w):                                  # trọng số mềm quanh sắc c, nửa rộng w
    d = np.abs((h - c + 180) % 360 - 180)
    return np.clip(1 - (d - w) / 20, 0, 1)


def tone(a, solid):
    h, s, v = hsv(a)
    st = solid & (bump(h, 180, 45) * (s < .75) > .5)
    lo, hi = np.percentile(v[st], 4), np.percentile(v[st], 96)
    q = np.clip((v - lo) / (hi - lo), 0, 1)
    vs = .29 + .37 * q ** .8                        # đá: 0,29 (nét) … 0,66 (mặt sáng), giữa ~0,49 như M8, M13
    stone = rgb(np.full_like(h, HUE), .07 + .10 * np.clip(s / .6, 0, 1), vs)
    moss = rgb(82 + (h - 70) * .4, np.clip(s * .80, 0, .62), np.clip(.20 + v * 1.05, 0, .82))
    root = rgb(h, np.clip(s * .75, 0, .5), np.clip(.18 + v * .95, 0, .70))
    purp = rgb(h, s * .55, np.clip(.15 + v, 0, .80))
    wm = bump(h, 75, 32) * np.clip((s - .25) / .15, 0, 1)
    wr = bump(h, 28, 16) * np.clip((s - .25) / .15, 0, 1) * (1 - wm)
    wp = bump(h, 275, 40) * np.clip((s - .15) / .15, 0, 1) * (1 - wm) * (1 - wr)
    ws = 1 - wm - wr - wp
    return stone * ws[..., None] + moss * wm[..., None] + root * wr[..., None] + purp * wp[..., None]


w = np.asarray(Image.open(HERE / 'wall_codex.png').convert('RGB')) / 255.
Image.fromarray((tone(w, np.ones(w.shape[:2], bool)) * 255).round().astype('uint8')).save(HERE / 'wall.png')
e = np.asarray(Image.open(HERE / 'edge_codex.png').convert('RGB')).astype(float)
g = e[..., 1] - np.maximum(e[..., 0], e[..., 2]); al = 1 - np.clip((g - 12) / 110, 0, 1)
e[..., 1] = np.where(g > 0, np.maximum(e[..., 0], e[..., 2]) + np.minimum(g, 6), e[..., 1])
t = tone(e / 255., al > .5)
Image.fromarray(np.dstack([t * 255, al * 255]).round().clip(0, 255).astype('uint8'), 'RGBA').save(HERE / 'edge.png')
print('vách, mép -> sắc đá', HUE)
