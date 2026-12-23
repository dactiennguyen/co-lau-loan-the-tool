"""raw/<job>/out.png -> raw/<new>/out.png with the two clouds at the feet enlarged and inked again. python3.13 clouds.py JOB NEW 1.13"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as nd
D = Path(__file__).resolve().parents[1]
TOP, INK, INK_RGB = 760, 8.5, (8, 4, 40)      # clouds lie below this line; width and colour of their outline

if __name__ == '__main__':
    job, new, k = sys.argv[1], sys.argv[2], float(sys.argv[3])
    im = Image.open(D / 'raw' / job / 'out.png').convert('RGB')
    a = np.asarray(im).astype(float)
    H, W = a.shape[:2]
    r, g, b = np.moveaxis(a, -1, 0)
    y, x = np.mgrid[:H, :W]
    lab, _ = nd.label(nd.binary_closing((b > 150) & (g > 105) & (b >= r) & (y > TOP), iterations=6))
    for i in np.argsort(-np.bincount(lab.ravel())[1:])[:2] + 1:
        paint = nd.binary_fill_holes(lab == i)
        ys, xs = np.where(paint)
        # the outer edge and the bottom stay, so the plate keeps its width
        ax, ay = (xs.min() if xs.mean() < W / 2 else xs.max()), ys.max()
        at = [ay + (y - ay) / k, ax + (x - ax) / k]
        src = nd.distance_transform_edt(~paint, return_distances=False, return_indices=True)
        fill = np.dstack([nd.map_coordinates(a[..., c][tuple(src)], at, order=1, mode='nearest') for c in range(3)])
        inside = nd.gaussian_filter(nd.map_coordinates(nd.binary_erosion(paint, iterations=2).astype(float), at, order=1), 1.6)
        out = nd.distance_transform_edt(inside < 0.5)
        ink = np.clip(INK + 0.5 - out, 0, 1)[..., None]
        old = nd.binary_dilation(paint, iterations=14) & (y > ys.mean()) & ~((r > 200) & (b < 120))      # what is left of the small cloud
        a[old & (ink[..., 0] == 0)] = (255, 0, 255)
        a = a * (1 - ink) + np.array(INK_RGB) * ink
        t = np.clip((inside[..., None] - 0.5) * 3 + 0.5, 0, 1)
        a = a * (1 - t) + fill * t
    (D / 'raw' / new).mkdir(exist_ok=True)
    Image.fromarray(a.round().clip(0, 255).astype(np.uint8)).save(D / 'raw' / new / 'out.png')
