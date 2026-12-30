"""Icon hộp thoại NPC, ghép từ hình gốc của game hoặc vẽ mới (DRAWN): python3.13 npc_menu.py [thư mục ra].

Nút nào có hình gốc thì app dùng thẳng khoá của hình đó (ServerTextSpec.NpcMenu.Icons). Ở đây chỉ có các việc game chưa có hình riêng, các món của Thợ Rèn đổi về một
màu thẻ, và npc_card: thẻ trống của icon túi để đặt icon menu lên. Mặc định ghi vào games/Assets/GameAssets/ui.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as nd
from skimage import color

import cards
import icon

S = 96


def art(key):
    return Image.open(cards.GA / f'{key}.png').convert('RGBA')


def cutout(n, card):
    """Món của icon túi iN, bỏ thẻ: vùng khác thẻ trống, tính cả lỗ bên trong viền đen. card None: thẻ lam của
    các viên đá 167–178, lấy từ trung vị của chúng (giữa thẻ bị đá che thì lấp lỗ)."""
    a, c = cards.item(n), cards.card(card) if card else np.median([cards.item(i) for i in (167, 168, 169, 170, 173, 176, 177)], 0)
    y, x = np.mgrid[:S, :S]
    inner = np.minimum.reduce([x, S - 1 - x, y, S - 1 - y]) >= 6
    diff = np.abs(a - c)[..., :3].max(-1)
    solid = nd.binary_fill_holes((diff > (46 if card else 30)) & inner)
    # Lỗ to lộ thẻ (lòng vòng dây chuyền) thì thủng; lỗ nhỏ là mảng sáng của món.
    label, count = nd.label((diff < 30) & solid)
    if card and count:
        size = nd.sum(diff < 30, label, range(1, count + 1))
        solid &= ~np.isin(label, 1 + np.flatnonzero(size > 200))
    label, count = nd.label(solid)
    if count:
        size = nd.sum(solid, label, range(1, count + 1))
        solid = np.isin(label, 1 + np.flatnonzero(size > 30))
    soft = np.clip((diff - 10) / 60, 0, 1) * (nd.binary_dilation(solid) & inner)
    a[..., 3] = np.where(solid, 1, soft) * 255
    im = Image.fromarray(a.clip(0, 255).astype(np.uint8))
    return im.crop(im.getchannel('A').point(lambda v: 255 * (v > 20)).getbbox())


def fit(im, size):
    k = size / max(im.size)
    # Thu nhỏ bằng alpha đã nhân để mép không ám màu thẻ.
    a = np.asarray(im).astype(float)
    a[..., :3] *= a[..., 3:] / 255
    small = [Image.fromarray(a[..., i].astype(np.float32)).resize((round(im.width * k), round(im.height * k)), Image.LANCZOS) for i in range(4)]
    a = np.stack([np.asarray(c) for c in small], -1)
    alpha = a[..., 3:].clip(0, 255)
    a[..., :3] = np.where(alpha > 0, a[..., :3] * 255 / np.maximum(alpha, 1), 0)
    a[..., 3:] = alpha
    return Image.fromarray(a.clip(0, 255).astype(np.uint8))


def stack(*parts):
    """Ghép các (ảnh, cỡ, tâm x, tâm y), món sau đè món trước."""
    out = Image.new('RGBA', (S, S))
    for im, size, x, y in parts:
        im = fit(im, size)
        layer = Image.new('RGBA', (S, S))
        layer.paste(im, (round(x - im.width / 2), round(y - im.height / 2)))
        out = Image.alpha_composite(out, layer)
    return out


def arrow(angle):
    """Mũi tên vàng của game (unclassified/arrow), quay ngược chiều kim đồng hồ từ hướng sang phải."""
    im = art('unclassified/arrow')
    im = im.resize((im.width * 4, im.height * 4), Image.LANCZOS).rotate(angle, Image.BICUBIC, expand=True)
    return im.crop(im.getchannel('A').point(lambda v: 255 * (v > 20)).getbbox())


def build():
    """Mỗi hình đọc ra một việc: thứ có trước → thứ có sau (chủ game: đồ đặt cạnh nhau thì "không mang ý nghĩa")."""
    ruby, amethyst, gold, blood = cutout(461, 'tim'), cutout(463, 'tim'), cutout(9, 'xam'), cutout(10, 'xam')
    fire, water, sword, stone = cutout(18, 'xam'), cutout(20, 'xam'), cutout(115, 'vukhi'), cutout(171, None)
    hole, pet, kim, xu = art('ui/gem_hole_open'), art('unclassified/i-pet'), art('unclassified/m-kim'), art('unclassified/m-xu')
    hole = hole.crop(hole.getbbox())
    right, down, up = arrow(0), arrow(-45), arrow(45)
    return {
        'npc_card': Image.fromarray(cards.card('xam').astype(np.uint8)),
        'npc_element': stack((fire, 46, 28, 28), (water, 46, 67, 67), (down, 32, 47, 47)),
        'npc_split': stack((sword, 80, 42, 46), (stone, 42, 70, 70), (down, 30, 51, 49)),
        'npc_inlay': stack((hole, 50, 64, 64), (ruby, 42, 26, 26), (down, 30, 45, 45)),
        'npc_unsocket': stack((hole, 50, 32, 64), (ruby, 42, 70, 26), (up, 30, 51, 45)),
        'npc_gem_craft': stack((gold, 36, 25, 26), (blood, 36, 25, 70), (amethyst, 50, 66, 48), (right, 22, 43, 48)),
        'npc_gem_fuse': stack((ruby, 36, 24, 24), (ruby, 36, 24, 70), (ruby, 50, 66, 48), (right, 22, 42, 48)),
        'npc_spirit_free': stack((pet, 66, 38, 48), (right, 34, 72, 50)),
        # Các việc có icon món nhưng thẻ khác màu: chỉ đổi thẻ cho cả menu Thợ Rèn một màu.
        'npc_fuse': stack((cutout(178, None), 80, 48, 48)),
        'npc_transmute': stack((cutout(244, 'tim'), 82, 48, 48)),
        'npc_ice_sword': stack((cutout(129, 'vukhi'), 82, 48, 48)),
        'npc_ring_merge': stack((cutout(405, 'tim'), 74, 48, 48)),
        'npc_exchange': stack((kim, 46, 29, 28), (xu, 46, 67, 66), (down, 30, 48, 46)),
    }


# Vẽ mới, cả nhóm một bộ (jobs/npc_*.json): tên → (job, lần vẽ, ô) của hình chủ game đã chọn.
CHOSEN = {
    'npc_hat': ('npc_ren', 1, 1), 'npc_coat': ('npc_ren', 1, 2), 'npc_weapon': ('npc_ren', 1, 3),
    'npc_ring': ('npc_ren', 1, 4), 'npc_shoes': ('npc_ren', 1, 5), 'npc_necklace': ('npc_ren', 1, 6),
    'npc_hat_m': ('npc_may', 1, 1), 'npc_hat_f': ('npc_non_nu', 2, 2), 'npc_coat_m': ('npc_may', 1, 3),
    'npc_coat_f': ('npc_may', 2, 4), 'npc_jewel': ('npc_may', 1, 5),
    'npc_gear': ('npc_nhom', 2, 2), 'npc_craft_gear': ('npc_nhom', 2, 3),
}
# Các hình trên đồ lại bằng tay cho bớt nét AI (npc_tay.py): tấm → tên theo thứ tự ô; TAY: tấm → lần vẽ được dùng.
SHEETS = {
    'npc_tay_ren': ['npc_hat', 'npc_coat', 'npc_weapon', 'npc_ring', 'npc_shoes', 'npc_necklace'],
    'npc_tay_may': ['npc_hat_m', 'npc_hat_f', 'npc_coat_m', 'npc_coat_f', 'npc_jewel'],
    'npc_tay_nhom': ['npc_gear', 'npc_craft_gear'],
}
TAY = {'npc_tay_ren': 1, 'npc_tay_may': 2, 'npc_tay_nhom': 1}


def keep_colour(piece, first):
    """Hình đồ lại (piece) lấy lại màu của hình đã chọn (first), từng mảng phẳng một: Codex đồ thép xám thành xanh, lưỡi kiếm nung
    thành đỏ máu. Nét mực giữ nguyên."""
    first = first.crop(first.getbbox()).resize(piece.size, Image.LANCZOS)
    a, b = np.asarray(piece.convert('RGBA')).astype(float), np.asarray(first.convert('RGBA')).astype(float)
    la, lb = color.rgb2lab(a[..., :3] / 255), color.rgb2lab(b[..., :3] / 255)
    flat = piece.convert('RGB').filter(ImageFilter.MedianFilter(5)).quantize(14, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    # Hai tông sát nhau là một mảng vẽ hơi lem: gộp, không thì mảng đó loang màu.
    paint = color.rgb2lab(np.array(flat.getpalette()[:42]).reshape(-1, 3) / 255)
    group = np.arange(len(paint))
    for i in range(len(paint)):
        for j in range(i):
            if np.linalg.norm(paint[i] - paint[j]) < 11:
                group[group == group[i]] = group[j]
    tone = group[np.asarray(flat)]
    body = (a[..., 3] > 200) & (la[..., 0] > 26)
    both = body & (b[..., 3] > 200) & (lb[..., 0] > 26)
    area, shift = np.zeros(tone.shape, int), [np.zeros(3)]
    for t in np.unique(tone[body]):
        label, count = nd.label(nd.binary_opening(body & (tone == t), iterations=1))
        for i in range(1, count + 1):
            seen = (label == i) & both
            if seen.sum() < 60:
                continue
            area[label == i] = len(shift)
            shift.append((np.median(lb[seen], 0) - np.median(la[seen], 0)) * (0.7, 1, 1))
    near = nd.distance_transform_edt(area == 0, return_distances=False, return_indices=True)
    move = np.array(shift)[area[tuple(near)]]
    la += move * np.clip((la[..., :1] - 14) / 20, 0, 1)
    a[..., :3] = np.clip(color.lab2rgb(la) * 255, 0, 255)
    return Image.fromarray(a.astype(np.uint8))


# Vẽ theo lối tô tay ngay từ đầu, không cần đồ lại.
INKED = {'npc_pet': ('npc_thu', 2, 5)}


def drawn():
    """Tấm Codex nằm ở raw/, git không giữ: không có thì hình đang dùng để nguyên."""
    for job, names in SHEETS.items():
        if not (icon.HERE / f'raw/{job}/out_{TAY[job]}.png').exists():
            print('không có tấm vẽ, giữ hình cũ:', job)
            continue
        spec, family = icon.spec(job)
        for name, piece, cell in zip(names, icon.pieces(job, TAY[job]), spec['cells']):
            first, run, number = CHOSEN[name]
            yield name, icon.build(keep_colour(piece, icon.pieces(first, run)[number - 1]), cell, family)
    for name, (job, run, number) in INKED.items():
        if not (icon.HERE / f'raw/{job}/out_{run}.png').exists():
            print('không có tấm vẽ, giữ hình cũ:', job)
            continue
        spec, family = icon.spec(job)
        yield name, icon.build(icon.pieces(job, run)[number - 1], spec['cells'][number - 1], family)


if __name__ == '__main__':
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else cards.GA / 'ui'
    for name, im in [*build().items(), *drawn()]:
        im.save(out / f'{name}.png')
