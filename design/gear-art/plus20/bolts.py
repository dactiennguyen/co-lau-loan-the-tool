"""Mảnh sét quanh người cho vũ khí +19/+20 (docs/app/character-sprites.md#vũ-khí-17-20).

  python3.13 design/gear-art/plus20/bolts.py

Cắt nguyên từng tia sét hệ Lôi bậc 4 của Băng Long Kiếm (design/gear-art/ai/kiem_rong/wfx/wfx_89899*), không uốn cong:
5 đoạn viền lưỡi kiếm có tia đẹp × 12 khung vòng lặp. Mỗi mảnh là một dải chạy dọc dây cung của đoạn viền, từ 9 điểm ảnh
trong mép kiếm ra 40 điểm ảnh ngoài; phần nằm trong kiếm bị xoá, hai đầu và mép ngoài mờ dần.
Ghi games/Assets/GameAssets/vfx/plus20/bolts.png: cột = đoạn viền, hàng = khung, mọi ô cùng cỡ (mảnh nằm giữa ô).
Màu ghi thẳng (không nhân alpha): alpha = kênh sáng nhất, màu = sét / alpha, nên vẽ bằng UI/Default ra đúng
nền × (1 − alpha) + sét. Cỡ ô in ra cuối cùng phải khớp WeaponBlazeSpec.BoltPieceWidth/Height. Cần numpy, scipy, Pillow."""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SRC = HERE.parent / 'ai/kiem_rong/wfx'
OUT = ROOT / 'games/Assets/GameAssets/vfx/plus20/bolts.png'
sys.path.insert(0, str(HERE.parent))
import compose as C  # noqa: E402

SHEET, TIER, FRAMES = 89800, '4', 12
# đoạn viền frame 0 của 89800 (chỉ số điểm trên viền, bước 1 px) có tia sạch; phần chuôi 112–350 không dùng được
WINDOWS = ((4, 72), (38, 108), (352, 420), (395, 465), (440, 512))
INSIDE, OUTSIDE, PAD = -9, 40, 22   # hàng: từ 9 px trong mép kiếm tới 40 px ngoài; cột thừa mỗi đầu
GAIN = 1.15


def outline(mask, close, smooth):
    """Viền ngoài bước 1 px, đã lấp khe lõm; trả (điểm, pháp tuyến hướng ra)."""
    p = close * 3 + 60
    m = np.pad(mask, p)
    yy, xx = np.ogrid[-close:close + 1, -close:close + 1]
    m = nd.binary_closing(m, xx * xx + yy * yy <= close * close)
    m = nd.binary_fill_holes(m)
    lab, n = nd.label(m)
    m = lab == 1 + np.argmax(nd.sum(m, lab, range(1, n + 1)))
    nxt = {}
    for y, x in zip(*np.nonzero(m)):
        if not m[y - 1, x]: nxt.setdefault((x, y), []).append((x + 1, y))
        if not m[y, x + 1]: nxt.setdefault((x + 1, y), []).append((x + 1, y + 1))
        if not m[y + 1, x]: nxt.setdefault((x + 1, y + 1), []).append((x, y + 1))
        if not m[y, x - 1]: nxt.setdefault((x, y + 1), []).append((x, y))
    q0 = min(nxt)
    c = [q0]
    q = nxt[q0].pop()
    while q != q0:
        c.append(q)
        q = nxt[q].pop()
    c = nd.gaussian_filter1d(np.array(c, float), smooth, axis=0, mode='wrap') - p
    d = np.r_[0, np.cumsum(np.hypot(*np.diff(np.r_[c, c[:1]], axis=0).T))]
    s = np.linspace(0, d[-1], int(d[-1]), endpoint=False)
    cc = np.r_[c, c[:1]]
    c = np.c_[np.interp(s, d, cc[:, 0]), np.interp(s, d, cc[:, 1])]
    if np.sum(c[:, 0] * np.roll(c[:, 1], -1) - np.roll(c[:, 0], -1) * c[:, 1]) < 0: c = c[::-1]
    t = np.roll(c, -3, 0) - np.roll(c, 3, 0)
    t /= np.hypot(*t.T)[:, None]
    return c, np.c_[t[:, 1], -t[:, 0]]


def main():
    wfx = json.loads((SRC / 'wfx_89899.json').read_text())
    page = np.asarray(Image.open(SRC / 'wfx_89899_lightning.png').convert('RGB')).astype(float) / 255
    frames, _, img, _ = C.meta(SHEET)
    x, y, w, h = frames[0]
    edge, normal = outline(np.asarray(img.crop((x, y, x + w, y + h)))[..., 3] > 100, 10, 3)
    tree = cKDTree(edge)
    loop = wfx['elements']['lightning']['loop'][TIER]
    rows = np.arange(INSIDE, OUTSIDE)

    def cut(f, win):
        rx, ry, rw, rh = loop[f]['rect']
        ox, oy = loop[f]['origin']
        cell = page[ry:ry + rh, rx:rx + rw]
        a, b = edge[win[0]], edge[win[1]]
        u = (b - a) / np.hypot(*(b - a))
        o = np.array([u[1], -u[0]])
        top = ((edge[win[0]:win[1]] - a) @ o).max()
        cols = np.arange(-PAD, np.hypot(*(b - a)) + PAD)
        gx = a[0] + u[0] * cols[None] + o[0] * (rows[:, None] + top)
        gy = a[1] + u[1] * cols[None] + o[1] * (rows[:, None] + top)
        q = np.dstack([nd.map_coordinates(cell[..., k], [gy - oy, gx - ox], order=1, cval=0) for k in range(3)])
        pts = np.c_[gx.ravel(), gy.ravel()]
        dist, near = tree.query(pts)
        side = ((pts - edge[near]) * normal[near]).sum(1)
        out = np.where(side > 0, dist, -dist).reshape(gx.shape)
        keep = np.clip((out - .5) / 2, 0, 1)
        n = len(cols)
        ends = np.clip(np.minimum(np.arange(n), n - 1 - np.arange(n)) / 10, 0, 1)
        fade = np.clip((OUTSIDE - rows) / 6, 0, 1)
        return np.clip(q * (keep * ends[None] * fade[:, None])[..., None] * GAIN, 0, 1)

    pieces = [[cut(f, win) for f in range(FRAMES)] for win in WINDOWS]
    cw = max(p.shape[1] for col in pieces for p in col)
    ch = OUTSIDE - INSIDE
    atlas = np.zeros((ch * FRAMES, cw * len(WINDOWS), 4))
    for i, col in enumerate(pieces):
        for f, p in enumerate(col):
            left = i * cw + (cw - p.shape[1]) // 2
            alpha = p.max(2)
            rgb = np.where(alpha[..., None] > 0, p / np.maximum(alpha[..., None], 1e-6), 0)
            atlas[f * ch:(f + 1) * ch, left:left + p.shape[1]] = np.dstack([rgb, alpha])
    OUT.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray((atlas * 255 + .5).astype(np.uint8), 'RGBA').save(OUT, optimize=True)
    print(f'{OUT.relative_to(ROOT)}: ô {cw} × {ch}, {len(WINDOWS)} cột × {FRAMES} hàng, hàng đầu = {INSIDE}')


if __name__ == '__main__':
    main()
