"""Icon túi đồ 151 không răng cưa: 6 vũ khí (i347–351, i400) và bộ Long Khải (i352–359), cắt từ bản vẽ khổ lớn.

    /opt/homebrew/bin/python3.13 design/gear-art/icons151_soft.py BẢNG.png [install [số icon ...]]

Thay weapon_icon_clean.build và set151/icon_cut.cut cho các icon này. Cách cũ kẻ viền SAU khi thu về 96 px (MaxFilter 3) hoặc
nắn lại alpha ở 96 px nên viền ra bậc thang; khung thẻ cũ còn đốm trắng ở mép. Ở đây viền kẻ ở khổ lớn (Z điểm cho 1 điểm
icon) theo khoảng cách, thu MỘT lần với màu nhân alpha, thẻ lấy từ design/icon-art/cards.py.
"""
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
for d in (HERE, HERE / 'set151', ROOT / 'design' / 'icon-art', ROOT / 'design' / 'pet-chest'):
    sys.path.insert(0, str(d))
import clean151 as CL  # noqa: E402
import gear_art as GA  # noqa: E402
import weapon_icon_clean as W  # noqa: E402
from cards import card, image  # noqa: E402
from sets import SET151, SLOTS151  # noqa: E402
from wing_cut import calm  # noqa: E402

ITEMS = ROOT / 'games' / 'Assets' / 'GameAssets' / 'items'
Z = 10
LUM = np.array([.3, .59, .11])
WEAPON_INK = {347: (66, 18, 20), 348: (58, 24, 44), 349: (66, 28, 20), 350: (72, 28, 18), 351: (26, 30, 62), 400: (72, 26, 22)}
KHAI = dict(zip(range(352, 360), SLOTS151))
KHAI_INK = (28, 30, 58)


def weapon(n):
    """Bản vẽ của vũ khí trên lưới 96·Z, đúng góc, cỡ, chỗ của icon đang dùng."""
    src, (ang, size, dx, dy) = next((W.AI / k / s, p) for k, (m, s, p) in W.ICONS.items() if m == n)
    m = Image.open(src).convert('RGBA')
    k = size * Z / m.width
    m = m.convert('RGBa').resize((round(m.width * k), round(m.height * k)), Image.LANCZOS).rotate(ang, Image.BICUBIC, expand=True).convert('RGBA')
    c = Image.new('RGBA', (96 * Z, 96 * Z))
    c.alpha_composite(m, (max(0, round((48 + dx) * Z - m.width / 2)), max(0, round((48 + dy) * Z - m.height / 2))),
                      (max(0, -round((48 + dx) * Z - m.width / 2)), max(0, -round((48 + dy) * Z - m.height / 2))))
    W.S = Z
    return CL.clean(W.fill_gaps(mend(c) if n == 347 else c), Z, **{**CL.WEAPON, 'ring': .5})       # bỏ quầng sáng quanh lưỡi kiếm


def mend(c):
    """Lấp chỗ bán trong suốt nằm lọt trong hình (tách nền magenta ăn vào mảng hồng của lông bút) bằng màu quanh nó."""
    a = np.asarray(c).astype(float)
    al = a[..., 3]
    lab, k = nd.label(al < 250)
    rim = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]])))
    size = nd.sum(np.ones_like(al), lab, range(k + 1))
    gap = np.isin(lab, [i for i in range(1, k + 1) if i not in rim and size[i] < (16 * Z) ** 2 and nd.minimum(al, lab, i) < 250])
    if not gap.any():
        return c
    w = (al / 255) ** 4                                            # màu của điểm càng trong càng không tin được
    near = lambda v: nd.gaussian_filter(v, Z * 1.2)
    fill = np.dstack([near(a[..., j] * w) for j in range(3)]) / np.maximum(near(w), 1e-4)[..., None]
    t = w[..., None]
    a[..., :3] = np.where(gap[..., None], a[..., :3] * t + fill * (1 - t), a[..., :3])
    a[..., 3] = np.where(gap, 255, al)
    return Image.fromarray(a.round().astype(np.uint8), 'RGBA')


