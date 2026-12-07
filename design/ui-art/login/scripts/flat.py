"""Clean a Codex background (hướng B, 07/12): crop 16:9 / 9:16, remove the grain / soft texture that reads as AI with
an edge-preserving guided filter (gradients and shape edges stay, noise goes), upscale to 1920x1080 / 1080x1920.
python3.13 flat.py in.png out.png [radius] [eps] [vị trí cắt 0..1, 0,5 = giữa; splash có nhân vật đứng dưới dùng 0,85]"""
import sys
import numpy as np
from PIL import Image

def box(a, r):
    """mean over a (2r+1)^2 window, edges clamped (integral image)."""
    p = np.pad(a, ((r + 1, r), (r + 1, r)) + ((0, 0),) * (a.ndim - 2), mode='edge')
    c = p.cumsum(0).cumsum(1)
    k = 2 * r + 1
    return (c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]) / (k * k)

def guided(img, r, eps):
    """per-channel self-guided filter (He et al.): smooths flat areas, keeps edges."""
    out = np.empty_like(img)
    for ch in range(3):
        I = img[..., ch]
        m = box(I, r); v = box(I * I, r) - m * m
        a = v / (v + eps); b = m - a * m
        out[..., ch] = box(a, r) * I + box(b, r)
    return out

src, dst = sys.argv[1], sys.argv[2]
r = int(sys.argv[3]) if len(sys.argv) > 3 else 3
eps = float(sys.argv[4]) if len(sys.argv) > 4 else 0.0008
at = float(sys.argv[5]) if len(sys.argv) > 5 else 0.5
im = Image.open(src).convert('RGB')
W, H = im.size
if W > H:
    h = round(W * 9 / 16); t = round((H - h) * at); im = im.crop((0, t, W, t + h)); size = (1920, 1080)
else:
    w = round(H * 9 / 16); l = round((W - w) * at); im = im.crop((l, 0, l + w, H)); size = (1080, 1920)
a = np.asarray(im, float) / 255
a = guided(a, r, eps)
im = Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).resize(size, Image.LANCZOS)
im.save(dst)
print(dst, im.size)
