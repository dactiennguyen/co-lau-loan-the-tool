"""Thu bản vẽ khổ lớn của Codex thành icon rương cánh (i408 Phi Vũ, i409 Thiên Dực) như icon rương gốc i324–i327:
mép mượt, viền nâu sẫm ~2 px, màu không chói.

    /opt/homebrew/bin/python3.13 design/pet-chest/wing_cut.py OUT.png [install]

Cách cũ (chest_icon.shrink: UnsharpMask 90 % rồi nắn alpha 50..210) làm viền răng cưa và màu nhựa; viền đỏ 6 px của Thiên
Dực thu 10 lần chỉ còn nửa điểm nên mất hẳn. Ở đây mọi việc với mép làm ở khổ lớn, thu nhỏ MỘT lần, không nắn alpha nữa.
"""
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd
from skimage import color

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / 'design' / 'icon-art'))
from cards import card, image  # noqa: E402
from icon import LIMIT, LIMIT_HUE  # noqa: E402

ITEMS = ROOT / 'games' / 'Assets' / 'GameAssets' / 'items'
# ink: màu viền ngoài đo ở i326 (rương tím) và i327 (rương đỏ); line: bề dày viền muốn có (px ở cỡ 96); own: viền Codex đã vẽ sẵn (px khổ lớn)
CHEST = {408: dict(src='phi_vu/r2/codex_1.png', ink=(60, 27, 40), line=1.7, own=13, colour=0.95, sharp=0.3, violet=9),
         409: dict(src='thien_duc/codex_2.png', ink=(80, 36, 18), line=1.7, own=7, colour=0.92, sharp=0.3)}
BOX = (84, 84)


def cut(n):
    c = CHEST[n]
    a = np.asarray(Image.open(HERE / 'ai' / c['src']).convert('RGB')).astype(float)
    far = np.sqrt(((a - [255, 0, 255]) ** 2).sum(-1))
    lab, k = nd.label(far < 80)
    size = nd.sum(np.ones_like(lab), lab, range(k + 1))
    mid = nd.median(far, lab, range(k + 1))
    body = ~np.isin(lab, [i for i in range(1, k + 1) if size[i] > 150 and mid[i] < 40])     # nền + lỗ giữa cánh và rương, không lấy vệt sáng tím trên nắp
    lab, k = nd.label(body)
    body = lab == 1 + int(np.argmax(nd.sum(body, lab, range(1, k + 1))))
    core = nd.binary_erosion(body, iterations=4)                             # bỏ 4 px lẫn màu nền tách
    ys, xs = np.where(body)
    s = min(BOX[0] / np.ptp(xs), BOX[1] / np.ptp(ys))
    for _ in range(2):                                                       # viền thêm làm món to ra: tính lại tỉ lệ
        grow = max(0, c['line'] / s - c['own'])
        s = min(BOX[0] / (np.ptp(xs) + 2 * grow), BOX[1] / (np.ptp(ys) + 2 * grow))
    out = nd.distance_transform_edt(~body)
    near = nd.distance_transform_edt(~core, return_distances=False, return_indices=True)
    rgb = a[near[0], near[1]]
    inside = nd.distance_transform_edt(body)
    # viền ngoài = dải `own` px trong mép (chỉ điểm tối) + phần nới ra, cùng một màu nâu sẫm
    lum = rgb @ [.3, .59, .11]
    rim = np.clip((c['own'] + 3 - inside) / 3, 0, 1) * np.clip((110 - lum) / 40, 0, 1)
    rgb += (np.array(c['ink'], float) - rgb) * np.where(body, rim, 1)[..., None]
    alpha = np.clip(grow + .5 - out, 0, 1)
    return shrink(np.dstack([rgb, alpha * 255]), s, c)


def shrink(p, s, c):
    """Thu một lần về lưới 96 px, đặt giữa ô; màu nhân alpha nên mép không lẫn nền."""
    ys, xs = np.where(p[..., 3] > 127)
    cx, cy = (xs.min() + xs.max() + 1) / 2, (ys.min() + ys.max() + 1) / 2
    half = 48 / s
    box = (cx - half, cy - half, cx + half, cy + half)
    pad = 400
    p = np.pad(p, ((pad, pad), (pad, pad), (0, 0)))
    w = p[..., 3] / 255
    plane = lambda v: np.asarray(Image.fromarray(v.astype(np.float32)).resize((96, 96), Image.HAMMING, box=[b + pad for b in box]))
    al = np.clip(plane(w), 0, 1)
    rgb = np.dstack([plane(p[..., i] * w) for i in range(3)]) / np.maximum(al, 1e-3)[..., None]
    im = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), al * 255]).round().astype(np.uint8), 'RGBA')
    q = calm(np.asarray(im).astype(float), c)
    # nét nhẹ: một hệ số cho cả ba kênh, kẹp trong min/max 3×3 nên không sinh quầng
    lum = q[..., :3] @ [.3, .59, .11]
    full = np.where(al > .99, lum, np.nan)
    flat = np.where(np.isnan(full), lum, full)
    new = np.clip(lum + c['sharp'] * 2 * (lum - nd.gaussian_filter(flat, 1)), nd.minimum_filter(lum, 3), nd.maximum_filter(lum, 3))
    q[..., :3] = np.clip(q[..., :3] * (np.maximum(new, 1) / np.maximum(lum, 1))[..., None], 0, 255)
    return Image.fromarray(q.round().astype(np.uint8), 'RGBA')


def calm(q, c):
    """Chặn độ rực như icon.grade nhưng giữ sắc tím (grade đổi tím sang chàm); `violet` kéo tím chàm về tím của i326."""
    L, x, y = np.moveaxis(color.rgb2lab(q[..., :3] / 255), -1, 0)
    ch, h = np.hypot(x, y), np.degrees(np.arctan2(y, x)) % 360
    turned = np.interp(h, [0, 285, 296, 330, 360], [0, 285, 296 + c.get('violet', 0), 330, 360])
    h += (turned - h) * np.clip((ch - 20) / 20, 0, 1)                         # lông trắng ánh tím giữ nguyên
    top = np.interp(h, LIMIT_HUE, LIMIT) * c['colour']
    knee = top * .6
    soft = np.where(ch > knee, knee + (top - knee) * np.tanh((ch - knee) / (top - knee)), ch)
    x, y = soft * np.cos(np.radians(h)), soft * np.sin(np.radians(h))
    q[..., :3] = np.clip(color.lab2rgb(np.stack([L, x, y], -1)) * 255, 0, 255)
    return q


def main(out, install):
    old = [Image.open(ITEMS / f'i{n}.png').convert('RGBA') for n in (324, 325, 326, 327)]
    row = []
    for n in CHEST:
        before = Image.open(ITEMS / f'i{n}.png').convert('RGBA')
        ic = image(card('xam')).convert('RGBA')
        ic.alpha_composite(cut(n))
        row += [before, ic]
        if install:
            p = ITEMS / f'i{n}.png'
            ic.save(p)
            subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(p), '-o', str(ROOT / 'data' / 'icons' / f'i{n}.webp')], check=True)
    b = Image.new('RGBA', (4 * 396, 2 * 396 + 110), (225, 235, 245, 255))
    for i, im in enumerate(old + row):
        b.alpha_composite(im.resize((384, 384), Image.NEAREST), (i % 4 * 396 + 6, i // 4 * 396 + 6))
        b.alpha_composite(im, (i * 104 + 6, 2 * 396 + 8))
    b.save(out, dpi=(144, 144))


if __name__ == '__main__':
    main(sys.argv[1], 'install' in sys.argv)
