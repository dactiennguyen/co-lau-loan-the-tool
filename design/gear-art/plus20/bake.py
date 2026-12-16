"""Dữ liệu hiệu ứng vũ khí +17…+20 cho game (docs/app/character-sprites.md#vũ-khí-17-20).

  python3.13 design/gear-art/plus20/bake.py

Đọc crescent.png (tranh vầng lửa, nền trong) và các tấm vũ khí cấp 151, ghi ra games/Assets/GameAssets/vfx/plus20/:
  crescent_fire.png, crescent_lightning.png, crescent_frost.png   vầng chém theo hệ, đã kèm quầng toả
  flames.json   chân lửa của từng khung vũ khí: [x0, x1, y0 … y8] (điểm ảnh tấm, gốc là góc trên-trái khung)
Cần numpy, scipy, Pillow."""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
OUT = ROOT / 'games/Assets/GameAssets/vfx/plus20'
sys.path.insert(0, str(HERE.parent))
import compose as C  # noqa: E402

WEAPONS = (88900, 89400, 89500, 89600, 89700, 89800)
ROUND = 89600          # Nhật Nguyệt Luân: lửa mọc từ vành trên, để thoáng lòng vòng
SAMPLES = 9
SLASH = 2              # động tác chém; bước 1, 2 là khung vệt chém
HAND_X, REACH_X = 76, 210
CRESCENT_HEIGHT, PAD = 400, 36
# màu theo độ sáng của tranh: gốc → thân → ruột → trắng
RAMPS = {
    'fire': [(0, (184, 18, 0)), (.16, (247, 51, 3)), (.36, (255, 110, 5)), (.58, (255, 189, 31)), (.80, (255, 240, 117)), (1, (255, 255, 235))],
    'lightning': [(0, (44, 10, 150)), (.16, (78, 34, 226)), (.36, (112, 84, 255)), (.58, (158, 150, 255)), (.80, (214, 218, 255)), (1, (255, 255, 255))],
    'frost': [(0, (0, 62, 150)), (.16, (4, 112, 214)), (.36, (22, 164, 245)), (.58, (98, 212, 255)), (.80, (196, 244, 255)), (1, (255, 255, 255))],
}


def ramp(v, stops):
    at = [s[0] for s in stops]
    return np.stack([np.interp(v, at, [s[1][i] / 255 for s in stops]) for i in range(3)], -1)


def crescents():
    im = Image.open(HERE / 'crescent.png').convert('RGBA')
    h = CRESCENT_HEIGHT
    a = np.asarray(im.resize((round(im.width * h / im.height), h), Image.LANCZOS)).astype(np.float32) / 255
    a = np.pad(a, ((PAD, PAD), (PAD, PAD), (0, 0)))
    rgb, alpha = a[..., :3], a[..., 3]
    light = np.clip(rgb @ np.array([.45, .45, .10]) * 1.12, 0, 1) ** 1.35
    glow = np.clip(nd.gaussian_filter(alpha, 6) * .55 + nd.gaussian_filter(alpha, 15) * .5, 0, 1) * .8
    for name, stops in RAMPS.items():
        art = ramp(light, stops)
        if name == 'fire':
            art = art * .7 + rgb * .3
        halo = np.array(stops[2][1]) / 255
        total = alpha + glow * (1 - alpha)
        mixed = (art * alpha[..., None] + halo * (glow * (1 - alpha))[..., None]) / np.maximum(total, 1e-4)[..., None]
        mixed[total < 1e-3] = halo
        out = np.dstack([mixed, total]).clip(0, 1)
        Image.fromarray((out * 255 + .5).astype(np.uint8)).save(OUT / f'crescent_{name}.png', optimize=True)
    print('crescent', a.shape[1], 'x', a.shape[0])


def flames(sheet):
    frames, actions, image, _ = C.meta(sheet)
    slash = {actions[SLASH][1][0]: actions[SLASH][1][1], actions[SLASH][2][0]: actions[SLASH][2][1]}
    subs, reach = [], []
    for i, (x, y, w, h) in enumerate(frames):
        mask = np.asarray(image.crop((x, y, x + w, y + h)).getchannel('A')) > 110
        ys, xs = np.where(mask)
        if not len(xs):
            subs.append([])
            continue
        smear = i in slash
        x0, x1 = xs.min(), xs.max()
        if smear:
            reach.append(x0 + slash[i])
            x1 = min(x1, HAND_X - slash[i])
        root = []
        for at in np.linspace(x0, x1, SAMPLES):
            near = ys[np.abs(xs - at) <= max(2, (x1 - x0) / 24)]
            if not len(near):
                root.append(root[-1] if root else float(ys.mean()))
                continue
            top, low = np.percentile(near, 6), np.percentile(near, 94)
            root.append(low - .35 * min(low - top, 60) if smear else top + (.16 if sheet == ROUND else .42) * min(low - top, 44))
        root = nd.gaussian_filter1d(np.array(root, float), .6, mode='nearest')
        subs.append([int(x0), int(x1)] + [round(float(v), 1) for v in root])
    return {'id': sheet + 99, 'reach': round(float(np.clip((62 - min(reach)) / REACH_X, .58, 1)), 3), 'subs': subs}


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    crescents()
    data = {'weapons': [flames(n) for n in WEAPONS]}
    for w in data['weapons']:
        print(w['id'], w['reach'], len(w['subs']))
    text = json.dumps(data, separators=(',', ':')).replace('{"id"', '\n{"id"')
    (OUT / 'flames.json').write_text(text + '\n')