def khai(n):
    """Một món của lưới Codex (cột trái là dáng đứng mẫu; 8 món xếp 3 cột) trên lưới 96·Z."""
    g = np.asarray(Image.open(HERE / 'ai/bang_long/icons/a/codex_1.png').convert('RGB')).astype(float)
    i = n - 352
    x0, y0, c = 512 + i % 3 * 341, i // 3 * 341, 341
    a = g[y0:y0 + c, x0:x0 + c]
    far = np.sqrt(((a - [255, 0, 255]) ** 2).sum(-1))
    body = far > 110
    lab, k = nd.label(body)
    size = nd.sum(body, lab, range(1, k + 1))
    body = np.isin(lab, 1 + np.where(size > size.max() * .02)[0])
    core = nd.binary_erosion(body)
    i = nd.distance_transform_edt(~core, return_distances=False, return_indices=True)
    rgb = a[i[0], i[1]]
    ys, xs = np.where(body)
    im = Image.fromarray(np.dstack([rgb, body * 255]).astype(np.uint8), 'RGBA').crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    base = dict(zip(SLOTS151, SET151['a']['icon_base']))[KHAI[n]]
    group = {'nhan': 'nhan', 'day_chuyen': 'day'}.get(KHAI[n], KHAI[n].split('_')[-1])
    b = GA.content(base, group)[1].getbbox()
    side = min(82, max(b[2] - b[0], b[3] - b[1], 72))
    k = side * Z / max(im.size)
    im = im.convert('RGBa').resize((round(im.width * k), round(im.height * k)), Image.LANCZOS).convert('RGBA')
    c = Image.new('RGBA', (96 * Z, 96 * Z))
    w, h = im.size
    at = lambda m, s: min(max(round(m * Z - s / 2), 7 * Z), 89 * Z - s)
    c.alpha_composite(im, (at((b[0] + b[2]) / 2, w), at((b[1] + b[3]) / 2, h)))
    return c


def soft(c, ink, line, sharp=.3, **kw):
    """Lưới 96·Z -> lớp món 96 px: viền `ink` dày `line` điểm icon quanh món, thu một lần, dịu màu, nét nhẹ không quầng."""
    a = np.asarray(c).astype(float)
    al = nd.gaussian_filter(a[..., 3], Z * .35)                    # nắn gợn của bản vẽ trước khi kẻ viền
    body = al > 128
    core = nd.binary_erosion(a[..., 3] > 200, iterations=2)
    i = nd.distance_transform_edt(~core, return_distances=False, return_indices=True)
    rgb = a[..., :3][i[0], i[1]]
    out = nd.distance_transform_edt(~body)
    rgb = np.where(body[..., None], rgb, np.array(ink, float))
    w = np.clip(line * Z + .5 - out, 0, 1)
    plane = lambda v: np.asarray(Image.fromarray(v.astype(np.float32)).resize((96, 96), Image.HAMMING))
    k = np.clip(plane(w), 0, 1)
    q = np.dstack([plane(rgb[..., j] * w) for j in range(3)]) / np.maximum(k, 1e-3)[..., None]
    q = calm(np.dstack([np.clip(q, 0, 255), k * 255]), dict(colour=.95, **kw))
    l = q[..., :3] @ LUM
    flat = np.where(k > .99, l, nd.gaussian_filter(l, 1))
    new = np.clip(l + sharp * 2 * (l - nd.gaussian_filter(flat, 1)), nd.minimum_filter(l, 3), nd.maximum_filter(l, 3))
    q[..., :3] = np.clip(q[..., :3] * np.where(k > .99, np.maximum(new, 1) / np.maximum(l, 1), 1)[..., None], 0, 255)
    return q


def build(n):
    if n in KHAI:
        q = soft(khai(n), KHAI_INK, .7, violet=-10)                # giảm rực trong Lab làm xanh lam ngả chàm: kéo lại
        name = {'nhan': 'tim', 'day_chuyen': 'tim'}.get(KHAI[n], KHAI[n].split('_')[-1])
    else:
        q = soft(weapon(n), WEAPON_INK[n], 1.2, violet=-10 if n == 351 else 0)
        name = 'vukhi'
    inner = np.zeros((96, 96))
    inner[6:90, 6:90] = 1                                          # món dài bị cắt ở mép trong của thẻ, không đè lên khung
    q[..., 3] *= inner
    ic = image(card(name)).convert('RGBA')
    ic.alpha_composite(Image.fromarray(q.round().astype(np.uint8), 'RGBA'))
    return ic


def main(out, install, only):
    ns = list(WEAPON_INK) + list(KHAI)
    b = Image.new('RGBA', (7 * 296, 4 * 296 + 20), (225, 235, 245, 255))
    for i, n in enumerate(ns):
        ic = build(n)
        p = ITEMS / f'i{n}.png'
        for r, im in enumerate((Image.open(p).convert('RGBA'), ic)):
            b.alpha_composite(im.resize((288, 288), Image.NEAREST), (i % 7 * 296 + 4, (i // 7 * 2 + r) * 296 + i // 7 * 20))
        if install and (not only or n in only):
            ic.save(p)
            subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(p), '-o', str(ROOT / f'data/icons/i{n}.webp')], check=True)
    b.save(out, dpi=(144, 144))


if __name__ == '__main__':
    main(sys.argv[1], 'install' in sys.argv, [int(v) for v in sys.argv[3:]])
