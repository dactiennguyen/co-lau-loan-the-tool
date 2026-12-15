"""Khử răng cưa tấm thú cưng vẽ mới (9310 Linh Điểu, 9311 Thần Long, 9319 Hồ Ly) cho giống thú gốc
9300–9302; giữ nguyên ô, neo, dáng. Kim Thiềm 9312 đã mượt sẵn.

    /opt/homebrew/bin/python3.13 design/pet-art/smooth_edge.py sheet <số>...     sửa pets-wings/pet_<số>.png tại chỗ
    /opt/homebrew/bin/python3.13 design/pet-art/smooth_edge.py icon <số>...      sửa items/i<số>.png + data/icons

Mỗi ô: phóng 4 lần, lọc trung vị theo màu nhân alpha (nắn bậc thang thành đường trơn mà không nhoè như làm mờ), thu lại bằng
trung bình ô; mép ngoài mềm ~1,5 px như Chồn; viền gần đen kéo về sắc tối ấm. Chỉ chạy MỘT lần trên mỗi tấm: STAMP ghi md5.
"""
import hashlib
import json
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / 'design' / 'icon-art'))
from cards import card  # noqa: E402

GA = ROOT / 'games' / 'Assets' / 'GameAssets'
STAMP = HERE / 'smooth_edge.json'
LUM = np.array([.3, .59, .11])
Z = 4
INK = {9310: (74, 20, 20), 9311: (44, 34, 16), 9319: (66, 24, 20)}
INK.update({343: INK[9310], 344: INK[9311], 410: INK[9319]})


def smooth(p, size=9, sharp=.5):
    """p: RGBA float nhân alpha trước, 0..255 -> cùng cỡ, đường biên trơn."""
    h, w = p.shape[:2]
    pad = 3
    q = np.pad(p, ((pad, pad), (pad, pad), (0, 0)), mode='edge')
    up = np.dstack([np.asarray(Image.fromarray(q[..., i].astype(np.float32)).resize(((w + 2 * pad) * Z, (h + 2 * pad) * Z), Image.BICUBIC))
                    for i in range(4)])
    r = int(size / 2)
    yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
    disc = xx ** 2 + yy ** 2 <= (size / 2) ** 2
    up = np.dstack([nd.median_filter(up[..., i], footprint=disc) for i in range(4)])
    out = up.reshape(h + 2 * pad, Z, w + 2 * pad, Z, 4).mean((1, 3))
    # nét nhẹ trên độ sáng, kẹp trong min/max 3×3: không quầng, không đổi sắc
    l = out[..., :3] @ LUM
    new = np.clip(l + sharp * (l - nd.gaussian_filter(l, 1)), nd.minimum_filter(l, 3), nd.maximum_filter(l, 3))
    solid = out[..., 3:] > 250
    k = np.where(solid, (np.maximum(new, 1) / np.maximum(l, 1))[..., None], 1)
    out[..., :3] = np.clip(out[..., :3] * k, 0, 255)
    return np.clip(out[pad:-pad, pad:-pad], 0, 255)


def frame(a, ink):
    p = np.pad(a, ((2, 2), (2, 2), (0, 0)))
    p[..., :3] *= p[..., 3:] / 255
    q = smooth(p)
    # sát mép nắn mạnh, trong lòng nắn nhẹ: giữ mắt, mỏ, vảy
    deep = np.clip((nd.distance_transform_edt(p[..., 3] > 128) - 4) / 2, 0, 1)[..., None]
    q += (smooth(p, size=5, sharp=.9) - q) * deep
    al = nd.gaussian_filter(q[..., 3], .45)
    rgb = q[..., :3] / np.maximum(q[..., 3:], 1) * 255
    ok = q[..., 3] > np.maximum(nd.maximum_filter(q[..., 3], 3) * .6, 20)      # so với quanh nó: chữ z, tim mờ dần vẫn giữ màu riêng
    i = nd.distance_transform_edt(~ok, return_distances=False, return_indices=True)
    rgb = np.clip(rgb[i[0], i[1]], 0, 255)
    # viền ngoài: chỉ điểm tối trong 3,5 px sát mép
    near = np.clip(4.5 - nd.distance_transform_edt(al > 128), 0, 1)
    l = rgb @ LUM
    w = near * np.clip((75 - l) / 35, 0, 1) * ~((rgb[..., 2] > rgb[..., 0] * .8) & (rgb[..., 2] > 45))      # không đụng chữ Zz tím, giọt nước
    rgb += (np.array(ink, float) - rgb) * (w * .85)[..., None]
    return np.dstack([rgb, np.where(al < 6, 0, al)])[2:-2, 2:-2]


def once(key, path):
    done = json.loads(STAMP.read_text()) if STAMP.exists() else {}
    if done.get(key) == hashlib.md5(path.read_bytes()).hexdigest():
        print(key, 'đã làm, bỏ qua')
        return None
    return done


def save(key, path, a, done):
    Image.fromarray(a.round().astype(np.uint8), 'RGBA').save(path)
    done[key] = hashlib.md5(path.read_bytes()).hexdigest()
    STAMP.write_text(json.dumps(done, indent=1, sort_keys=True) + '\n')
    print(key, 'ok')


def sheet(n):
    path = GA / 'pets-wings' / f'pet_{n}.png'
    done = once(f'pet_{n}', path)
    if done is None:
        return
    d = json.loads((GA / 'pets-wings' / f'pet_{n}.pet.bytes').read_text())
    a = np.asarray(Image.open(path).convert('RGBA')).astype(float)
    k = round(a.shape[1] / d['size'][0])
    out = a.copy()
    for b in {(f['x'], f['y'], f['w'], f['h']) for f in d['frames']}:
        x, y, w, h = (round(v * k) for v in b)
        out[y:y + h, x:x + w] = frame(a[y:y + h, x:x + w], INK[n])
    save(f'pet_{n}', path, out, done)


def icon(n):
    path = GA / 'items' / f'i{n}.png'
    done = once(f'i{n}', path)
    if done is None:
        return
    a = np.asarray(Image.open(path).convert('RGBA')).astype(float)
    bg = card('tim')[..., :3]
    s = slice(7, 89)                                    # lòng thẻ; khung thẻ giữ nguyên
    far = np.abs(a[s, s, :3] - bg[s, s]).max(-1)
    lab, m = nd.label(far < 26)
    # nền: mảng chạm mép trên / hai bên; mảng kín chỉ khi đúng màu thẻ (lông trắng của Hồ Ly gần màu thẻ)
    rim = set(lab[0]) | set(lab[:, 0]) | set(lab[:, -1])
    back = np.isin(lab, [i for i in range(1, m + 1) if (i in rim and (lab == i).sum() > 60) or ((lab == i).sum() > 12 and np.median(far[lab == i]) < 8)])
    pic = np.dstack([a[s, s, :3], np.where(back, 0, 255)])
    q = frame(np.pad(pic, ((6, 6), (6, 6), (0, 0)), mode='edge'), INK[n])[6:-6, 6:-6]
    out = a.copy()
    k = q[..., 3:] / 255
    out[s, s, :3] = q[..., :3] * k + bg[s, s] * (1 - k)
    save(f'i{n}', path, out, done)
    subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(path), '-o', str(ROOT / 'data' / 'icons' / f'i{n}.webp')], check=True)


if __name__ == '__main__':
    for n in sys.argv[2:]:
        {'sheet': sheet, 'icon': icon}[sys.argv[1]](int(n))
