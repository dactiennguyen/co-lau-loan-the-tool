"""edge_aa.py: làm mượt mép ngoài 3 tấm cải trang (ai/<bộ>/pose/out/<tấm>.png), ghi đè tại chỗ.
posesheet.py khoá nền cứng nên alpha gần như chỉ 0 hoặc 255: đường bao thành bậc thang (cải trang gốc 1.2.1 có ~17 % điểm
viền bán trong suốt, tấm mới ~1 %). Mỗi khung (theo .meta): phóng alpha ×S, làm mờ Gauss SIGMA điểm tấm, cắt ngưỡng 128 ra
đường bao mượt, thu về lấy tỉ lệ phủ làm alpha, chỉ trong dải 1 điểm quanh mép; điểm trước trong suốt nay có alpha lấy màu
điểm đặc gần nhất (viền tối). Không đổi màu bên trong, hình lệch ~0,2 % số điểm (toàn ở mép). SIGMA 0,8 giữ góc nhọn; 1,2 làm
tròn góc.
Chạy sau posesheet.py, trước icon.py và install.py. Tấm đã làm (md5 trong pose/out/edge_aa.json) thì bỏ qua.
  /opt/homebrew/bin/python3.13 edge_aa.py"""
import hashlib
import json
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from cmeta import meta

HERE = Path(__file__).resolve().parent
SETS = {'pirate_c_s': 140700, 'ninja_c_s': 140800, 'samurai_c_s': 140900}
S, SIGMA = 4, 0.8


def aa(frame):
    a = np.asarray(frame).astype(np.float32); al = a[..., 3]
    solid = al >= 128
    if not solid.any(): return frame
    big = nd.gaussian_filter(np.repeat(np.repeat(al, S, 0), S, 1), SIGMA * S)
    cov = (big >= 128).astype(np.float32).reshape(al.shape[0], S, al.shape[1], S).mean((1, 3)) * 255
    band = nd.binary_dilation(solid) & ~nd.binary_erosion(solid)
    na = np.where(band, cov, al)
    idx = nd.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    rgb = a[..., :3].copy(); empty = ~solid
    rgb[empty] = a[..., :3][idx[0][empty], idx[1][empty]]
    return Image.fromarray(np.dstack([rgb, na]).clip(0, 255).astype(np.uint8), 'RGBA')


def md5(p): return hashlib.md5(p.read_bytes()).hexdigest()


for key, n in SETS.items():
    out = HERE / 'ai' / key / 'pose/out'; png = out / f'{n}.png'; stamp = out / 'edge_aa.json'
    if stamp.exists() and json.loads(stamp.read_text()).get('md5') == md5(png):
        print(key, n, 'đã làm'); continue
    m = meta(n, out / f'{n + 99}.meta.bytes'); im = Image.open(png).convert('RGBA')
    for x, y, w, h in m['frames']:
        if w and h: im.paste(aa(im.crop((x, y, x + w, y + h))), (x, y))
    im.save(png)
    stamp.write_text(json.dumps({'md5': md5(png), 'S': S, 'sigma': SIGMA}) + '\n')
    print(key, n, 'xong')
